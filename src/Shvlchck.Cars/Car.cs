// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Physics;

namespace Shvlchck.Cars;

/// <summary>
/// A car with four wheels, an engine, brakes and steering. It knows nothing of roads, races or keys: it only needs a physics
/// world and what its driver does.
/// </summary>
/// <remarks>
/// In each step of the game, call <see cref="BeginStep"/> once. Then call <see cref="Drive"/> before each step of the physics
/// world. Four small steps of the world in one step of the game make the springs and the tires exact.<br/>
/// The car needs gravity. Its wheels stand only on the surfaces of the world. Other cars touch only its body.
/// </remarks>
public sealed class Car
{
    /// <summary>How often the wheels correct each other in a small step.</summary>
    private const int GripRounds = 8;

    /// <summary>A car without a driver's foot on a pedal holds its place when it is slower than this, in meters per second.</summary>
    private const float ParkingSpeed = 0.5f;

    private readonly CarSettings settings;
    private readonly PhysicsWorld world;
    private readonly Gearbox gearbox;
    private readonly SteeringGear steering;
    private readonly Balance balance;
    private readonly Wheel[] wheels;

    /// <summary>Creates a car and puts it into a world. It is in the middle of the world until <see cref="StandAt"/> moves it.</summary>
    /// <param name="settings">How the car drives, such as from <see cref="CarSettings.Load"/>.</param>
    /// <param name="world">The world with the ground and the gravity.</param>
    /// <exception cref="ArgumentException">Thrown when a value makes no sense.</exception>
    public Car(CarSettings settings, PhysicsWorld world)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(world);
        settings.ThrowIfWrong();
        this.settings = settings;
        this.world = world;
        ChassisSettings chassis = settings.Chassis;
        BodyShape shape = new()
        {
            Mass = chassis.Mass,
            Size = new Vector3(chassis.Width, chassis.Height, chassis.Length),
            Balls = [.. chassis.Balls.Select(ball => new BodyBall(new Vector3(ball.Right, ball.Up, ball.Back), ball.Radius))],
            Bars = [.. chassis.Bars.Select(bar => new BodyBar(GetPlace(bar.Start), GetPlace(bar.End), bar.Radius))],
            Roughness = chassis.Roughness,
            Springiness = chassis.Springiness,
        };
        Body = new Body(shape, chassis.HighestSpeed);
        gearbox = new Gearbox(settings.Engine);
        steering = new SteeringGear(settings.Steering);
        balance = new Balance(Body, settings.Balance);
        wheels =
        [
            CreateWheel(-settings.Wheels.ToSide, isFront: true),
            CreateWheel(settings.Wheels.ToSide, isFront: true),
            CreateWheel(-settings.Wheels.ToSide, isFront: false),
            CreateWheel(settings.Wheels.ToSide, isFront: false),
        ];
        world.Add(Body);
    }

    /// <summary>Gets the car as the physics sees it: where it is, how it moves and what it touches.</summary>
    public Body Body { get; }

    /// <summary>Gets the wheels: front left, front right, rear left and rear right.</summary>
    public IReadOnlyList<Wheel> Wheels => wheels;

    /// <summary>Gets where the car was before this step of the game, for smooth drawing.</summary>
    public Vector3 PreviousPosition { get; private set; }

    /// <summary>Gets how the car was turned before this step of the game, for smooth drawing.</summary>
    public Quaternion PreviousRotation { get; private set; } = Quaternion.Identity;

    /// <summary>Gets which way the front points. Its length is 1.</summary>
    public Vector3 Forward => Body.GetDirection(-Vector3.UnitZ);

    /// <summary>Gets how fast the car drives forward, in meters per second. Below 0, it drives backward.</summary>
    public float ForwardSpeed => Directions.GetShare(Body.Velocity, Forward);

    /// <summary>Gets the gear from 1, or 0 while the car drives backward.</summary>
    public int Gear => gearbox.Gear;

    /// <summary>Gets whether the engine pulls. It does not without the throttle, and for a moment while it shifts up. It can also be true in the air.</summary>
    public bool IsPulling => gearbox.Pull != 0f;

    /// <summary>Gets where the steering wheel is, from -1 for the left to 1 for the right.</summary>
    public float Steering => steering.Position;

    /// <summary>Gets how many wheels are on the ground, from 0 to 4.</summary>
    public int WheelsOnGround { get; private set; }

    /// <summary>Finds how high the middle of the car's weight is above level ground when the car stands still.</summary>
    public float GetStandingHeight()
    {
        float swing = MathF.Tau * settings.Springs.SwingsPerSecond;
        float compression = Directions.GetLength(world.Gravity) / (swing * swing);
        return settings.Springs.Length + settings.Wheels.Radius - settings.Wheels.SpringTop - compression;
    }

    /// <summary>Puts the car somewhere at once. There it stands still.</summary>
    /// <param name="position">Where the middle of its weight is.</param>
    /// <param name="rotation">How it is turned. A car that is not turned points to the far side, toward negative Z.</param>
    public void PlaceAt(Vector3 position, Quaternion rotation)
    {
        Body.PlaceAt(position, rotation);
        gearbox.Reset();
        steering.Reset();
        WheelsOnGround = 0;

        foreach (Wheel wheel in wheels)
        {
            wheel.Reset();
        }

        BeginStep();
    }

    /// <summary>Puts the car on the ground at once. There it stands still.</summary>
    /// <param name="place">The place on the ground.</param>
    public void StandAt(StandingPlace place)
    {
        Vector3 up = Vector3.Transform(Vector3.UnitY, place.Rotation);
        PlaceAt(place.Ground + (up * GetStandingHeight()), place.Rotation);
    }

    /// <summary>Goes on where another car is now, just as fast. Use it to try out changed settings while the game runs.</summary>
    /// <param name="other">The car to go on from. It can be in another world.</param>
    public void ContinueFrom(Car other)
    {
        ArgumentNullException.ThrowIfNull(other);
        PlaceAt(other.Body.Position, other.Body.Rotation);
        Body.Velocity = other.Body.Velocity;
        Body.Spin = other.Body.Spin;
    }

    /// <summary>Remembers where the car is, for smooth drawing. Call it once at the start of each step of the game.</summary>
    public void BeginStep()
    {
        PreviousPosition = Body.Position;
        PreviousRotation = Body.Rotation;
    }

    /// <summary>Lets the engine, the brakes and the wheels push the car. Call it before each step of the world.</summary>
    /// <param name="controls">What the driver does.</param>
    /// <param name="stepSeconds">How long the next step of the world is. Give <see cref="PhysicsWorld.Step"/> the same.</param>
    /// <exception cref="ArgumentException">Thrown when a pedal, the steering wheel or the time is outside of its range.</exception>
    public void Drive(in CarControls controls, float stepSeconds)
    {
        controls.ThrowIfWrong();
        NumberCheck.ThrowIfOutside(stepSeconds, 0.00001f, 1f, nameof(stepSeconds));
        float speed = ForwardSpeed;
        gearbox.Step(controls, speed, stepSeconds);
        steering.Step(controls.Steering, MathF.Abs(speed), stepSeconds);
        WheelsOnGround = 0;

        foreach (Wheel wheel in wheels)
        {
            wheel.StandOnGround(world, steering.Turn, stepSeconds);
            WheelsOnGround += wheel.IsOnGround ? 1 : 0;
        }

        balance.Step(WheelsOnGround, stepSeconds);
        SlowInAir(stepSeconds);
        PushWithTires(stepSeconds);
    }

    private void PushWithTires(float seconds)
    {
        BrakeSettings brakes = settings.Brakes;
        bool isParked = gearbox.IsCoasting && Directions.GetLength(Body.Velocity) < ParkingSpeed;
        float braking = (isParked ? 1f : gearbox.Braking) * brakes.Slowing;
        float coasting = gearbox.IsCoasting ? brakes.Coasting : 0f;

        // Each share is for two wheels.
        foreach (Wheel wheel in wheels)
        {
            float pullShare = (wheel.IsFront ? settings.Engine.FrontShare : 1f - settings.Engine.FrontShare) / 2f;
            float brakeShare = (wheel.IsFront ? brakes.FrontShare : 1f - brakes.FrontShare) / 2f;
            wheel.PrepareTire(gearbox.Pull * pullShare, (braking * brakeShare) + (coasting / wheels.Length), seconds);
        }

        Vector3 fall = world.Gravity * seconds;

        for (int round = 0; round < GripRounds; round++)
        {
            foreach (Wheel wheel in wheels)
            {
                wheel.HoldOn(fall);
            }
        }
    }

    private void SlowInAir(float seconds)
    {
        float share = settings.Brakes.AirDrag * Directions.GetLength(Body.Velocity) * seconds;
        Body.Velocity *= 1f - MathF.Min(share, 1f);
    }

    private static Vector3 GetPlace(ChassisPoint point)
    {
        return new Vector3(point.Right, point.Up, point.Back);
    }

    private Wheel CreateWheel(float toRight, bool isFront)
    {
        WheelSettings place = settings.Wheels;
        return new Wheel(Body, settings, new Vector3(toRight, place.SpringTop, isFront ? -place.ToFront : place.ToBack), isFront);
    }
}
