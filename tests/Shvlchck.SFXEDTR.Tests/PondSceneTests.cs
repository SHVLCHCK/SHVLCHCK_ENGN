// 261229_code
// 261229_documentation
using System.Numerics;
using System.Text;
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>The recipes at the flat pond: that all of their controls are seen, what a click does, and that nothing jumps when somebody drags a slider.</summary>
[Collection(GraphicsCardTests.CollectionName)]
public sealed class PondSceneTests : IDisposable
{
    private const string CalmPond = "water/calm-pond-2d";
    private const string Waves = "water/waves-2d";
    private const string UnderWater = "water/under-water-2d";
    private const string Downpour = "weather-and-sky/downpour-2d";
    private const string SoftSnow = "weather-and-sky/soft-snow-2d";
    private const string GreenSlime = "nature-and-ground/green-slime-2d";
    private const string Jelly = "nature-and-ground/wobbling-jelly-2d";
    private const int StepsPerSecond = 60;

    /// <summary>The recipes that are shown at the pond.</summary>
    internal static readonly string[] Recipes =
    [
        CalmPond, "water/stream-2d", Waves, UnderWater, "weather-and-sky/drizzle-2d", Downpour, SoftSnow, "weather-and-sky/blizzard-2d",
        "weather-and-sky/ground-fog-2d", GreenSlime, "nature-and-ground/lava-slime-2d", Jelly,
    ];

    private readonly HeadlessGame<EffectsEditor> editor =
        HeadlessGame.Start(start => new EffectsEditor(start), canTakeScreenshots: true, screenSize: new ScreenSize(1280, 720));

    public static TheoryData<string> Names => [.. Recipes];

    private EffectStage Stage => editor.Game.EffectPage.Stage;

    private PondScene Pond => Stage.Pond!;

    private ScreenArea View => editor.Game.EffectPage.ViewArea;

    private ScreenSize ViewSize => new((int)View.Width, (int)View.Height);

