// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Graphics.Tests;

public sealed class SeaWavesTests
{
    private static readonly SeaWaves Storm = SeaWaves.CreateWind(length: 30f, height: 4f, steepness: 1f, degrees: 70f, spreadDegrees: 90f);

    /// <summary>One wave that runs to the right, whose numbers one can work out by hand.</summary>
    private static readonly SeaWaves One = new([new SeaWave(Length: 8f, Height: 1f, Degrees: 0f, Steepness: 0.5f)]);

    /// <summary>The water that a calm sea has at a place is somewhere else among waves. There, the search must find the same water again.</summary>
    [Fact]
    public void TheSearchFindsTheWaterThatTheWavesMovedThere()
    {
        for (int index = 0; index < 2000; index++)
        {
            Vector2 calm = new((index * 7.31f % 200f) - 100f, (index * 3.77f % 180f) - 90f);
            float seconds = index * 0.37f;
            Vector3 moved = Storm.FindMoved(calm, seconds);

            WaterPoint found = Storm.FindPoint(new Vector2(moved.X, moved.Z), seconds);

            Assert.Equal(moved.Y, found.Height, 0.004f);
        }
    }

    [Fact]
    public void ACrestIsAtTheTopAndSharperThanTheValley()
    {
        // At the beginning, a crest is in the middle of the world and a valley half of a length away.
        Assert.Equal(0.5f, One.FindPoint(Vector2.Zero, 0f).Height, 0.0001f);
        Assert.Equal(-0.5f, One.FindPoint(new Vector2(4f, 3f), 0f).Height, 0.0001f);
        Assert.Equal(0.5f, One.Highest);
        float besideCrest = 0.5f - One.FindPoint(new Vector2(0.5f, 0f), 0f).Height;
        float besideValley = One.FindPoint(new Vector2(4.5f, 0f), 0f).Height + 0.5f;
        Assert.True(besideCrest > besideValley * 2f, $"{besideCrest} and {besideValley}");
    }

    [Fact]
    public void TheSlopeIsHowMuchTheHeightChanges()
    {
        const float Way = 0.01f;

        for (int index = 0; index < 300; index++)
        {
            Vector2 place = new(index * 0.83f, index * -0.41f);
            float seconds = index * 0.2f;
            WaterPoint point = Storm.FindPoint(place, seconds);
            float alongX = (FindHeight(place + new Vector2(Way, 0f)) - FindHeight(place - new Vector2(Way, 0f))) / (2f * Way);
            float alongZ = (FindHeight(place + new Vector2(0f, Way)) - FindHeight(place - new Vector2(0f, Way))) / (2f * Way);

            Assert.Equal(alongX, point.Slope.X, 0.03f);
            Assert.Equal(alongZ, point.Slope.Y, 0.03f);

            float FindHeight(Vector2 other) => Storm.FindPoint(other, seconds).Height;
        }
    }

    /// <summary>The water of a crest goes the way of the wave, and that of a valley back. In front of a crest it rises.</summary>
    [Fact]
    public void TheWaterGoesAroundInCircles()
    {
        Assert.True(One.FindPoint(Vector2.Zero, 0f).Velocity.X > 0.1f);
        Assert.True(One.FindPoint(new Vector2(4f, 0f), 0f).Velocity.X < -0.1f);
        Assert.True(One.FindPoint(new Vector2(1.5f, 0f), 0f).Velocity.Y > 0.1f);
        Assert.True(One.FindPoint(new Vector2(-1.5f, 0f), 0f).Velocity.Y < -0.1f);
    }

    [Theory]
    [InlineData(0f, 1f, 0f)]
    [InlineData(90f, 0f, -1f)]
    [InlineData(180f, -1f, 0f)]
    [InlineData(270f, 0f, 1f)]
    public void AWaveRunsWhereItsDegreesSay(float degrees, float x, float z)
    {
        SeaWaves waves = new([new SeaWave(8f, 1f, degrees, 0f)]);
        float speed = MathF.Sqrt(9.81f * 8f / MathF.Tau);

        // After a quarter of a second, the crest is that much farther.
        Assert.Equal(0.5f, waves.FindPoint(new Vector2(x, z) * (speed * 0.25f), 0.25f).Height, 0.0001f);
    }

    /// <summary>With the most steepness that a sea can have, places never change their order, so the water does not go through itself.</summary>
    [Fact]
    public void TheSteepestSeaNeverGoesThroughItself()
    {
        SeaWaves steepest = new(
            [new SeaWave(10f, 1.4f, 0f, SeaWaves.MostSteepness / 2f), new SeaWave(6.1f, 0.8f, 0f, SeaWaves.MostSteepness / 2f)]);
        float before = float.NegativeInfinity;

        for (float calm = -100f; calm < 100f; calm += 0.01f)
        {
            float moved = steepest.FindMoved(new Vector2(calm, 0f), 3f).X;
            Assert.True(moved > before);
            before = moved;
        }
    }

    [Fact]
    public void ImpossibleWavesAreRefused()
    {
        Assert.Contains("through itself", Assert.Throws<ArgumentException>(
            () => new SeaWaves([new SeaWave(10f, 1f, 0f, 0.6f), new SeaWave(7f, 1f, 0f, 0.5f)])).Message, StringComparison.Ordinal);
        Assert.Contains("seventh", Assert.Throws<ArgumentException>(() => new SeaWaves([new SeaWave(7f, 1.1f, 0f, 0f)])).Message, StringComparison.Ordinal);
        Assert.Contains("seventh", Assert.Throws<ArgumentException>(() => SeaWaves.CreateWind(20f, 3f)).Message, StringComparison.Ordinal);
        Assert.Throws<ArgumentException>(() => new SeaWaves([]));
        Assert.Throws<ArgumentException>(() => new SeaWaves(new SeaWave[SeaWaves.MostWaves + 1]));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SeaWaves([new SeaWave(0f, 0f, 0f, 0f)]));
        Assert.Throws<ArgumentOutOfRangeException>(() => SeaWaves.CreateWind(20f, 1f, steepness: 1.1f));
    }

    /// <summary>The height of a sea is what most large waves have. A few are higher, and most are lower.</summary>
    [Theory]
    [InlineData(12f, 0.5f, 0.3f)]
    [InlineData(30f, 4f, 1f)]
    [InlineData(100f, 14f, 1f)]
    public void WindMakesWavesOfTheWantedHeight(float length, float height, float steepness)
    {
        SeaWaves waves = SeaWaves.CreateWind(length, height, steepness);
        double squares = 0.0;
        const int Places = 20000;

        for (int index = 0; index < Places; index++)
        {
            float found = waves.FindMoved(new Vector2(index * length * 0.37f, index * length * 0.11f), index * 0.01f).Y;
            squares += found * found;
        }

        Assert.Equal(height, 4f * (float)Math.Sqrt(squares / Places), height * 0.12f);
        Assert.True(waves.Waves.Sum(wave => wave.Steepness) <= SeaWaves.MostSteepness);
    }

    [Fact]
    public void FindingWaterMakesNoGarbage()
    {
        GarbageCheck.AssertMakesNone(() => Storm.FindPoint(new Vector2(3f, 4f), 5f));
    }
}
