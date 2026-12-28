// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Graphics.Rendering;
using Shvlchck.Particles;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Effects.Tests;

/// <summary>Things that burst into others, bands behind them, the wind, and what goes first when there is no room.</summary>
public sealed class BurstsAndRibbonsTests
{
    private const float StepSeconds = 1f / 60f;

    private const string Rocket =
        """{ "id": "rocket", "kind": "particles", "picture": "disk", "color": "hot", "count": 1, "life": 0.5, "size": 0.2, "upwardSpeed": 4, "burstInto": ["ball", "bang", "flash"] }""";

    private const string Ball =
        """{ "id": "ball", "kind": "particles", "picture": "disk", "color": "hot", "count": 10, "life": 0.4, "size": 0.2, "outwardSpeed": 3 }""";

    private const string Bang = """{ "id": "bang", "kind": "sound", "file": "bang.wav" }""";

    private const string Flash = """{ "id": "flash", "kind": "lamp", "color": "hot", "strength": 3, "reach": 9, "seconds": 0.2 }""";

    private const string Ribbon = """{ "id": "tail", "kind": "ribbon", "behind": "rocket", "color": "hot", "width": 0.1, "life": 0.3 }""";

    private const string Smoke =
        """{ "id": "smoke", "kind": "puffs", "color": "hot", "count": 20, "life": 2, "size": 1 }""";

    private readonly GraphicsDevice graphics = GraphicsDevice.CreateWithoutCard();
    private readonly Frame frame;
    private readonly Camera flatCamera = new();
    private readonly Camera spaceCamera = new() { View = CameraView.Perspective };
    private readonly WorldEffects world = new();
    private readonly Light light = new();

    public BurstsAndRibbonsTests()
    {
        frame = new Frame(graphics);
    }

    public static TheoryData<string, ArtStyleName> NewEffectsAndStyles
    {
        get
        {
            TheoryData<string, ArtStyleName> data = [];

            foreach (string name in (string[])["big-blast", "burning-house", "colored-ball", "falling-ash", "plasma-blast"])
            {
                foreach (ArtStyleName style in Enum.GetValues<ArtStyleName>())
                {
                    data.Add(name, style);
                }
            }

            return data;
        }
    }

