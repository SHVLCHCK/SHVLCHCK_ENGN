// 261228_code
// 261228_documentation
using System.Numerics;

namespace Shvlchck.Physics;

/// <summary>
/// A solid thing that moves, turns, and can be shoved at any place, such as the body of a car. Add it to a
/// <see cref="PhysicsWorld"/>, which moves it.
/// </summary>
/// <remarks>
/// It touches the fixed surfaces of the world with a few balls that sit at fixed places in it. Other bodies touch it at its bars, or
/// at its balls when it has no bars. It does not notice <see cref="Ball"/>, <see cref="MovingSurface"/> or <see cref="Area"/>.<br/>
/// Its own directions are those of the world while it is not turned: X points to its right, Y up, and Z backward.
/// </remarks>
public sealed class Body
{
    private readonly List<Contact> contacts = [];
    private readonly PreciseVector turningMass;
    private readonly WorldBar[] bars;

    /// <summary>Creates a body that lies still at the middle of the world.</summary>
    /// <param name="shape">How heavy it is, and what it touches surfaces with.</param>
    /// <param name="highestSpeed">
    /// The body never gets faster than this, in units per second, and does not spin so fast that one of its balls would. A higher
    /// limit does no harm, but a very fast body takes more time to calculate.
    /// </param>
    /// <exception cref="ArgumentException">Thrown when a number makes no sense, or when the shape has no balls.</exception>
    public Body(BodyShape shape, float highestSpeed)
    {
        ArgumentNullException.ThrowIfNull(shape);
        shape.ThrowIfWrong();
        NumberCheck.ThrowIfNotAboveZero(highestSpeed, nameof(highestSpeed));
        Shape = shape;
        HighestSpeed = highestSpeed;

        // A solid box with this size and mass. Each number says how hard it is to turn around one of its own axes.
        PreciseVector size = PreciseVector.From(shape.Size);
        double part = (double)shape.Mass / 12.0;
        turningMass = new PreciseVector(
            part * ((size.Y * size.Y) + (size.Z * size.Z)),
            part * ((size.X * size.X) + (size.Z * size.Z)),
            part * ((size.X * size.X) + (size.Y * size.Y)));

        foreach (BodyBall ball in shape.Balls)
        {
            FarthestBall = Math.Max(FarthestBall, PreciseVector.From(ball.Position).Length);
            SmallestRadius = Math.Min(SmallestRadius, ball.Radius);
        }

        bars = shape.Bars.Count > 0
            ? [.. shape.Bars.Select(bar => CreateBar(bar.Start, bar.End, bar.Radius))]
            : [.. shape.Balls.Select(ball => CreateBar(ball.Position, ball.Position, ball.Radius))];

        foreach (WorldBar bar in bars)
        {
            double farthestEnd = Math.Max(bar.Start.Length, bar.GetPlace(1.0).Length);
            FarthestBarEnd = Math.Max(FarthestBarEnd, farthestEnd);
            OuterRadius = Math.Max(OuterRadius, farthestEnd + bar.Radius);
            SmallestRadius = Math.Min(SmallestRadius, bar.Radius);
        }
    }

    /// <summary>Gets what the body is like.</summary>
    public BodyShape Shape { get; }

    /// <summary>
    /// Gets the speed, in units per second, that a step keeps the body to. A <see cref="Velocity"/> that is set directly can be
    /// higher until the next step.
    /// </summary>
    public float HighestSpeed { get; }

    /// <summary>Gets where the middle is, around which the body turns. <see cref="PlaceAt"/> puts it somewhere else.</summary>
    public Vector3 Position => ExactPosition.ToVector3();

    /// <summary>Gets where the middle was before the last step, for smooth drawing.</summary>
    public Vector3 PreviousPosition { get; private set; }

    /// <summary>Gets how the body is turned.</summary>
    public Quaternion Rotation => ExactRotation.ToQuaternion();

    /// <summary>Gets how the body was turned before the last step, for smooth drawing.</summary>
    public Quaternion PreviousRotation { get; private set; } = Quaternion.Identity;

    /// <summary>Gets or sets where the middle moves, and how far in one second.</summary>
    public Vector3 Velocity
    {
        get => ExactVelocity.ToVector3();
        set => ExactVelocity = ExactInput.ToExact(value, nameof(Velocity));
    }

