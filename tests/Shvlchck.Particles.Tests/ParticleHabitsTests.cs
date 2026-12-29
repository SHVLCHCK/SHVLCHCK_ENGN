// 261229_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Particles.Tests;

/// <summary>What particles do besides flying: bounce, circle, get pulled, follow the wind and burst.</summary>
public sealed class ParticleHabitsTests
{
    private const float StepSeconds = 1f / 60f;

    private static readonly ParticleBurst Sparks = new()
    {
        Color = Color.White,
        Count = 12,
        Size = 0.1f,
        Seconds = 5f,
        Spread = 0f,
        Speed = 1f,
        UpwardSpeed = 1f,
        Gravity = 0f,
    };

    [Fact]
    public void ItBouncesLowerEachTimeAndThenLiesStill()
    {
        ParticleCloud cloud = Add(new Particle(60f)
        {
            Position = new Vector3(0f, 2f, 0f),
            Gravity = 10f,
            Ground = 0f,
            TurnSpeed = 3f,
            Habits = new ParticleHabits { Bounce = 0.6f },
        });
        List<float> tops = [];
        float before = 2f;
        bool wasRising = false;

        for (int step = 0; step < 600; step++)
        {
            cloud.Step(StepSeconds);
            float height = cloud.Particles[0].Position.Y;
            Assert.True(height >= 0f);

            if (wasRising && height < before)
            {
                tops.Add(before);
            }

            wasRising = height > before;
            before = height;
        }

        Assert.True(tops.Count >= 3, $"It jumped only {tops.Count} times.");
        Assert.InRange(tops[0], 0.6f, 0.8f);
        Assert.Equal(tops.OrderDescending(), tops);
        Assert.Equal((0f, Vector3.Zero, 0f), (before, cloud.Particles[0].Velocity, cloud.Particles[0].TurnSpeed));
    }

    [Fact]
    public void ItCirclesWithoutComingNearer()
    {
        ParticleCloud cloud = Add(new Particle(60f)
        {
            Position = new Vector3(3f, 1f, 0f),
            Habits = new ParticleHabits { Center = Vector3.UnitY, Circling = new Vector3(0f, MathF.PI, 0f) },
        });

        Step(cloud, 60);

        // Half a turn around in one second.
        Assert.InRange(Vector3.Distance(new Vector3(-3f, 1f, 0f), cloud.Particles[0].Position), 0f, 0.01f);
    }

    [Theory]
    [InlineData(4f, 1)]
    [InlineData(-4f, -1)]
    public void APullTakesItToTheCenterOrAway(float pull, int nearer)
    {
        ParticleCloud cloud = Add(new Particle(60f)
        {
            Position = new Vector3(5f, 0f, 0f),
            Habits = new ParticleHabits { Pull = pull },
        });

        Step(cloud, 30);

        Assert.Equal(nearer, MathF.Sign(5f - cloud.Particles[0].Position.X));
        Assert.Equal(0f, cloud.Particles[0].Position.Y);
    }

    [Fact]
    public void TheWindTakesAlongOnlyWhatFollowsIt()
    {
        ParticleCloud cloud = new(mostAtOnce: 3, ParticleView.Space);
        cloud.UseWind(new Vector3(0f, 0f, -7f), strength: 2f);

        foreach (float share in (float[])[0f, 0.5f, 1f])
        {
            cloud.Add(new Particle(60f) { Habits = new ParticleHabits { WindShare = share } });
        }

        Step(cloud, 60);

        Assert.Equal([0f, -1f, -2f], cloud.Particles.ToArray().Select(particle => MathF.Round(particle.Position.Z, 3)));
    }

    [Theory]
    [InlineData(null, 30)]
    [InlineData(0.2f, 12)]
    [InlineData(9f, 30)]
    public void ItBurstsOnceAtItsMoment(float? after, int stepsUntilBurst)
    {
        ParticleCloud cloud = new(mostAtOnce: 100, ParticleView.Space);
        ParticleMaker maker = new(cloud);
        cloud.Add(new Particle(0.5f)
        {
            Position = new Vector3(4f, 5f, 6f),
            Habits = new ParticleHabits { Burst = Sparks, BurstAfter = after },
        });
        int steps = 0;

        while (cloud.Count <= 1 && cloud.Particles.Length > 0 && steps < 100)
        {
            maker.Step(StepSeconds);
            steps++;
        }

        Assert.InRange(steps, stepsUntilBurst - 1, stepsUntilBurst + 1);
        Assert.Contains(cloud.Particles.ToArray(), particle => Vector3.Distance(particle.Position, new Vector3(4f, 5f, 6f)) < 0.1f);
        StepWith(maker, 60);
        Assert.Equal(12, cloud.Count);
    }

