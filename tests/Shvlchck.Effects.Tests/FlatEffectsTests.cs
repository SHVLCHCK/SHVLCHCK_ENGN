// 261229_code
// 261229_documentation
using System.Numerics;
using System.Text;
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Graphics;
using Shvlchck.Particles;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Effects.Tests;

/// <summary>Water, weather, slime and jelly for a flat view.</summary>
public sealed class FlatEffectsTests
{
    private const float StepSeconds = 1f / 60f;

    private const string Pond = """ "water": { "deepColor": "a", "clearDistance": 2, "rippleStrength": 0.2 """;
    private const string Slime = """ "slime": { "color": "a", "drops": 14, "dropSize": 0.4, "width": 4, "dripSeconds": 1 """;

    private static readonly Vector2 ViewSize = new(20f, 11.25f);

    [Fact]
    public void SideWaterIsAsTheFileSays()
    {
        EffectSideWater water = new(
            Read(Pond + """, "splash": 0.5, "ringSpeed": 3, "ringHalfSeconds": 2, "waveHeight": 0.2, "waveLength": 4, "surfaceDepth": 0.8, "beams": 0.5, "flowSpeed": 1 }"""),
            ArtStyle.PixelArt);

        WaterLine line = water.AddLine(0f, 10f, 1f);

        Assert.Equal(3f, line.RunSpeed);
        Assert.Equal(2f, line.HalfSeconds);
        Assert.Equal(0.2f, line.WaveHeight);
        Assert.Equal(0.5f, line.SplashHeight);
        Assert.Equal(ArtStyle.PixelArt.PicturesPerSecond, line.PicturesPerSecond);
        Assert.Equal(1f / 16f, water.Look.Look.PixelSize);
        Assert.Equal(0.8f, water.Look.SurfaceDepth);
        Assert.Equal(1f, water.Look.FlowSpeed);
        Assert.Same(line, Assert.Single(water.Lines));
    }

    [Fact]
    public void AllSizesAndSpeedsOfAFileArePossible()
    {
        string all = Pond + """, "waveHeight": 0.2, "waveLength": 4 }""";

        foreach (string more in new[] { "\"size\": 0.1, \"speed\": 0.1, \"strength\": 0,", "\"size\": 10, \"speed\": 10, \"strength\": 3," })
        {
            EffectSideWater water = new(Read(all, more), ArtStyle.Cartoon);
            WaterLine line = water.AddLine(0f, 10f, 1f);
            line.Splash(5f, 1f, 10f);
            water.Step(StepSeconds);
        }
    }

    [Fact]
    public void AFlatWeatherIsAsTheFileSays()
    {
        EffectFlatWeather weather = new(
            Read("""
                "wind": { "speed": 4 },
                "weather": { "kind": "snow", "amount": 0.6, "haze": 0.5, "hazeColor": "a", "fogSize": 2, "coverDepth": 0.4, "cover": 0.8 }
                """),
            ArtStyle.Realistic);

        Assert.Equal(FallingKind.Snow, weather.Weather.Kind);
        Assert.Equal(0.5f, weather.Falling.Fog);
        Assert.Equal(2f, weather.Falling.FogLumpSize);
        Assert.Equal(0.4f, weather.Falling.SnowDepth);
        Assert.Same(weather.Wind!.Wind, weather.Weather.Wind);

        weather.Settle();
        weather.Share = 0.5f;
        weather.Step(StepSeconds, Vector2.Zero, ViewSize);

        Assert.InRange(weather.Weather.SnowCover, 0.79f, 0.8f);
        Assert.Equal(0.25f, weather.Falling.Fog);
        Assert.Null(weather.Falling.FogGround);
    }

    [Fact]
    public void InFogNothingFalls()
    {
        EffectFlatWeather weather = new(Read(""" "weather": { "kind": "fog", "amount": 0.7, "hazeColor": "a" } """), ArtStyle.Realistic) { Ground = -3f };
        weather.Falling.SetLedges([new Ledge(-20f, 20f, -3f)]);

        for (int step = 0; step < 600; step++)
        {
            weather.Step(StepSeconds, Vector2.Zero, ViewSize);
        }

        Assert.Equal(0L, weather.Falling.LandedCount);
        Assert.Equal(0.7f, weather.Falling.Fog);
        Assert.Equal(-3f, weather.Falling.FogGround);
        Assert.Equal(2.5f, weather.Falling.FogHeight);
    }