    /// <summary>
    /// Gets or sets how the body turns. The direction is the axis, and the length is the angle in one second, in radians. Seen
    /// from the tip of the axis, it turns counterclockwise.
    /// </summary>
    public Vector3 Spin
    {
        get => ExactSpin.ToVector3();
        set => ExactSpin = ExactInput.ToExact(value, nameof(Spin));
    }

    /// <summary>
    /// Gets every push that surfaces and other bodies gave the body in the last step, in order. The list is empty while nothing
    /// touches it. <see cref="Contact.Strength"/> is how much the push changed the speed of the whole body.
    /// </summary>
    public IReadOnlyList<Contact> Contacts => contacts;

    internal PreciseVector ExactPosition { get; set; }

    internal PreciseVector ExactVelocity { get; set; }

    internal PreciseVector ExactSpin { get; set; }

    internal PreciseRotation ExactRotation { get; set; } = PreciseRotation.None;

    /// <summary>How far the center of a ball is from the middle at most.</summary>
    internal double FarthestBall { get; }

    /// <summary>The smallest radius of all balls and bars.</summary>
    internal double SmallestRadius { get; } = double.PositiveInfinity;

    /// <summary>How many bars other bodies touch. A body without bars has one for each ball.</summary>
    internal int BarCount => bars.Length;

    /// <summary>How far an end of a bar is from the middle at most.</summary>
    internal double FarthestBarEnd { get; }

    /// <summary>No other body can touch this one farther away from its middle than this.</summary>
    internal double OuterRadius { get; }

    /// <summary>The energy of its movement and of its spin together.</summary>
    internal double Energy =>
        0.5 * ((Shape.Mass * ExactVelocity.LengthSquared) + PreciseVector.Dot(ExactSpin, GetSwing(ExactSpin)));

    /// <summary>Puts the body somewhere else, where it lies still. It is drawn there right away, and does not fly there.</summary>
    /// <param name="position">Where the middle is. Leave some space between its balls and every surface.</param>
    /// <param name="rotation">How it is turned.</param>
    public void PlaceAt(Vector3 position, Quaternion rotation)
    {
        ExactRotation = PreciseRotation.From(rotation, nameof(rotation));
        ExactPosition = ExactInput.ToExact(position, nameof(position));
        ExactVelocity = PreciseVector.Zero;
        ExactSpin = PreciseVector.Zero;
        BeginStep();
    }

    /// <summary>Finds where a place of the body is in the world now.</summary>
    /// <param name="placeInBody">The place, seen from the middle of the body while it is not turned.</param>
    public Vector3 GetPlace(Vector3 placeInBody)
    {
        return (ExactPosition + ExactRotation.Rotate(PreciseVector.From(placeInBody))).ToVector3();
    }

    /// <summary>Finds where a direction of the body points in the world now. (0, 0, -1) gives where its front points.</summary>
    /// <param name="directionInBody">The direction while the body is not turned.</param>
    public Vector3 GetDirection(Vector3 directionInBody)
    {
        return ExactRotation.Rotate(PreciseVector.From(directionInBody)).ToVector3();
    }

    /// <summary>Finds how a place of the body moves, with its spin.</summary>
    /// <param name="place">The place, in the world.</param>
    /// <returns>Where it moves, and how far in one second.</returns>
    public Vector3 GetVelocityAt(Vector3 place)
    {
        return GetVelocityAt(PreciseVector.From(place) - ExactPosition).ToVector3();
    }

    /// <summary>
    /// Finds how heavy the body feels to a shove. In line with its middle, that is its whole mass. Elsewhere it is less, because
    /// the body also turns away. To change the speed of the place by 2, shove with 2 times this.
    /// </summary>
    /// <param name="place">Where the shove would be, in the world.</param>
    /// <param name="direction">Where it would go. Its length does not matter, but it must not be 0.</param>
    public float GetMassAt(Vector3 place, Vector3 direction)
    {
        return (float)GetMassAt(PreciseVector.From(place) - ExactPosition, ExactInput.ToExactDirection(direction, nameof(direction)));
    }

