// 261228_code
// 261228_documentation
using System.Numerics;
using System.Text.Json;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Graphics.Rendering;
using Shvlchck.Particles;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Effects.Tests;

/// <summary>Beams, lightning, painted patterns, shields that are hit, tints of figures, and crystals.</summary>
public sealed class MagicPartsTests
{
    private const float StepSeconds = 1f / 60f;

    private const string Beam = """{ "id": "beam", "kind": "beam", "form": "straight", "color": "hot", "width": 0.4 }""";

    private const string Lightning =
        """{ "id": "bolt", "kind": "beam", "form": "lightning", "color": "hot", "width": 0.2, "seconds": 2, "forks": 5, "waysPerSecond": 4 }""";

    private const string Shield =
        """{ "id": "shield", "kind": "shape", "form": "painted", "pattern": "honeycomb", "onBall": true, "color": "hot", "size": 2 }""";

    private const string Crystals =
        """{ "id": "ice", "kind": "pieces", "form": "crystal", "fromGround": true, "color": "hot", "count": 12, "life": 3, "spread": 1, "hollow": 0.5, "size": 1 }""";

    private readonly GraphicsDevice graphics = GraphicsDevice.CreateWithoutCard();
    private readonly Frame frame;
    private readonly Camera flatCamera = new() { ViewHeight = 9f };

    public MagicPartsTests()
    {
        frame = new Frame(graphics);
    }

    [Fact]
    public void LightningIsTheSameForTheSameNumber()
    {
        Vector3 end = new(5f, 1f, 0f);

        Vector3[] first = FindCorners(Play(Lightning, end, chance: 7, steps: 20));

        Assert.Equal(first, FindCorners(Play(Lightning, end, chance: 7, steps: 20)));
        Assert.NotEqual(first, FindCorners(Play(Lightning, end, chance: 8, steps: 20)));
        Assert.NotEqual(first, FindCorners(Play(Lightning, end, chance: 7, steps: 40)));
    }

    [Theory]
    [InlineData(ParticleView.Flat)]
    [InlineData(ParticleView.FromAbove)]
    [InlineData(ParticleView.Space)]
    public void ABeamGoesFromItsPlaceToItsEndWhileBothMove(ParticleView view)
    {
        EffectPlayer player = new(graphics, view);
        PlayingEffect playing = player.Start(EffectSamples.Read(Beam), Vector3.Zero);

        for (int step = 1; step <= 3; step++)
        {
            Vector3 start = new(step, 0f, 0f);
            Vector3 end = new(step + 4f, step, 0f);
            playing.MoveTo(start);
            playing.ReachTo(end);
            player.Step(StepSeconds);
            PatternInstance piece = Assert.Single(Draw(player));

            Assert.Equal(0f, Vector3.Distance(start, (ToPlace(piece.BottomLeft) + ToPlace(piece.TopLeft)) / 2f), 0.001f);
            Assert.Equal(0f, Vector3.Distance(end, (ToPlace(piece.BottomRight) + ToPlace(piece.TopRight)) / 2f), 0.001f);
        }
    }

    [Fact]
    public void ABeamWithoutAnEndGoesInTheDirectionOfTheEffect()
    {
        EffectPlayer player = new(graphics, ParticleView.Flat);
        player.Start(EffectSamples.Read(Beam.Replace("0.4", "0.4, \"reach\": 3")), Vector3.Zero).PointAlong(Vector3.UnitY);
        player.Step(StepSeconds);

        Vector3[] corners = FindCorners(Draw(player));

        Assert.Equal(3f, corners.Max(corner => corner.Y), 0.001f);
        Assert.Equal(0.2f, corners.Max(corner => corner.X), 0.001f);
    }

    /// <summary>Two figures can stand at one place, and a bolt can come from very far away.</summary>
    [Theory]
    [InlineData("straight", 0f)]
    [InlineData("straight", 0.0005f)]
    [InlineData("straight", 100000f)]
    [InlineData("bent", 0f)]
    [InlineData("bent", 0.002f)]
    [InlineData("bent", 100000f)]
    [InlineData("lightning", 0f)]
    [InlineData("lightning", 0.002f)]
    [InlineData("lightning", 100000f)]
    public void ABeamOfAnyLengthHasOrdinaryNumbers(string form, float length)
    {
        string part = $$"""{ "id": "beam", "kind": "beam", "form": "{{form}}", "color": "hot", "width": 0.4, "startGlow": 1, "endGlow": 1 }""";

        foreach (ParticleView view in Enum.GetValues<ParticleView>())
        {
            Vector3[] corners = FindCorners(Play(part, new Vector3(0f, length, 0f), chance: 3, steps: 10, view));

            Assert.All(corners, corner => Assert.True(float.IsFinite(corner.LengthSquared())));
            Assert.Equal(length >= 0.001f, corners.Length > 0);
            Assert.All(corners, corner => Assert.InRange(corner.Length(), 0f, (length * 1.6f) + 1f));
        }
    }

