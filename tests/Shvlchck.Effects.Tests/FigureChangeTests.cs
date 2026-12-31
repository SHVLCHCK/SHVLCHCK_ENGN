// 261230_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Graphics.Rendering;
using Shvlchck.Particles;

namespace Shvlchck.Effects.Tests;

/// <summary>Figures that dissolve, hide, look like a hologram or fall into their own pieces.</summary>
public sealed class FigureChangeTests
{
    private const float StepSeconds = 1f / 60f;

    private const string Break =
        """{ "id": "break", "kind": "pieces", "form": "own", "material": "glass", "color": "hot", "count": 20, "life": 1, "size": 1, "outwardSpeed": 4, "gravity": 9, "turnDegrees": 200 }""";

    private readonly GraphicsDevice graphics = GraphicsDevice.CreateWithoutCard();
    private readonly Frame frame;
    private readonly Camera flatCamera = new() { ViewHeight = 9f };
    private readonly EffectPlayer player;
    private readonly FigureLook look = new() { Height = 2f };
    private readonly Sprite figure;

    public FigureChangeTests()
    {
        frame = new Frame(graphics);
        player = new EffectPlayer(graphics, ParticleView.Flat);
        figure = new Sprite(new SpriteSheet(graphics.CreateTexture(new Image(1, 1)), pixelsPerUnit: 1f)) { Size = new Vector2(1f, 2f) };
    }

    private ReadOnlySpan<GuiseInstance> Guises => frame.DrawList.Guises;

    [Fact]
    public void WhatDissolvedStaysAwayUntilItIsRestored()
    {
        Start(WriteLook("dissolve", ", \"seconds\": 0.5"));
        Step(0.25f);

        Draw();
        Assert.True(frame.DrawList.Sprites.IsEmpty);
        Assert.InRange(Assert.Single(Guises.ToArray()).Look.Share, 0.4f, 0.6f);

        Step(0.5f);
        Draw();
        Assert.True(look.IsGone);
        Assert.True(IsNothingDrawn());

        look.Restore();
        Draw();
        Assert.Equal(1, frame.DrawList.Sprites.Length);
        Assert.True(Guises.IsEmpty);
    }

    [Fact]
    public void WhatDissolvesGoesOnWhenTheEffectIsEnded()
    {
        PlayingEffect playing = Start(WriteLook("dissolve", ", \"seconds\": 0.5"));
        Step(0.1f);
        playing.End();
        Step(0.2f);

        Draw();
        Assert.Equal(1, Guises.Length);
        Step(0.5f);
        Assert.True(look.IsGone);
    }

    /// <summary>A teleport dissolves a figure and lets it appear somewhere else.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AFigureCanAppearAgainInTheSameEffect(bool appearsFirstInTheFile)
    {
        string away = WriteLook("dissolve", ", \"seconds\": 0.3");
        string back = WriteLook("dissolve", ", \"seconds\": 0.3, \"grown\": \"grow\", \"startAfter\": \"dissolve\"").Replace("\"id\": \"dissolve\"", "\"id\": \"back\"");
        Start(appearsFirstInTheFile ? $"{back}, {away}" : $"{away}, {back}");
        Step(0.45f);

        Draw();
        Assert.Contains(Guises.ToArray(), guise => guise.Look.Share is > 0.2f and < 0.8f);
        Step(0.4f);
        Draw();
        Assert.False(look.IsGone);
        Assert.Equal(1, frame.DrawList.Sprites.Length);
    }

    [Theory]
    [InlineData("hologram", GuiseForm.Hologram, 1)]
    [InlineData("signal", GuiseForm.BrokenSignal, 1)]
    [InlineData("shimmer", GuiseForm.Shimmer, 1)]
    [InlineData("scan", GuiseForm.Scanned, 1)]
    public void AGuiseTakesThePlaceOfTheFigure(string form, GuiseForm expected, int count)
    {
        Start(WriteLook(form, ", \"seconds\": 0.5"));
        Step(0.2f);

        Draw();

        Assert.Equal(count, Guises.Length);
        Assert.Equal(expected, Guises[0].Look.Form);
        Assert.Equal(Vector3.Zero, Guises[0].Look.Center);
        Assert.Equal(1f, Guises[0].Look.Reach);
        Assert.True(frame.DrawList.Sprites.IsEmpty);
    }

