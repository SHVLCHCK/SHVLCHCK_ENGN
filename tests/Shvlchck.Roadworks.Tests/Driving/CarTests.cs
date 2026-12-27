// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Games.Roadworks.Driving;
using Shvlchck.Games.Roadworks.Files;

namespace Shvlchck.Roadworks.Tests.Driving;

/// <summary>What the pedals and the steering wheel do.</summary>
public sealed class CarTests
{
    private static readonly CarControls Throttle = new(1f, 0f, 0f);
    private static readonly CarControls Brake = new(0f, 1f, 0f);

    [Fact]
    public void TheCarStartsAtRestOnAllFourWheels()
    {
        CarLab lab = new();
        Vector3 start = lab.Car.Body.Position;

        lab.Run(120);

        Assert.Equal(4, lab.Car.WheelsOnGround);
        Assert.True(Vector3.Distance(start, lab.Car.Body.Position) < 0.01f, $"It moved from {start} to {lab.Car.Body.Position}.");
        Assert.Empty(lab.Car.Body.Contacts);
    }

    [Fact]
    public void TheThrottleDrivesStraightAheadThroughAllGearsUpToTheTopSpeed()
    {
        CarLab lab = new();
        List<int> gears = [];

        lab.Run(60 * 9, Throttle, () =>
        {
            if (gears.LastOrDefault() != lab.Car.Gear)
            {
                gears.Add(lab.Car.Gear);
            }
        });

        float lastTopSpeed = TestFiles.Game.Car.Engine.Gears[^1].TopSpeed;
        Assert.Equal(Enumerable.Range(1, TestFiles.Game.Car.Engine.Gears.Count), gears);
        Assert.InRange(lab.Car.ForwardSpeed, lastTopSpeed * 0.8f, lastTopSpeed);
        Assert.True(MathF.Abs(lab.Car.Body.Position.X) < 0.05f);
        Assert.True(lab.Car.Body.Position.Z < -100f);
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
        lab.StartWith(30f);

        lab.Run(60 * 4, Brake);
        Assert.InRange(lab.Car.ForwardSpeed, -20f, 0f);
        Assert.Equal(0, lab.Car.Gear);

        lab.Run(60 * 3, Brake);
        float topSpeed = TestFiles.Game.Car.Engine.Reverse.TopSpeed;
        Assert.InRange(lab.Car.ForwardSpeed, -topSpeed, topSpeed * -0.7f);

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

        TireSettings tires = TestFiles.Game.Car.Tires;
        float limit = MathF.Max(tires.FrontGrip, tires.RearGrip) * TestFiles.Game.World.Gravity;
        Assert.InRange(strongest, limit * 0.5f, limit * 1.15f);
    }

    /// <summary>The plan asks for sliding in fast corners that the player can catch again.</summary>
    [Fact]
    public void BrakingInAFastCornerSlidesAndTheThrottleCatchesIt()
    {
        CarLab lab = new();
        lab.StartWith(37f);
        float fastestSlide = 0f;

        lab.Run(24, new CarControls(0f, 1f, 1f));
        lab.Run(60, new CarControls(1f, 0f, 0.5f), () => fastestSlide = MathF.Max(fastestSlide, MathF.Abs(lab.SideSpeed)));
        lab.Run(90, new CarControls(1f, 0f, 0f));

        Assert.True(fastestSlide > 4f, $"The car slid sideways with {fastestSlide}.");
        Assert.True(MathF.Abs(lab.SideSpeed) < 0.5f, $"The car still slides sideways with {lab.SideSpeed}.");
        Assert.True(lab.Car.ForwardSpeed > 25f);
    }

    [Fact]
    public void RoughGroundSlowsTheCarDown()
    {
        AreaRoughPlace rough = new() { X = 0f, Z = 0f, Width = 700f, Length = 700f, BumpHeight = 0f };
        CarLab smooth = new();
        CarLab onRough = new(CarLab.FlatGround with { RoughPlaces = [rough] });

        smooth.Run(60 * 8, Throttle);
        onRough.Run(60 * 8, Throttle);

        Assert.True(onRough.Car.ForwardSpeed < smooth.Car.ForwardSpeed * 0.85f, $"{onRough.Car.ForwardSpeed} on rough ground.");
        Assert.True(onRough.Car.ForwardSpeed > 10f);
    }

    /// <summary>The strength of the springs, the engine and the brakes is given for each kilogram.</summary>
    [Fact]
    public void AHeavierCarDrivesTheSame()
    {
        CarSettings car = TestFiles.Game.Car;
        CarLab light = new();
        CarLab heavy = new(car: car with { Chassis = car.Chassis with { Mass = car.Chassis.Mass * 3f } });

        light.Run(180, new CarControls(1f, 0f, 0.5f));
        heavy.Run(180, new CarControls(1f, 0f, 0.5f));

        Assert.True(Vector3.Distance(light.Car.Body.Position, heavy.Car.Body.Position) < 0.05f);
    }

    [Fact]
    public void PuttingTheCarBackForgetsEverything()
    {
        CarLab lab = new();
        Vector3 start = lab.Car.Body.Position;
        lab.Run(200, new CarControls(1f, 0f, 1f));

        lab.Drive.PutBackForPlayer();

        Assert.Equal(start, lab.Car.Body.Position);
        Assert.Equal(start, lab.Car.PreviousPosition);
        Assert.Equal(Quaternion.Identity, lab.Car.Body.Rotation);
        Assert.Equal((0f, 1, 0f), (lab.Car.ForwardSpeed, lab.Car.Gear, lab.Car.Steering));
        Assert.Equal(1, lab.Drive.PutBackCount);
    }

    [Fact]
    public void ACarThatFallsOutOfTheWorldComesBack()
    {
        CarLab lab = new();
        Vector3 start = lab.Car.Body.Position;
        lab.Car.PlaceAt(new Vector3(1000f, 0f, 0f), Quaternion.Identity);

        lab.Run(60 * 4);

        Assert.True(Vector3.Distance(start, lab.Car.Body.Position) < 0.01f);
        Assert.Equal(1, lab.Drive.PutBackCount);
    }

    [Fact]
    public void AStepMakesNoGarbage()
    {
        CarLab lab = new(TestFiles.Game.Area);
        lab.Run(600, new CarControls(1f, 0f, 0.1f));
        lab.Drive.PutBackForPlayer();
        long before = GC.GetAllocatedBytesForCurrentThread();

        for (int step = 0; step < 600; step++)
        {
            lab.Drive.Step(new CarControls(1f, 0f, 0.1f), CarLab.StepSeconds);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }
}