    [Fact]
    public void ABeamGrowsUntilItReachesItsEnd()
    {
        string growing = Beam.Replace("0.4", "0.4, \"growSeconds\": 0.5");

        Assert.InRange(FindFarthest(steps: 15), 4f, 6f);
        Assert.Equal(10f, FindFarthest(steps: 40), 0.01f);

        float FindFarthest(int steps)
        {
            return FindCorners(Play(growing, new Vector3(10f, 0f, 0f), chance: 1, steps)).Max(corner => corner.X);
        }
    }

    [Fact]
    public void LightningJumpsFromOnePlaceToTheNext()
    {
        const int StepsPerJump = 12;
        EffectPlayer player = new(graphics, ParticleView.Flat);
        PlayingEffect playing = player.Start(EffectSamples.Read(Lightning.Replace("\"forks\": 5", "\"jumpSeconds\": 0.2, \"jagged\": 0")), Vector3.Zero);
        Vector3[] places = [new(3f, 0f, 0f), new(3f, 3f, 0f), new(0f, 3f, 0f)];
        List<int> reached = [];
        Step(player, 0.1f);

        for (int jump = 0; jump < places.Length; jump++)
        {
            playing.ReachAlong(places);
            Vector3[] corners = FindCorners(Draw(player));
            reached.Add(corners.Length);
            Assert.True(corners.Min(corner => Vector3.Distance(corner, places[jump])) < 0.15f, $"Place {jump} is not reached.");
            Step(player, StepsPerJump * StepSeconds);
        }

        Assert.True(reached[0] < reached[1] && reached[1] < reached[2]);
    }

    [Fact]
    public void MorePlacesThanItCanReachMakeNoDifference()
    {
        Vector3[] places = [.. Enumerable.Range(1, 30).Select(index => new Vector3(index, 0f, 0f))];
        EffectPlayer player = new(graphics, ParticleView.Flat);
        PlayingEffect playing = player.Start(EffectSamples.Read(Beam), Vector3.Zero);

        playing.ReachAlong(places);
        player.Step(StepSeconds);

        Assert.Equal(8f, FindCorners(Draw(player)).Max(corner => corner.X), 0.001f);
        Assert.Throws<ArgumentException>(() => playing.ReachAlong([]));
        Assert.Throws<ArgumentException>(() => playing.ReachTo(new Vector3(float.NaN)));
    }

    /// <summary>A line of light is important in a game, so one that would be a flash too many is weaker and not gone.</summary>
    [Fact]
    public void ManyBoltsKeepToTheLimitForFlashes()
    {
        EffectPlayer player = new(graphics, ParticleView.Flat);
        Effect bolt = EffectSamples.Read(Lightning.Replace("\"seconds\": 2", "\"seconds\": 0.02").Replace("\"forks\": 5, ", ""));
        List<byte> strengths = [];

        for (int step = 0; step < 60; step++)
        {
            if (step % 6 == 0)
            {
                player.Start(bolt, Vector3.Zero, chance: step).ReachTo(new Vector3(4f, 0f, 0f));
            }

            player.Step(StepSeconds);

            if (step % 6 == 0)
            {
                strengths.Add(Draw(player)[0].Color.Alpha);
            }
        }

        Assert.Equal(10, strengths.Count);
        Assert.Equal(3, strengths.Count(strength => strength == byte.MaxValue));
        Assert.Equal(7, strengths.Count(strength => strength is > 100 and < 150));
    }

    [Theory]
    [InlineData("\"waysPerSecond\": 4", "\"waysPerSecond\": 6")]
    [InlineData("\"waysPerSecond\": 4", "\"flicker\": 1, \"changesPerSecond\": 6")]
    public void AFileCannotLetLightningFlickerFaster(string old, string replacement)
    {
        Assert.Contains("5", EffectSamples.FindMistake(EffectSamples.Write(Lightning.Replace(old, replacement))), StringComparison.Ordinal);
    }

