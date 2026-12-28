// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Particles;

/// <summary>One little picture that flies for a moment. Give it to <see cref="ParticleCloud.Add"/>.</summary>
/// <remarks>Lengths are in units of the world. Y is up in every <see cref="ParticleView"/>.</remarks>
/// <param name="Seconds">How long it is there, above 0.</param>
public readonly record struct Particle(float Seconds)
{
    /// <summary>Gets where its middle is.</summary>
    public Vector3 Position { get; init; }

    /// <summary>Gets where it was one step ago, so that it can be drawn in between.</summary>
    public Vector3 PreviousPosition { get; internal init; }

    /// <summary>Gets how fast it moves, in units each second. Everything below changes it over time.</summary>
    public Vector3 Velocity { get; init; }

    /// <summary>Gets a movement that is added all the time and never gets slower, such as wind or the rising of warm smoke.</summary>
    public Vector3 Drift { get; init; }

    /// <summary>Gets how much faster it falls each second, in units each second.</summary>
    public float Gravity { get; init; }

    /// <summary>Gets which part of its speed it loses each second, such as 2 for smoke that soon stands still.</summary>
    public float Slowing { get; init; }

    /// <summary>Gets how far its way along the ground bends each second, in radians, such as for a firefly.</summary>
    public float Bend { get; init; }

    /// <summary>Gets the height at which it stops and stays, or null when nothing stops it.</summary>
    public float? Ground { get; init; }

    /// <summary>Gets what else it does, such as bounce or follow the wind.</summary>
    public ParticleHabits Habits { get; init; }

    /// <summary>Gets how wide and high it is at first.</summary>
    public float Size { get; init; } = 1f;

    /// <summary>Gets how wide and high it is at the end, or null when it keeps its size.</summary>
    public float? EndSize { get; init; }

    /// <summary>Gets its color at first. The picture is multiplied by it, and an alpha below 1 makes it see-through.</summary>
    public Color Color { get; init; } = Color.White;

    /// <summary>Gets its color at the end, or null when it keeps its color.</summary>
    public Color? EndColor { get; init; }

    /// <summary>Gets how it fades.</summary>
    public ParticleFade Fade { get; init; }

    /// <summary>Gets the part of its time in which it appears slowly, from 0 to 1. With 0 it is there at once.</summary>
    public float AppearShare { get; init; }

    /// <summary>Gets how it shines in a dark world. The light becomes less while it fades.</summary>
    public Glow Glow { get; init; }

    /// <summary>Gets how far it is turned at first, in radians.</summary>
    public float Turn { get; init; }

    /// <summary>Gets how fast it turns, in radians each second.</summary>
    public float TurnSpeed { get; init; }

    /// <summary>Gets its part of the picture file, or null for the whole picture.</summary>
    public PixelRegion? Region { get; init; }

    /// <summary>Gets for how long it has been there, in seconds.</summary>
    public float Age { get; internal init; }

    /// <summary>Gets how much of its time is over, from 0 to 1.</summary>
    public float Share => Age / Seconds;

    /// <summary>Gives it one step later. Somebody else has to notice when its time is over.</summary>
    /// <param name="seconds">The length of the step.</param>
    /// <param name="wind">How the wind blows, in units each second.</param>
    internal Particle Move(float seconds, Vector3 wind = default)
    {
        Vector3 velocity = (Velocity * MathF.Max(1f - (Slowing * seconds), 0f)) - new Vector3(0f, Gravity * seconds, 0f);

        if (Bend != 0f)
        {
            velocity = Vector3.Transform(velocity, Quaternion.CreateFromAxisAngle(Vector3.UnitY, Bend * seconds));
        }

        velocity = Habits.PullOn(velocity, Position, seconds);
        Vector3 position = Habits.CircleOn(Position + ((velocity + Drift + (wind * Habits.WindShare)) * seconds), seconds);

        if (Ground is float ground && position.Y <= ground)
        {
            return Habits.Bounce > 0f
                ? BounceOff(ground, position, velocity, seconds)
                : this with { PreviousPosition = Position, Position = Position with { Y = ground }, Velocity = velocity, Age = Age + seconds };
        }

        return this with { PreviousPosition = Position, Position = position, Velocity = velocity, Age = Age + seconds };
    }

    /// <summary>Whether its burst comes in the next step.</summary>
    /// <param name="seconds">The length of the step.</param>
    internal bool BurstsWithin(float seconds)
    {
        float moment = MathF.Min(Habits.BurstAfter ?? Seconds, Seconds);
        return Age < moment && Age + seconds >= moment;
    }

    /// <summary>Gives how solid it is now, from 0 to 1.</summary>
    internal float GetOpacity()
    {
        float share = Share;
        float left = 1f - share;
        float appeared = AppearShare > 0f ? MathF.Min(share / AppearShare, 1f) : 1f;

        return Fade switch
        {
            ParticleFade.Even => appeared * left,
            ParticleFade.Late => appeared * (1f - (share * share)),
            ParticleFade.Early => appeared * left * left,
            _ => appeared,
        };
    }

    /// <summary>Stops mistakes where they are made. One wrong number would let the particle vanish without a reason.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfNotAboveZero(Seconds, nameof(Seconds));
        NumberCheck.ThrowIfNotFinite(Position, nameof(Position));
        NumberCheck.ThrowIfNotFinite(Velocity, nameof(Velocity));
        NumberCheck.ThrowIfNotFinite(Drift, nameof(Drift));
        NumberCheck.ThrowIfBelowZero(Size, nameof(Size));
        NumberCheck.ThrowIfBelowZero(EndSize ?? 0f, nameof(EndSize));
        NumberCheck.ThrowIfBelowZero(Slowing, nameof(Slowing));
        NumberCheck.ThrowIfNotFinite(Gravity, nameof(Gravity));
        NumberCheck.ThrowIfNotFinite(Bend, nameof(Bend));
        NumberCheck.ThrowIfNotFinite(Ground ?? 0f, nameof(Ground));
        NumberCheck.ThrowIfNotFinite(Turn, nameof(Turn));
        NumberCheck.ThrowIfNotFinite(TurnSpeed, nameof(TurnSpeed));
        NumberCheck.ThrowIfNotPart(AppearShare, nameof(AppearShare));
        Habits.ThrowIfWrong();
    }

    /// <summary>Lets it jump up again, a little slower each time, until it lies still.</summary>
    private Particle BounceOff(float ground, Vector3 position, Vector3 velocity, float seconds)
    {
        // Below this speed, nobody sees it jump, and it would tremble on the ground forever.
        const float SlowestJump = 0.35f;

        float age = Age + seconds;
        float turn = Turn + (TurnSpeed * Age);
        float up = -velocity.Y * Habits.Bounce;
        bool rests = up < SlowestJump;

        // The ground also slows it down along its way, and its turning.
        float along = (1f + Habits.Bounce) / 2f;
        float turnSpeed = rests ? 0f : TurnSpeed * along;

        return this with
        {
            PreviousPosition = Position,
            Position = position with { Y = ground },
            Velocity = rests ? Vector3.Zero : new Vector3(velocity.X * along, up, velocity.Z * along),
            Turn = turn - (turnSpeed * Age),
            TurnSpeed = turnSpeed,
            Age = age,
        };
    }
}
