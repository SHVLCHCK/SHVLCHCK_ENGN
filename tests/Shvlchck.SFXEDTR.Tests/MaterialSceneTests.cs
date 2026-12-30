// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Editors.SFXEDTR.Manual;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>The bench and the ground that wear a material, the block with round edges, and the wet road of the street.</summary>
[Collection(GraphicsCardTests.CollectionName)]
public sealed class MaterialSceneTests : IDisposable
{
    private const string Folder = "effects/materials/";

    private readonly HeadlessGame<EffectsEditor> editor =
        HeadlessGame.Start(start => new EffectsEditor(start), canTakeScreenshots: true, screenSize: new ScreenSize(1280, 720));

    private readonly EditorHand hand;

    public MaterialSceneTests()
    {
        hand = new EditorHand(editor);
        hand.Play("wait 2 steps");
    }

    private EffectStage Stage => editor.Game.EffectPage.Stage;

    private ScreenArea View => editor.Game.EffectPage.ViewArea;

    public void Dispose()
    {
        editor.Dispose();
    }

    [Fact]
    public void GlassIsNeverAFloor()
    {
        Assert.Equal([BackdropKind.Workbench, BackdropKind.WorkbenchLamp, BackdropKind.WorkbenchNight], FindBackdrops("clear-glass"));
        Assert.Equal([BackdropKind.Workbench, BackdropKind.WorkbenchLamp, BackdropKind.WorkbenchNight, BackdropKind.Ground], FindBackdrops("gold"));
        Assert.Equal([BackdropKind.Ground, BackdropKind.Workbench, BackdropKind.WorkbenchLamp, BackdropKind.WorkbenchNight], FindBackdrops("grass"));
    }

    [Fact]
    public void ThingsTurnWhileTheCameraStandsStill()
    {
        Open("raw-wood");
        Stage.IsCameraHeld = true;
        Image before = editor.TakeScreenshot();

        Step(seconds: 3f);

        Assert.True(IsDifferent(before, editor.TakeScreenshot()));
    }

    [Fact]
    public void DraggingTurnsTheCameraAndAClickChangesNothing()
    {
        Open("dry-stone");
        string text = hand.Document.History.Current;
        Vector2 middle = View.Center;
        Vector2? before = FindCornerOfBench();

        hand.ClickAt(middle);
        hand.Play(FormattableString.Invariant(
            $"move mouse to {middle.X:0} {middle.Y:0}\nwait 1 step\nhold press for 2 steps\nmove mouse to {middle.X + 160f:0} {middle.Y + 40f:0}\nhold press for 2 steps\nwait 2 steps"));

        Assert.True(Stage.HasMaterial);
        Assert.False(Stage.IsCameraHeld);
        Assert.True(Vector2.Distance(before!.Value, FindCornerOfBench()!.Value) > 20f);
        Assert.Same(text, hand.Document.History.Current);
    }

    [Fact]
    public void LavaDoesNotJumpWhenAControlChangesIt()
    {
        Open("lava");
        Step(seconds: 2f);
        double before = Stage.Surface!.Seconds;

        hand.Document.History.Change("Glow", EffectEdits.SetControl(hand.Document.History.Current, 0, 0.5f));
        editor.Play("wait 1 step");

        Assert.InRange(Stage.Surface!.Seconds, before, before + 0.1d);
        Assert.Equal(6f, Stage.Surface.Material.GlowStrength, 3);
    }

    /// <summary>The scene makes the glass of each thing as thick as the thing, and has to put that back.</summary>
    [Fact]
    public void DrawingLeavesTheMaterialAsItIs()
    {
        Open("clear-glass");
        float thickness = Stage.Surface!.Material.Thickness;

        editor.TakeScreenshot();

        Assert.Equal(thickness, Stage.Surface.Material.Thickness);
    }

    [Fact]
    public void ABlockHasRoundEdgesAndKeepsItsSize()
    {
        Vector3 size = new(2f, 1f, 0.5f);
        const float Radius = 0.1f;

        MeshData block = RoundedBlock.Create(size, Radius);

        Vector3 inner = (size / 2f) - new Vector3(Radius);
        Assert.Equal(size.X / 2f, block.Vertices.ToArray().Max(corner => corner.Position.X), 0.0001f);
        Assert.Equal(size.Y / 2f, block.Vertices.ToArray().Max(corner => corner.Position.Y), 0.0001f);
        Assert.Equal(size.Z / 2f, block.Vertices.ToArray().Max(corner => corner.Position.Z), 0.0001f);

        foreach (MeshVertex corner in block.Vertices)
        {
            Vector3 fromInside = corner.Position - Vector3.Clamp(corner.Position, -inner, inner);
            Assert.Equal(Radius, fromInside.Length(), 0.0001f);
            Assert.True(Vector3.Dot(Vector3.Normalize(fromInside), corner.Normal!.Value) > 0.999f);
        }
    }