    private static GameData Library => GameData.OpenFolder(Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data"));

    [Fact]
    public void ARocketBurstsWhereItIs()
    {
        EffectPlayer player = Start(ParticleView.Space, $"{Rocket}, {Ball}, {Bang}, {Flash}");
        Step(player, 0.45f);
        Assert.Equal(1, player.ThingCount);
        Assert.Empty(player.Wishes.ToArray());
        List<EffectWish> wishes = [];

        for (int step = 0; step < 6; step++)
        {
            player.Step(StepSeconds);
            wishes.AddRange(player.Wishes);
        }

        Assert.Equal(10, player.ThingCount);
        EffectWish bang = Assert.Single(wishes);
        Assert.Equal((EffectWishKind.Sound, "bang.wav"), (bang.Kind, bang.File));
        Assert.InRange(bang.Place.Y, 1.8f, 2.1f);
        Draw(player);
        Assert.Equal(bang.Place, Assert.Single(frame.DrawList.Lamps.ToArray()).Position);
        Step(player, 0.6f);
        Assert.Equal((0, 0), (player.ThingCount, player.EffectCount));
    }

    [Fact]
    public void ItCanBurstBeforeItsTimeIsOver()
    {
        string early = Rocket.Replace("\"burstInto\": [\"ball\", \"bang\", \"flash\"]", "\"burstAfter\": 0.2, \"burstInto\": [\"ball\"]");
        EffectPlayer player = Start(ParticleView.Flat, $"{early}, {Ball}");

        Step(player, 0.15f);
        Assert.Equal(1, player.ThingCount);
        Step(player, 0.1f);

        Assert.Equal(11, player.ThingCount);
    }

    [Fact]
    public void ABandFollowsItsRocketAndGoesOutBehindIt()
    {
        string alone = Rocket.Replace(", \"burstInto\": [\"ball\", \"bang\", \"flash\"]", "");
        EffectPlayer player = Start(ParticleView.Space, $"{alone}, {Ribbon}");
        Step(player, 0.4f);

        PaintingInstance[] band = DrawPaintings(player);

        Assert.NotEmpty(band);
        Assert.InRange(band.Max(piece => piece.TopRight.Y) - band.Min(piece => piece.BottomLeft.Y), 1f, 1.4f);
        Step(player, 0.2f);
        Assert.Equal(0, player.ThingCount);
        Assert.NotEmpty(DrawPaintings(player));
        Step(player, 0.3f);
        Assert.Empty(DrawPaintings(player));
        Assert.Equal(0, player.EffectCount);
    }

    [Fact]
    public void ABandBehindTheEffectFollowsTheGame()
    {
        const string Alone = """{ "id": "tail", "kind": "ribbon", "color": "hot", "width": 0.5, "life": 0.5 }""";
        EffectPlayer player = new(graphics, ParticleView.Flat);
        PlayingEffect playing = player.Start(EffectSamples.Read(Alone), Vector3.Zero);

        for (int step = 0; step < 60; step++)
        {
            playing.MoveTo(new Vector3(step * 0.1f, 0f, 0f));
            player.Step(StepSeconds);
        }

        PaintingInstance[] band = DrawPaintings(player);

        // It moved 6 units each second, and the band lives for half a second.
        Assert.InRange(band.Max(piece => piece.BottomRight.X) - band.Min(piece => piece.BottomLeft.X), 2.7f, 3.3f);
        playing.End();
        Step(player, 0.7f);
        Assert.False(playing.IsPlaying);
    }

    [Fact]
    public void ASoundComesAgainUntilTheGameEndsIt()
    {
        EffectPlayer player = new(graphics, ParticleView.Flat);
        PlayingEffect playing = player.Start(EffectSamples.Read(Bang.Replace(" }", ", \"repeatAfter\": 0.5 }")), Vector3.Zero);

        Assert.Equal(5, CountWishes(player, 2.2f));
        playing.End();
        Assert.Equal(0, CountWishes(player, 1f));
        Assert.False(playing.IsPlaying);
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(0.5f, 1.5f)]
    [InlineData(1f, 3f)]
    public void TheWindOfTheGameTakesAlongWhatFollowsIt(float share, float expected)
    {
        string part = FormattableString.Invariant(
            $$"""{ "id": "smoke", "kind": "puffs", "color": "hot", "count": 1, "life": 2, "size": 1, "followsWind": {{share}} }""");
        EffectPlayer player = Start(ParticleView.Space, part);
        player.UseWind(Vector3.UnitX, strength: 3f);
        Step(player, 1f);

        Assert.Equal(expected, Assert.Single(DrawPaintings(player)).Center.X, 0.15f);
    }

    [Fact]
    public void TheLeastImportantPartsAreLeftOutFirst()
    {
        EffectPlayer player = new(graphics, ParticleView.Flat, mostThings: 20);
        PlayingEffect smoke = player.Start(EffectSamples.Read(Smoke), Vector3.Zero);
        player.Step(StepSeconds);
        Assert.Equal(20, player.ThingCount);

        player.Start(EffectSamples.Read(EffectSamples.Sparks), Vector3.Zero);
        player.Step(StepSeconds);

        Assert.Equal(20, player.ThingCount);
        smoke.Stop();
        Assert.Equal(10, player.ThingCount);
    }

    [Fact]
    public void SmokeTakesNoPlaceFromAHit()
    {
        EffectPlayer player = new(graphics, ParticleView.Flat, mostThings: 10);
        PlayingEffect hit = player.Start(EffectSamples.Read(EffectSamples.Sparks), Vector3.Zero);
        player.Step(StepSeconds);

        player.Start(EffectSamples.Read(Smoke), Vector3.Zero);
        player.Step(StepSeconds);

        hit.Stop();
        Assert.Equal(0, player.ThingCount);
    }

    [Fact]
    public void AFileCanSayHowImportantAPartIs()
    {
        string important = Smoke.Replace("\"count\"", "\"importance\": \"high\", \"count\"");
        EffectPlayer player = new(graphics, ParticleView.Flat, mostThings: 20);
        PlayingEffect sparks = player.Start(EffectSamples.Read($"{EffectSamples.Sparks}"), Vector3.Zero);
        player.Step(StepSeconds);

        player.Start(EffectSamples.Read(important), Vector3.Zero);
        player.Step(StepSeconds);

        sparks.Stop();
        Assert.Equal(20, player.ThingCount);
    }

    [Fact]
    public void AFullPlayerGivesAnImportantEffectThePlaceOfAnother()
    {
        EffectPlayer player = new(graphics, ParticleView.Flat, mostEffects: 2);
        PlayingEffect first = player.Start(EffectSamples.Read(EffectSamples.Sparks), Vector3.Zero);
        PlayingEffect smoke = player.Start(EffectSamples.Read(Smoke), Vector3.Zero);
        Step(player, 0.1f);

        PlayingEffect second = player.Start(EffectSamples.Read(EffectSamples.Sparks), Vector3.Zero);

        Assert.Equal((true, false, true), (first.IsPlaying, smoke.IsPlaying, second.IsPlaying));
        Assert.False(player.Start(EffectSamples.Read(Smoke), Vector3.Zero).IsPlaying);
    }

    [Fact]
    public void WhatOnlyTheGameEndsKeepsItsPlace()
    {
        EffectPlayer player = new(graphics, ParticleView.Flat, mostEffects: 1);
        PlayingEffect fire = player.Start(EffectSamples.Read(EffectSamples.Smoke), Vector3.Zero);
        Step(player, 20f);

        Assert.False(player.Start(EffectSamples.Read(EffectSamples.Sparks), Vector3.Zero).IsPlaying);
        Assert.True(fire.IsPlaying);
    }

    [Theory]
    [MemberData(nameof(NewEffectsAndStyles))]
    public void TheNewPartsMakeNoGarbage(string name, ArtStyleName style)
    {
        string folder = "effects/fire-and-blasts/";
        Effect effect = Effect.Read(Library, $"{folder}{name}.json", ArtStyle.Get(style));
        EffectPlayer player = new(graphics, ParticleView.Space);
        PlayRound();
        long least = long.MaxValue;

        // The runtime sometimes counts something that nobody here made, so one round without garbage is enough.
        for (int attempt = 0; attempt < 5 && least > 0; attempt++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            PlayRound();
            least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        Assert.Equal(0, least);

        void PlayRound()
        {
            PlayingEffect playing = player.Start(effect, Vector3.Zero, chance: 1);

            for (int step = 0; step < 150; step++)
            {
                player.Step(StepSeconds);
                Draw(player);
            }

            playing.Stop();
        }
    }

    [Fact]
    public void TheSameNumberGivesTheSameFireworks()
    {
        Effect finale = Effect.Read(Library, "effects/fire-and-blasts/finale.json");

        Assert.Equal(PlayFor(chance: 7), PlayFor(chance: 7));
        Assert.NotEqual(PlayFor(chance: 7), PlayFor(chance: 8));

        Vector3[] PlayFor(int chance)
        {
            EffectPlayer player = new(graphics, ParticleView.Space);
            player.Start(finale, Vector3.Zero, chance);
            Step(player, 9.5f);
            return [.. DrawPaintings(player).Select(painting => painting.Center)];
        }
    }

    private static void Step(EffectPlayer player, float seconds)
    {
        int steps = (int)MathF.Round(seconds / StepSeconds);

        for (int step = 0; step < steps; step++)
        {
            player.Step(StepSeconds);
        }
    }

    private static int CountWishes(EffectPlayer player, float seconds)
    {
        int count = 0;

        for (float done = 0f; done < seconds; done += StepSeconds)
        {
            player.Step(StepSeconds);
            count += player.Wishes.Length;
        }

        return count;
    }

    private EffectPlayer Start(ParticleView view, string parts)
    {
        EffectPlayer player = new(graphics, view);
        player.Start(EffectSamples.Read(parts), Vector3.Zero, chance: 1);
        return player;
    }

    private PaintingInstance[] DrawPaintings(EffectPlayer player)
    {
        Draw(player);
        return frame.DrawList.Paintings.ToArray();
    }

    private void Draw(EffectPlayer player)
    {
        frame.Begin(blend: 1f, new ScreenSize(200, 100));
        frame.UseCamera(player.View == ParticleView.Space ? spaceCamera : flatCamera);
        frame.UseEffects(world);

        if (player.View == ParticleView.Space)
        {
            frame.UseLight(light);
        }

        player.Draw(frame, frame.Blend);
    }
}
