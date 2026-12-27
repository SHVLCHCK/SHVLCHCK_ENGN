// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Physics;

namespace Shvlchck.Cars.Tests;

/// <summary>What the pedals and the steering wheel do.</summary>
public sealed class CarTests
{
    private static readonly CarControls Throttle = new(1f, 0f, 0f);
    private static readonly CarControls Brake = new(0f, 1f, 0f);

    [Fact]
    public void ACarThatWasPutOnTheGroundStaysThere()
    {
        CarLab lab = new();
        Vector3 start = lab.Car.Body.Position;

        lab.Run(120);

        Assert.Equal(4, lab.Car.WheelsOnGround);
        Assert.True(Vector3.Distance(start, lab.Car.Body.Position) < 0.01f, $"It moved from {start} to {lab.Car.Body.Position}.");
        Assert.Empty(lab.Car.Body.Contacts);
    }

    [Fact]
    public void ACarStandsWhereItIsPutAndPointsWhereItIsTurned()
    {
        CarLab lab = new();
        Quaternion toLeft = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2f);

        lab.Car.StandAt(new StandingPlace(new Vector3(5f, 0f, -8f), toLeft));
        lab.Run(60, new CarControls(1f, 0f, 0f));

        // The front rises a little while the engine pulls.
        Assert.True(lab.Car.Forward.X < -0.99f);
        Assert.True(lab.Car.Body.Position.X < 2f);
        Assert.Equal(-8f, lab.Car.Body.Position.Z, 0.01f);
    }

    [Fact]
    public void TheThrottleDrivesStraightAheadThroughAllGears()
    {
        CarLab lab = new();
        List<int> gears = [];

        lab.Run(60 * 15, Throttle, () =>
        {
            if (gears.LastOrDefault() != lab.Car.Gear)
            {
                gears.Add(lab.Car.Gear);
            }
        });

        float topSpeed = CarLab.Settings.Engine.Gears[^1].TopSpeed;
        Assert.Equal([1, 2, 3], gears);
        Assert.InRange(lab.Car.ForwardSpeed, topSpeed * 0.8f, topSpeed);
        Assert.True(MathF.Abs(lab.Car.Body.Position.X) < 0.05f);
    }

    [Fact]
    public void TheEngineDoesNotPullWithoutTheThrottle()
    {
        CarLab lab = new();

        lab.Run(10);
        Assert.False(lab.Car.IsPulling);

        lab.Run(10, Throttle);
        Assert.True(lab.Car.IsPulling);
    }

    [Fact]
    public void HalfAThrottlePullsLessThanAWholeOne()
    {
        CarLab half = new();
        CarLab whole = new();

        half.Run(60, new CarControls(0.5f, 0f, 0f));
        whole.Run(60, Throttle);

        Assert.InRange(half.Car.ForwardSpeed, whole.Car.ForwardSpeed * 0.4f, whole.Car.ForwardSpeed * 0.6f);
    }

    [Fact]
    public void TheBrakeStopsTheCarAndThenDrivesBackward()
    {
        CarLab lab = new();
        lab.StartWith(25f);

        lab.Run(60 * 6, Brake);
        float topSpeed = CarLab.Settings.Engine.Reverse.TopSpeed;
        Assert.InRange(lab.Car.ForwardSpeed, -topSpeed, topSpeed * -0.7f);
        Assert.Equal(0, lab.Car.Gear);

        // The throttle brakes first, and then drives forward again.
        lab.Run(60 * 3, Throttle);
        Assert.True(lab.Car.ForwardSpeed > 5f);
        Assert.True(lab.Car.Gear > 0);
    }

    [Fact]
    public void WithoutAPedalTheCarRollsSlowlyToAStop()
    {
        CarLab lab = new();
        lab.StartWith(10f);

        lab.Run(60);
        Assert.InRange(lab.Car.ForwardSpeed, 7f, 9.5f);

        lab.Run(60 * 10);
        Assert.True(lab.Car.Body.Velocity.Length() < 0.001f);
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(1f)]
    public void TheSteeringWheelTurnsTheCarToItsSide(float steering)
    {
        CarLab lab = new();
        lab.StartWith(12f);

        lab.Run(30, new CarControls(0.3f, 0f, steering));

        // To the left is counterclockwise from above.
        Assert.True(lab.GetHeading() * -steering > 0.2f, $"The car has turned {lab.GetHeading()}.");
        Assert.Equal(steering, lab.Car.Steering);
    }

    [Fact]
    public void BackwardTheCarSteersLikeACar()
    {
        CarLab lab = new();

        lab.Run(150, new CarControls(0f, 1f, 1f));

        // The rear goes to the right, so the front points to the left.
        Assert.True(lab.GetHeading() > 0.3f, $"The car has turned {lab.GetHeading()}.");
    }

    [Fact]
    public void TheFasterTheCarTheLessTheWheelsTurn()
    {
        Assert.True(GetTurn(5f) > GetTurn(20f) * 1.3f);
        Assert.True(GetTurn(20f) > GetTurn(40f) * 1.3f);

        static float GetTurn(float speed)
        {
            CarLab lab = new();
            lab.StartWith(speed);
            lab.Run(20, new CarControls(0f, 0f, 1f));
            Assert.Equal(0f, lab.Car.Wheels[2].Turn);
            return lab.Car.Wheels[0].Turn;
        }
    }

    [Fact]
    public void TheWheelsAreDrawnTheWayTheyTurnAndRoll()
    {
        CarLab lab = new();
        lab.Run(2, Throttle);
        Vector3 topOfRearWheel = Vector3.Transform(Vector3.UnitY, lab.Car.Wheels[2].RotationInCar);
        Assert.True(topOfRearWheel.Z < 0f, "The top of a wheel goes forward.");

        lab.Run(30, new CarControls(0f, 0f, 1f));
        Vector3 axle = Vector3.Transform(Vector3.UnitX, lab.Car.Wheels[0].RotationInCar);
        Assert.True(axle.Z > 0.2f, "Steering to the right, the right end of the axle goes back.");
        Assert.True(Vector3.Distance(Vector3.UnitX, Vector3.Transform(Vector3.UnitX, lab.Car.Wheels[2].RotationInCar)) < 0.0001f);
    }

    [Fact]
    public void ALeftCornerIsTheMirrorOfARightCorner()
    {
        CarLab left = new();
        CarLab right = new();
        left.StartWith(25f);
        right.StartWith(25f);

        left.Run(120, new CarControls(0.5f, 0f, -1f));
        right.Run(120, new CarControls(0.5f, 0f, 1f));

        Vector3 mirrored = right.Car.Body.Position with { X = -right.Car.Body.Position.X };
        Assert.True(Vector3.Distance(left.Car.Body.Position, mirrored) < 0.1f, $"{left.Car.Body.Position} is not the mirror of {mirrored}.");
    }

    [Fact]
    public void GripHasALimit()
    {
        CarLab lab = new();
        lab.StartWith(35f);
        float strongest = 0f;
        Vector3 before = lab.Car.Body.Velocity;

        lab.Run(90, new CarControls(0f, 0f, 1f), () =>
        {
            strongest = MathF.Max(strongest, (lab.Car.Body.Velocity - before).Length() / CarLab.StepSeconds);
            before = lab.Car.Body.Velocity;
        });

        float limit = CarLab.Settings.Tires.FrontGrip * CarLab.Gravity;
        Assert.InRange(strongest, limit * 0.5f, limit * 1.15f);
    }

    /// <summary>The strength of the springs, the engine and the brakes is given for each kilogram.</summary>
    [Fact]
    public void AHeavierCarDrivesTheSame()
    {
        CarSettings heavySettings = CarLab.Settings with
        {
            Chassis = CarLab.Settings.Chassis with { Mass = CarLab.Settings.Chassis.Mass * 3f },
        };
        CarLab light = new();
        CarLab heavy = new(heavySettings);

        light.Run(180, new CarControls(1f, 0f, 0.5f));
        heavy.Run(180, new CarControls(1f, 0f, 0.5f));

        Assert.True(Vector3.Distance(light.Car.Body.Position, heavy.Car.Body.Position) < 0.05f);
    }

    [Fact]
    public void ACarThatLandsOnItsRoofComesBackOnItsWheels()
    {
        CarLab lab = new();
        lab.Car.PlaceAt(new Vector3(0f, 3f, 0f), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 3f));

        lab.Run(60 * 5);

        Assert.Equal(4, lab.Car.WheelsOnGround);
        Assert.True(lab.Car.Body.GetDirection(Vector3.UnitY).Y > 0.99f);
    }

    /// <summary>A flat wall takes the speed in one small step, and later small steps must not hide that.</summary>
    [Fact]
    public void AWallIsAHitWithTheSpeedThatItTakes()
    {
        CarLab lab = new(wallAt: 20f);
        lab.StartWith(20f);
        Hit hardest = default;

        lab.Run(90, default, () => hardest = lab.Hits.Get(HitKind.Wall).Strength > hardest.Strength ? lab.Hits.Get(HitKind.Wall) : hardest);

        Assert.InRange(hardest.Strength, 14f, 32f);
        Assert.True(Vector3.Dot(hardest.Push, Vector3.UnitZ) > 0.9f);
        Assert.Equal(0f, lab.Hits.Get(HitKind.OtherBody).Strength);
    }

    [Fact]
    public void ACarCanGoOnWhereAnotherOneIs()
    {
        CarLab first = new();
        first.Run(120, new CarControls(1f, 0f, 0.3f));
        CarLab second = new(CarLab.Settings with { Tires = CarLab.Settings.Tires with { Lean = 0f } });

        second.Car.ContinueFrom(first.Car);

        Assert.Equal(first.Car.Body.Position, second.Car.Body.Position);
        Assert.Equal(first.Car.Body.Rotation, second.Car.Body.Rotation);
        Assert.Equal(first.Car.Body.Velocity, second.Car.Body.Velocity);
        Assert.Equal(first.Car.Body.Position, second.Car.PreviousPosition);
    }

    [Fact]
    public void PlacingACarForgetsHowItMoved()
    {
        CarLab lab = new();
        lab.Run(200, new CarControls(1f, 0f, 1f));

        lab.Car.StandAt(new StandingPlace(Vector3.Zero, Quaternion.Identity));

        Assert.Equal((0f, 1, 0f, 0), (lab.Car.ForwardSpeed, lab.Car.Gear, lab.Car.Steering, lab.Car.WheelsOnGround));
        Assert.Equal(lab.Car.Body.Position, lab.Car.PreviousPosition);
    }

    [Fact]
    public void TheSameDriveEndsInTheSamePlaceInEveryDigit()
    {
        Assert.Equal(Play(), Play());

        static (Vector3, Quaternion, Vector3, Vector3) Play()
        {
            CarLab lab = new(wallAt: 60f);
            lab.Run(300, new CarControls(1f, 0f, -0.2f));
            lab.Run(120, new CarControls(0f, 1f, 1f));
            Body body = lab.Car.Body;
            return (body.Position, body.Rotation, body.Velocity, body.Spin);
        }
    }

    [Fact]
    public void AStepMakesNoGarbage()
    {
        CarLab lab = new();
        lab.Run(300, new CarControls(1f, 0f, 0.1f));
        long before = GC.GetAllocatedBytesForCurrentThread();

        lab.Run(300, new CarControls(1f, 0f, 0.1f));

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Theory]
    [InlineData(float.NaN, 0f, 0f, "Throttle")]
    [InlineData(1.5f, 0f, 0f, "Throttle")]
    [InlineData(0f, -1f, 0f, "Brake")]
    [InlineData(0f, 0f, 2f, "Steering")]
    public void ControlsOutsideOfTheirRangeAreRefused(float throttle, float brake, float steering, string expected)
    {
        CarLab lab = new();

        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => lab.Car.Drive(new CarControls(throttle, brake, steering), 0.01f));

        Assert.Contains($"{expected} is ", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-0.01f)]
    [InlineData(float.NaN)]
    public void ATimeThatIsNotAboveZeroIsRefused(float seconds)
    {
        CarLab lab = new();
        Assert.Throws<ArgumentException>(() => lab.Car.Drive(default, seconds));
    }
}
