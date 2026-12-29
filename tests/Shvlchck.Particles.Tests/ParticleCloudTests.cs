// 261228_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Particles.Tests;

/// <summary>How particles move, how many there are, and when they go away.</summary>
public sealed class ParticleCloudTests
{
    private const float StepSeconds = 1f / 60f;

    [Fact]
    public void AParticleIsGoneAfterItsTime()
    {
        ParticleCloud cloud = new(mostAtOnce: 5, ParticleView.Flat);
        cloud.Add(new Particle(0.5f));

        Step(cloud, 29);
        Assert.Equal(1, cloud.Count);

        Step(cloud, 2);
        Assert.Equal(0, cloud.Count);
    }

    [Fact]
    public void AFullCloudTakesNoMore()
    {
        ParticleCloud cloud = new(mostAtOnce: 2, ParticleView.Flat);

        for (int number = 0; number < 5; number++)
        {
            cloud.Add(new Particle(1f) { Size = number });
        }

        Assert.True(cloud.IsFull);
        Assert.Equal([0f, 1f], cloud.Particles.ToArray().Select(particle => particle.Size));

        cloud.Clear();
        Assert.Equal((0, false), (cloud.Count, cloud.IsFull));
    }

    [Fact]
    public void TheOthersKeepTheirOrderWhenOneGoesAway()
    {
        ParticleCloud cloud = new(mostAtOnce: 3, ParticleView.Flat);
        cloud.Add(new Particle(1f) { Size = 1f });
        cloud.Add(new Particle(0.1f) { Size = 2f });
        cloud.Add(new Particle(1f) { Size = 3f });

        Step(cloud, 10);

        Assert.Equal([1f, 3f], cloud.Particles.ToArray().Select(particle => particle.Size));
    }

    [Fact]
    public void ItFliesUpAndFallsDown()
    {
        ParticleCloud cloud = CreateWith(ParticleView.Flat, new Particle(3f) { Velocity = new Vector3(2f, 4f, 0f), Gravity = 8f });

        Step(cloud, 30);
        AssertNear(new Vector3(1f, 1f, 0f), cloud.Particles[0].Position);

        Step(cloud, 60);
        AssertNear(new Vector3(3f, -3f, 0f), cloud.Particles[0].Position);
    }

    [Fact]
    public void OnTheGroundItLiesStill()
    {
        Particle clod = new(5f) { Velocity = new Vector3(1f, 2f, 0.5f), Gravity = 8f, Ground = 0f };
        ParticleCloud cloud = CreateWith(ParticleView.FromAbove, clod);

        Step(cloud, 60);
        Vector3 landed = cloud.Particles[0].Position;
        Step(cloud, 60);

        Assert.Equal(0f, landed.Y);
        Assert.InRange(landed.X, 0.4f, 0.5f);
        Assert.Equal(landed, cloud.Particles[0].Position);
    }

    [Fact]
    public void SlowingStopsTheSpeedButNotTheDrift()
    {
        Particle smoke = new(20f) { Velocity = new Vector3(3f, 0f, 0f), Slowing = 3f, Drift = new Vector3(0f, 1f, 0f) };
        ParticleCloud cloud = CreateWith(ParticleView.Space, smoke);

        Step(cloud, 600);

        Assert.InRange(cloud.Particles[0].Position.X, 0.8f, 1.1f);
        Assert.Equal(10f, cloud.Particles[0].Position.Y, 0.01f);
    }

    /// <summary>A quarter turn each second leads back to the start after four seconds.</summary>
    [Fact]
    public void ABentWayIsACircle()
    {
        ParticleCloud cloud = CreateWith(ParticleView.FromAbove, new Particle(9f) { Velocity = Vector3.UnitX, Bend = MathF.Tau / 4f });

        Step(cloud, 120);
        Assert.Equal(4f / MathF.PI, cloud.Particles[0].Position.Length(), 0.02f);

        Step(cloud, 120);
        AssertNear(Vector3.Zero, cloud.Particles[0].Position);
    }

