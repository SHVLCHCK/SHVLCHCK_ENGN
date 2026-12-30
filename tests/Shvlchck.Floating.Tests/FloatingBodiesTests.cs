// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Graphics;
using Shvlchck.Physics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Floating.Tests;

public sealed class FloatingBodiesTests
{
    private const float StepSeconds = 1f / 60f;
    private const float Radius = 0.25f;

    private static readonly SeaWaves Storm = SeaWaves.CreateWind(length: 28f, height: 3.8f, steepness: 1f, degrees: 70f, spreadDegrees: 80f);

    /// <summary>The part of a ball that is below the water has the same part of its room as the ball has of the weight of water.</summary>
    [Theory]
    [InlineData(0.1f)]
    [InlineData(0.5f)]
    [InlineData(0.85f)]
    public void ABallRestsAsDeepAsItsDensitySays(float density)
    {
        PhysicsWorld world = CreateWorld();
        FloatingBodies floating = new(world, _ => default(WaterPoint));
        Body ball = AddBall(world, floating, new Vector3(0f, 1.5f, 0f), density);

        Play(world, floating, seconds: 25f);

        float depth = -ball.Position.Y / Radius;
        Assert.Equal(density, (2f + (3f * depth) - (depth * depth * depth)) / 4f, 0.01f);
        Assert.True(ball.Velocity.Length() < 0.01f, $"It still moves with {ball.Velocity}.");
        Assert.Equal(density, floating.GetShareInWater(ball), 0.01f);
    }

    [Theory]
    [InlineData(0.3f)]
    [InlineData(0.7f)]
    public void ABoxRestsAsDeepAsItsDensitySaysAndLiesFlat(float density)
    {
        Vector3 size = new(1.2f, 0.4f, 0.8f);
        PhysicsWorld world = CreateWorld();
        FloatingBodies floating = new(world, _ => new WaterPoint(2f, default, default));
        Body box = new(new BodyShape { Mass = 20f, Size = size, Balls = [new BodyBall(Vector3.Zero, 0.2f)] }, highestSpeed: 30f);
        box.PlaceAt(new Vector3(0f, 2.6f, 0f), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 0.4f));
        world.Add(box);
        floating.Add(box, FloatShape.CreateBox(size), density);

        Play(world, floating, seconds: 30f);