    [Fact]
    public void FlatLightningStaysInThePictureAndNeverFlashesTooOften()
    {
        string storm = """
            "parts": [{ "id": "bolt", "kind": "beam", "form": "lightning", "color": "a", "width": 0.3, "seconds": 0.4, "opacity": "fade" }],
            "weather": { "kind": "rain", "amount": 1, "lightning": 20, "thunder": "sounds/thunder.wav", "darkness": 0.6, "clouds": 1 }
            """;
        EffectFlatWeather weather = new(Read(storm), ArtStyle.Realistic) { Ground = -4f };
        EffectPlayer player = new(GraphicsDevice.CreateWithoutCard(), ParticleView.Flat);
        Vector2 center = new(100f, 1f);
        List<int> flashes = [];
        float before = 0f;
        float darkest = weather.FindLight(Color.White).Red;

        for (int step = 0; step < 60 * 60; step++)
        {
            weather.Step(StepSeconds, center, ViewSize, player);
            player.Step(StepSeconds);
            Color light = weather.FindLight(Color.White);
            Assert.InRange(light.Red, darkest - 0.001f, 1f);

            if (weather.FlashStrength > before + 0.1f)
            {
                flashes.Add(step);
            }

            before = weather.FlashStrength;

            foreach (EffectWish thunder in weather.Wishes)
            {
                Assert.InRange(thunder.Place.X, center.X - (ViewSize.X / 2f), center.X + (ViewSize.X / 2f));
                Assert.Equal(-4f, thunder.Place.Y);
            }
        }

        Assert.True(flashes.Count > 15);
        Assert.InRange(darkest, 0.2f, 0.7f);
        Assert.All(flashes, first => Assert.InRange(flashes.Count(moment => moment >= first && moment < first + 60), 1, 3));
    }

    [Fact]
    public void SlimeStaysTogetherAndIsAlwaysTheSame()
    {
        EffectSlime first = CreateSlime();
        EffectSlime second = CreateSlime();

        for (int step = 0; step < 60 * 30; step++)
        {
            if (step % 200 == 100)
            {
                first.Push(new Vector2(5f, 1f), 2f, 500f);
                second.Push(new Vector2(5f, 1f), 2f, 500f);
            }

            first.Step(StepSeconds);
            second.Step(StepSeconds);
        }

        Assert.InRange(first.FallenCount, 20, 32);
        Assert.Equal(first.FallenCount, second.FallenCount);

        // After a while without a push, all of it is near its place again.
        for (int step = 0; step < 60 * 5; step++)
        {
            first.Step(StepSeconds);
            second.Step(StepSeconds);
        }

        SlimeDrop[] drops = [.. first.FindShownDrops().ToArray().Where(drop => drop.Radius > 0f)];
        Assert.Equal(drops, second.FindShownDrops().ToArray().Where(drop => drop.Radius > 0f));
        Assert.All(drops, drop => Assert.InRange(drop.Place.X, -2.5f, 2.5f));
        Assert.All(drops, drop => Assert.InRange(drop.Place.Y, 0f, 5f));
    }

    [Fact]
    public void SlimeWithoutACeilingDoesNotDrip()
    {
        EffectSlime slime = new(Read(Slime + "}"), ArtStyle.PixelArt);

        for (int step = 0; step < 600; step++)
        {
            slime.Step(StepSeconds);
        }

        Assert.Equal(0, slime.FallenCount);
        Assert.Equal(14, slime.FindShownDrops().ToArray().Count(drop => drop.Radius > 0f));
    }

    [Fact]
    public void JellyIsAsTheFileSays()
    {
        EffectJelly jelly = new(Read(""" "jelly": { "softness": 0.8, "wobblesPerSecond": 3, "halfSeconds": 0.5, "color": "a" } """, "\"strength\": 0.5,"), ArtStyle.Cartoon);

        Assert.Equal(0.4f, jelly.Wobble.Softness);
        Assert.Equal(3f, jelly.Wobble.SwingsPerSecond);
        Assert.Equal(0.5f, jelly.Wobble.HalfSeconds);
        Assert.NotNull(jelly.Color);

        jelly.Wobble.Land(8f);
        jelly.Step(0.05f);
        Assert.False(jelly.Wobble.IsAtRest);
    }

    [Fact]
    public void TheyMakeNoGarbage()
    {
        EffectSlime slime = CreateSlime();
        EffectSideWater water = new(Read(Pond + "}"), ArtStyle.Realistic) { IsCalm = true };
        EffectFlatWeather weather = new(Read(""" "weather": { "kind": "rain", "amount": 1, "haze": 0.4, "hazeColor": "a" } """), ArtStyle.Realistic);
        WaterLine line = water.AddLine(-5f, 5f, -2f);
        weather.Falling.AddWater(line);

        GarbageCheck.AssertMakesNone(() =>
        {
            for (int step = 0; step < 100; step++)
            {
                slime.Step(StepSeconds);
                weather.Step(StepSeconds, Vector2.Zero, ViewSize);
                water.Step(StepSeconds);
                _ = weather.FindLight(Color.White);
            }

            slime.Push(Vector2.Zero, 1f, 3f);
            line.Splash(0f, 1f, 9f);
        });
    }

