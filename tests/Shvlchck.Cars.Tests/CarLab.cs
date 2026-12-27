// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Physics;

namespace Shvlchck.Cars.Tests;

/// <summary>A car on a large flat ground, moved the way a game does it.</summary>
internal sealed class CarLab
{
    public const float StepSeconds = 1f / 60f;
    public const float Gravity = 20f;
    private const int SmallSteps = 4;
    private const float Reach = 1000f;

    public CarLab(CarSettings? settings = null, float? wallAt = null)
    {
        World = new PhysicsWorld { Gravity = new Vector3(0f, -Gravity, 0f) };
        World.Add(CreateGround(wallAt));
        Car = new Car(settings ?? Settings, World);
        Car.StandAt(new StandingPlace(Vector3.Zero, Quaternion.Identity));
    }

    /// <summary>The car of these tests, from the file <c>Data/car.json</c>.</summary>
    public static CarSettings Settings { get; } = Load();

    public static string DataFolder => Path.Combine(AppContext.BaseDirectory, "Data");

    public PhysicsWorld World { get; }

    public Car Car { get; }

    public HardestHits Hits { get; } = new();

    /// <summary>How fast the car slides to its own right.</summary>
    public float SideSpeed => Vector3.Dot(Car.Body.Velocity, Car.Body.GetDirection(Vector3.UnitX));

    public void Run(int steps, CarControls controls = default, Action? afterStep = null)
    {
        for (int step = 0; step < steps; step++)
        {
            Step(controls);
            afterStep?.Invoke();
        }
    }

    public void Step(in CarControls controls)
    {
        Car.BeginStep();
        Hits.Clear();

        for (int smallStep = 0; smallStep < SmallSteps; smallStep++)
        {
            Car.Drive(controls, StepSeconds / SmallSteps);
            World.Step(StepSeconds / SmallSteps);
            Hits.Add(Car.Body.Contacts);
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

    private static CarSettings Load()
    {
        using GameData data = GameData.OpenFolder(DataFolder);
        return CarSettings.Load(data, "car.json");
    }

    /// <param name="wallAt">How far ahead a wall stands across the way, or null for none.</param>
    private static Surface CreateGround(float? wallAt)
    {
        SurfaceMaterial material = new() { Friction = 1f, RollingResistance = 0f, Bounciness = 0f };
        SurfaceBuilder builder = new();
        AddQuad(new(-Reach, 0f, Reach), new(Reach, 0f, Reach), new(Reach, 0f, -Reach), new(-Reach, 0f, -Reach));

        if (wallAt is float distance)
        {
            AddQuad(new(-Reach, -1f, -distance), new(Reach, -1f, -distance), new(Reach, 5f, -distance), new(-Reach, 5f, -distance));
        }

        return builder.Build();

        void AddQuad(Vector3 first, Vector3 second, Vector3 third, Vector3 fourth)
        {
            builder.AddTriangle(first, second, third, material);
            builder.AddTriangle(first, third, fourth, material);
        }
    }
}