    [Theory]
    [InlineData(ParticleFade.None, 1f)]
    [InlineData(ParticleFade.Even, 0.75f)]
    [InlineData(ParticleFade.Late, 0.9375f)]
    [InlineData(ParticleFade.Early, 0.5625f)]
    public void ItFadesAsItShould(ParticleFade fade, float expectedAfterAQuarter)
    {
        Particle particle = new(4f) { Fade = fade, Age = 1f };

        Assert.Equal(expectedAfterAQuarter, particle.GetOpacity(), 0.0001f);
        Assert.Equal(expectedAfterAQuarter / 2f, (particle with { AppearShare = 0.5f }).GetOpacity(), 0.0001f);
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    public void ASteppedLengthBelowZeroOrNotANumberIsRefused(float seconds)
    {
        ParticleCloud cloud = CreateWith(ParticleView.Flat, new Particle(1f));

        Assert.Throws<ArgumentOutOfRangeException>(() => cloud.Step(seconds));
        Assert.Equal(0f, cloud.Particles[0].Age);
    }

    [Fact]
    public void WrongNumbersAreFoundAtOnce()
    {
        ParticleCloud cloud = new(mostAtOnce: 1, ParticleView.Space);

        Assert.Throws<ArgumentOutOfRangeException>(() => cloud.Add(default));
        Assert.Throws<ArgumentOutOfRangeException>(() => cloud.Add(new Particle(1f) { Size = -1f }));
        Assert.Throws<ArgumentException>(() => cloud.Add(new Particle(1f) { Position = new Vector3(float.NaN, 0f, 0f) }));
        Assert.Throws<ArgumentException>(() => cloud.Add(new Particle(1f) { Velocity = new Vector3(float.PositiveInfinity) }));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ParticleCloud(mostAtOnce: -1, ParticleView.Space));
        Assert.Equal(0, cloud.Count);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void AnErrorNamesTheNumberThatIsNotOrdinary(float wrong)
    {
        AssertRefused(nameof(Particle.Gravity), new Particle(1f) { Gravity = wrong });
        AssertRefused(nameof(Particle.Bend), new Particle(1f) { Bend = wrong });
        AssertRefused(nameof(Particle.Ground), new Particle(1f) { Ground = wrong });
        AssertRefused(nameof(Particle.Turn), new Particle(1f) { Turn = wrong });
        AssertRefused(nameof(Particle.TurnSpeed), new Particle(1f) { TurnSpeed = wrong });
        AssertRefused(nameof(Particle.AppearShare), new Particle(1f) { AppearShare = wrong });
    }

    [Theory]
    [InlineData(-0.1f)]
    [InlineData(1.1f)]
    public void AParticleCannotAppearInLessThanNoneOrMoreThanAllOfItsTime(float share)
    {
        AssertRefused(nameof(Particle.AppearShare), new Particle(1f) { AppearShare = share });
    }

    [Fact]
    public void NumbersBelowZeroAreFineWhereTheyMeanTheOtherWay()
    {
        ParticleCloud cloud = CreateWith(
            ParticleView.Space, new Particle(1f) { Gravity = -1f, Bend = -1f, Ground = -1f, Turn = -1f, TurnSpeed = -1f, AppearShare = 1f });

        Assert.Equal(1, cloud.Count);
    }

    [Fact]
    public void APlaceSeenFromAboveCanBeTakenApartAgain()
    {
        Vector3 place = ParticleCloud.GetPlace(new Vector2(3f, 7f), height: 2f);

        Assert.Equal(2f, place.Y);
        Assert.Equal(new Vector2(3f, 7f), ParticleCloud.GetGround(place));
    }

    internal static void Step(ParticleCloud cloud, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            cloud.Step(StepSeconds);
        }
    }

    private static ParticleCloud CreateWith(ParticleView view, Particle particle)
    {
        ParticleCloud cloud = new(mostAtOnce: 1, view);
        cloud.Add(particle);
        return cloud;
    }

    private static void AssertRefused(string expectedName, Particle particle)
    {
        ParticleCloud cloud = new(mostAtOnce: 1, ParticleView.Space);

        ArgumentException error = Assert.ThrowsAny<ArgumentException>(() => cloud.Add(particle));
        Assert.Equal(expectedName, error.ParamName);
        Assert.Equal(0, cloud.Count);
    }

    /// <summary>Steps are small but not endlessly small, so a way is a little off the exact one.</summary>
    private static void AssertNear(Vector3 expected, Vector3 actual)
    {
        Assert.True(Vector3.Distance(expected, actual) < 0.11f, $"{actual} is not near {expected}.");
    }
}
