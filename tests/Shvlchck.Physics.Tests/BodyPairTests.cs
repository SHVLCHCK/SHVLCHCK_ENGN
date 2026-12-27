// 261227_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Physics.Tests;

/// <summary>What happens when bodies touch each other: neither gets through the other one, and nothing is won or lost.</summary>
public sealed class BodyPairTests
{
    /// <summary>Bars of two bodies may come this much closer to each other than their radii, because bodies turn on a curve.</summary>
    private const float DeepestInside = 0.04f;

    private const float Radius = CrateLab.BallRadius;

    /// <summary>The crate of the other tests, with a bar along each of its sides.</summary>
    private static readonly BodyShape CrateWithBars = CrateLab.CreateShape() with
    {
        Bars =
        [
            new BodyBar(new Vector3(-0.5f, 0f, -1.2f), new Vector3(-0.5f, 0f, 1.2f), Radius),
            new BodyBar(new Vector3(0.5f, 0f, -1.2f), new Vector3(0.5f, 0f, 1.2f), Radius),
            new BodyBar(new Vector3(-0.5f, 0f, -1.2f), new Vector3(0.5f, 0f, -1.2f), Radius),
            new BodyBar(new Vector3(-0.5f, 0f, 1.2f), new Vector3(0.5f, 0f, 1.2f), Radius),
        ],
    };