    [Theory]
    [InlineData("\"slime\": { \"color\": \"a\", \"drops\": 5, \"dropSize\": 1, \"width\": 2 }", "\"2d\", \"3d\"", "Slime is only for a flat view. Write [\"2d\"]")]
    [InlineData("\"jelly\": { \"softness\": 1, \"color\": \"a\" }", "\"3d\"", "Jelly is only for a flat view. Write [\"2d\"]")]
    [InlineData("\"weather\": { \"kind\": \"fog\", \"amount\": 1, \"hazeColor\": \"a\" }", "\"3d\"", "sky.groundFog")]
    [InlineData("\"weather\": { \"kind\": \"fog\", \"amount\": 1, \"color\": \"a\" }", "\"2d\"", "'weather.color' changes nothing for \"fog\"")]
    [InlineData("\"weather\": { \"kind\": \"rain\", \"amount\": 1, \"color\": \"a\", \"puddles\": 0.5 }", "\"2d\"", "'weather.puddles' changes something only in a world with depth")]
    [InlineData("\"weather\": { \"kind\": \"snow\", \"amount\": 1, \"color\": \"a\", \"coverDepth\": 0.5 }", "\"3d\"", "'weather.coverDepth' changes something only in a flat view")]
    [InlineData("\"weather\": { \"kind\": \"rain\", \"amount\": 1, \"color\": \"a\", \"fogHeight\": 2 }", "\"2d\"", "'weather.fogHeight'")]
    [InlineData("\"water\": { \"deepColor\": \"a\", \"clearDistance\": 1, \"rippleStrength\": 1, \"glitter\": 1 }", "\"2d\"", "'water.glitter' changes something only in a world with depth")]
    [InlineData("\"water\": { \"deepColor\": \"a\", \"clearDistance\": 1, \"rippleStrength\": 1, \"splash\": 1 }", "\"3d\"", "'water.splash' changes something only in a flat view")]
    [InlineData("\"wind\": { \"speed\": 1, \"haze\": 0.5, \"hazeColor\": \"a\" }", "\"2d\"", "A wind without 'weather' is only for a world with depth")]
    public void WhatDoesNotWorkInAViewIsExplained(string family, string views, string expected)
    {
        IReadOnlyList<DataProblem> problems = EffectChecker.Check(Write(family, views, ""), "test.json", otherFiles: null);

        Assert.Contains(expected, Assert.Single(problems).Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"water\": { \"deepColor\": \"a\", \"clearDistance\": 1, \"rippleStrength\": 1, \"foam\": 1, \"splash\": 1 }", "\"2d\"")]
    [InlineData("\"water\": { \"deepColor\": \"a\", \"clearDistance\": 1, \"rippleStrength\": 1, \"glitter\": 1, \"splash\": 1 }", "\"2d\", \"3d\"")]
    [InlineData("\"weather\": { \"kind\": \"rain\", \"amount\": 1, \"color\": \"a\", \"puddles\": 0.5 }, \"wind\": { \"speed\": 5 }", "\"2d\", \"3d\"")]
    public void WhatWorksIsAllowed(string family, string views)
    {
        Assert.Empty(EffectChecker.Check(Write(family, views, ""), "test.json", otherFiles: null).Select(problem => problem.Message));
    }

    [Fact]
    public void AFileForTheOtherKindOfViewNamesTheRightClass()
    {
        GameData library = GameData.OpenFolder(Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data"));

        Assert.EndsWith(
            "This is water for a world with depth. Read it with EffectWater.Read.",
            Assert.Throws<ShvlchckException>(() => EffectSideWater.Read(library, "effects/water/mountain-lake.json")).Message);
        Assert.EndsWith(
            "This is a weather for a world with depth. Read it with EffectWeather.Read.",
            Assert.Throws<ShvlchckException>(() => EffectFlatWeather.Read(library, "effects/weather-and-sky/drizzle.json")).Message);
        Assert.EndsWith(
            "This is water. Read it with EffectWater.Read.",
            Assert.Throws<ShvlchckException>(() => EffectSlime.Read(library, "effects/water/mountain-lake.json")).Message);
    }

    private static EffectSlime CreateSlime()
    {
        return new EffectSlime(Read(Slime + "}"), ArtStyle.Realistic) { Place = new Vector2(5f, 1f), Ceiling = 5f };
    }

    private static EffectFile Read(string family, string more = "")
    {
        byte[] file = Write(family, "\"2d\"", more);
        Assert.Empty(EffectChecker.Check(file, "test.json", otherFiles: null).Select(problem => problem.Message));
        return EffectText.Adjust(file, ArtStyleName.Realistic);
    }

    private static byte[] Write(string family, string views, string more)
    {
        string colors = family.Contains("\"a\"", StringComparison.Ordinal) ? "\"a\": \"#4080c0\"" : "";
        return Encoding.UTF8.GetBytes($$"""
            {
              "formatVersion": 1, "name": "Test", "about": "A test.", "theme": "water", "group": "Tests", "tags": [], "views": [{{views}}],
              "style": "realistic", "colors": { {{colors}} }, {{more}} {{family}}
            }
            """);
    }
}