    /// <summary>Between two pictures, calm lightning moves only a little, and does not flicker.</summary>
    [Fact]
    public void CalmLightningChangesItsWaySlowly()
    {
        string flickering = Lightning.Replace("\"forks\": 5", "\"flicker\": 1");
        (float calmWay, int calmStrengths) = Measure(isCalm: true);
        (float way, int strengths) = Measure(isCalm: false);

        Assert.True(calmWay * 2f < way, $"It moves {calmWay} while it is calm, and else {way}.");
        Assert.Equal(1, calmStrengths);
        Assert.True(strengths > 10);

        (float Way, int Strengths) Measure(bool isCalm)
        {
            EffectPlayer player = new(graphics, ParticleView.Flat) { IsCalm = isCalm };
            player.Start(EffectSamples.Read(flickering), Vector3.Zero, chance: 2).ReachTo(new Vector3(4f, 0f, 0f));
            Vector3[] before = [];
            HashSet<byte> strengths = [];
            float moved = 0f;

            for (int step = 0; step < 90; step++)
            {
                player.Step(StepSeconds);
                PatternInstance[] pieces = Draw(player);
                Vector3[] corners = FindCorners(pieces);
                moved += corners.Zip(before, Vector3.Distance).Sum();
                before = corners;

                // A flash of its own is weaker while effects are calm, and that is the same all the time.
                strengths.UnionWith(pieces.Select(piece => piece.Color.Alpha));
            }

            return (moved, strengths.Count);
        }
    }

    [Theory]
    [InlineData(ParticleView.Flat)]
    [InlineData(ParticleView.FromAbove)]
    [InlineData(ParticleView.Space)]
    public void AShieldRemembersManyHitsAndForgetsThem(ParticleView view)
    {
        EffectPlayer player = new(graphics, view);
        PlayingEffect playing = player.Start(EffectSamples.Read(Shield), Vector3.Zero);
        player.Step(StepSeconds);
        Assert.Equal(0, CountRipples());

        for (int hit = 1; hit <= 40; hit++)
        {
            playing.Hit(new Vector3(MathF.Cos(hit), MathF.Sin(hit), 0.3f));
            player.Step(StepSeconds / 10f);
            Assert.Equal(Math.Min(hit, PatternHits.Most), CountRipples());
        }

        Step(player, 1f);
        Assert.Equal(0, CountRipples());
        Assert.Throws<ArgumentException>(() => playing.Hit(new Vector3(float.PositiveInfinity)));

        int CountRipples()
        {
            PatternInstance shield = Assert.Single(Draw(player));
            Assert.True(shield.IsBall);
            PackedFour[] hits = [shield.FirstHits, shield.LastHits];
            return hits.SelectMany(four => new[] { four.First, four.Second, four.Third, four.Fourth }).Count(packed => packed != 0);
        }
    }

    [Fact]
    public void WhatWaitsForAHitBeginsWhereItIsHit()
    {
        const string Spark = """{ "id": "spark", "kind": "particles", "picture": "disk", "color": "hot", "count": 3, "life": 1, "size": 0.2, "onHit": true }""";
        EffectPlayer player = new(graphics, ParticleView.Flat);
        PlayingEffect playing = player.Start(EffectSamples.Read($"{Shield}, {Spark}"), Vector3.Zero);
        Step(player, 0.5f);
        Assert.Equal(0, player.ThingCount);

        playing.Hit(new Vector3(2f, 1f, 0f));
        player.Step(StepSeconds);
        playing.Hit(new Vector3(-2f, 1f, 0f));
        player.Step(StepSeconds);

        Assert.Equal(6, player.ThingCount);
        Draw(player);
        Assert.Equal([-2f, 2f], frame.DrawList.Sprites.ToArray().Select(sprite => MathF.Round(sprite.Center.X, 3)).Distinct().Order());

        playing.End();
        playing.Hit(Vector3.Zero);
        player.Step(StepSeconds);
        Assert.Equal(6, player.ThingCount);
    }