    private readonly PhysicsWorld emptySpace = new() { Gravity = Vector3.Zero };

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(0.5f, 2.5f)]
    [InlineData(1f, 5f)]
    public void TwoEqualBodiesThatMeetBounceAsMuchAsTheWorldSays(float bounciness, float expectedSpeed)
    {
        emptySpace.BodyBounciness = bounciness;
        Body left = AddBody(CrateWithBars, new Vector3(-3f, 0f, 0f), new Vector3(5f, 0f, 0f));
        Body right = AddBody(CrateWithBars, new Vector3(3f, 0f, 0f), new Vector3(-5f, 0f, 0f));

        Run(emptySpace, 60);

        AssertNear(new Vector3(-expectedSpeed, 0f, 0f), left.Velocity);
        AssertNear(new Vector3(expectedSpeed, 0f, 0f), right.Velocity);
        AssertNear(Vector3.Zero, left.Spin);
    }

    [Fact]
    public void AHeavyBodyPushesALightOneAway()
    {
        Body heavy = AddBody(CrateWithBars with { Mass = 1800f }, new Vector3(-3f, 0f, 0f), new Vector3(8f, 0f, 0f));
        Body light = AddBody(CrateWithBars, Vector3.Zero, Vector3.Zero);

        Run(emptySpace, 60);

        // Without a bounce, both go on together: 1800 * 8 = (1800 + 600) * 6.
        AssertNear(new Vector3(6f, 0f, 0f), heavy.Velocity);
        AssertNear(new Vector3(6f, 0f, 0f), light.Velocity);
    }

    [Fact]
    public void AHitBesideTheMiddleAlsoTurnsBoth()
    {
        Body moving = AddBody(CrateWithBars, new Vector3(-3f, 0f, 1.6f), new Vector3(8f, 0f, 0f));
        Body waiting = AddBody(CrateWithBars, Vector3.Zero, Vector3.Zero);

        Run(emptySpace, 60);

        // The waiting one is pushed to the right at its back, which turns it counterclockwise, seen from above.
        Assert.True(waiting.Spin.Y > 0.5f, $"The spin is {waiting.Spin}.");
        Assert.True(waiting.Velocity.X > 1f);
        AssertNear(new Vector3(8f, 0f, 0f), moving.Velocity + waiting.Velocity);
    }

    [Fact]
    public void BothKnowWhoPushedThemAndHowStrongly()
    {
        Body heavy = AddBody(CrateWithBars with { Mass = 1800f }, new Vector3(-1.85f, 0f, 0f), new Vector3(8f, 0f, 0f));
        Body light = AddBody(CrateWithBars, Vector3.Zero, Vector3.Zero);

        Run(emptySpace, 1);

        Assert.NotEmpty(light.Contacts);
        Assert.All(light.Contacts, contact => Assert.Same(heavy, contact.OtherBody));
        Assert.All(heavy.Contacts, contact => Assert.Same(light, contact.OtherBody));
        Assert.All(light.Contacts, contact => AssertNear(Vector3.UnitX, contact.Normal));
        Assert.All(light.Contacts, contact => Assert.Equal(-0.9f, contact.Position.X, 0.1f));
        Assert.Equal(6f, light.Contacts.Sum(contact => contact.Strength), 0.05f);
        Assert.Equal(2f, heavy.Contacts.Sum(contact => contact.Strength), 0.05f);
    }

    /// <summary>
    /// One overtakes the other and presses against its side meanwhile. With bars there is nothing to catch on, and with balls alone
    /// there is.
    /// </summary>
    [Fact]
    public void BodiesWithBarsSlideAlongEachOther()
    {
        Assert.InRange(GetSpeedLostWhilePassing(CrateWithBars), -0.01f, 0.01f);
        Assert.InRange(GetSpeedLostWhilePassing(CrateLab.CreateShape()), 0.1f, 10f);

        static float GetSpeedLostWhilePassing(BodyShape shape)
        {
            PhysicsWorld world = new() { Gravity = Vector3.Zero };
            Body slow = AddBody(world, shape, Vector3.Zero, new Vector3(0f, 0f, -20f), Quaternion.Identity);
            Body fast = AddBody(world, shape, new Vector3(1.85f, 0f, 1f), new Vector3(0f, 0f, -30f), Quaternion.Identity);

            for (int step = 0; step < 30; step++)
            {
                slow.Shove(new Vector3(slow.Shape.Mass * 0.03f, 0f, 0f), slow.Position);
                fast.Shove(new Vector3(fast.Shape.Mass * -0.03f, 0f, 0f), fast.Position);
                world.Step(CrateLab.StepSeconds);
            }

            Assert.True(fast.Position.Z < slow.Position.Z - 1f);
            return 10f - (slow.Velocity.Z - fast.Velocity.Z);
        }
    }

    [Fact]
    public void FrictionTakesTheOtherOneAlong()
    {
        emptySpace.BodyFriction = 0.5f;
        Body still = AddBody(CrateWithBars, Vector3.Zero, new Vector3(3f, 0f, 0f));
        Body passing = AddBody(CrateWithBars, new Vector3(1.85f, 0f, 1f), new Vector3(-3f, 0f, -20f));

        Run(emptySpace, 20);

        Assert.True(still.Velocity.Z < -0.5f);
        Assert.Equal(-20f, still.Velocity.Z + passing.Velocity.Z, 0.001f);
    }

    [Fact]
    public void BodiesWithoutBarsTouchWithTheirBalls()
    {
        BodyShape ball = new() { Mass = 1f, Size = Vector3.One, Balls = [new BodyBall(Vector3.Zero, 0.5f)] };
        Body first = AddBody(ball, new Vector3(-2f, 0f, 0f), new Vector3(4f, 0f, 0f));
        Body second = AddBody(ball, Vector3.Zero, Vector3.Zero);

        Run(emptySpace, 60);

        AssertNear(new Vector3(2f, 0f, 0f), second.Velocity);

        // They stop before they touch when they would touch within the same small move.
        Assert.InRange(second.Position.X - first.Position.X, 0.999f, 1.05f);
    }

    /// <summary>From every side, turned in every way, and much faster than any car.</summary>
    [Theory]
    [InlineData(20f)]
    [InlineData(200f)]
    public void AFastBodyDoesNotGetThroughAnotherOne(float speed)
    {
        for (int turn = 0; turn < 24; turn++)
        {
            for (int aim = -2; aim <= 2; aim++)
            {
                PhysicsWorld world = new() { Gravity = Vector3.Zero, BodyBounciness = 0.3f, BodyFriction = 0.2f };
                (float sine, float cosine) = MathF.SinCos(turn * MathF.Tau / 24f);
                Vector3 direction = new(cosine, 0f, sine);
                Body target = AddBody(world, CrateWithBars, Vector3.Zero, Vector3.Zero, Quaternion.Identity);
                Vector3 toSide = new(-sine, 0f, cosine);
                Vector3 start = (direction * -8f) + (toSide * aim * 0.4f);
                Quaternion rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (turn * 0.7f) + aim);
                Body flying = AddBody(world, CrateWithBars, start, direction * speed, rotation);
                bool hasTouched = false;

                for (int step = 0; step < 60; step++)
                {
                    world.Step(CrateLab.StepSeconds);
                    hasTouched |= target.Contacts.Count > 0;
                    AssertAreApart(target, flying, $"from {direction}, aimed at {aim}, in step {step}");
                }

                // What went through would still be faster than the one that was hit.
                Assert.True(hasTouched);
                Assert.True(Vector3.Dot(target.Velocity, direction) >= Vector3.Dot(flying.Velocity, direction) - 0.01f || target.Velocity.Length() > 0.1f);
            }
        }
    }

    [Fact]
    public void ABodyRestsOnAnotherOne()
    {
        CrateLab lab = new(Ground.CreateFlat(30f, 12, Ground.CreateMaterial(friction: 0.6f)), new Vector3(0f, CrateLab.HalfHeight, 0f));
        lab.World.BodyFriction = 0.5f;
        Body upper = new(CrateWithBars, 200f);
        upper.PlaceAt(new Vector3(0f, 1.6f, 0f), Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2f));
        lab.World.Add(upper);

        Run(lab.World, 600);
        (Vector3 lower, Vector3 place) = (lab.Body.Position, upper.Position);
        Run(lab.World, 300);

        Assert.Equal(CrateLab.HalfHeight, lower.Y, 0.002f);
        Assert.Equal(3f * CrateLab.HalfHeight, place.Y, 0.05f);
        Assert.True(Vector3.Distance(place, upper.Position) < 0.01f);
        Assert.True(Vector3.Distance(lower, lab.Body.Position) < 0.01f);
    }

    /// <summary>A body between a wall and one that pushes must not be pushed into the wall.</summary>
    [Fact]
    public void ABodyIsNotPushedThroughAWall()
    {
        Surface wall = Ground.CreateBox(new Vector3(0.2f, 20f, 20f), 10, Ground.CreateMaterial());
        PhysicsWorld world = new() { Gravity = Vector3.Zero };
        world.Add(wall);
        Body between = AddBody(world, CrateWithBars, new Vector3(1.05f, 0f, 0f), Vector3.Zero, Quaternion.Identity);
        Body pushing = AddBody(world, CrateWithBars, new Vector3(3f, 0f, 0.3f), Vector3.Zero, Quaternion.Identity);

        for (int step = 0; step < 300; step++)
        {
            pushing.Shove(new Vector3(-pushing.Shape.Mass, 0f, 0f), pushing.Position);
            world.Step(CrateLab.StepSeconds);

            foreach (BodyBall ball in between.Shape.Balls)
            {
                Assert.True(between.GetPlace(ball.Position).X > 0.1f + Radius - 0.02f);
            }

            AssertAreApart(between, pushing, $"in step {step}");
        }
    }

    /// <summary>A game can put a body into another one by mistake. They go apart slowly, and are not shot away.</summary>
    [Theory]
    [InlineData(0f, 0f, 0f)]
    [InlineData(0.5f, 0f, 0.6f)]
    [InlineData(0.5f, 0f, 0f)]
    [InlineData(0.1f, 0f, 2f)]
    [InlineData(0.9f, 0.1f, 1.1f)]
    public void BodiesThatAreInsideEachOtherGoApart(float x, float y, float z)
    {
        Body first = AddBody(CrateWithBars, Vector3.Zero, Vector3.Zero);
        Body second = AddBody(CrateWithBars, new Vector3(x, y, z), Vector3.Zero);

        Run(emptySpace, 120);

        AssertAreApart(first, second, "after two seconds");
        Assert.InRange(first.Velocity.Length() + second.Velocity.Length(), 0f, 0.001f);
    }

    [Fact]
    public void ABodyMovesTheSameWhenAnotherOneIsFarAway()
    {
        Assert.Equal(Play(hasOther: false), Play(hasOther: true));

        static (PreciseVector, PreciseRotation, PreciseVector) Play(bool hasOther)
        {
            Surface floor = Ground.CreateFlat(60f, 24, Ground.CreateMaterial(friction: 0.5f, bounciness: 0.3f));
            CrateLab lab = new(floor, new Vector3(0f, 3f, 0f), Quaternion.CreateFromYawPitchRoll(1f, 0.5f, 0.2f));
            lab.Body.Velocity = new Vector3(6f, 0f, -4f);

            if (hasOther)
            {
                AddBody(lab.World, CrateWithBars, new Vector3(-50f, 2f, 50f), new Vector3(3f, 0f, 0f), Quaternion.Identity);
            }

            lab.Run(300);
            return (lab.Body.ExactPosition, lab.Body.ExactRotation, lab.Body.ExactVelocity);
        }
    }

    /// <summary>Throws four bodies into a small room. They stay in it and apart from each other, and get no energy from nothing.</summary>
    [Fact]
    public void ManyRandomRunsNeverGoWrong()
    {
        Surface room = CreateRoom();

        // Every run has a world and random numbers of its own, so the order in which they run changes nothing.
        Parallel.For(0, 200, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, run => ThrowIntoRoom(room, run));
    }

    [Fact]
    public void TheSameStepsGiveTheSameResultInEveryDigit()
    {
        Assert.Equal(Play(), Play());

        static List<PreciseVector> Play()
        {
            PhysicsWorld world = CreateCrowd(CreateRoom(), new Random(5));
            Run(world, 300);
            return [.. world.Bodies.SelectMany(body => new[] { body.ExactPosition, body.ExactVelocity, body.ExactSpin })];
        }
    }

    [Fact]
    public void AStepMakesNoGarbage()
    {
        PhysicsWorld world = CreateCrowd(CreateRoom(), new Random(5));

        // The lists of what touches grow at first, and keep their length.
        for (int run = 0; run < 30; run++)
        {
            SendToMiddle(world);
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        bool haveTouched = SendToMiddle(world);

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
        Assert.True(haveTouched);

        static bool SendToMiddle(PhysicsWorld world)
        {
            bool haveTouched = false;

            // Going through the list by its interface would itself make garbage.
            for (int index = 0; index < world.Bodies.Count; index++)
            {
                world.Bodies[index].Velocity = Vector3.Normalize(-world.Bodies[index].Position) * 10f;
            }

            for (int step = 0; step < 30; step++)
            {
                world.Step(CrateLab.StepSeconds);
                Body first = world.Bodies[0];

                for (int index = 0; index < first.Contacts.Count; index++)
                {
                    haveTouched |= first.Contacts[index].OtherBody is not null;
                }
            }

            return haveTouched;
        }
    }

    [Fact]
    public void WhatMakesNoSenseIsRefusedWhereItComesIn()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => emptySpace.BodyBounciness = 1.5f);
        Assert.Throws<ArgumentOutOfRangeException>(() => emptySpace.BodyFriction = -1f);
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Body(CrateWithBars with { Bars = [new BodyBar(Vector3.Zero, Vector3.UnitX, 0f)] }, 10f));
        Assert.Throws<ArgumentException>(
            () => new Body(CrateWithBars with { Bars = [new BodyBar(new Vector3(float.NaN, 0f, 0f), Vector3.UnitX, 1f)] }, 10f));
    }

    private static void ThrowIntoRoom(Surface room, int run)
    {
        PhysicsWorld world = CreateCrowd(room, new Random(run));
        double energy = GetEnergy(world);

        for (int step = 0; step < 90; step++)
        {
            world.Step(CrateLab.StepSeconds);
            double newEnergy = GetEnergy(world);
            Assert.True(newEnergy <= energy + 0.01 + (Math.Abs(energy) * 1e-6), $"Run {run}, step {step}: {energy} became {newEnergy}.");
            energy = newEnergy;

            for (int first = 0; first < world.Bodies.Count; first++)
            {
                foreach (BodyBall ball in world.Bodies[first].Shape.Balls)
                {
                    Vector3 center = world.Bodies[first].GetPlace(ball.Position);
                    float farthest = 8f - Radius + 0.03f;
                    Assert.True(
                        MathF.Abs(center.X) < farthest && MathF.Abs(center.Z) < farthest && center.Y > Radius - 0.03f,
                        $"Run {run}, step {step}: a ball is at {center}.");
                }

                for (int second = first + 1; second < world.Bodies.Count; second++)
                {
                    AssertAreApart(world.Bodies[first], world.Bodies[second], $"in run {run}, step {step}");
                }
            }
        }
    }

    private static PhysicsWorld CreateCrowd(Surface room, Random random)
    {
        PhysicsWorld world = new()
        {
            Gravity = new Vector3(0f, -CrateLab.Gravity, 0f),
            BodyBounciness = random.NextSingle(),
            BodyFriction = random.NextSingle(),
        };
        world.Add(room);

        foreach (Vector3 corner in new Vector3[] { new(-4f, 3f, -4f), new(4f, 3f, -4f), new(-4f, 3f, 4f), new(4f, 3f, 4f) })
        {
            Quaternion rotation = Quaternion.CreateFromYawPitchRoll(Pick(3f), Pick(3f), Pick(3f));
            Body body = AddBody(world, CrateWithBars, corner, new Vector3(Pick(40f), Pick(20f), Pick(40f)), rotation);
            body.Spin = new Vector3(Pick(10f), Pick(10f), Pick(10f));
        }

        return world;

        float Pick(float most)
        {
            return ((random.NextSingle() * 2f) - 1f) * most;
        }
    }

    /// <summary>A closed room of 16 by 16 units with very high walls.</summary>
    private static Surface CreateRoom()
    {
        SurfaceMaterial stone = Ground.CreateMaterial(friction: 0.5f, bounciness: 0.4f);
        SurfaceBuilder builder = new();
        Ground.AddGrid(builder, Ground.CreateLines(-8f, 8f, 8), Ground.CreateLines(-8f, 8f, 8), (_, _) => 0f, stone);
        Vector3[] corners = [new(-8f, 0f, 8f), new(-8f, 0f, -8f), new(8f, 0f, -8f), new(8f, 0f, 8f)];

        for (int index = 0; index < corners.Length; index++)
        {
            Vector3 left = corners[index];
            Vector3 right = corners[(index + 1) % corners.Length];
            Vector3 up = new(0f, 300f, 0f);
            builder.AddTriangle(left, right, right + up, stone);
            builder.AddTriangle(left, right + up, left + up, stone);
        }

        return builder.Build();
    }

    private static double GetEnergy(PhysicsWorld world)
    {
        return world.Bodies.Sum(body => body.Energy + (body.Shape.Mass * CrateLab.Gravity * body.ExactPosition.Y));
    }

    private static void AssertAreApart(Body first, Body second, string when)
    {
        WorldBar[] firstBars = new WorldBar[first.BarCount];
        WorldBar[] secondBars = new WorldBar[second.BarCount];
        first.FindBars(firstBars);
        second.FindBars(secondBars);

        foreach (WorldBar firstBar in firstBars)
        {
            foreach (WorldBar secondBar in secondBars)
            {
                (double firstShare, double secondShare) = WorldBar.FindClosest(firstBar, secondBar);
                double distance = (firstBar.GetPlace(firstShare) - secondBar.GetPlace(secondShare)).Length;
                Assert.True(
                    distance > firstBar.Radius + secondBar.Radius - DeepestInside,
                    $"The bodies at {first.Position} and {second.Position} are inside each other {when}: {distance}.");
            }
        }
    }

    private Body AddBody(BodyShape shape, Vector3 position, Vector3 velocity)
    {
        return AddBody(emptySpace, shape, position, velocity, Quaternion.Identity);
    }

    private static Body AddBody(PhysicsWorld world, BodyShape shape, Vector3 position, Vector3 velocity, Quaternion rotation)
    {
        Body body = new(shape, 200f);
        body.PlaceAt(position, rotation);
        body.Velocity = velocity;
        world.Add(body);
        return body;
    }

    private static void Run(PhysicsWorld world, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            world.Step(CrateLab.StepSeconds);
        }
    }

    private static void AssertNear(Vector3 expected, Vector3 actual)
    {
        Assert.True(Vector3.Distance(expected, actual) < 0.001f, $"Expected {expected}, but it is {actual}.");
    }
}