    [Fact]
    public void EveryTriangleOfABlockIsSeenFromOutside()
    {
        MeshData block = RoundedBlock.Create(Vector3.One, 0.1f);
        MeshVertex[] corners = block.Vertices.ToArray();
        int[] places = block.Indices.ToArray();

        for (int first = 0; first < places.Length; first += 3)
        {
            (MeshVertex one, MeshVertex two, MeshVertex three) = (corners[places[first]], corners[places[first + 1]], corners[places[first + 2]]);
            Vector3 front = Vector3.Cross(two.Position - one.Position, three.Position - one.Position);
            Assert.True(Vector3.Dot(front, one.Normal!.Value + two.Normal!.Value + three.Normal!.Value) >= 0f);
        }
    }

    /// <summary>What the road mirrors is taken without an effect, so the light of the first one must not stay in it.</summary>
    [Fact]
    public void TheWetRoadKeepsNoLightOfAnEarlierEffect()
    {
        const string WithoutLight = "effects/screen-and-scene-changes/toy-world.json";

        Image expected = DrawStreetAfter(editor, WithoutLight, WithoutLight);
        using HeadlessGame<EffectsEditor> other =
            HeadlessGame.Start(start => new EffectsEditor(start), canTakeScreenshots: true, screenSize: new ScreenSize(1280, 720));
        other.Play("wait 2 steps");
        Image picture = DrawStreetAfter(other, "effects/fire-and-blasts/campfire.json", WithoutLight);

        Assert.False(IsDifferent(expected, picture));
    }

    /// <summary>Shows two effects in the street, and gives a picture of the second one. The camera stays at the same place.</summary>
    private static Image DrawStreetAfter(HeadlessGame<EffectsEditor> game, string first, string second)
    {
        game.Game.EffectPage.Stage.IsCameraHeld = true;

        foreach (string name in (string[])[first, second])
        {
            ShelfEffect effect = game.Game.Library.Find(name)!;
            game.Game.Open(effect);
            game.Play("wait 2 steps");
            game.Game.EffectPage.Stage.IsCameraHeld = true;
            game.Game.EffectPage.Stage.Show(effect.File, ArtStyle.Realistic, BackdropKind.Street, chance: 1);

            // The fire needs a moment until it gives light.
            for (int step = 0; step < 60; step++)
            {
                game.Game.EffectPage.Stage.Step(speed: 1f);
            }

            game.TakeScreenshot();
        }

        return game.TakeScreenshot();
    }

    private IReadOnlyList<BackdropKind> FindBackdrops(string name)
    {
        return EffectStage.FindBackdrops(editor.Game.Library.Find($"{Folder}{name}.json")!.File);
    }

    private void Open(string name)
    {
        editor.Game.Open(editor.Game.Library.Find($"{Folder}{name}.json")!);
        editor.Play("wait 2 steps");
    }

    private void Step(float seconds)
    {
        for (float gone = 0f; gone < seconds; gone += 1f / 60f)
        {
            Stage.Step(speed: 1f);
        }
    }

    private Vector2? FindCornerOfBench()
    {
        Stage.IsCameraHeld = true;
        Vector2? corner = Stage.AimSpaceCamera().WorldToScreen(new Vector3(1.5f, 0.9f, 0.8f), new ScreenSize((int)View.Width, (int)View.Height));
        Stage.IsCameraHeld = false;
        return corner;
    }

    /// <summary>Whether many pixels of the view are clearly different.</summary>
    private bool IsDifferent(Image first, Image second)
    {
        const float Clearly = 0.03f;
        const int Many = 200;
        int count = 0;

        for (int y = (int)View.Top + 2; y < (int)View.Bottom - 40; y++)
        {
            for (int x = (int)View.Left + 2; x < (int)View.Right - 2; x++)
            {
                Color one = first.GetPixel(x, y);
                Color other = second.GetPixel(x, y);
                count += MathF.Abs(one.Red - other.Red) + MathF.Abs(one.Green - other.Green) + MathF.Abs(one.Blue - other.Blue) > Clearly ? 1 : 0;
            }
        }

        return count > Many;
    }
}
