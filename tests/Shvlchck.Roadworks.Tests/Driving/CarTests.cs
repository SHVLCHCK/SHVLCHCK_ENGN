// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Cars;
using Shvlchck.Games.Roadworks.Files;

namespace Shvlchck.Roadworks.Tests.Driving;

/// <summary>How the car of the game drives with its real numbers. The tests of the library show what the pedals do.</summary>
public sealed class CarTests
{
    private static readonly CarControls Throttle = new(1f, 0f, 0f);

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

    [Fact]
    public void PuttingTheCarBackForgetsEverything()
    {
        CarLab lab = new();
        Vector3 start = lab.Car.Body.Position;
        lab.Run(200, new CarControls(1f, 0f, 1f));

        lab.Drive.PutBack();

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
        lab.Drive.PutBack();
        long before = GC.GetAllocatedBytesForCurrentThread();

        for (int step = 0; step < 600; step++)
        {
            lab.Drive.Step(new CarControls(1f, 0f, 0.1f), CarLab.StepSeconds);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }
}
