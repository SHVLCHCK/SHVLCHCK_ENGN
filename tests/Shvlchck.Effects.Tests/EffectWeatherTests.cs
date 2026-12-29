// 261229_code
// 261229_documentation
using System.Numerics;
using System.Text;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.Effects.Tests;

/// <summary>Weathers from files, with their lightning and thunder.</summary>
public sealed class EffectWeatherTests
{
    private const float StepSeconds = 1f / 60f;

    private const string Head = """
        "formatVersion": 1, "name": "Test", "about": "A test.", "theme": "weatherAndSky", "group": "Rain", "tags": ["test"], "style": "realistic", "views": ["3d"],
        """;
    private const string Bolt = """
        "colors": { "bolt": "#ccddff" },
        "parts": [{ "id": "bolt", "kind": "beam", "form": "lightning", "color": "bolt", "width": 1, "seconds": 0.4, "opacity": "fade" }],
        """;

    [Fact]
    public void AWeatherIsAsTheFileSays()
    {
        EffectWeather weather = new(Read("""
            { HEAD "colors": { "flake": "#ffffff", "ground": "#808080" }, "wind": { "speed": 4 },
              "weather": { "kind": "ash", "amount": 0.6, "dropSize": 2, "sway": 0.5, "glow": 0.3, "color": "flake", "coverColor": "ground", "cover": 0.7, "secondsToChange": 12 } }
            """));

        Assert.Equal(FallingKind.Ash, weather.Weather.Kind);
        Assert.Equal(0.6f, weather.Weather.Amount);
        Assert.Equal(2f, weather.Weather.Size);
        Assert.Equal(0.5f, weather.Weather.Sway);
        Assert.Equal(0.3f, weather.Weather.Glow);
        Assert.Equal(0.7f, weather.Weather.MostCover);
        Assert.Equal(12f, weather.Weather.SecondsToCover);
        Assert.Same(weather.Wind!.Wind, weather.Weather.Wind);
        Assert.Equal(0f, weather.Weather.SnowCover);

        weather.Settle();
        Assert.Equal(0.7f, weather.Weather.SnowCover);
    }

    [Fact]
    public void AStormComesUpAndGoesAway()
    {
        EffectWeather weather = new(Read("""{ HEAD "colors": {}, "wind": { "speed": 10 }, "weather": { "kind": "rain", "amount": 0.8 } }"""));
        weather.Share = 0.5f;

        Assert.Equal(0.4f, weather.Weather.Amount, 0.0001f);
        Assert.Equal(5f, weather.Wind!.Wind.Speed);
        Assert.Throws<ArgumentOutOfRangeException>(() => weather.Share = -0.1f);
    }

    [Fact]
    public void ThunderComesAsMuchLaterAsItsSoundNeeds()
    {
        const float Distance = 340f;
        EffectWeather weather = new(Read(CreateStorm("\"lightning\": 10, \"lightningNear\": 340, \"lightningFar\": 340, \"thunder\": \"sounds/thunder.wav\"")));
        List<float> flashes = [];
        List<float> thunders = [];
        float before = 0f;

        for (int step = 0; step < 60 * 60; step++)
        {
            weather.Step(StepSeconds);

            // The second flash of a strike comes before the light of the first one is gone, and is weaker.
            if (weather.FlashStrength > 0.7f * weather.Weather.Amount && before < 0.05f)
            {
                flashes.Add(step * StepSeconds);
            }

            before = weather.FlashStrength;

            foreach (EffectWish wish in weather.Wishes)
            {
                Assert.Equal("sounds/thunder.wav", wish.File);
                Assert.Equal(Distance, new Vector2(wish.Place.X, wish.Place.Z).Length(), 0.1f);
                thunders.Add(step * StepSeconds);
            }
        }

        Assert.InRange(thunders.Count, 8, 11);
        Assert.All(thunders, thunder => Assert.Contains(flashes, flash => MathF.Abs(thunder - flash - 1f) < 0.05f));
    }

    [Fact]
    public void LightningAndOtherEffectsTogetherNeverFlashMoreThanThreeTimesInASecond()
    {
        EffectWeather weather = new(Read(CreateStorm("\"lightning\": 20, \"lightningNear\": 100, \"lightningFar\": 100")));
        EffectPlayer player = new(GraphicsDevice.CreateWithoutCard(), ParticleView.Space);
        List<float> flashes = [];
        float before = 0f;

        for (int step = 0; step < 60 * 90; step++)
        {
            weather.Step(StepSeconds, player: player);
            player.Step(StepSeconds);

            if (weather.FlashStrength > before + 0.1f)
            {
                flashes.Add(step * StepSeconds);
            }

            before = weather.FlashStrength;
        }

        Assert.True(flashes.Count > 20);
        Assert.All(flashes, first => Assert.InRange(flashes.Count(moment => moment >= first && moment < first + 1f), 1, 3));
    }

    [Fact]
    public void LightningDoesNotStrikeWhileOthersFlashAlready()
    {
        EffectWeather weather = new(Read(CreateStorm("\"lightning\": 20")));
        EffectPlayer player = new(GraphicsDevice.CreateWithoutCard(), ParticleView.Space);

        for (int step = 0; step < 60 * 20; step++)
        {
            // Something else in the game takes all three flashes of every second.
            player.Flashes.TryBegin([0f, 0.3f, 0.6f]);
            weather.Step(StepSeconds, player: player);
            player.Step(StepSeconds);
            Assert.Equal(0, player.EffectCount);
            Assert.Equal(0f, weather.FlashStrength);
        }
    }

