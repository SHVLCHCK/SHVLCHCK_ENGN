// 261229_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Editors.SFXEDTR.Manual;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>An effect that is dragged to another place, shines to a second point, or flies along a path.</summary>
public sealed class PathTests : IDisposable
{
    private const string BlastName = "effects/fire-and-blasts/big-blast.json";
    private const float Speed = 6f;

    private static readonly Vector3 Start = new(1f, 2f, 3f);
    private static readonly Vector3 Way = new(3f, 0f, 0f);

    private readonly HeadlessGame<EffectsEditor> editor =
        HeadlessGame.Start(start => new EffectsEditor(start), screenSize: new ScreenSize(1440, 860));

    private readonly EditorHand hand;

    public PathTests()
    {
        hand = new EditorHand(editor);
        hand.Play("wait 2 steps");
        editor.Game.Open(editor.Game.Library.Find(BlastName)!);
        hand.Play("wait 2 steps");
    }

    private EffectStage Stage => editor.Game.EffectPage.Stage;

    private ScreenSize View => new((int)editor.Game.EffectPage.ViewArea.Width, (int)editor.Game.EffectPage.ViewArea.Height);

    public void Dispose()
    {
        editor.Dispose();
    }

    [Theory]
    [InlineData(0, 0.25f, 0f, 0f)]
    [InlineData(1, 0f, 0f, 0f)]
    [InlineData(1, 0.25f, 1.5f, 0f)]
    [InlineData(1, 0.5f, 3f, 0f)]
    [InlineData(1, 0.75f, 1.5f, 0f)]
    [InlineData(1, 1f, 0f, 0f)]
    [InlineData(2, 0.25f, 1.5f, 1.2f)]
    [InlineData(2, 0.5f, 3f, 0f)]
    public void ItMovesBetweenTheTwoPoints(int kind, float seconds, float right, float up)
    {
        Vector3 place = EffectPath.Find((EffectPathKind)kind, Start, Way, Speed, seconds, isUpright: false);

        Assert.True(Vector3.Distance(Start + new Vector3(right, up, 0f), place) < 0.001f, $"It is at {place}.");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ItGoesAroundInAConstantDistance(bool isUpright)
    {
        for (int step = 0; step < 100; step++)
        {
            Vector3 way = EffectPath.Find(EffectPathKind.Around, Start, Way, Speed, step * 0.05f, isUpright) - Start;

            Assert.Equal(3f, way.Length(), 0.001f);
            Assert.Equal(0f, isUpright ? way.Z : way.Y, 0.001f);
        }
    }

    [Fact]
    public void TheSecondPointIsThereOnlyWhenSomethingNeedsIt()
    {
        Assert.False(Stage.HasSecondPoint);

        hand.Choose("Moves", (int)EffectPathKind.ThereAndBack);

        Assert.True(Stage.HasSecondPoint);
        Assert.False(hand.Document.History.HasUnsavedChanges);
        hand.Choose("Moves", (int)EffectPathKind.StandsStill);
        Assert.False(Stage.HasSecondPoint);
    }

    [Fact]
    public void TheSecondPointIsDraggedAlone()
    {
        hand.Choose("Backdrop", FindFlatBackdrop());
        hand.Choose("Moves", (int)EffectPathKind.ThereAndBack);
        Vector2 place = Stage.FindInView(StagePoint.Place, View)!.Value;
        Vector2 second = Stage.FindInView(StagePoint.Second, View)!.Value;
        Vector2 corner = new(editor.Game.EffectPage.ViewArea.Left, editor.Game.EffectPage.ViewArea.Top);
        Vector2 way = new(40f, -70f);

        hand.Play(FormattableString.Invariant(
            $"move mouse to {corner.X + second.X} {corner.Y + second.Y}\nhold press for 2 steps\nmove mouse to {corner.X + second.X + way.X} {corner.Y + second.Y + way.Y}\nhold press for 2 steps\nwait 1 step"));

        Assert.True(Vector2.Distance(second + way, Stage.FindInView(StagePoint.Second, View)!.Value) < 1f);
        Assert.True(Vector2.Distance(place, Stage.FindInView(StagePoint.Place, View)!.Value) < 0.01f);
    }

    [Fact]
    public void TheKeyboardMovesBothPoints()
    {
        hand.Choose("Moves", (int)EffectPathKind.ThereAndBack);
        Assert.True(editor.Game.Screen.GiveKeyboardTo("lamp"));
        hand.Play("wait 1 step");
        Vector2 place = Stage.FindInView(StagePoint.Place, View)!.Value;
        Vector2 second = Stage.FindInView(StagePoint.Second, View)!.Value;

        hand.Play("press key enter\npress key right\npress key right\nwait 1 step");

        Assert.True(Stage.FindInView(StagePoint.Second, View)!.Value.X > second.X + 5f);
        Assert.Equal(place.X, Stage.FindInView(StagePoint.Place, View)!.Value.X, 3f);
        hand.Play("press key home\npress key enter\npress key left\npress key left\nwait 1 step");
        Assert.True(Stage.FindInView(StagePoint.Place, View)!.Value.X < place.X - 5f);
    }

    [Fact]
    public void VariationsShareThePlaceAndThePath()
    {
        hand.Choose("Moves", (int)EffectPathKind.Around);

        hand.GoTo(EditingWay.Variations);
        hand.Play("wait 10 steps");

        Assert.Equal(Variations.Count, editor.Game.EffectPage.Variations.Texts.Count);
        Assert.Equal(EffectPathKind.Around, Stage.Path);
    }

    private int FindFlatBackdrop()
    {
        return EffectStage.FindBackdrops(editor.Game.Library.Find(BlastName)!.File).ToList()
            .FindIndex(backdrop => backdrop is BackdropKind.Dark or BackdropKind.Bright or BackdropKind.Place);
    }
}
