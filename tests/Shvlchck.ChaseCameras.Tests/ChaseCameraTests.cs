// 261227_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Graphics;
using Shvlchck.Physics;

namespace Shvlchck.ChaseCameras.Tests;

public sealed class ChaseCameraTests
{
    private const float StepSeconds = 1f / 60f;

    private static readonly ChaseCameraSettings Settings = new()
    {
        Distance = 5f,
        DistancePerSpeed = 0.05f,
        Height = 1.5f,
        LookAbove = 1f,
        DegreesOfView = 60f,
        SecondsToTurn = 0.2f,
        SecondsToRise = 0.1f,
        LookAlongWay = 0.5f,
    };

    private static readonly PhysicsWorld Empty = new() { Gravity = -Vector3.UnitY };

    [Fact]
    public void ItLooksFromBehindAndAbove()
    {
        ChaseCamera camera = new(Settings, Vector3.Zero, -Vector3.UnitZ);

        Assert.Equal(new Vector3(0f, Settings.LookAbove, 0f), camera.Target);
        Assert.Equal(new Vector3(0f, Settings.LookAbove + Settings.Height, Settings.Distance), camera.Position);

        Camera drawn = camera.GetCamera(1f);
        Vector3 looksTo = Vector3.Transform(-Vector3.UnitZ, drawn.Rotation);
        Assert.True(Vector3.Distance(Vector3.Normalize(camera.Target - camera.Position), looksTo) < 0.001f);

        // The engine works out the distance from the height of the view.
        float distance = drawn.ViewHeight / (2f * MathF.Tan(drawn.FieldOfView / 2f));
        Assert.Equal(Vector3.Distance(camera.Position, camera.Target), distance, 0.001f);
    }

    [Fact]
    public void ItTurnsWithTheCarSmoothly()
    {
        ChaseCamera camera = new(Settings, Vector3.Zero, -Vector3.UnitZ);
        float largestTurn = 0f;

        for (int step = 0; step < 180; step++)
        {
            Vector3 before = camera.Heading;
            camera.Follow(Vector3.Zero, Vector3.UnitX, Vector3.Zero, Empty, StepSeconds);
            largestTurn = MathF.Max(largestTurn, MathF.Acos(Math.Clamp(Vector3.Dot(before, camera.Heading), -1f, 1f)));
        }

        Assert.True(Vector3.Distance(Vector3.UnitX, camera.Heading) < 0.01f);
        Assert.InRange(largestTurn, 0.01f, 0.3f);
    }

    [Fact]
    public void ItTurnsAllTheWayAroundAndNeverStopsHalfway()
    {
        ChaseCamera camera = new(Settings, Vector3.Zero, -Vector3.UnitZ);

        for (int step = 0; step < 240; step++)
        {
            camera.Follow(Vector3.Zero, Vector3.UnitZ, Vector3.Zero, Empty, StepSeconds);
        }

        Assert.True(Vector3.Distance(Vector3.UnitZ, camera.Heading) < 0.01f);
    }

    [Fact]
    public void ItLooksAheadWhenTheCarDrivesBackward()
    {
        ChaseCamera camera = new(Settings, Vector3.Zero, -Vector3.UnitZ);

        for (int step = 0; step < 120; step++)
        {
            camera.Follow(Vector3.Zero, -Vector3.UnitZ, Vector3.UnitZ * 9f, Empty, StepSeconds);
        }

        Assert.True(Vector3.Distance(-Vector3.UnitZ, camera.Heading) < 0.001f);
    }