    [Fact]
    public void AFullCloudBurstsIntoNoMoreThanItHasRoomFor()
    {
        ParticleCloud cloud = new(mostAtOnce: 5, ParticleView.Space);
        ParticleMaker maker = new(cloud);
        cloud.Add(new Particle(0.1f) { Habits = new ParticleHabits { Burst = Sparks } });

        StepWith(maker, 10);

        Assert.InRange(cloud.Count, 4, 5);
    }

    [Fact]
    public void WrongNumbersAreFoundAtOnce()
    {
        ParticleCloud cloud = new(mostAtOnce: 5, ParticleView.Space);

        Assert.ThrowsAny<ArgumentException>(() => cloud.Add(new Particle(1f) { Habits = new ParticleHabits { Bounce = 1.5f } }));
        Assert.ThrowsAny<ArgumentException>(() => cloud.Add(new Particle(1f) { Habits = new ParticleHabits { Pull = float.NaN } }));
        Assert.ThrowsAny<ArgumentException>(() => cloud.Add(new Particle(1f) { Habits = new ParticleHabits { BurstAfter = -1f } }));
        Assert.ThrowsAny<ArgumentException>(() => cloud.UseWind(Vector3.Zero, 1f));
        Assert.ThrowsAny<ArgumentException>(() => cloud.UseWind(Vector3.UnitX, -1f));
    }

    [Fact]
    public void HabitsMakeNoGarbage()
    {
        ParticleCloud cloud = new(mostAtOnce: 200, ParticleView.Space);
        ParticleMaker maker = new(cloud);
        cloud.UseWind(Vector3.UnitX, 1f);
        ParticleHabits habits = new() { Bounce = 0.5f, Circling = Vector3.UnitY, Pull = 1f, WindShare = 1f, Burst = Sparks, BurstAfter = 0.3f };
        PlayRound();
        long least = long.MaxValue;

        // The runtime sometimes counts something that nobody here made, so one round without garbage is enough.
        for (int attempt = 0; attempt < 5; attempt++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            PlayRound();
            least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        Assert.Equal(0, least);

        void PlayRound()
        {
            cloud.Clear();
            maker.AddBurst(Sparks, Vector3.Zero, habits: habits);
            StepWith(maker, 60);
        }
    }

    [Theory]
    [InlineData(0.5f, 3f)]
    [InlineData(0f, 2f)]
    [InlineData(-0.5f, 1f)]
    [InlineData(-4f, 0f)]
    public void ACircleGetsWiderByItsSpeed(float widening, float expected)
    {
        Vector3 center = new(1f, 0f, 0f);
        ParticleCloud cloud = Add(new Particle(10f)
        {
            Position = new Vector3(3f, 5f, 0f),
            Habits = new ParticleHabits { Center = center, Circling = Vector3.UnitY * 2f, CircleWidening = widening },
        });

        Step(cloud, 120);

        Vector3 way = cloud.Particles[0].Position - center;
        Assert.Equal(5f, way.Y, 0.001f);
        Assert.Equal(expected, new Vector2(way.X, way.Z).Length(), 0.01f);
    }

    [Fact]
    public void InTheWindOfTheWorldEachParticleFliesAsFastAsTheGustAtItsPlace()
    {
        Wind wind = new() { Speed = 8f, Gusts = 1f, Degrees = 30f };
        Vector3 place = new(4f, 1f, -7f);
        ParticleCloud cloud = Add(new Particle(10f) { Position = place, Habits = new ParticleHabits { WindShare = 0.5f } });
        cloud.UseWind(wind);
        wind.Step(StepSeconds);

        Vector3 expected = wind.FindVelocity(place) * 0.5f;
        cloud.Step(StepSeconds);

        Assert.True(expected.Length() > 0.1f);
        Assert.Equal(0f, Vector3.Distance(expected, (cloud.Particles[0].Position - place) / StepSeconds), 0.01f);

        // An even wind takes the place of that of the world.
        cloud.UseWind(Vector3.UnitX, 2f);
        Vector3 before = cloud.Particles[0].Position;
        cloud.Step(StepSeconds);
        Assert.Equal(1f, (cloud.Particles[0].Position - before).X / StepSeconds, 0.01f);
    }

    private static ParticleCloud Add(Particle particle)
    {
        ParticleCloud cloud = new(mostAtOnce: 1, ParticleView.Space);
        cloud.Add(particle);
        return cloud;
    }

    private static void Step(ParticleCloud cloud, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            cloud.Step(StepSeconds);
        }
    }

    private static void StepWith(ParticleMaker maker, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            maker.Step(StepSeconds);
        }
    }
}
