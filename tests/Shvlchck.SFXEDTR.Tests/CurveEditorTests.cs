// 261229_code
// 261229_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Editors.SFXEDTR.Manual;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>Curves that somebody draws with the mouse or the keyboard.</summary>
public sealed class CurveEditorTests : IDisposable
{
    private const string BlastName = "effects/fire-and-blasts/big-blast.json";

    /// <summary>How high the picture is, without the room for half a point at each side.</summary>
    private const float InnerHeight = 109f;

    private readonly HeadlessGame<EffectsEditor> editor =
        HeadlessGame.Start(start => new EffectsEditor(start), screenSize: new ScreenSize(1440, 860));

    private readonly EditorHand hand;

    public CurveEditorTests()
    {
        hand = new EditorHand(editor);
        hand.Play("wait 2 steps");
        editor.Game.Open(editor.Game.Library.Find(BlastName)!);
        editor.Game.EffectPage.Controls.GoTo(EditingWay.Parts);
        hand.Document.ChosenPart = "smoke";
        hand.Play("wait 3 steps");
        hand.Click("Opacity");
    }

    private string Text => hand.Document.History.Current;

    private string? CurveName => ((PuffsPart)hand.File.Parts!.First(part => part.Id == "smoke")).Opacity!.Value.Curve;

    private IReadOnlyList<CurvePoint> Points => hand.File.Curves![CurveName!];

    public void Dispose()
    {
        editor.Dispose();
    }

    [Fact]
    public void AClickAddsAPointAndDraggingMovesItAsOneChange()
    {
        string before = Text;
        IReadOnlyList<CurvePoint> usual = LibraryValues.UsualCurves[CurveName!];
        Vector2 middle = hand.Find("Curve");

        Hold(middle, middle + new Vector2(0f, 20f), middle + new Vector2(0f, InnerHeight / 4f));

        // The usual curve stays as it is, and this number has one of its own now.
        Assert.Equal("smokeOpacity", CurveName);
        Assert.Equal(usual.Count + 1, Points.Count);
        CurvePoint added = Assert.Single(Points, point => !usual.Contains(point));
        Assert.Equal(0.5f, added.At, 0.01f);
        Assert.Equal(0.25f, added.Value, 0.02f);
        UndoAndRedo(before);
    }

    [Fact]
    public void TheFirstPointStaysAtTheBeginning()
    {
        DrawNewOne();
        Vector2 middle = hand.Find("Curve");
        float left = middle.X - (FindWidth() / 2f);
        Vector2 first = new(left, middle.Y - (InnerHeight / 2f));

        Hold(first, first + new Vector2(30f, 10f), first + new Vector2(60f, InnerHeight / 2f));

        Assert.Equal(2, Points.Count);
        Assert.Equal(0f, Points[0].At);
        Assert.Equal(0.5f, Points[0].Value, 0.02f);
    }

    [Fact]
    public void ANewCurveBeginsAsAStraightLine()
    {
        string before = Text;

        DrawNewOne();

        Assert.Equal([(0f, 1f), (1f, 1f)], Points.Select(point => (point.At, point.Value)));
        UndoAndRedo(before);
    }

    [Fact]
    public void ButtonsAddAndRemoveAPoint()
    {
        DrawNewOne();

        hand.Click("Add a point");
        Assert.Equal([0f, 0.5f, 1f], Points.Select(point => point.At));
        string before = Text;
        hand.Click("Remove it");

        Assert.Equal(2, Points.Count);
        UndoAndRedo(before);
    }

    [Fact]
    public void FieldsTakeExactNumbers()
    {
        DrawNewOne();
        hand.Click("Add a point");

        hand.Type("When##curve", "0.33");
        hand.Type("Times##curve", "1.75");

        Assert.Equal((0.33f, 1.75f), (Points[1].At, Points[1].Value));
        Assert.Null(editor.Game.Library.FindMistake(BlastName, Text));
    }

    [Fact]
    public void TheKeyboardChoosesMovesAndRemovesAPoint()
    {
        DrawNewOne();
        hand.Click("Add a point");
        FocusPicture();
        string before = Text;

        // The first one is chosen by the click, so Enter goes to the middle one.
        hand.Play("press key enter\nwait 1 step\npress key right\npress key right\npress key down\nwait 40 steps");

        Assert.Equal(0.54f, Points[1].At, 0.001f);
        Assert.Equal(0.98f, Points[1].Value, 0.001f);
        UndoAndRedo(before);
        FocusPicture();
        hand.Play("press key enter\nwait 1 step\npress key delete\nwait 2 steps");
        Assert.Equal(2, Points.Count);
    }

    [Fact]
    public void PointsNeverPassEachOther()
    {
        DrawNewOne();
        hand.Click("Add a point");
        Vector2 middle = hand.Find("Curve");
        Vector2 point = middle - new Vector2(0f, InnerHeight / 2f);

        Hold(point, point + new Vector2(100f, 0f), point + new Vector2(600f, 0f));

        Assert.Equal(0.99f, Points[1].At, 0.001f);
        Assert.Null(editor.Game.Library.FindMistake(BlastName, Text));
    }

    [Fact]
    public void LookingAtACurveChangesNothing()
    {
        string before = Text;

        hand.Find("Curve");
        FocusPicture();
        hand.Play("press key enter\npress key enter\nwait 40 steps");

        Assert.Same(before, Text);
    }

    /// <summary>Begins a new curve with the last choice of the list.</summary>
    private void DrawNewOne()
    {
        hand.Click("Over time");
        hand.Play("press key end\npress key enter\nwait 3 steps");
    }

    /// <summary>Clicks the first point, which changes nothing.</summary>
    private void FocusPicture()
    {
        Vector2 middle = hand.Find("Curve");
        CurvePoint first = (hand.File.Curves?.GetValueOrDefault(CurveName!) ?? LibraryValues.UsualCurves[CurveName!])[0];
        hand.ClickAt(new Vector2(middle.X - (FindWidth() / 2f), middle.Y + (InnerHeight * (0.5f - first.Value))));
    }

    /// <summary>Gives the width between the first and the last point.</summary>
    private float FindWidth()
    {
        return editor.Game.EffectPage.Controls.CurvePicture.Width;
    }

    private void UndoAndRedo(string before)
    {
        string after = Text;
        Assert.NotEqual(before, after);
        Assert.Null(editor.Game.Library.FindMistake(BlastName, after));
        hand.Play("press key z with control\nwait 2 steps");
        Assert.Equal(before, Text);
        hand.Play("press key y with control\nwait 2 steps");
        Assert.Equal(after, Text);
        hand.Play("press key z with control\nwait 2 steps");
    }

    private void Hold(params Vector2[] places)
    {
        hand.Play($"{MoveMouse(places[0])}\nwait 1 step\nhold press for 2 steps");

        foreach (Vector2 place in places[1..])
        {
            hand.Play($"{MoveMouse(place)}\nhold press for 2 steps");
        }

        hand.Play("wait 2 steps");
    }

    private static string MoveMouse(Vector2 place)
    {
        return string.Create(CultureInfo.InvariantCulture, $"move mouse to {place.X:0.#} {place.Y:0.#}");
    }
}