    [Fact]
    public void ATintLiesOnTheFigureUntilTheEffectEnds()
    {
        const string Ice = """{ "id": "ice", "kind": "look", "form": "tint", "pattern": "crystals", "color": "hot" }""";
        EffectPlayer player = new(graphics, ParticleView.Flat);
        FigureLook look = new() { Height = 2f };
        Sprite figure = new(new SpriteSheet(graphics.CreateTexture(new Image(1, 1)), pixelsPerUnit: 1f));
        PlayingEffect playing = player.Start(EffectSamples.Read(Ice), Vector3.Zero);
        playing.ShowOn(look);
        Step(player, 1f);

        SilhouettePattern pattern = Assert.Single(DrawFigure()).Look.Pattern!.Value;
        Assert.Equal(PatternForm.Crystals, pattern.Pattern.Form);

        playing.End();
        Step(player, 2f);
        Assert.Empty(DrawFigure());

        SilhouetteInstance[] DrawFigure()
        {
            Begin();
            look.Draw(frame, figure);
            return frame.DrawList.Silhouettes.ToArray();
        }
    }

    [Fact]
    public void TwoConditionsLieOnOneFigureAtOnce()
    {
        EffectPlayer player = new(graphics, ParticleView.Flat);
        FigureLook look = new();
        GameData library = OpenLibrary();
        Sprite figure = new(new SpriteSheet(graphics.CreateTexture(new Image(1, 1)), pixelsPerUnit: 1f));

        foreach (string name in (string[])["poisoned", "frozen"])
        {
            player.Start(Effect.Read(library, $"effects/magic-and-energy/{name}.json", ArtStyle.Realistic), Vector3.Zero).ShowOn(look);
        }

        Step(player, 1f);
        Begin();
        look.Draw(frame, figure);

        PatternForm[] forms = [.. frame.DrawList.Silhouettes.ToArray().Where(shape => shape.HasPattern).Select(shape => shape.Look.Pattern!.Value.Pattern.Form)];
        Assert.Equal(2, forms.Distinct().Count());
    }

    /// <summary>In 3D they are solid things. In 2D and in pixel art they are painted.</summary>
    [Theory]
    [InlineData(ParticleView.Space, ArtStyleName.Realistic, true)]
    [InlineData(ParticleView.Space, ArtStyleName.PixelArt, false)]
    [InlineData(ParticleView.Flat, ArtStyleName.Realistic, false)]
    [InlineData(ParticleView.FromAbove, ArtStyleName.Cartoon, false)]
    public void CrystalsStandWhereTheyGrewAndLeaveTheMiddleEmpty(ParticleView view, ArtStyleName style, bool isMesh)
    {
        EffectPlayer player = new(graphics, view);
        player.Start(EffectSamples.Read(Crystals, style: ArtStyle.Get(style)), Vector3.Zero, chance: 3);
        Step(player, 0.5f);
        Draw(player);

        Assert.Equal(isMesh ? 12 : 0, frame.DrawList.Meshes.Length);
        Assert.Equal(isMesh ? 0 : 12, frame.DrawList.Patterns.Length);

        if (isMesh)
        {
            Assert.All(
                frame.DrawList.Meshes.ToArray(),
                crystal =>
                {
                    Assert.Equal(0f, crystal.Position.Y, 0.001f);
                    Assert.InRange(crystal.Position.Length(), 0.49f, 1.01f);
                });
        }
    }

    /// <summary>The names in files and those of the graphics are two lists, so that a file does not need the graphics. They must not drift apart.</summary>
    [Fact]
    public void TheNamesInFilesAreThoseOfTheGraphics()
    {
        AssertSame<EffectPatternMix, PatternMix>();
        AssertSame<EffectPatternMask, PatternMask>();
        AssertSame<EffectPatternGrowth, PatternGrowth>();
        Assert.Equal(
            Enum.GetValues<PatternForm>().Where(form => form != PatternForm.None).Select(form => (form.ToString(), (int)form)),
            Enum.GetValues<EffectPattern>().Select(pattern => (pattern.ToString(), (int)pattern)));

        static void AssertSame<TFile, TGraphics>()
            where TFile : struct, Enum
            where TGraphics : struct, Enum
        {
            Assert.Equal(
                Enum.GetValues<TGraphics>().Select(value => (value.ToString(), Convert.ToInt32(value))),
                Enum.GetValues<TFile>().Select(value => (value.ToString(), Convert.ToInt32(value))));
        }
    }

    [Fact]
    public void EveryPatternCanBeWrittenInAFile()
    {
        foreach (EffectPattern pattern in Enum.GetValues<EffectPattern>())
        {
            string part = Shield.Replace("\"honeycomb\"", JsonSerializer.Serialize(pattern));
            Assert.Single(Play(part, end: null, chance: 1, steps: 2));
        }
    }