    public void Dispose()
    {
        editor.Dispose();
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void EveryControlIsSeen(string name)
    {
        const int Seen = 400;

        // A splash is high at this step, and jelly has just landed. In the downpour, lightning strikes when its control is at its most.
        int steps = name switch { Waves => 95, Jelly => 66, Downpour => FindStepOfLightning(), _ => 80 };
        ShelfEffect effect = Find(name);
        IReadOnlyList<EffectControl> controls = effect.File.Controls!;
        ControlPictures pictures = new(editor);
        pictures.Open(effect);

        // Only the first picture tells the pond how much of it is seen. A window has always drawn one before.
        pictures.TakeWith(null, 1f, steps: 1);
        Assert.Equal(0, pictures.CountChanges(pictures.TakeWith(null, 1f, steps), pictures.TakeWith(null, 1f, steps)));

        for (int index = 0; index < controls.Count; index++)
        {
            int changes = pictures.CountChanges(
                pictures.TakeWith(index, value: 0f, steps), pictures.TakeWith(index, controls[index].Most ?? 2f, steps));
            Assert.True(changes > Seen, $"The control '{controls[index].Name}' of {name} can hardly be seen. It changes {changes} pixels.");
        }
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void AllStylesLookDifferentAtThePond(string name)
    {
        ControlPictures pictures = new(editor);
        pictures.Open(Find(name));
        Assert.Equal(BackdropKind.Pond, Stage.Backdrop);
        Image[] taken = [Take(name, ArtStyleName.Realistic), Take(name, ArtStyleName.Cartoon), Take(name, ArtStyleName.PixelArt)];

        // Jelly is a picture that only bends, so its styles are the steps in which it moves.
        int leastChanges = name == Jelly ? 0 : 500;
        Assert.InRange(pictures.CountChanges(taken[0], taken[1]), leastChanges, int.MaxValue);
        Assert.InRange(pictures.CountChanges(taken[1], taken[2]), leastChanges, int.MaxValue);
    }

    [Fact]
    public void TheFigureJumpsWhereSomebodyClicksAndComesBack()
    {
        Open(CalmPond);
        ClickAt(new Vector2(1f, -1.2f));
        Assert.False(Pond.Figure.IsStanding);

        StepUntil(() => Pond.Line.DropCount > 0, seconds: 3f);
        Assert.Equal(1f, Pond.Figure.Position.X, 0.3f);
        Assert.True(Pond.Line.FindHeight(1f) < Pond.Line.Height);

        StepUntil(() => Pond.Figure.IsStanding, seconds: 12f);
        Assert.Equal(1f, Pond.Figure.Position.Y);
    }

    [Fact]
    public void ThePondIsStillAgainAfterAJump()
    {
        Open(CalmPond);
        ClickAt(new Vector2(0f, -1.2f));
        StepUntil(() => Pond.Line.DropCount > 0, seconds: 3f);
        Step(seconds: 25f);

        Assert.True(Pond.Line.IsAtRest);
    }

    [Fact]
    public void AClickThrowsAPebbleWhileTheFigureIsOnItsWay()
    {
        Open(CalmPond);
        ClickAt(new Vector2(0f, -1.2f));
        ClickAt(new Vector2(3f, -1.2f));

        Assert.True(Pond.Line.DropCount > 0);
        Assert.False(Pond.Figure.IsInWater);
    }

    [Theory]
    [InlineData(Waves)]
    [InlineData(UnderWater)]
    public void SomebodyJumpsAgainAndAgain(string name)
    {
        Open(name);

        for (int jump = 0; jump < 2; jump++)
        {
            StepUntil(() => Pond.Figure.IsInWater, seconds: 12f);
            StepUntil(() => Pond.Figure.IsStanding, seconds: 12f);
        }
    }

    [Fact]
    public void AClickPushesTheSlime()
    {
        Open(GreenSlime);
        Step(seconds: 1f);
        ControlPictures pictures = new(editor);
        Image before = editor.TakeScreenshot();
        ClickAt(new Vector2(15.5f, 0.3f));
        Assert.Equal(PondTouch.Slime, Pond.Touchable);
        Step(seconds: 0.2f);

        Assert.True(pictures.CountChanges(before, editor.TakeScreenshot()) > 500);
    }

    [Fact]
    public void AClickLetsTheJellyWobble()
    {
        Open(Jelly);
        StepUntil(() => Pond.Jelly!.Wobble.IsAtRest, seconds: 0.4f, isNeeded: false);
        ClickAt(new Vector2(7f, 0.6f));

        Assert.Equal(PondTouch.Jelly, Pond.Touchable);
        Assert.False(Pond.Jelly!.Wobble.IsAtRest);
    }

    [Fact]
    public void ASliderKeepsTheWavesAndTheFigure()
    {
        Open(CalmPond);
        ClickAt(new Vector2(0f, -1.2f));
        StepUntil(() => Pond.Line.DropCount > 0, seconds: 3f);
        Vector2 place = Pond.Figure.Position;
        ChangeControl(index: 0, value: 0.3f);

        Assert.True(Pond.Line.FindHeight(0f) < Pond.Line.Height - 0.05f);
        Assert.True(Pond.Line.DropCount > 0);
        Assert.True(Vector2.Distance(place, Pond.Figure.Position) < 0.3f);
    }

    [Fact]
    public void ASliderKeepsWhatFalls()
    {
        Open(SoftSnow);
        Step(seconds: 3f);
        PondScene scene = Pond;
        ControlPictures pictures = new(editor);
        Image before = editor.TakeScreenshot();
        ChangeControl(index: 1, value: 1.01f);
        int changes = pictures.CountChanges(before, editor.TakeScreenshot());
        Assert.Same(scene, Pond);

        // Now other flakes fall somewhere else.
        Stage.Restart();
        Stage.Pond!.Settle();
        Step(seconds: 1f);
        Assert.InRange(changes, 0, pictures.CountChanges(before, editor.TakeScreenshot()) / 3);
    }

    [Fact]
    public void DraggingLooksAroundAndDoesNotLetTheFigureJump()
    {
        Open(CalmPond);
        Vector2 middle = Pond.Middle;
        Vector2 from = new(View.Left + (View.Width / 2f), View.Top + (View.Height / 2f));
        editor.Play(FormattableString.Invariant($"move mouse to {from.X:0} {from.Y:0}\nwait 1 step\nhold press for 2 steps"));
        editor.Play(FormattableString.Invariant($"move mouse to {from.X - 90f:0} {from.Y:0}\nhold press for 2 steps\nwait 2 steps"));

        Assert.True(Pond.Middle.X > middle.X + 0.5f);
        Assert.True(Pond.Figure.IsStanding);
    }

    [Fact]
    public void OnePixelOfTheArtIsAWholeNumberOfPixels()
    {
        const float PixelsPerUnit = 32f;
        Open(CalmPond);
        float scale = View.Height / Stage.FindViewHeight(ViewSize) / PixelsPerUnit;

        Assert.Equal(MathF.Round(scale), scale, 0.001f);
    }

    [Fact]
    public void ALedgeEndsWhereItsWoodEnds()
    {
        Open(SoftSnow);
        Ledge[] ledges = [.. Pond.Weather!.Falling.OpenLedges];

        Assert.Contains(ledges, ledge => ledge is { Left: -1f, Right: 2f, Height: 4f });
        Assert.Contains(ledges, ledge => ledge is { Left: 3f, Right: 5f, Height: 2f });
        Assert.Contains(ledges, ledge => ledge.Left > 6.9f && ledge.Height == 0f);
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void ThePondMakesNoGarbage(string name)
    {
        Open(name);
        Step(seconds: 8f);
        long before = GC.GetAllocatedBytesForCurrentThread();
        Step(seconds: 2f);

        Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    /// <summary>Gives a step in which lightning is bright when there is as much of it as the control allows.</summary>
    private int FindStepOfLightning()
    {
        const int MostSteps = 60 * StepsPerSecond;
        ShelfEffect storm = Find(Downpour);
        ControlPictures pictures = new(editor);
        pictures.Open(storm);
        string text = EffectEdits.SetControl(editor.Game.EffectPage.Document!.History.Current, 2, storm.File.Controls![2].Most ?? 2f);
        Stage.Show(EffectText.Adjust(Encoding.UTF8.GetBytes(text), ArtStyleName.Realistic), ArtStyle.Realistic, Stage.Backdrop, chance: 1);
        Stage.Restart();
        Pond.Settle();

        for (int step = 1; step < MostSteps; step++)
        {
            Stage.Step(speed: 1f);

            if (Pond.Weather!.FlashStrength > 0.2f)
            {
                return step;
            }
        }

        throw new InvalidOperationException("Lightning never strikes.");
    }

    private Image Take(string name, ArtStyleName style)
    {
        byte[] text = Encoding.UTF8.GetBytes(EffectTextOf(name));
        Stage.Show(EffectText.Adjust(text, style), ArtStyle.Get(style), BackdropKind.Pond, chance: 1);
        Stage.Restart();
        Step(seconds: 1.4f);
        return editor.TakeScreenshot();
    }

    private string EffectTextOf(string name)
    {
        Assert.Equal(Find(name).File.Name, editor.Game.EffectPage.Document!.Effect.File.Name);
        return editor.Game.EffectPage.Document.History.Current;
    }

    private ShelfEffect Find(string name)
    {
        return editor.Game.Library.Find($"effects/{name}.json")!;
    }

    private void Open(string name)
    {
        editor.Game.Open(Find(name));
        editor.Play("wait 2 steps");
        Stage.Restart();
    }

    private void ChangeControl(int index, float value)
    {
        EffectDocument document = editor.Game.EffectPage.Document!;
        document.History.Change("Control", EffectEdits.SetControl(document.History.Current, index, value));
        editor.Play("wait 1 step");
    }

    /// <summary>Clicks on a place of the world, as somebody does with the mouse.</summary>
    private void ClickAt(Vector2 place)
    {
        float pixelsPerUnit = View.Height / Stage.FindViewHeight(ViewSize);
        Vector2 way = (place - Pond.Middle) * pixelsPerUnit;
        Vector2 spot = new(View.Left + (View.Width / 2f) + way.X, View.Top + (View.Height / 2f) - way.Y);
        editor.Play(FormattableString.Invariant($"move mouse to {spot.X:0} {spot.Y:0}\nwait 1 step\nhold press for 1 step\nwait 2 steps"));
    }

    private void StepUntil(Func<bool> isReached, float seconds, bool isNeeded = true)
    {
        for (int step = 0; step < seconds * StepsPerSecond && !isReached(); step++)
        {
            Stage.Step(speed: 1f);
        }

        Assert.True(isReached() || !isNeeded);
    }

    private void Step(float seconds)
    {
        for (int step = 0; step < seconds * StepsPerSecond; step++)
        {
            Stage.Step(speed: 1f);
        }
    }
}