    /// <summary>While a shimmer comes, the figure itself goes. Otherwise it would be there and suddenly not.</summary>
    [Fact]
    public void AFigureGoesAwayWhileAShimmerComes()
    {
        Start(WriteLook("shimmer", ", \"growSeconds\": 1"));
        Step(0.5f);

        Draw();

        Assert.Equal([GuiseForm.Shimmer, GuiseForm.Dissolved], Guises.ToArray().Select(guise => guise.Look.Form));
        Assert.Equal(1f, Guises[0].Look.Strength + Guises[1].Look.Share, 0.001f);
    }

    [Fact]
    public void AHiddenFigureIsSeenOnlyWhereTheScannerIs()
    {
        look.Hide();
        Draw();
        Assert.True(IsNothingDrawn());

        Start(WriteLook("scan", ", \"seconds\": 0.5"));
        Step(0.2f);
        Draw();
        Assert.Equal(1, Guises.Length);

        Step(0.5f);
        Draw();
        Assert.True(IsNothingDrawn());
    }

    [Fact]
    public void ALightShowsAFigureWithTheLampOfTheEffectOrOfTheGame()
    {
        const string Torch = """{ "id": "torch", "kind": "lamp", "color": "hot", "strength": 1, "reach": 3 }""";
        PlayingEffect playing = Start($"{WriteLook("light", "")}, {Torch}");
        playing.MoveTo(new Vector3(2f, 0f, 0f));
        Step(0.1f);

        Draw();
        Assert.Equal(new Vector3(2f, 0f, 0f), Assert.Single(Guises.ToArray()).Look.Lamp!.Value.Position);

        look.Lamp = new Lamp(5f) { Position = Vector3.UnitY };
        Step(StepSeconds);
        Draw();
        Assert.Equal(Vector3.UnitY, Guises[0].Look.Lamp!.Value.Position);
    }

    [Fact]
    public void InTheLightOfNoLampNothingIsSeen()
    {
        Start(WriteLook("light", ""));
        Step(0.1f);

        Draw();

        Assert.True(IsNothingDrawn());
    }

    [Fact]
    public void CalmEffectsHaveAWeakerSignal()
    {
        Start(WriteLook("signal", ""));
        Step(0.1f);
        Draw();
        Assert.Equal(1f, Guises[0].Look.Strength);

        player.IsCalm = true;
        Step(StepSeconds);
        Draw();

        Assert.Equal(player.CalmShare, Guises[0].Look.Strength, 0.001f);
    }

    [Theory]
    [InlineData(ParticleView.Flat)]
    [InlineData(ParticleView.FromAbove)]
    [InlineData(ParticleView.Space)]
    public void AtTheFirstMomentNoPieceHasMoved(ParticleView view)
    {
        EffectPlayer inView = new(graphics, view);
        Draw(new Vector3(3f, 1f, 0f));
        inView.Start(EffectSamples.Read(Break), new Vector3(3f, 0f, 0f)).ShowOn(look);
        inView.Step(StepSeconds);

        Draw(new Vector3(3f, 1f, 0f));

        BrokenPiece[] pieces = FindPieces();
        Assert.NotEmpty(pieces);
        Assert.All(pieces, piece => Assert.Equal((Vector3.Zero, 0f, 1f, 0f), (piece.Offset, piece.Rotation, piece.Size, piece.Looseness)));
        Assert.All(pieces, piece => Assert.Equal(new Vector3(3f, 1f, 0f), piece.Center));
        Assert.True(frame.DrawList.Sprites.IsEmpty);
    }