    /// <summary>Shoves the body at a place, which changes <see cref="Velocity"/> and <see cref="Spin"/> at once.</summary>
    /// <remarks>
    /// A shove is a mass times a speed. For something that pushes all the time, such as a spring, shove once in each step with its
    /// force times the length of the step. A force is a mass times what it makes the body faster in one second.
    /// </remarks>
    /// <param name="shove">The direction and the strength.</param>
    /// <param name="place">Where, in the world. It can also be outside the body.</param>
    public void Shove(Vector3 shove, Vector3 place)
    {
        Shove(ExactInput.ToExact(shove, nameof(shove)), ExactInput.ToExact(place, nameof(place)) - ExactPosition);
    }

    /// <param name="lever">The place, seen from the middle, in the directions of the world.</param>
    internal PreciseVector GetVelocityAt(PreciseVector lever)
    {
        return ExactVelocity + PreciseVector.Cross(ExactSpin, lever);
    }

    /// <param name="lever">The place, seen from the middle, in the directions of the world.</param>
    /// <param name="direction">Where the shove would go. Its length is 1.</param>
    internal double GetMassAt(PreciseVector lever, PreciseVector direction)
    {
        PreciseVector turn = PreciseVector.Cross(lever, direction);
        return 1.0 / ((1.0 / Shape.Mass) + PreciseVector.Dot(turn, GetSpinFrom(turn)));
    }

    /// <param name="shove">The direction and the strength.</param>
    /// <param name="lever">The place, seen from the middle, in the directions of the world.</param>
    internal void Shove(PreciseVector shove, PreciseVector lever)
    {
        ExactVelocity += shove / Shape.Mass;
        ExactSpin += GetSpinFrom(PreciseVector.Cross(lever, shove));
    }

    /// <summary>Moves and turns the body with the speed that it has.</summary>
    /// <param name="seconds">How much time passes.</param>
    /// <param name="wayOut">A small correction of the place for a body that is inside something.</param>
    internal void Move(double seconds, PreciseVector wayOut)
    {
        ExactPosition += (ExactVelocity * seconds) + wayOut;

        // What turns freely keeps its swing. Its spin changes when it is harder to turn around one axis than around another. The
        // energy stays the same then, and rounding must not add any.
        PreciseVector swing = GetSwing(ExactSpin);
        double energy = PreciseVector.Dot(ExactSpin, swing);
        ExactRotation = ExactRotation.Turn(ExactSpin * seconds);
        PreciseVector spin = GetSpinFrom(swing);
        double newEnergy = PreciseVector.Dot(spin, swing);
        ExactSpin = newEnergy > energy ? spin * Math.Sqrt(energy / newEnergy) : spin;
    }

    /// <summary>Finds where the bars are in the world now.</summary>
    /// <param name="places">Where to write them. It has room for <see cref="BarCount"/>.</param>
    internal void FindBars(Span<WorldBar> places)
    {
        for (int index = 0; index < bars.Length; index++)
        {
            WorldBar bar = bars[index];
            places[index] = new WorldBar(
                ExactPosition + ExactRotation.Rotate(bar.Start), ExactRotation.Rotate(bar.Way), bar.Radius);
        }
    }

    internal void BeginStep()
    {
        contacts.Clear();
        PreviousPosition = Position;
        PreviousRotation = Rotation;
    }

    internal void AddContact(in Contact contact)
    {
        contacts.Add(contact);
    }

    /// <summary>A bar whose places are seen from the middle of the body.</summary>
    private static WorldBar CreateBar(Vector3 start, Vector3 end, float radius)
    {
        PreciseVector exactStart = PreciseVector.From(start);
        return new WorldBar(exactStart, PreciseVector.From(end) - exactStart, radius);
    }

    /// <summary>How much turning is in a spin. Heavy and large things have more.</summary>
    private PreciseVector GetSwing(PreciseVector spin)
    {
        PreciseVector own = ExactRotation.RotateBack(spin);
        return ExactRotation.Rotate(new PreciseVector(own.X * turningMass.X, own.Y * turningMass.Y, own.Z * turningMass.Z));
    }

    private PreciseVector GetSpinFrom(PreciseVector swing)
    {
        PreciseVector own = ExactRotation.RotateBack(swing);
        return ExactRotation.Rotate(new PreciseVector(own.X / turningMass.X, own.Y / turningMass.Y, own.Z / turningMass.Z));
    }
}
