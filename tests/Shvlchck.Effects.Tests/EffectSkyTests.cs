// 261229_code
// 261229_documentation
using System.Numerics;
using System.Text;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects.Tests;

/// <summary>Skies from a file: their colors or their time, what is on them, and what is in the air.</summary>
public sealed class EffectSkyTests
{
    /// <summary>What a sky without a time must have.</summary>
    private const string Plain = "\"top\": \"a\", \"horizon\": \"b\", \"below\": \"a\", \"horizonDegrees\": 20, \"sun\": \"b\", \"sunStrength\": 1.5, "
        + "\"sunDegrees\": 30, \"shade\": \"a\", \"shadeStrength\": 0.4";

    private const string Colors = "\"a\": \"#204060\", \"b\": \"#ffffff\"";

    private readonly GraphicsDevice graphics = GraphicsDevice.CreateWithoutCard();

    [Fact]
    public void ASkyOfTheOldKindHasNothingNew()
    {
        EffectSky sky = Create(Plain, Colors);

        Assert.Null(sky.Day);
        Assert.Null(sky.GroundFog);
        Assert.Null(sky.Sunbeams);
        Assert.Equal((null, null, null, null), (sky.Sky.Sun, sky.Sky.Moon, sky.Sky.Stars, sky.Sky.Clouds));
        Assert.Equal((null, null, null), (sky.Sky.NorthernLights, sky.Sky.ShootingStars, sky.Sky.Rainbow));
        Assert.Equal(ColorMood.None, sky.Mood);
        Assert.Equal(0f, Vector3.Distance(new Vector3(0.7f * 0.866f, -0.5f, -0.7f * 0.866f), sky.Light.Direction), 0.01f);
    }

    [Fact]
    public void TheSunStandsOnTheSideThatTheFileSays()
    {
        // 90 is away from the viewer, so its light comes toward them.
        EffectSky sky = Create(Plain + ", \"sunToward\": 90, \"sunWidth\": 3", Colors);

        Assert.Equal(0f, Vector3.Distance(new Vector3(0f, -0.5f, 0.866f), sky.Light.Direction), 0.01f);
        Assert.Equal(sky.Light.Direction, sky.Sky.Sun!.Direction);
        Assert.Equal(3f, sky.Sky.Sun.Degrees);
    }

    [Fact]
    public void AnHourBringsADayWithTheSunWhereTheFileSays()
    {
        EffectSky sky = Create("\"hour\": 12, \"sunToward\": 90, \"sunDegrees\": 40, \"sunStrength\": 1.7, \"shadeStrength\": 0.6, \"moonPhase\": 0.2, \"moonWidth\": 5");

        Assert.Equal(12f, sky.Day!.Hours);
        Assert.Equal(40f, sky.Day.SunHeightDegrees, 0.01f);
        Assert.True(sky.Light.Direction.Z > 0.7f, "The sun is in front of the viewer.");
        Assert.Equal((1.7f, 0.6f), (sky.Day.SunStrength, sky.Day.AmbientStrength));
        Assert.Equal((0.2f, 5f), (sky.Sky.Moon!.Phase, sky.Sky.Moon.Degrees));
    }

    [Fact]
    public void WhatIsOnTheSkyHasTheValuesOfTheFile()
    {
        Sky sky = Create(
            Plain + ", \"stars\": 2, \"starAmount\": 0.3, \"starTwinkle\": 0.7, \"milkyWay\": 0.1, \"clouds\": 0.3, \"cloudSize\": 2, \"cloudSoftness\": 0.9, "
                + "\"cloudThickness\": 0.2, \"cloudSpeed\": 4, \"cloudDegrees\": 45, \"cloudColor\": \"a\", \"cloudShade\": \"b\", \"northernLights\": 2, "
                + "\"northernLow\": \"a\", \"northernHigh\": \"b\", \"shootingStars\": 30, \"sunWidth\": 1, \"sunGlow\": 2, \"rainbow\": 0.4",
            Colors).Sky;

        Color blue = sky.TopColor;
        Assert.Equal((2f, 0.3f, 0.7f, 0.1f), (sky.Stars!.Brightness, sky.Stars.Amount, sky.Stars.Twinkle, sky.Stars.MilkyWay));
        Assert.Equal((0.3f, 2f, 0.9f, 0.2f), (sky.Clouds!.Cover, sky.Clouds.Size, sky.Clouds.Softness, sky.Clouds.Thickness));
        Assert.Equal((4f, 45f, blue, Color.White), (sky.Clouds.Speed, sky.Clouds.WindDegrees, sky.Clouds.Color, sky.Clouds.ShadeColor));
        Assert.Equal((2f, blue, Color.White), (sky.NorthernLights!.Strength, sky.NorthernLights.LowColor, sky.NorthernLights.HighColor));
        Assert.Equal((30f, 2f, 0.4f), (sky.ShootingStars!.PerMinute, sky.Sun!.Glow, sky.Rainbow!.Strength));
    }

