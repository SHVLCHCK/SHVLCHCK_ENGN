// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics.Tests;

/// <summary>How wet and how white a weather makes the world, without a graphics card.</summary>
public sealed class WeatherTests
{
    private const float StepSeconds = 1f / 60f;

    [Fact]
    public void TheWorldGetsWetAndDriesMoreSlowly()
    {
        Weather weather = new() { Amount = 1f, SecondsToWet = 10f, SecondsToDry = 40f };
        Step(weather, seconds: 5f);
        Assert.Equal(0.5f, weather.Wetness, 0.01f);

        Step(weather, seconds: 10f);
        Assert.Equal(1f, weather.Wetness);

        weather.Amount = 0f;
        Step(weather, seconds: 10f);
        Assert.Equal(0.75f, weather.Wetness, 0.01f);
        Step(weather, seconds: 31f);
        Assert.Equal(0f, weather.Wetness);
    }

    [Fact]
    public void ADrizzleMakesTheWorldLessWetThanADownpour()
    {
        Weather weather = new() { Amount = 0.2f };
        float inTheEnd = weather.FindWetnessInTheEnd();
        Step(weather, seconds: 120f);

        Assert.InRange(inTheEnd, 0.4f, 0.8f);
        Assert.Equal(inTheEnd, weather.Wetness, 0.001f);
    }

    [Theory]
    [InlineData(FallingKind.Snow, 1f)]
    [InlineData(FallingKind.Ash, 1f)]
    [InlineData(FallingKind.Hail, 0.4f)]
    [InlineData(FallingKind.Rain, 0f)]
    public void WhatFallsDecidesHowWhiteTheWorldGets(FallingKind kind, float expected)
    {
        Weather weather = new() { Kind = kind, Amount = 1f, SecondsToCover = 5f };
        Step(weather, seconds: 6f);

        Assert.Equal(expected, weather.SnowCover, 0.001f);
        Assert.Equal(expected, weather.FindCoverInTheEnd());
    }

    [Fact]
    public void SnowMeltsFasterInRainAndLeavesTheWorldWet()
    {
        Weather warm = new() { SnowCover = 1f, SecondsToMelt = 20f };
        Weather rain = new() { SnowCover = 1f, SecondsToMelt = 20f, Amount = 1f };
        Step(warm, seconds: 5f);
        Step(rain, seconds: 5f);

        Assert.Equal(0.75f, warm.SnowCover, 0.01f);
        Assert.Equal(0.25f, rain.SnowCover, 0.01f);
        Assert.True(warm.Wetness > 0f);
    }

    [Fact]
    public void TheSameStepsGiveTheSameWorld()
    {
        Weather first = CreateStorm();
        Weather second = CreateStorm();
        Step(first, seconds: 7f);
        Step(second, seconds: 7f);

        Assert.Equal(first.Wetness, second.Wetness);
        Assert.Equal(first.SnowCover, second.SnowCover);
        AssertSamePose(first.GetPose(0.4f), second.GetPose(0.4f));
    }

    [Fact]
    public void ASavedWorldGoesOnAsIfNothingHappened()
    {
        Weather played = new() { Kind = FallingKind.Snow, Amount = 0.7f, Wetness = 0.5f };
        Step(played, seconds: 9f);
        Weather loaded = new() { Kind = FallingKind.Snow, Amount = 0.7f, Wetness = played.Wetness, SnowCover = played.SnowCover };
        Step(played, seconds: 4f);
        Step(loaded, seconds: 4f);

        Assert.Equal(played.Wetness, loaded.Wetness);
        Assert.Equal(played.SnowCover, loaded.SnowCover);
    }

    [Fact]
    public void AWeatherCanContinueAnother()
    {
        Weather first = CreateStorm();
        Step(first, seconds: 3f);
        Weather next = CreateStorm();
        next.ContinueFrom(first);

        AssertSamePose(first.GetPose(0.5f), next.GetPose(0.5f));
    }

    [Fact]
    public void AWorldThatWasSetDoesNotBlendWithTheOneBefore()
    {
        Weather weather = new() { Amount = 1f };
        Step(weather, seconds: 1f);
        weather.Wetness = 0.9f;

        Assert.Equal(0.9f, weather.GetPose(0f).Wetness);
        Assert.Equal(0.9f, weather.GetPose(1f).Wetness);
    }

    [Fact]
    public void StepsMakeNoGarbage()
    {
        Weather weather = CreateStorm();
        Step(weather, seconds: 1f);
        long before = GC.GetAllocatedBytesForCurrentThread();
        Step(weather, seconds: 1f);

        Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void ImpossibleNumbersAreRefused()
    {
        Weather weather = new();
        Assert.Throws<ArgumentOutOfRangeException>(() => weather.Amount = 1.1f);
        Assert.Throws<ArgumentOutOfRangeException>(() => weather.Wetness = -0.1f);
        Assert.Throws<ArgumentOutOfRangeException>(() => weather.SnowCover = float.NaN);
        Assert.Throws<ArgumentOutOfRangeException>(() => weather.Kind = (FallingKind)9);
        Assert.Throws<ArgumentOutOfRangeException>(() => weather.SecondsToDry = 0f);
        Assert.ThrowsAny<ArgumentException>(() => weather.MirrorArea = new PuddleArea(Vector2.One, Vector2.Zero, Height: 0f));
        Assert.Throws<ArgumentNullException>(() => weather.ContinueFrom(null!));
    }

    private static void AssertSamePose(in WeatherPose expected, in WeatherPose actual)
    {
        Assert.Equal(expected.Wetness, actual.Wetness);
        Assert.Equal(expected.Cover, actual.Cover);
        Assert.Equal(expected.Seconds, actual.Seconds);

        for (int box = 0; box < WeatherPose.BoxCount; box++)
        {
            Assert.Equal(expected.GetBox(box).Moved, actual.GetBox(box).Moved);
        }
    }

    private static Weather CreateStorm()
    {
        return new Weather { Amount = 0.8f, Wind = new Wind { Speed = 8f }, SnowCover = 0.6f };
    }

    private static void Step(Weather weather, float seconds)
    {
        for (int step = 0; step < (int)MathF.Round(seconds / StepSeconds); step++)
        {
            weather.Wind?.Step(StepSeconds);
            weather.Step(StepSeconds);
        }
    }
}