    [Fact]
    public void AStreamThatBeginsAtTheEndStopsByItself()
    {
        const string Last = """{ "id": "last", "kind": "particles", "picture": "disk", "color": "hot", "count": 10, "life": 1, "size": 0.2, "startAfter": "beam" }""";
        string text = PartEdits.SetFlow(EffectSamples.Write($"{Beam}, {Last}"), "last", PartFlow.StreamUntilTheEnd);

        Assert.Empty(EffectChecker.Check(System.Text.Encoding.UTF8.GetBytes(text), "test.json", otherFiles: null));
        Assert.Contains("\"seconds\": 1", text, StringComparison.Ordinal);
    }

    [Fact]
    public void MagicMakesNoGarbage()
    {
        const int Steps = 200;
        GameData library = OpenLibrary();
        Effect[] effects =
        [
            .. ((string[])["shield-honeycomb", "chain-lightning", "steady-beam", "frozen", "burning", "black-hole", "tear-in-the-air", "fireball"])
                .Select(name => Effect.Read(library, $"effects/magic-and-energy/{name}.json", ArtStyle.Realistic)),
        ];
        EffectPlayer player = new(graphics, ParticleView.Space);
        FigureLook look = new();
        Sprite figure = new(new SpriteSheet(graphics.CreateTexture(new Image(1, 1)), pixelsPerUnit: 1f));
        Vector3[] places = [new(2f, 0f, 0f), new(4f, 1f, 0f), new(5f, 0f, 1f)];
        PlayingEffect[] playing = new PlayingEffect[effects.Length];
        long[] leastOfStep = [.. Enumerable.Repeat(long.MaxValue, Steps)];

        // While other tests run, .NET counts a little garbage in a few steps by chance. What the effects make would be there in every round.
        for (int round = 0; round < 8; round++)
        {
            for (int step = 0; step < Steps; step++)
            {
                long before = GC.GetAllocatedBytesForCurrentThread();
                PlayStep(step);
                leastOfStep[step] = Math.Min(leastOfStep[step], GC.GetAllocatedBytesForCurrentThread() - before);
            }
        }

        Assert.All(leastOfStep, least => Assert.Equal(0, least));

        void PlayStep(int step)
        {
            int now = step / 5 % effects.Length;

            if (step % 5 == 0)
            {
                playing[now].End();
                playing[now] = player.Start(effects[now], new Vector3(now, 0f, 0f), chance: step);
                playing[now].ShowOn(look);
            }

            foreach (PlayingEffect effect in playing)
            {
                effect.ReachAlong(places);
                effect.Hit(new Vector3(MathF.Cos(step), 1f, MathF.Sin(step)));
            }

            player.Step(StepSeconds);
            Begin();
            look.Draw(frame, figure);
            player.Draw(frame, blend: 1f);
        }
    }

    private static GameData OpenLibrary()
    {
        return GameData.OpenFolder(Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data"));
    }

    private static void Step(EffectPlayer player, float seconds)
    {
        for (int step = 0; step < MathF.Round(seconds / StepSeconds); step++)
        {
            player.Step(StepSeconds);
        }
    }

    private static Vector3[] FindCorners(IEnumerable<PatternInstance> pieces)
    {
        return [.. pieces.SelectMany(piece => new[] { ToPlace(piece.BottomLeft), ToPlace(piece.BottomRight), ToPlace(piece.TopLeft), ToPlace(piece.TopRight) })];
    }

    /// <summary>The fourth number of a corner is not a place.</summary>
    private static Vector3 ToPlace(Vector4 corner)
    {
        return new Vector3(corner.X, corner.Y, corner.Z);
    }

    private PatternInstance[] Play(string part, Vector3? end, int chance, int steps, ParticleView view = ParticleView.Flat)
    {
        EffectPlayer player = new(graphics, view);
        PlayingEffect playing = player.Start(EffectSamples.Read(part), Vector3.Zero, chance: chance);

        if (end is Vector3 place)
        {
            playing.ReachTo(place);
        }

        Step(player, steps * StepSeconds);
        return Draw(player);
    }

    private PatternInstance[] Draw(EffectPlayer player)
    {
        Begin();

        if (player.View == ParticleView.Space)
        {
            Camera camera = new() { View = CameraView.Perspective };
            camera.LookFrom(new Vector3(0f, 2f, 9f), Vector3.Zero);
            frame.UseCamera(camera);
        }

        player.Draw(frame, blend: 1f);
        return frame.DrawList.Patterns.ToArray();
    }

    private void Begin()
    {
        frame.Begin(blend: 1f, new ScreenSize(640, 360));
        frame.UseCamera(flatCamera);
    }
}
