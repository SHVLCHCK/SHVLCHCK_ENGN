// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Games.Roadworks.Cameras;
using Shvlchck.Graphics;
using Shvlchck.Physics;

namespace Shvlchck.Roadworks.Tests;

public sealed class ChaseCameraTests
{
    private const float StepSeconds = 1f / 60f;

    private static readonly ChaseCameraSettings Settings = TestFiles.Game.Cameras.Views[0];
    private static readonly PhysicsWorld Empty = new() { Gravity = -Vector3.UnitY };

    [Fact]
    public void ItLooksFromBehindAndAbove()
    {
        ChaseCamera camera = new(Settings, Vector3.Zero, -Vector3.UnitZ);

        Assert.Equal(new Vector3(0f, Settings.LookAbove, 0f), camera.Target);
        Assert.Equal(new Vector3(0f, Settings.LookAbove + Settings.Height, Settings.Distance), camera.Eye);

        Camera drawn = camera.GetCamera(1f);
        Vector3 looksTo = Vector3.Transform(-Vector3.UnitZ, drawn.Rotation);
        Assert.True(Vector3.Distance(Vector3.Normalize(camera.Target - camera.Eye), looksTo) < 0.001f);

        // The engine works out the distance from the height of the view.
        float distance = drawn.ViewHeight / (2f * MathF.Tan(drawn.FieldOfView / 2f));
        Assert.Equal(Vector3.Distance(camera.Eye, camera.Target), distance, 0.001f);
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
        SurfaceMaterial material = TestFiles.Game.Area.WallMaterial;
        builder.AddTriangle(new Vector3(-50f, -50f, 3f), new Vector3(-50f, 50f, 3f), new Vector3(50f, 50f, 3f), material);
        builder.AddTriangle(new Vector3(-50f, -50f, 3f), new Vector3(50f, 50f, 3f), new Vector3(50f, -50f, 3f), material);
        PhysicsWorld world = new() { Gravity = -Vector3.UnitY };
        world.Add(builder.Build());
        ChaseCamera camera = new(Settings, Vector3.Zero, -Vector3.UnitZ);

        camera.Follow(Vector3.Zero, -Vector3.UnitZ, Vector3.Zero, world, StepSeconds);

        Assert.InRange(camera.Eye.Z, 1f, 2.9f);
    }

    [Fact]
    public void BetweenTwoStepsItIsBetweenTheTwoPlaces()
    {
        ChaseCamera camera = new(Settings with { SecondsToRise = 0f }, Vector3.Zero, -Vector3.UnitZ);

        camera.Follow(new Vector3(0f, 0f, -2f), -Vector3.UnitZ, Vector3.Zero, Empty, StepSeconds);

        Assert.Equal(-1f, camera.GetCamera(0.5f).Target.Z, 0.001f);
        Assert.Equal(-2f, camera.GetCamera(1f).Target.Z, 0.001f);
    }
}