    [Fact]
    public void PiecesFlyAwayFromTheHitAndThenAreGone()
    {
        Draw();
        PlayingEffect playing = Start(Break);
        playing.Hit(new Vector3(-0.5f, 0f, 0f));
        Step(0.2f);
        Draw();

        Assert.True(FindPieces().Average(piece => piece.Offset.X) > 0.2f);
        Assert.True(look.IsChanged);

        // The game goes on with its figure, but the pieces are those of the moment when it broke.
        Draw(new Vector3(50f, 0f, 0f));
        Assert.All(FindPieces(), piece => Assert.InRange(piece.Center.X, -0.01f, 0.01f));

        Step(1.2f);
        Draw();
        Assert.True(IsNothingDrawn());
        Assert.Equal((0, false, true), (player.EffectCount, look.IsChanged, look.IsGone));
    }

    [Fact]
    public void PiecesLieOnTheGround()
    {
        Draw();
        Start(Break.Replace("\"gravity\"", "\"groundBelow\": 1, \"gravity\""));
        Step(0.9f);

        Assert.All(FindPieces(), piece => Assert.True(piece.Offset.Y >= -1f - piece.Pattern.GetCenter(piece.Index).Y - 0.001f));
    }

    [Fact]
    public void ARestoredFigureCanBreakAgain()
    {
        Draw();
        Start(Break);
        Step(0.2f);
        look.Restore();
        Draw();
        Assert.Equal((1, 0), (frame.DrawList.Sprites.Length, Guises.Length));

        Start(Break);
        Step(StepSeconds);
        Draw();
        Assert.All(FindPieces(), piece => Assert.Equal(Vector3.Zero, piece.Offset));

        // What is broken already cannot break again.
        Start(Break);
        Step(0.1f);
        Draw();
        Assert.All(FindPieces(), piece => Assert.NotEqual(Vector3.Zero, piece.Offset));
    }

    [Fact]
    public void ABrokenFigureCanAppearFromItsPieces()
    {
        string back = WriteLook("dissolve", ", \"seconds\": 0.3, \"grown\": \"grow\", \"start\": 0.3");
        Draw();
        Start($"{Break}, {back}");
        Step(0.45f);
        Draw();

        Assert.NotEmpty(FindPieces());
        Assert.Contains(Guises.ToArray(), guise => guise.Piece is null);
        Step(1f);
        Assert.False(look.IsGone);
    }

    [Fact]
    public void AHitCanBreakAFigure()
    {
        Draw();
        PlayingEffect playing = Start($"{Break.Replace("\"count\"", "\"onHit\": true, \"count\"")}, {EffectSamples.Smoke}");
        Step(0.2f);
        Assert.False(look.IsGone);

        playing.Hit(Vector3.UnitX);
        Step(StepSeconds);

