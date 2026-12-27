// 261227_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Physics;

namespace Shvlchck.Cars;

/// <summary>
/// One wheel of a <see cref="Car"/>, for drawing it and for effects such as dust. It is no thing of its own in the world: it looks down
/// for the ground, and pushes the car there.
/// </summary>
public sealed class Wheel
{
    /// <summary>Ground that is steeper than this, seen from the car, is a wall. The wheels leave it to the car itself.</summary>
    private const float LeastUpright = 0.3f;

    /// <summary>The part of the car's weight that each of the four wheels carries.</summary>
    private const float WeightShare = 0.25f;

    private readonly Body body;
    private readonly CarSettings settings;
    private readonly Vector3 springTop;
    private readonly float grip;
    private readonly float radius;

    // These belong to the small step that is played now.
    private Vector3 normal;
    private Vector3 forward;
    private Vector3 toRight;
    private Vector3 pushPlace;
    private float load;
    private float sideMass;
    private float forwardMass;
    private float sideLimit;
    private float slowingLimit;
    private float drivingShove;

    // What the tire does is kept from one small step to the next. A car on a slope needs the same shoves again and again.
    private float sideShove;
    private float slowingShove;

    /// <param name="body">The car that it carries.</param>
    /// <param name="settings">Everything that changes how the car drives.</param>
    /// <param name="springTop">The upper end of its spring, measured from the middle of the car's weight.</param>
    /// <param name="isFront">True for a wheel that steers.</param>
    internal Wheel(Body body, CarSettings settings, Vector3 springTop, bool isFront)
    {
        this.body = body;
        this.settings = settings;
        this.springTop = springTop;
        IsFront = isFront;
        grip = isFront ? settings.Tires.FrontGrip : settings.Tires.RearGrip;
        radius = settings.Wheels.Radius;
    }

    /// <summary>Gets whether it is one of the two wheels that steer.</summary>
    public bool IsFront { get; }

    /// <summary>Gets whether it stands on something.</summary>
    public bool IsOnGround { get; private set; }

    /// <summary>Gets what the wheel stands on, or null in the air.</summary>
    public SurfaceMaterial? Ground { get; private set; }

    /// <summary>Gets how far the spring is pressed together, in meters.</summary>
    public float Compression { get; private set; }

    /// <summary>Gets how far the wheel points to the right for each meter that it points forward. It is the tangent of the angle.</summary>
    internal float Turn { get; private set; }

    /// <summary>Gets how far the wheel has rolled, in radians. Only the picture needs it.</summary>
    internal float RolledAngle { get; private set; }

    /// <summary>Gets how much the tire slips to the side, as a part of the speed.</summary>
    public float Slip { get; private set; }

    /// <summary>Gets the middle of the wheel, measured from the middle of the car's weight.</summary>
    public Vector3 PlaceInCar => springTop - new Vector3(0f, settings.Springs.Length - Compression, 0f);

