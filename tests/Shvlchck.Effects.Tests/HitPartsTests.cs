// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Graphics.Rendering;
using Shvlchck.Particles;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Effects.Tests;

/// <summary>Swings, words, marks, looks, and the moments in which a game stands still.</summary>
public sealed class HitPartsTests
{
    private const float StepSeconds = 1f / 60f;

    private const string Swing = """{ "id": "swing", "kind": "ribbon", "isSwing": true, "color": "hot", "width": 0.5, "life": 0.3 }""";

    private const string Word = """{ "id": "word", "kind": "word", "color": "hot", "size": 0.5, "seconds": 1 }""";

    private const string Mark = """{ "id": "mark", "kind": "mark", "form": "crack", "color": "hot", "size": 1, "seconds": 20 }""";

    private const string Hold = """{ "id": "hold", "kind": "feel", "freeze": 0.1, "zoom": 0.05, "seconds": 0.3 }""";

    private const string BlackAndWhite = """{ "id": "ink", "kind": "feel", "blackAndWhite": 1, "seconds": 0.1 }""";

    private const string Buzz = """{ "id": "buzz", "kind": "feel", "vibrateSlow": 0.8, "vibrateQuick": 0.4, "seconds": 0.2 }""";

    private static readonly ScreenSize Screen = new(640, 360);

    private readonly GraphicsDevice graphics = GraphicsDevice.CreateWithoutCard();
    private readonly Frame frame;
    private readonly Camera flatCamera = new() { ViewHeight = 9f };

    public HitPartsTests()
    {
        frame = new Frame(graphics);
    }

    /// <summary>In a fast swing there are few steps, and still the band has to be round.</summary>
    [Theory]
    [InlineData(4, "0.3")]
    [InlineData(6, "0.3")]
    [InlineData(40, "1")]
    public void ASwingLeavesACrescentAndNotALine(int stepsOfSwing, string life)
    {
        const float Handle = 0.4f;
        const float Tip = 1.4f;
        EffectPlayer player = new(graphics, ParticleView.Flat);
        PlayingEffect playing = player.Start(EffectSamples.Read(Swing.Replace("0.3", life)), FindOnSwing(0f, Tip));

        for (int step = 0; step <= stepsOfSwing; step++)
        {
            float share = step / (float)stepsOfSwing;
            playing.Swing(FindOnSwing(share, Handle), FindOnSwing(share, Tip));
            player.Step(StepSeconds);
        }

        PaintingInstance[] band = DrawPaintings(player);

        // Half of the weapon leaves the band, so all of it lies between the middle and the tip.
        float[] distances = [.. band.SelectMany(FindCorners).Select(corner => corner.Length())];
        Assert.InRange(distances.Min(), 0.84f, 0.95f);
        Assert.InRange(distances.Max(), 1.35f, 1.42f);
        Assert.InRange(band.Length, 8, 200);
    }

    [Fact]
    public void AWeaponThatStandsStillLeavesNothing()
    {
        EffectPlayer player = new(graphics, ParticleView.Flat);
        PlayingEffect playing = player.Start(EffectSamples.Read(Swing), Vector3.UnitX);

        for (int step = 0; step < 30; step++)
        {
            playing.Swing(Vector3.Zero, Vector3.UnitX);
            player.Step(StepSeconds);
        }

        float area = DrawPaintings(player).Sum(FindArea);
        Assert.Equal(0f, area, 0.001f);
    }

    [Theory]
    [InlineData(-50f, 0f)]
    [InlineData(50f, 0f)]
    [InlineData(0f, 30f)]
    [InlineData(0f, -30f)]
    [InlineData(7.9f, 4.4f)]
    public void AWordAtTheEdgeOfThePictureStaysInside(float x, float y)
    {
        EffectPlayer player = CreatePlayerWithWords();
        player.Start(EffectSamples.Read(Word), new Vector3(x, y, 0f)).Say("Critical");
        player.Step(StepSeconds);

        Draw(player);

        SpriteInstance[] letters = frame.ScreenDrawList.Sprites.ToArray();
        Assert.NotEmpty(letters);

        // The screen goes from the left and the top, and there up is above 0.
        Assert.All(letters, letter => Assert.InRange(letter.Center.X - (letter.Size.X / 2f), 0f, Screen.Width - letter.Size.X));
        Assert.All(letters, letter => Assert.InRange(-letter.Center.Y - (letter.Size.Y / 2f), 0f, Screen.Height - letter.Size.Y));
    }