        Assert.Equal(density, (2f - (box.Position.Y - 0.2f)) / 0.4f, 0.03f);
        Assert.True(box.GetDirection(Vector3.UnitY).Y > 0.999f, $"Its top points to {box.GetDirection(Vector3.UnitY)}.");
    }

    [Fact]
    public void WhatIsHeavierThanWaterSinks()
    {
        PhysicsWorld world = CreateWorld();
        FloatingBodies floating = new(world, _ => default(WaterPoint));
        Body stone = AddBall(world, floating, Vector3.Zero, density: 2.5f);

        Play(world, floating, seconds: 3f);

        // The water holds it, so it is much slower than in the air.
        Assert.InRange(stone.Position.Y, -20f, -2f);
        Assert.True(stone.Velocity.Y > -8f);
    }

    [Fact]
    public void WithoutWaterItFallsAsInTheAir()
    {
        PhysicsWorld world = CreateWorld();
        PhysicsWorld other = CreateWorld();
        FloatingBodies floating = new(world, _ => null);
        Body ball = AddBall(world, floating, Vector3.Zero, density: 0.5f);
        Body alone = CreateBall(Vector3.Zero);
        other.Add(alone);

        for (int step = 0; step < 60; step++)
        {
            floating.Step(StepSeconds);
            world.Step(StepSeconds);
            other.Step(StepSeconds);
        }

        Assert.Equal(alone.Position, ball.Position);
        Assert.Equal(0f, floating.GetShareInWater(ball));
    }

    /// <summary>A long box follows a slope, because one of its ends is deeper in the water.</summary>
    [Fact]
    public void TheSlopeOfTheWaterTurnsABody()
    {
        const float Rise = 0.3f;
        PhysicsWorld world = CreateWorld();
        FloatingBodies floating = new(world, place => new WaterPoint(place.X * Rise, new Vector2(Rise, 0f), default));
        Vector3 size = new(2f, 0.3f, 0.6f);
        Body plank = new(new BodyShape { Mass = 30f, Size = size, Balls = [new BodyBall(Vector3.Zero, 0.15f)] }, highestSpeed: 30f);
        world.Add(plank);
        floating.Add(plank, FloatShape.CreateBox(size), density: 0.5f);

        Play(world, floating, seconds: 2f);

        Vector3 along = plank.GetDirection(Vector3.UnitX);
        Assert.Equal(Rise, along.Y / along.X, 0.08f);
        Assert.True(plank.Velocity.X < -0.1f, "Something on a slope slides down.");
    }

    /// <summary>Ten minutes of the highest storm, for something light, something heavy and something long.</summary>
    [Fact]
    public void AStormThrowsNothingOutOfTheWorldOrUnderIt()
    {
        float seconds = 0f;
        PhysicsWorld world = CreateWorld();
        FloatingBodies floating = new(world, place => Storm.FindPoint(place, seconds));
        Body light = AddBall(world, floating, new Vector3(0f, 6f, 0f), density: 0.08f);
        Body heavy = AddBall(world, floating, new Vector3(5f, 0f, 0f), density: 0.9f);
        Body log = new(new BodyShape { Mass = 60f, Size = new Vector3(3f, 0.5f, 0.5f), Balls = [new BodyBall(Vector3.Zero, 0.25f)] }, highestSpeed: 40f);
        world.Add(log);
        log.PlaceAt(new Vector3(-5f, 0f, 0f), Quaternion.Identity);
        floating.Add(log, FloatShape.CreateBar(3f, 0.25f), density: 0.6f);

        for (int step = 0; step < 60 * 600; step++)
        {
            seconds += StepSeconds;
            floating.Step(StepSeconds);
            world.Step(StepSeconds);

            foreach (Body body in (ReadOnlySpan<Body>)[light, heavy, log])
            {
                float above = body.Position.Y - Storm.FindPoint(new Vector2(body.Position.X, body.Position.Z), seconds).Height;
                Assert.True(above is > -2.5f and < 7f, $"After {seconds} seconds, a body is {above} above the water.");
            }
        }

        // The water of a wave goes around in circles, so everything stays about where it is.
        Assert.True(new Vector2(light.Position.X, light.Position.Z).Length() < 2000f);
    }

    [Theory]
    [InlineData(0.6f)]
    [InlineData(2.8f)]
    public void ARiverCarriesALogToItsEnd(float speed)
    {
        River river = new(
            [
                new RiverPoint(new Vector3(0f, 2f, 0f), 4f),
                new RiverPoint(new Vector3(8f, 1.9f, 3f), 3f) { Fall = 1.2f },
                new RiverPoint(new Vector3(16f, 0.6f, 0f), 4f),
                new RiverPoint(new Vector3(24f, 0.5f, -2f), 3f),
            ])
        {
            Speed = speed,
        };
        PhysicsWorld world = CreateWorld();
        FloatingBodies floating = new(world, river.FindPoint);
        Body log = new(new BodyShape { Mass = 40f, Size = new Vector3(1.4f, 0.3f, 0.3f), Balls = [new BodyBall(Vector3.Zero, 0.15f)] }, highestSpeed: 40f);
        log.PlaceAt(new Vector3(0.6f, 2f, 0.3f), Quaternion.Identity);
        world.Add(log);
        floating.Add(log, FloatShape.CreateBar(1.4f, 0.15f), density: 0.6f);
        Vector3 end = river.GetPlace(river.Length).Position;
        float nearest = float.PositiveInfinity;

        for (int step = 0; step < 60 * 150 && nearest > 2f; step++)
        {
            floating.Step(StepSeconds);
            world.Step(StepSeconds);
            nearest = MathF.Min(nearest, Vector3.Distance(log.Position, end));
        }

        Assert.True(nearest <= 2f, $"The log came only within {nearest} of the end. It is at {log.Position}.");
    }

    [Fact]
    public void EachRunIsTheSame()
    {
        Assert.Equal(PlayStorm(), PlayStorm());

        static (Vector3 Position, Quaternion Rotation) PlayStorm()
        {
            float seconds = 0f;
            PhysicsWorld world = CreateWorld();
            FloatingBodies floating = new(world, place => Storm.FindPoint(place, seconds));
            Body body = new(new BodyShape { Mass = 20f, Size = Vector3.One, Balls = [new BodyBall(Vector3.Zero, 0.5f)] }, highestSpeed: 30f);
            world.Add(body);
            floating.Add(body, FloatShape.CreateBox(Vector3.One), density: 0.4f);

            for (int step = 0; step < 1000; step++)
            {
                seconds += StepSeconds;
                floating.Step(StepSeconds);
                world.Step(StepSeconds);
            }

            return (body.Position, body.Rotation);
        }
    }

    [Fact]
    public void OnlyWhatFallsInMakesASplash()
    {
        PhysicsWorld world = CreateWorld();
        FloatingBodies floating = new(world, _ => new WaterPoint(1f, default, default));
        Body ball = AddBall(world, floating, new Vector3(3f, 3f, -2f), density: 0.5f);
        List<Splash> splashes = [];

        for (int step = 0; step < 600; step++)
        {
            floating.Step(StepSeconds);
            splashes.AddRange(floating.Splashes);
            world.Step(StepSeconds);
        }

        Splash splash = Assert.Single(splashes);
        Assert.Same(ball, splash.Body);
        Assert.Equal(new Vector3(3f, 1f, -2f), splash.Place);
        Assert.Equal(MathF.Sqrt(2f * 9.81f * (2f - Radius)), splash.Speed, 0.3f);
    }

    [Fact]
    public void ABodyThatIsRemovedNoLongerFloats()
    {
        PhysicsWorld world = CreateWorld();
        FloatingBodies floating = new(world, _ => default(WaterPoint));
        Body ball = AddBall(world, floating, Vector3.Zero, density: 0.5f);

        Assert.Throws<ArgumentException>(() => floating.Add(ball, FloatShape.CreateBall(Radius), 0.5f));
        Assert.True(floating.Remove(ball));
        Assert.False(floating.Remove(ball));
        Play(world, floating, seconds: 1f);

        Assert.True(ball.Position.Y < -4f);
    }

    [Fact]
    public void FiftyBodiesMakeNoGarbage()
    {
        float seconds = 0f;
        PhysicsWorld world = CreateWorld();
        FloatingBodies floating = new(world, place => Storm.FindPoint(place, seconds));

        for (int index = 0; index < 50; index++)
        {
            AddBall(world, floating, new Vector3(index * 3f, 3f, 0f), density: 0.5f);
        }

        GarbageCheck.AssertMakesNone(() =>
        {
            seconds += StepSeconds;
            floating.Step(StepSeconds);
        });
    }

    [Fact]
    public void ShapesKnowTheirRoom()
    {
        FloatShape box = FloatShape.CreateBox(new Vector3(2f, 0.5f, 1f));
        FloatShape bar = FloatShape.CreateBar(3f, 0.5f);

        Assert.Equal(1f, box.Volume, 0.0001f);
        Assert.Equal(MathF.PI * 0.75f, bar.Volume, 0.0001f);
        Assert.Equal(box.Volume + bar.Volume, FloatShape.Combine(box, bar).Volume, 0.0001f);
        Assert.Throws<ArgumentException>(() => FloatShape.Combine());
        Assert.Throws<ArgumentOutOfRangeException>(() => FloatShape.CreateBall(0f));
    }

    private static PhysicsWorld CreateWorld()
    {
        return new PhysicsWorld { Gravity = new Vector3(0f, -9.81f, 0f) };
    }

    private static Body CreateBall(Vector3 place)
    {
        Body ball = new(new BodyShape { Mass = 3f, Size = new Vector3(Radius * 2f), Balls = [new BodyBall(Vector3.Zero, Radius)] }, highestSpeed: 30f);
        ball.PlaceAt(place, Quaternion.Identity);
        return ball;
    }

    private static Body AddBall(PhysicsWorld world, FloatingBodies floating, Vector3 place, float density)
    {
        Body ball = CreateBall(place);
        world.Add(ball);
        floating.Add(ball, FloatShape.CreateBall(Radius), density);
        return ball;
    }

    private static void Play(PhysicsWorld world, FloatingBodies floating, float seconds)
    {
        for (float time = 0f; time < seconds; time += StepSeconds)
        {
            floating.Step(StepSeconds);
            world.Step(StepSeconds);
        }
    }
}
