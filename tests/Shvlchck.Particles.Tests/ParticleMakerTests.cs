// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Particles.Tests;

/// <summary>Bursts and streams as a data file describes them.</summary>
public sealed class ParticleMakerTests
{
    private const float StepSeconds = 1f / 60f;

    private static readonly ParticleBurst Burst = new()
    {
        Color = Color.White,
        Count = 40,
        Size = 0.1f,
        Seconds = 1f,
        Spread = 0.5f,
        Speed = 2f,
        UpwardSpeed = 3f,
        Gravity = 10f,
    };

    private static readonly ParticleStream Stream = new()
    {
        Color = Color.White,
        PerSecond = 90f,
        Size = 0.1f,
        Seconds = 60f,
        Spread = 0f,
        Speed = 0f,
        UpwardSpeed = 0f,
        Gravity = 0f,
        LeastShare = 1f,
    };

    [Fact]
    public void ABurstStaysWithinWhatTheFileSays()
    {
        Particle[] particles = MakeBurst(Burst, ParticleView.Space);

        Assert.Equal(40, particles.Length);
        Assert.All(particles, particle =>
        {
            Assert.InRange(particle.Position.Length(), 0f, 0.5f);
            Assert.InRange(new Vector2(particle.Velocity.X, particle.Velocity.Z).Length(), 0.79f, 2.01f);
            Assert.InRange(particle.Velocity.Y, 1.19f, 3.01f);
            Assert.InRange(particle.Seconds, 0.39f, 1f);
        });
    }

    [Fact]
    public void AFlatWorldHasNoDepthAndOneFromAboveHasGround()
    {
        Assert.All(MakeBurst(Burst, ParticleView.Flat), particle => Assert.Equal((0f, 0f), (particle.Position.Z, particle.Velocity.Z)));
        Assert.All(MakeBurst(Burst, ParticleView.FromAbove), particle =>
        {
            Assert.Equal(0f, particle.Ground);
            Assert.InRange(MathF.Abs(particle.Velocity.Z), 0f, 1f);
        });
    }

    [Fact]
    public void APushIsAddedToEachOne()
    {
        Vector3 push = new(100f, 0f, 0f);
        Particle[] pushed = MakeBurst(Burst, ParticleView.Space, push);

        Assert.All(pushed, particle => Assert.InRange(particle.Velocity.X, 98f, 102f));
    }

    [Fact]
    public void AboutHalfHaveTheOtherColor()
    {
        Particle[] particles = MakeBurst(Burst with { Count = 200, OtherColor = Color.Black }, ParticleView.Space);

        Assert.InRange(particles.Count(particle => particle.Color == Color.Black), 70, 130);
    }

    [Fact]
    public void WhatAFileLeavesOutChangesNothing()
    {
        Particle plain = MakeBurst(Burst, ParticleView.Space)[0];

        Assert.Equal((0f, 0f, 0f, 0f), (plain.Slowing, plain.Bend, plain.Turn, plain.TurnSpeed));
        Assert.Equal((Vector3.Zero, ParticleFade.None, 0f), (plain.Drift, plain.Fade, plain.AppearShare));
        Assert.Null(plain.Region);
    }

    /// <summary>One and a half in each step are 90 in a second.</summary>
    [Fact]
    public void AStreamGivesAsManyAsTheFileSays()
    {
        ParticleMaker maker = new(new ParticleCloud(mostAtOnce: 2000, ParticleView.Space));

        for (int step = 0; step < 600; step++)
        {
            maker.AddStream(Stream, Vector3.Zero, StepSeconds);
        }

        Assert.InRange(maker.Cloud.Count, 850, 950);
        Assert.Equal(0, maker.CountNew(Stream, StepSeconds, share: 0f));
    }

    [Fact]
    public void ThereAreNeverTooMany()
    {
        ParticleMaker maker = new(new ParticleCloud(mostAtOnce: 50, ParticleView.Space));

        maker.AddBurst(Burst, Vector3.Zero);
        maker.AddBurst(Burst, Vector3.Zero);
        maker.AddStream(Stream, Vector3.Zero, seconds: 10f);

        Assert.Equal(50, maker.Cloud.Count);
    }

    [Fact]
    public void TheSameCallsGiveTheSameParticles()
    {
        Assert.Equal(MakeBurst(Burst, ParticleView.Space), MakeBurst(Burst, ParticleView.Space));
    }

    [Fact]
    public void ParticlesMakeNoGarbage()
    {
        ParticleMaker maker = new(new ParticleCloud(mostAtOnce: 100, ParticleView.FromAbove));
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
            maker.AddBurst(Burst, Vector3.Zero);

            for (int step = 0; step < 90; step++)
            {
                maker.AddStream(Stream, Vector3.Zero, StepSeconds);
                maker.Cloud.Step(StepSeconds);
            }
        }
    }

    private static Particle[] MakeBurst(ParticleBurst burst, ParticleView view, Vector3 push = default)
    {
        ParticleMaker maker = new(new ParticleCloud(mostAtOnce: 500, view));
        maker.AddBurst(burst, Vector3.Zero, push);
        return maker.Cloud.Particles.ToArray();
    }
}