    [Fact]
    public void FogAndBeamsHaveTheValuesOfTheFileAndItsStrength()
    {
        EffectSky sky = Create(
            Plain + ", \"groundFog\": 0.8, \"fogTop\": 2, \"fogHeight\": 3, \"fogHalf\": 5, \"fogLumps\": 0.9, \"fogColor\": \"a\", \"sunbeams\": 1.2, "
                + "\"beamReach\": 15, \"beamDust\": 0.6",
            Colors,
            "\"strength\": 0.5,");

        GroundFog fog = sky.GroundFog!;
        Assert.Equal((0.4f, 2f, 3f, 5f, 0.9f), (fog.Strength, fog.Top, fog.FadeHeight, fog.HalfDistance, fog.Lumps));
        Assert.Equal(sky.Sky.TopColor, fog.Color);
        Assert.Equal((0.6f, 15f, 0.6f), (sky.Sunbeams!.Strength, sky.Sunbeams.Reach, sky.Sunbeams.Dust));
    }

    [Fact]
    public void TheDayGoesOnWithTheStepsAndTheSpeed()
    {
        EffectSky sky = Create("\"hour\": 23, \"daySeconds\": 24", multipliers: "\"speed\": 2,");

        sky.Step(1f);

        Assert.Equal(1f, sky.Day!.Hours, 0.001f);
        Assert.Equal(2f, sky.Seconds);
    }

    [Fact]
    public void GoingToAMomentIsTheSameAsWaitingForIt()
    {
        const string Day = "\"hour\": 7, \"daySeconds\": 30, \"clouds\": 0.5";
        EffectSky waited = Create(Day);
        EffectSky went = Create(Day);

        for (int step = 0; step < 600; step++)
        {
            waited.Step(1f / 60f);
        }

        went.GoTo(10.0);
        Assert.Equal(waited.Day!.Hours, went.Day!.Hours, 0.01f);
        Assert.Equal(waited.Day.Seconds, went.Day.Seconds, 0.01f);
        Assert.Throws<ArgumentOutOfRangeException>(() => went.GoTo(-1.0));
    }

    [Fact]
    public void AGameCanFollowAClock()
    {
        EffectSky sky = Create("\"hour\": 12");

        sky.Day!.SetClock(new TimeOnly(21, 0));
        sky.Use(BeginFrame());

        Assert.True(sky.Day.SunHeightDegrees < 0f);
        Assert.True(sky.Sky.Stars!.Brightness > 0f);
    }

    [Fact]
    public void ACalmSkyTwinklesLessAndGetsItBack()
    {
        EffectSky sky = Create("\"hour\": 0.5, \"starTwinkle\": 0.5, \"shootingStars\": 10");
        sky.IsCalm = true;
        sky.CalmShare = 0.1f;
        sky.Use(BeginFrame());
        Assert.Equal((0.05f, 0.1f), (sky.Sky.Stars!.Twinkle, sky.Sky.ShootingStars!.Brightness));

        sky.IsCalm = false;
        sky.Use(BeginFrame());
        Assert.Equal((0.5f, 1f), (sky.Sky.Stars.Twinkle, sky.Sky.ShootingStars.Brightness));
        Assert.Throws<ArgumentOutOfRangeException>(() => sky.CalmShare = 2f);
    }