    [Fact]
    public void ManyWordsAtOnePlaceDoNotLieOnEachOther()
    {
        const int Words = 12;
        EffectPlayer player = CreatePlayerWithWords();
        Effect effect = EffectSamples.Read(Word.Replace("\"color\": \"hot\"", "\"color\": \"hot\", \"edgeColor\": \"hot\""));

        for (int word = 0; word < Words; word++)
        {
            player.Start(effect, Vector3.Zero, chance: word).Say(8);
        }

        player.Step(StepSeconds);
        Draw(player);

        // Each word of one letter is drawn nine times: eight times for its edge and then once itself.
        SpriteInstance[] letters = [.. frame.ScreenDrawList.Sprites.ToArray().Chunk(9).Select(copies => copies[^1])];
        Assert.Equal(Words, letters.Length);
        Assert.Equal(Words, letters.Select(letter => (MathF.Round(letter.Center.X, 2), MathF.Round(letter.Center.Y, 2))).Distinct().Count());
    }

    [Fact]
    public void AnEffectWithWordsNeedsAFont()
    {
        EffectPlayer player = new(graphics, ParticleView.Flat);

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => player.Start(EffectSamples.Read(Word), Vector3.Zero));

        Assert.Contains("WordFont", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void WhenThereAreTooManyMarksTheOldestFade()
    {
        const int Most = 5;
        EffectPlayer player = new(graphics, ParticleView.Flat, mostMarks: Most);
        Effect effect = EffectSamples.Read(Mark);

        for (int mark = 0; mark < 9; mark++)
        {
            player.Start(effect, new Vector3(mark, 0f, 0f));
            player.Step(StepSeconds);
        }

        Assert.InRange(player.MarkCount, Most + 1, 9);
        Step(player, 1f);
        Assert.Equal(Most, player.MarkCount);
        Assert.Equal([4f, 5f, 6f, 7f, 8f], DrawPaintings(player).Select(mark => MathF.Round(mark.Center.X)).Order());
        player.ClearMarks();
        Assert.Equal(0, player.MarkCount);
    }

    [Fact]
    public void AMarkStaysAfterItsEffectIsOver()
    {
        EffectPlayer player = new(graphics, ParticleView.Flat);
        player.Start(EffectSamples.Read(Mark), Vector3.Zero);

        Step(player, 3f);

        Assert.Equal((0, 1), (player.EffectCount, player.MarkCount));
        Step(player, 18f);
        Assert.Equal(0, player.MarkCount);
    }

    [Fact]
    public void AFigureWithoutAnEffectIsDrawnAsBefore()
    {
        Sprite figure = new(new SpriteSheet(graphics.CreateTexture(new Image(1, 1)), pixelsPerUnit: 1f)) { Position = new Vector3(1f, 2f, 0f) };
        Begin();
        frame.Draw(figure);
        SpriteInstance[] before = frame.DrawList.Sprites.ToArray();
        Begin();

        new FigureLook().Draw(frame, figure);

        Assert.Equal(before, frame.DrawList.Sprites.ToArray());
        Assert.True(frame.DrawList.Silhouettes.IsEmpty);
    }

    [Theory]
    [InlineData("flash", "", 1)]
    [InlineData("outline", "", 1)]
    [InlineData("copies", ", \"copies\": 4, \"gap\": 0.05", 4)]
    public void ALookAddsSilhouettesUntilItIsOver(string form, string more, int expected)
    {
        EffectPlayer player = new(graphics, ParticleView.Flat);
        FigureLook look = new();
        Sprite figure = new(new SpriteSheet(graphics.CreateTexture(new Image(1, 1)), pixelsPerUnit: 1f));
        string part = $$"""{ "id": "look", "kind": "look", "form": "{{form}}", "color": "hot", "seconds": 0.5{{more}} }""";
        player.Start(EffectSamples.Read(part), Vector3.Zero).ShowOn(look);

        for (int step = 0; step < 20; step++)
        {
            player.Step(StepSeconds);
            look.Remember([figure with { Position = new Vector3(step, 0f, 0f) }]);
        }

        Begin();
        look.Draw(frame, figure);
        Assert.Equal(expected, frame.DrawList.Silhouettes.Length);
        Assert.True(look.IsChanged);
        Step(player, 0.5f);
        Assert.False(look.IsChanged);
        Begin();
        look.Draw(frame, figure);
        Assert.True(frame.DrawList.Silhouettes.IsEmpty);
    }

    /// <summary>The figure of a small game walks one unit in each step in which it is not frozen.</summary>
    [Fact]
    public void AGameWithFreezesPlaysTheSameAgain()
    {
        (int Walked, bool Frozen)[] first = PlayGame(isCalm: false, canFreeze: true);

        Assert.Equal(first, PlayGame(isCalm: false, canFreeze: true));
        Assert.Equal(first, PlayGame(isCalm: true, canFreeze: true));

        // Two hits, and each one holds for a tenth of a second.
        Assert.Equal(12, first.Count(step => step.Frozen));
        Assert.Equal(first.Length, PlayGame(isCalm: false, canFreeze: false)[^1].Walked);
    }

    [Fact]
    public void TheEffectGoesOnWhileTheGameStandsStill()
    {
        EffectPlayer player = new(graphics, ParticleView.Flat);
        EffectFeel feel = new();
        string flying = EffectSamples.Sparks.Replace("\"size\": 0.2", "\"size\": 0.2, \"upwardSpeed\": 5");
        player.Start(EffectSamples.Read($"{Hold}, {flying}"), Vector3.Zero);
        player.Step(StepSeconds);
        feel.Step(StepSeconds, player.Wishes);
        Assert.True(feel.IsFrozen);
        float before = FindHighest(player);

        player.Step(StepSeconds);

        Assert.True(FindHighest(player) > before);
    }

    [Fact]
    public void CalmEffectsHaveNoBlackAndWhiteAndNoZoomButStillFreeze()
    {
        Assert.Equal([EffectWishKind.Freeze, EffectWishKind.Zoom, EffectWishKind.BlackAndWhite], CollectWishes(isCalm: false).Order());
        Assert.Equal([EffectWishKind.Freeze], CollectWishes(isCalm: true));
    }

    [Theory]
    [InlineData(false, 0.8f, 0.4f)]
    [InlineData(true, 0.4f, 0.2f)]
    public void AnEffectAsksForVibrationAndCalmEffectsAskForLess(bool isCalm, float slow, float quick)
    {
        EffectPlayer player = new(graphics, ParticleView.Flat) { IsCalm = isCalm, CalmShare = 0.5f };
        player.Start(EffectSamples.Read(Buzz), Vector3.Zero);
        player.Step(StepSeconds);

        EffectWish wish = Assert.Single(player.Wishes.ToArray());

        Assert.Equal(EffectWishKind.Vibrate, wish.Kind);
        Assert.Equal(slow, wish.Strength, 0.001f);
        Assert.Equal(quick, wish.QuickStrength, 0.001f);
        Assert.Equal(0.2f, wish.Seconds, 0.001f);
    }

    [Fact]
    public void TheGameVibratesOnlyWhenItGivesItsGamepadAndClearingStopsIt()
    {
        GamepadVibration vibration = new();
        EffectPlayer player = new(graphics, ParticleView.Flat);
        EffectFeel without = new();
        EffectFeel feel = new() { Vibration = vibration };
        player.Start(EffectSamples.Read(Buzz), Vector3.Zero);
        player.Step(StepSeconds);

        without.Step(StepSeconds, player.Wishes);
        Assert.False(vibration.IsVibrating);

        feel.Step(StepSeconds, player.Wishes);
        Assert.True(vibration.IsVibrating);

        feel.Clear();
        Assert.False(vibration.IsVibrating);
    }

    [Fact]
    public void AVibrationCountsAsSomethingThatIsFelt()
    {
        Assert.Contains("'vibrateSlow' and 'vibrateQuick'", EffectSamples.FindMistake(EffectSamples.Write("""{ "id": "none", "kind": "feel", "seconds": 1 }""")), StringComparison.Ordinal);
    }

    [Fact]
    public void BlackAndWhiteCountsAsAFlash()
    {
        EffectPlayer player = new(graphics, ParticleView.Flat);
        Effect effect = EffectSamples.Read(BlackAndWhite);
        int flashes = 0;

        for (int step = 0; step < 60; step++)
        {
            if (step % 6 == 0)
            {
                player.Start(effect, Vector3.Zero);
            }

            player.Step(StepSeconds);
            flashes += player.Wishes.ToArray().Count(wish => wish.Kind is EffectWishKind.Flash or EffectWishKind.BlackAndWhite);
        }

        Assert.InRange(flashes, 1, 3);
    }

    [Theory]
    [InlineData("word", "\"text\": \"\"", "has 0 letters")]
    [InlineData("word", "\"text\": \"A sentence that nobody can read\"", "has 31 letters")]
    public void AWordHasToBeShort(string kind, string text, string expected)
    {
        string part = Word.Replace($"\"kind\": \"{kind}\"", $"\"kind\": \"{kind}\", {text}");

        Assert.Contains(expected, EffectSamples.FindMistake(EffectSamples.Write(part)), StringComparison.Ordinal);
    }

    [Fact]
    public void AHundredHitsMakeNoGarbage()
    {
        GameData library = GameData.OpenFolder(Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data"));
        EffectPlayer player = CreatePlayerWithWords();
        EffectFeel feel = new();
        FigureLook look = new();
        WorldEffects world = new();
        Sprite figure = new(new SpriteSheet(graphics.CreateTexture(new Image(1, 1)), pixelsPerUnit: 1f));
        Effect[] effects =
        [
            .. ((string[])["metal-hit", "splinters", "sword", "damage", "scorch-mark", "copies-behind-a-dash", "freeze-and-zoom"])
                .Select(name => Effect.Read(library, $"effects/hits/{name}.json", ArtStyle.Realistic)),
        ];

        long[] leastOfStep = new long[200];
        Array.Fill(leastOfStep, long.MaxValue);

        // While other tests run, .NET counts a little garbage in a few steps by chance. What the effects make would be there in every round.
        for (int round = 0; round < 8; round++)
        {
            Play();
        }

        Assert.All(leastOfStep, least => Assert.Equal(0, least));

        void Play()
        {
            for (int step = 0; step < leastOfStep.Length; step++)
            {
                long before = GC.GetAllocatedBytesForCurrentThread();

                if (step % 2 == 0)
                {
                    PlayingEffect playing = player.Start(effects[step / 2 % effects.Length], new Vector3(step % 13, step % 7, 0f), chance: step);
                    playing.Say(step);
                    playing.ShowOn(look);
                    playing.Swing(Vector3.Zero, new Vector3(MathF.Cos(step), MathF.Sin(step), 0f));
                }

                player.Step(StepSeconds);
                feel.Step(StepSeconds, player.Wishes);
                Begin();
                feel.Show(frame, blend: 1f, world);
                look.Draw(frame, figure);
                player.Draw(frame, blend: 1f);
                leastOfStep[step] = Math.Min(leastOfStep[step], GC.GetAllocatedBytesForCurrentThread() - before);
            }
        }
    }

    private static Vector3 FindOnSwing(float share, float distance)
    {
        (float sine, float cosine) = MathF.SinCos(float.Lerp(2.4f, -0.6f, share));
        return new Vector3(cosine, sine, 0f) * distance;
    }

    private static IEnumerable<Vector3> FindCorners(PaintingInstance piece)
    {
        return [FindPlace(piece.BottomLeft), FindPlace(piece.BottomRight), FindPlace(piece.TopLeft), FindPlace(piece.TopRight)];
    }

    /// <summary>The fourth number of a corner is not a place.</summary>
    private static Vector3 FindPlace(Vector4 corner)
    {
        return new Vector3(corner.X, corner.Y, corner.Z);
    }

    private static float FindArea(PaintingInstance piece)
    {
        return Vector3.Cross(FindPlace(piece.BottomRight - piece.BottomLeft), FindPlace(piece.TopLeft - piece.BottomLeft)).Length();
    }

    private static void Step(EffectPlayer player, float seconds)
    {
        for (int step = 0; step < MathF.Round(seconds / StepSeconds); step++)
        {
            player.Step(StepSeconds);
        }
    }

    private (int Walked, bool Frozen)[] PlayGame(bool isCalm, bool canFreeze)
    {
        EffectPlayer player = new(graphics, ParticleView.Flat) { IsCalm = isCalm };
        EffectFeel feel = new() { CanFreeze = canFreeze };
        Effect effect = EffectSamples.Read(Hold);
        List<(int, bool)> steps = [];
        int walked = 0;

        for (int step = 0; step < 60; step++)
        {
            if (!feel.IsFrozen)
            {
                walked++;
            }

            if (step is 10 or 40)
            {
                player.Start(effect, Vector3.Zero, chance: step);
            }

            player.Step(StepSeconds);
            feel.Step(StepSeconds, player.Wishes);
            steps.Add((walked, feel.IsFrozen));
        }

        return [.. steps];
    }

    private List<EffectWishKind> CollectWishes(bool isCalm)
    {
        EffectPlayer player = new(graphics, ParticleView.Flat) { IsCalm = isCalm };
        player.Start(EffectSamples.Read($"{Hold}, {BlackAndWhite}"), Vector3.Zero);
        List<EffectWishKind> kinds = [];

        for (int step = 0; step < 10; step++)
        {
            player.Step(StepSeconds);
            kinds.AddRange(player.Wishes.ToArray().Select(wish => wish.Kind));
        }

        return kinds;
    }

    private EffectPlayer CreatePlayerWithWords()
    {
        return new EffectPlayer(graphics, ParticleView.Flat) { WordFont = EffectSamples.LoadFont(graphics) };
    }

    private float FindHighest(EffectPlayer player)
    {
        Draw(player);
        return frame.DrawList.Sprites.ToArray().Max(sprite => sprite.Center.Y);
    }

    private PaintingInstance[] DrawPaintings(EffectPlayer player)
    {
        Draw(player);
        return frame.DrawList.Paintings.ToArray();
    }

    private void Draw(EffectPlayer player)
    {
        Begin();
        player.Draw(frame, blend: 1f);
    }

    private void Begin()
    {
        frame.Begin(blend: 1f, Screen);
        frame.UseCamera(flatCamera);
    }
}