    [Fact]
    public void AWallBehindTheCarMovesTheCameraCloser()
    {
        SurfaceBuilder builder = new();
        SurfaceMaterial material = new() { Friction = 1f, RollingResistance = 0f, Bounciness = 0f };
        builder.AddTriangle(new Vector3(-50f, -50f, 3f), new Vector3(-50f, 50f, 3f), new Vector3(50f, 50f, 3f), material);
        builder.AddTriangle(new Vector3(-50f, -50f, 3f), new Vector3(50f, 50f, 3f), new Vector3(50f, -50f, 3f), material);
        PhysicsWorld world = new() { Gravity = -Vector3.UnitY };
        world.Add(builder.Build());
        ChaseCamera camera = new(Settings, Vector3.Zero, -Vector3.UnitZ);

        camera.Follow(Vector3.Zero, -Vector3.UnitZ, Vector3.Zero, world, StepSeconds);

        Assert.InRange(camera.Position.Z, 1f, 2.9f);
    }

    [Fact]
    public void BetweenTwoStepsItIsBetweenTheTwoPlaces()
    {
        ChaseCamera camera = new(Settings with { SecondsToRise = 0f }, Vector3.Zero, -Vector3.UnitZ);

        camera.Follow(new Vector3(0f, 0f, -2f), -Vector3.UnitZ, Vector3.Zero, Empty, StepSeconds);

        Assert.Equal(-1f, camera.GetCamera(0.5f).Target.Z, 0.001f);
        Assert.Equal(-2f, camera.GetCamera(1f).Target.Z, 0.001f);
    }

    [Fact]
    public void TheFasterTheCarTheFurtherBehindTheCameraIs()
    {
        ChaseCamera camera = new(Settings, Vector3.Zero, -Vector3.UnitZ);

        for (int step = 0; step < 240; step++)
        {
            camera.Follow(Vector3.Zero, -Vector3.UnitZ, -Vector3.UnitZ * 40f, Empty, StepSeconds);
        }

        Assert.Equal(Settings.Distance + (40f * Settings.DistancePerSpeed), camera.Position.Z, 0.01f);
    }

    [Fact]
    public void InASlideItLooksPartlyWhereTheCarGoes()
    {
        ChaseCamera camera = new(Settings, Vector3.Zero, -Vector3.UnitZ);
        Vector3 way = Vector3.Normalize(new Vector3(1f, 0f, -1f));

        for (int step = 0; step < 240; step++)
        {
            camera.Follow(Vector3.Zero, -Vector3.UnitZ, way * 20f, Empty, StepSeconds);
        }

        float degrees = float.RadiansToDegrees(MathF.Atan2(camera.Heading.X, -camera.Heading.Z));
        Assert.Equal(22.5f, degrees, 0.5f);
        Assert.True(Vector3.Distance(camera.RightOnScreen, new Vector3(-camera.Heading.Z, 0f, camera.Heading.X)) < 0.0001f);
    }

    [Fact]
    public void AnotherViewComesAtOnce()
    {
        ChaseCamera camera = new(Settings, Vector3.Zero, Vector3.UnitX);

        camera.ChangeView(Settings with { Distance = 9f, DegreesOfView = 40f }, new Vector3(2f, 0f, 0f));

        Assert.Equal(new Vector3(-7f, Settings.LookAbove + Settings.Height, 0f), camera.Position);
        Assert.Equal(float.DegreesToRadians(40f), camera.GetCamera(0f).FieldOfView);
        Assert.Equal(2f, camera.GetCamera(0f).Target.X);
    }

    [Fact]
    public void NumbersThatMakeNoSenseAreRefused()
    {
        ChaseCameraSettings wrong = Settings with { DegreesOfView = 180f };
        ChaseCamera camera = new(Settings, Vector3.Zero, -Vector3.UnitZ);

        string message = Assert.Throws<ArgumentException>(() => new ChaseCamera(wrong, Vector3.Zero, Vector3.UnitX)).Message;

        Assert.Contains("DegreesOfView is 180, but it must be from 10 to 120", message, StringComparison.Ordinal);
        Assert.Throws<ArgumentException>(() => camera.ChangeView(wrong, Vector3.Zero));
        Assert.Throws<ArgumentException>(() => camera.Follow(Vector3.Zero, Vector3.UnitX, Vector3.Zero, Empty, 0f));
    }
}