    [Fact]
    public void ACalmWeatherFlashesOnlyALittle()
    {
        string storm = CreateStorm("\"lightning\": 10");
        float usual = FindBrightest(new EffectWeather(Read(storm)));
        float calm = FindBrightest(new EffectWeather(Read(storm)) { IsCalm = true });

        Assert.True(usual > 0.5f);
        Assert.Equal(usual * 0.2f, calm, 0.001f);
    }

    [Fact]
    public void LightningPlaysItsPartsWhereItStrikes()
    {
        EffectWeather weather = new(Read(CreateStorm("\"lightning\": 20")));
        EffectPlayer player = new(GraphicsDevice.CreateWithoutCard(), ParticleView.Space);
        int most = 0;

        for (int step = 0; step < 60 * 10; step++)
        {
            weather.Step(StepSeconds, player: player);
            player.Step(StepSeconds);
            most = Math.Max(most, player.EffectCount);
        }

        Assert.NotNull(weather.Bolt);
        Assert.Equal(1, most);
    }

    [Fact]
    public void TheSameStepsGiveTheSameStorm()
    {
        string storm = CreateStorm("\"lightning\": 15");
        EffectWeather first = new(Read(storm));
        EffectWeather second = new(Read(storm));

        for (int step = 0; step < 60 * 30; step++)
        {
            first.Step(StepSeconds);
            second.Step(StepSeconds);
            Assert.Equal(first.FlashStrength, second.FlashStrength);
        }

        Assert.Equal(first.Weather.Wetness, second.Weather.Wetness);
    }

    [Fact]
    public void AWeatherThatContinuesAnotherDoesNotCatchUpWithLightning()
    {
        EffectWeather first = new(Read(CreateStorm("\"lightning\": 5")));

        for (int step = 0; step < 60 * 40; step++)
        {
            first.Step(StepSeconds);
        }

        EffectWeather next = new(Read(CreateStorm("\"lightning\": 20, \"thunder\": \"sounds/thunder.wav\", \"lightningFar\": 90")));
        next.ContinueFrom(first);
        int thunders = 0;

        for (int step = 0; step < 60 * 4; step++)
        {
            next.Step(StepSeconds);
            thunders += next.Wishes.Length;
        }

        Assert.Equal(first.Weather.Wetness, next.Weather.Wetness, 0.2f);
        Assert.InRange(thunders, 0, 2);
    }

    [Fact]
    public void AStormMakesNoGarbage()
    {
        EffectWeather weather = new(Read(CreateStorm("\"lightning\": 20, \"thunder\": \"sounds/thunder.wav\"")));
        Run(weather, seconds: 20f);
        long before = GC.GetAllocatedBytesForCurrentThread();
        Run(weather, seconds: 20f);

        Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Theory]
    [InlineData("\"weather\": { \"kind\": \"rain\", \"amount\": 1, \"hazeHalf\": 5 }", "weather.hazeHalf")]
    [InlineData("\"weather\": { \"kind\": \"rain\", \"amount\": 1, \"cover\": 0.5 }", "weather.cover")]
    [InlineData("\"weather\": { \"kind\": \"snow\", \"amount\": 1, \"glow\": 0.5 }", "weather.glow")]
    [InlineData("\"weather\": { \"kind\": \"rain\", \"amount\": 1, \"sway\": 0.5 }", "weather.sway")]
    [InlineData("\"weather\": { \"kind\": \"rain\", \"amount\": 1, \"lightningFar\": 50 }", "weather.lightningFar")]
    [InlineData("\"weather\": { \"kind\": \"rain\", \"amount\": 1, \"lightning\": 5, \"lightningNear\": 300, \"lightningFar\": 100 }", "weather.lightningFar")]
    [InlineData("\"weather\": { \"kind\": \"rain\", \"amount\": 1, \"color\": \"blue\" }", "weather.color")]
    [InlineData("\"weather\": { \"kind\": \"rain\", \"amount\": 2 }", "weather.amount")]
    public void AMistakeNamesItsValue(string values, string expected)
    {
        Assert.Contains("'" + expected + "'", FindMistakes("{ HEAD \"colors\": {}, " + values + " }"), StringComparison.Ordinal);
    }

    [Fact]
    public void AWeatherNeedsAWorldWithDepth()
    {
        string text = Complete("""{ HEAD "colors": {}, "weather": { "kind": "rain", "amount": 1 } }""").Replace("\"3d\"", "\"2d\", \"3d\"", StringComparison.Ordinal);
        Assert.Contains("only for a world with depth", FindMistakes(text), StringComparison.Ordinal);
    }

    private static string CreateStorm(string lightning)
    {
        return "{ HEAD " + Bolt + " \"weather\": { \"kind\": \"rain\", \"amount\": 1, " + lightning + " } }";
    }

    private static float FindBrightest(EffectWeather weather)
    {
        float brightest = 0f;

        for (int step = 0; step < 60 * 30; step++)
        {
            weather.Step(StepSeconds);
            brightest = MathF.Max(brightest, weather.FlashStrength);
        }

        return brightest;
    }

    private static void Run(EffectWeather weather, float seconds)
    {
        for (float gone = 0f; gone < seconds; gone += StepSeconds)
        {
            weather.Step(StepSeconds);
        }
    }

    private static EffectFile Read(string text)
    {
        byte[] file = Encoding.UTF8.GetBytes(Complete(text));
        Assert.Empty(EffectChecker.Check(file, "weather.json", otherFiles: null).Select(problem => problem.Message));
        return EffectText.Adjust(file, ArtStyleName.Realistic);
    }

    private static string FindMistakes(string text)
    {
        return string.Join("\n", EffectChecker.Check(Encoding.UTF8.GetBytes(Complete(text)), "weather.json", otherFiles: null).Select(problem => problem.Message));
    }

    private static string Complete(string text)
    {
        return text.Replace("HEAD", Head, StringComparison.Ordinal);
    }
}
