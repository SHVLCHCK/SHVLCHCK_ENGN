// 261227_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Games.Roadworks;
using Shvlchck.Games.Roadworks.Area;
using Shvlchck.Games.Roadworks.Driving;
using Shvlchck.Games.Roadworks.Files;

namespace Shvlchck.Roadworks.Tests.Driving;

/// <summary>The real car on a large flat ground with a fence, or in an area that a test changes.</summary>
internal sealed class CarLab
{
    public const float StepSeconds = 1f / 60f;

    /// <summary>Flat, 800 meters wide, and with nothing on it.</summary>
    public static AreaFile FlatGround { get; } = TestFiles.Game.Area with
    {
        Fields = 100,
        FieldSize = 8f,
        Start = new AreaStart { X = 0f, Z = 0f, DegreesAround = 0f },
        Hills = [],
        BankedCurves = [],
        Ramps = [],
        RoughPlaces = [],
        Walls = [],
    };

    private static readonly TestArea SharedFlatArea = new(FlatGround);

    public CarLab(AreaFile? area = null, CarSettings? car = null)
        : this(area is null ? SharedFlatArea : new TestArea(area), car)
    {
    }

    public CarLab(TestArea area, CarSettings? car = null)
    {
        Drive = new Drive(car ?? TestFiles.Game.Car, TestFiles.Game.World, TestFiles.Game.Rules, area);
    }

    public Drive Drive { get; }

    public Car Car => Drive.Car;

    public Vector3 Up => Car.Body.GetDirection(Vector3.UnitY);

    /// <summary>How fast the car slides to its own right.</summary>
    public float SideSpeed => Vector3.Dot(Car.Body.Velocity, Car.Body.GetDirection(Vector3.UnitX));

    public void Run(int steps, CarControls controls = default, Action? afterStep = null)
    {
        for (int step = 0; step < steps; step++)
        {
            Drive.Step(controls, StepSeconds);
            afterStep?.Invoke();
        }
    }

    /// <summary>Lets the car drive straight ahead with a speed.</summary>
    public void StartWith(float speed)
    {
        Car.Body.Velocity = Car.Forward * speed;
    }

    /// <summary>How far the car has turned to the left since it pointed to the far side, in radians from -pi to pi.</summary>
    public float GetHeading()
    {
        return MathF.Atan2(-Car.Forward.X, -Car.Forward.Z);
    }
}