    /// <summary>Gets how the wheel is turned in the car, by the steering and by rolling. It is only for the picture.</summary>
    public Quaternion RotationInCar =>
        Quaternion.CreateFromAxisAngle(Vector3.UnitY, -MathF.Atan(Turn)) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -RolledAngle);

    internal void Reset()
    {
        LeaveGround();
        Turn = 0f;
        RolledAngle = 0f;
    }

    /// <summary>Looks for the ground, and lets the spring push the car away from it.</summary>
    internal void StandOnGround(PhysicsWorld world, float turn, float seconds)
    {
        Turn = IsFront ? turn : 0f;
        Vector3 up = body.GetDirection(Vector3.UnitY);
        float reach = settings.Springs.Length + radius;

        if (world.LookAlong(body.GetPlace(springTop), -up, reach) is not LineHit hit
            || Directions.GetShare(up, hit.Normal) is not (>= LeastUpright and float upright)
            || Directions.LayOn(hit.Normal, body.GetDirection(new Vector3(Turn, 0f, -1f))) is not Vector3 forwardOnGround)
        {
            LeaveGround();
            return;
        }

        IsOnGround = true;
        Ground = hit.Material;
        Compression = reach - hit.Distance;
        normal = hit.Normal;
        forward = forwardOnGround;
        toRight = Directions.GetSquareTo(forward, normal);

        // A spring with this strength swings as often as the settings say, whatever the car weighs.
        float swing = MathF.Tau * settings.Springs.SwingsPerSecond;
        float mass = body.Shape.Mass * WeightShare;
        float closingSpeed = -Directions.GetShare(body.GetVelocityAt(hit.Position), normal) / upright;
        float push = mass * swing * ((swing * Compression) + (2f * settings.Springs.Calming * closingSpeed));

        // A spring only pushes. It never holds the car on the ground.
        load = MathF.Max(push, 0f) * seconds;
        body.Shove(normal * load, hit.Position);

        // Pushed at the ground, a car leans outward in a corner. Pushed at the height of its weight, it does not lean.
        float height = Directions.GetShare(body.Position - hit.Position, normal);
        pushPlace = hit.Position + (normal * height * (1f - settings.Tires.Lean));
    }

    /// <summary>Works out the limits of the tire for this small step, and starts with the shoves of the last one.</summary>
    /// <param name="pull">How much faster the engine makes the car in one second.</param>
    /// <param name="slowing">How much slower the brakes make the car in one second.</param>
    /// <param name="seconds">How long the small step is.</param>
    internal void PrepareTire(float pull, float slowing, float seconds)
    {
        if (!IsOnGround || Ground is null)
        {
            return;
        }

        Vector3 velocity = body.GetVelocityAt(pushPlace);
        float forwardSpeed = Directions.GetShare(velocity, forward);
        Slip = GetSlip(Directions.GetShare(velocity, toRight), forwardSpeed);
        RolledAngle = (RolledAngle + (forwardSpeed * seconds / radius)) % MathF.Tau;

        float mostShove = load * grip * Ground.Friction;
        sideLimit = mostShove * GetGripShare(Slip, Directions.GetLength(velocity));
        slowingLimit = (body.Shape.Mass * slowing * seconds) + (load * Ground.RollingResistance);
        drivingShove = Math.Clamp(body.Shape.Mass * pull * seconds, -mostShove, mostShove);
        sideMass = body.GetMassAt(pushPlace, toRight);
        forwardMass = body.GetMassAt(pushPlace, forward);

        (float side, float slowingBefore) = (sideShove, slowingShove);
        (sideShove, slowingShove) = Limit(side, slowingBefore, mostShove);
        Shove(sideShove, drivingShove + slowingShove);
    }

    /// <summary>Corrects the shoves of the tire. The wheels share the work, so this happens in several rounds.</summary>
    /// <param name="fall">The speed that gravity adds in this small step. Against it, a car on a slope stands still.</param>
    internal void HoldOn(Vector3 fall)
    {
        if (!IsOnGround || Ground is null)
        {
            return;
        }

        Vector3 velocity = body.GetVelocityAt(pushPlace) + fall;
        float wantedSide = sideShove - (Directions.GetShare(velocity, toRight) * sideMass);
        float wantedSlowing = slowingShove - (Directions.GetShare(velocity, forward) * forwardMass);
        (float side, float slowing) = Limit(wantedSide, wantedSlowing, load * grip * Ground.Friction);
        Shove(side - sideShove, slowing - slowingShove);
        (sideShove, slowingShove) = (side, slowing);
    }

    /// <summary>A tire has only so much grip, and what it uses for braking and driving is missing in a corner.</summary>
    private (float Side, float Slowing) Limit(float side, float slowing, float mostShove)
    {
        side = Math.Clamp(side, -sideLimit, sideLimit);
        slowing = Math.Clamp(slowing, -slowingLimit, slowingLimit);
        float along = drivingShove + slowing;
        float length = MathF.Sqrt((side * side) + (along * along));

        if (length <= mostShove)
        {
            return (side, slowing);
        }

        float share = mostShove / length;
        return (side * share, (along * share) - drivingShove);
    }

    private void Shove(float side, float along)
    {
        body.Shove((toRight * side) + (forward * along), pushPlace);
    }

    private float GetSlip(float sideSpeed, float forwardSpeed)
    {
        return MathF.Abs(sideSpeed) / MathF.Max(MathF.Abs(forwardSpeed), settings.Tires.SlowSpeed);
    }

    /// <summary>The grip rises with the slip up to the best one, and then falls to what a sliding tire has.</summary>
    private float GetGripShare(float slip, float speed)
    {
        TireSettings tires = settings.Tires;
        float rising = slip / tires.BestSlip;
        float falling = Math.Clamp((slip - tires.BestSlip) / (tires.SlidingSlip - tires.BestSlip), 0f, 1f);
        float share = rising < 1f ? rising : 1f + ((tires.SlidingGrip - 1f) * falling);
        return MathF.Max(share, 1f - (speed / tires.SlowSpeed));
    }

    private void LeaveGround()
    {
        IsOnGround = false;
        Ground = null;
        Compression = 0f;
        Slip = 0f;
        load = 0f;
        sideShove = 0f;
        slowingShove = 0f;
    }
}