    [Fact]
    public void FogAndDustMoveWithTheSky()
    {
        EffectSky sky = Create("\"hour\": 8, \"groundFog\": 1, \"fogSpeed\": 2, \"sunbeams\": 1, \"beamDust\": 1");
        sky.Step(1f);
        sky.Step(1f);

        sky.Use(BeginFrame());

        Assert.Equal(4f, sky.GroundFog!.Offset.X, 0.001f);
        Assert.Equal(2f, sky.Sunbeams!.Seconds, 0.001f);
    }

    [Theory]
    [InlineData("\"hour\": 12, \"top\": \"a\"", "'sky.top' changes nothing with 'hour'")]
    [InlineData("\"clouds\": 0.5", "'sky' has no 'top'")]
    [InlineData("\"hour\": 12, \"cloudSize\": 2", "'sky.cloudSize' changes nothing without 'clouds'")]
    [InlineData("\"hour\": 12, \"fogTop\": 2", "'sky.fogTop' changes nothing without 'groundFog'")]
    [InlineData("\"hour\": 12, \"beamDust\": 1", "'sky.beamDust' changes nothing without 'sunbeams'")]
    [InlineData("\"hour\": 25", "sky.hour")]
    public void MistakesAreFound(string values, string expected)
    {
        Assert.Contains(expected, string.Join("\n", FindMistakes(values, "\"a\": \"#204060\"")), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"moonPhase\": 0.2", "'sky.moonPhase' changes nothing without 'hour'")]
    [InlineData("\"daySeconds\": 60", "'sky.daySeconds' changes nothing without 'hour'")]
    [InlineData("\"rainbow\": 1", "'sky.rainbow' changes nothing without a sun to see")]
    [InlineData("\"milkyWay\": 1", "'sky.milkyWay' changes nothing without 'stars'")]
    [InlineData("\"northernLights\": 1, \"northernLow\": \"c\"", "There is no such color")]
    public void MistakesOfASkyWithItsOwnColorsAreFound(string values, string expected)
    {
        Assert.Contains(expected, string.Join("\n", FindMistakes($"{Plain}, {values}", Colors)), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"hour\": 12", "\"speed\": 2,", null)]
    [InlineData("\"hour\": 12", "\"strength\": 2,", "'strength' changes nothing")]
    [InlineData("\"hour\": 12, \"groundFog\": 1", "\"strength\": 2,", null)]
    [InlineData("\"hour\": 12", "\"size\": 2,", "'size' changes nothing")]
    public void AMultiplierNeedsSomethingToMultiply(string values, string multipliers, string? expected)
    {
        string found = string.Join("\n", FindMistakes(values, "", multipliers));

        Assert.Equal(expected is null, found.Length == 0);
        Assert.Contains(expected ?? "", found, StringComparison.Ordinal);
    }

    [Fact]
    public void AStillSkyHasNoSpeed()
    {
        Assert.Contains("'speed' changes nothing", FindMistakes(Plain, Colors, "\"speed\": 2,").Single(), StringComparison.Ordinal);
    }

    private static EffectSky Create(string values, string colors = "", string multipliers = "")
    {
        byte[] file = Encoding.UTF8.GetBytes(Write(values, colors, multipliers));
        Assert.Empty(EffectChecker.Check(file, "sky.json", otherFiles: null).Select(problem => problem.Message));
        return new EffectSky(EffectText.Adjust(file, ArtStyleName.Realistic));
    }

    private static string[] FindMistakes(string values, string colors, string multipliers = "")
    {
        return [.. EffectChecker.Check(Encoding.UTF8.GetBytes(Write(values, colors, multipliers)), "sky.json", otherFiles: null).Select(problem => problem.Message)];
    }

    private static string Write(string values, string colors, string multipliers)
    {
        return $$"""
            {
              "formatVersion": 1, "name": "Sky", "about": "A sky.", "theme": "weatherAndSky", "group": "Sky", "tags": [], "views": ["3d"],
              "style": "realistic", {{multipliers}} "colors": { {{colors}} },
              "sky": { {{values}} }
            }
            """;
    }

    private Frame BeginFrame()
    {
        Frame frame = new(graphics);
        frame.Begin(blend: 1f, new ScreenSize(64, 64));
        return frame;
    }
}