        Assert.True(look.IsGone);
        Draw();
        Assert.NotEmpty(FindPieces());
    }

    [Fact]
    public void AFigureOfMeshesFallsIntoThem()
    {
        EffectPlayer inSpace = new(graphics, ParticleView.Space);
        Mesh box = graphics.CreateMesh(MeshData.CreateBox(Vector3.One));
        Texture white = graphics.CreateTexture(new Image(1, 1));
        MeshInstance[] body = [new(box, white), new(box, white) { Position = Vector3.UnitY }];
        look.Remember(body);
        inSpace.Start(EffectSamples.Read(Break), Vector3.Zero).ShowOn(look);
        inSpace.Step(StepSeconds);

        frame.Begin(blend: 1f, new ScreenSize(640, 360));
        look.Draw(frame, body);
        Assert.Equal([Vector3.Zero, Vector3.UnitY], frame.DrawList.Meshes.ToArray().Select(mesh => mesh.Position));

        for (int step = 0; step < 12; step++)
        {
            inSpace.Step(StepSeconds);
        }

        frame.Begin(blend: 1f, new ScreenSize(640, 360));
        look.Draw(frame, body);
        Assert.All(frame.DrawList.Meshes.ToArray(), mesh => Assert.True(mesh.Position is not { X: 0f, Z: 0f } && mesh.Rotation != Quaternion.Identity));
    }

    [Fact]
    public void AMeshFallsIntoItsPreparedPieces()
    {
        EffectPlayer inSpace = new(graphics, ParticleView.Space);
        MeshData data = MeshData.CreateBox(Vector3.One);
        using BrokenMesh pieces = new(graphics, data, BreakMaterial.Clay, Vector3.UnitZ, Color.White);
        MeshInstance body = new(graphics.CreateMesh(data), graphics.CreateTexture(new Image(1, 1)))
        {
            Position = new Vector3(4f, 0f, 0f),
            Scale = new Vector3(2f),
            Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, 1f),
        };
        look.BreaksInto = pieces;
        look.Remember([body]);
        inSpace.Start(EffectSamples.Read(Break), body.Position).ShowOn(look);
        inSpace.Step(StepSeconds);

        frame.Begin(blend: 1f, new ScreenSize(640, 360));
        look.Draw(frame, body);

        MeshInstance[] drawn = frame.DrawList.Meshes.ToArray();
        Assert.Equal(pieces.Count, drawn.Length);

        for (int piece = 0; piece < drawn.Length; piece++)
        {
            Vector3 expected = body.Position + Vector3.Transform(pieces.GetCenter(piece) * 2f, body.Rotation);
            Assert.InRange(Vector3.Distance(expected, drawn[piece].Position), 0f, 0.0001f);
        }
    }

    [Fact]
    public void BreakingAndDissolvingMakeNoGarbage()
    {
        Effect[] effects =
        [
            EffectSamples.Read(Break), EffectSamples.Read(WriteLook("dissolve", ", \"seconds\": 0.2")), EffectSamples.Read(WriteLook("signal", ", \"seconds\": 0.2")),
        ];
        long[] leastOfStep = new long[120];
        Array.Fill(leastOfStep, long.MaxValue);

        // While other tests run, .NET counts a little garbage in a few steps by chance. What the effects make would be there in every round.
        for (int round = 0; round < 8; round++)
        {
            for (int step = 0; step < leastOfStep.Length; step++)
            {
                long before = GC.GetAllocatedBytesForCurrentThread();

                if (step % 20 == 0)
                {
                    look.Restore();
                    player.Start(effects[step / 20 % effects.Length], Vector3.Zero, chance: step).ShowOn(look);
                }

                player.Step(StepSeconds);
                Draw();
                leastOfStep[step] = Math.Min(leastOfStep[step], GC.GetAllocatedBytesForCurrentThread() - before);
            }
        }

        Assert.All(leastOfStep, least => Assert.Equal(0, least));
    }

    [Theory]
    [InlineData("\"form\": \"dissolve\"", "Give it 'seconds'")]
    [InlineData("\"form\": \"dissolve\", \"seconds\": 1, \"opacity\": 0.5", "'parts[0].opacity' is only for")]
    [InlineData("\"form\": \"dissolve\", \"seconds\": 1, \"flowUp\": 0.5", "'parts[0].flowUp' is only for a tint")]
    [InlineData("\"form\": \"tint\", \"grown\": 0.5", "'parts[0].grown' is only for something that dissolves")]
    [InlineData("\"form\": \"tint\", \"from\": \"top\"", "'parts[0].from' is only for something that dissolves")]
    [InlineData("\"form\": \"hologram\", \"pattern\": \"waves\"", "'parts[0].pattern' is only for a tint")]
    [InlineData("\"form\": \"hologram\", \"blackens\": 1", "'parts[0].blackens' is only for something that dissolves")]
    [InlineData("\"form\": \"shimmer\", \"halo\": 1", "'parts[0].halo' is only for")]
    [InlineData("\"form\": \"flash\", \"halo\": 1", "'parts[0].halo' is only for")]
    [InlineData("\"form\": \"flash\", \"edgeWidth\": 1", "'parts[0].edgeWidth' is only for")]
    [InlineData("\"form\": \"light\", \"hotColor\": \"hot\"", "'parts[0].hotColor' is only for")]
    public void AValueOfAnotherLookIsFound(string values, string message)
    {
        string part = $$"""{ "id": "a", "kind": "look", "color": "hot", {{values}} }""";

        Assert.Contains(message, EffectSamples.FindMistake(EffectSamples.Write(part)), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"size\": 1,", "\"size\": 0.5,", "'parts[0].size' must be 1")]
    [InlineData("\"size\": 1,", "\"size\": 1, \"spread\": 1,", "'parts[0].spread' does not fit")]
    [InlineData("\"count\": 20", "\"perSecond\": 20", "'parts[0].perSecond' does not fit")]
    [InlineData("\"own\"", "\"stone\"", "'parts[0].material' is only for")]
    public void AValueThatDoesNotFitOwnPiecesIsFound(string old, string changed, string message)
    {
        Assert.Contains(message, EffectSamples.FindMistake(EffectSamples.Write(Break.Replace(old, changed))), StringComparison.Ordinal);
    }

    /// <summary>Where an arm covers the body, two flashes on top of each other would be brighter than one.</summary>
    [Fact]
    public void EachPartOfAFigureFlashesBeforeTheNextOneCoversIt()
    {
        Sprite part = figure with { PartOf = new SpriteFigure(Vector3.Zero, Width: 1f) };
        Start(WriteLook("flash", ", \"seconds\": 0.5"));
        Step(0.1f);
        frame.Begin(blend: 1f, new ScreenSize(640, 360));
        frame.UseCamera(flatCamera);

        look.Draw(frame, [part, part]);
        look.Draw(frame, [figure, figure]);

        Assert.Equal(
            [
                DrawKind.Sprite, DrawKind.Silhouette, DrawKind.Sprite, DrawKind.Silhouette,
                DrawKind.Sprite, DrawKind.Sprite, DrawKind.Silhouette, DrawKind.Silhouette,
            ],
            frame.DrawList.Items.ToArray().Select(item => item.Kind));
    }

    /// <summary>Otherwise holes would wander over a figure while its arms move.</summary>
    [Fact]
    public void AJointedFigureDissolvesAroundTheSamePlaceWhileItMoves()
    {
        Sprite part = figure with { PartOf = new SpriteFigure(Vector3.UnitX, Width: 1f) { Stretch = 1.5f } };
        Start(WriteLook("dissolve", ", \"seconds\": 0.5"));
        Step(0.1f);
        frame.Begin(blend: 1f, new ScreenSize(640, 360));
        frame.UseCamera(flatCamera);

        look.Draw(frame, [part, part with { Position = new Vector3(3f, 4f, 0f) }]);

        // The figure is 2 units high, and 1.5 times as high on the picture.
        Assert.All(Guises.ToArray(), guise => Assert.Equal(new Vector3(1f, 1.5f, 0f), guise.Look.Center));
    }

    private static string WriteLook(string form, string more)
    {
        return $$"""{ "id": "{{form}}", "kind": "look", "form": "{{form}}", "color": "hot"{{more}} }""";
    }

    private PlayingEffect Start(string parts)
    {
        PlayingEffect playing = player.Start(EffectSamples.Read(parts), Vector3.Zero);
        playing.ShowOn(look);
        return playing;
    }

    private void Step(float seconds)
    {
        for (int step = 0; step < MathF.Round(seconds / StepSeconds); step++)
        {
            player.Step(StepSeconds);
        }
    }

    private void Draw(Vector3 place = default)
    {
        frame.Begin(blend: 1f, new ScreenSize(640, 360));
        frame.UseCamera(flatCamera);
        look.Draw(frame, figure with { Position = place });
    }

    private BrokenPiece[] FindPieces()
    {
        return [.. Guises.ToArray().Where(guise => guise.Piece is not null).Select(guise => guise.Piece!.Value)];
    }

    private bool IsNothingDrawn()
    {
        return frame.DrawList.Sprites.IsEmpty && Guises.IsEmpty;
    }
}
