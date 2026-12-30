// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>The recipes with marks: who walks there, what the mouse leaves, and what a slider does with marks that are already there.</summary>
[Collection(GraphicsCardTests.CollectionName)]
public sealed class MarksSceneTests : IDisposable
{
    private const string InSnow = "nature-and-ground/footprints-in-snow";
    private const string InSand = "nature-and-ground/footprints-in-sand";
    private const string InMud = "nature-and-ground/wheel-marks-in-mud";
    private const string InGrass = "nature-and-ground/trampled-grass";
    private const string InFog = "weather-and-sky/fog-that-parts";

    private readonly HeadlessGame<EffectsEditor> editor =
        HeadlessGame.Start(start => new EffectsEditor(start), canTakeScreenshots: true, screenSize: new ScreenSize(1280, 720));

    public static TheoryData<string> Names => [InSnow, InSand, InMud, InGrass, InFog];

    private EffectStage Stage => editor.Game.EffectPage.Stage;

    private EffectDocument Document => editor.Game.EffectPage.Document!;

    private GroundMemory Memory => Stage.Marks!.Memory;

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
        const int Steps = 60;
        const int Seen = 400;
        ShelfEffect marks = Find(name);
        IReadOnlyList<EffectControl> controls = marks.File.Controls!;
        ControlPictures pictures = new(editor);
        pictures.Open(marks);

        for (int index = 0; index < controls.Count; index++)
        {
            int changes = pictures.CountChanges(
                pictures.TakeWith(index, value: 0f, Steps), pictures.TakeWith(index, controls[index].Most ?? 2f, Steps));
            Assert.True(changes > Seen, $"The control '{controls[index].Name}' of {name} can hardly be seen. It changes {changes} pixels.");
        }
    }

    [Theory]
    [InlineData(InSnow, nameof(BackdropKind.SnowField), false)]
    [InlineData(InSand, nameof(BackdropKind.Ground), false)]
    [InlineData(InMud, nameof(BackdropKind.Ground), true)]
    [InlineData(InGrass, nameof(BackdropKind.Meadow), false)]
    [InlineData(InFog, nameof(BackdropKind.Clearing), false)]
    public void TheMarksDecideWhoGoesWhere(string name, string backdrop, bool isCar)
    {
        Open(name);

        Assert.Equal(backdrop, Stage.Backdrop.ToString());
        Assert.True(Stage.HasMarks);
        Assert.Equal(isCar, Stage.Marks!.Walker!.IsCar);
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void MarksAreThereFromTheBeginning(string name)
    {
        Open(name);

        Assert.False(Memory.IsEmpty);
    }

    [Theory]
    [InlineData(InSnow)]
    [InlineData(InSand)]
    [InlineData(InMud)]
    public void AnotherRoundLeavesNoOtherMarks(string name)
    {
        Open(name);
        Stage.Restart();
        Step(Stage.Marks!.Walker!.SecondsForRound + 0.5f);
        float deepest = FindDeepest();
        Step(Stage.Marks.Walker.SecondsForRound);

        Assert.InRange(FindDeepest(), deepest - 0.01f, deepest + 0.001f);
    }

    [Theory]
    [InlineData(InSnow)]
    [InlineData(InSand)]
    [InlineData(InMud)]
    public void ADragLeavesMarksInTheGround(string name)
    {
        Vector2 place = DragOver(name);

        Assert.True(FindDeepestNear(place) > 0.02f);
    }

    [Fact]
    public void PlayTakesTheTrailAwayAndKeepsTheSnow()
    {
        Vector2 place = DragOver(InSnow);
        Stage.Restart();

        Assert.Equal(0f, FindDeepestNear(place));
        Assert.True(Stage.Weather!.Weather.SnowCover > 0.9f);
    }

    [Fact]
    public void ADragLaysTheGrassDown()
    {
        Vector2 place = DragOver(InGrass);

        Assert.True(Memory.Find(place).Trodden.Length() > 0.8f);
    }

    [Fact]
    public void ADragOpensTheFog()
    {
        Vector2 place = DragOver(InFog);

        Assert.True(Memory.Find(place).Stirred > 0.5f);
    }

    [Fact]
    public void ADragInTheSkyTurnsTheCamera()
    {
        Open(InSnow);
        Stage.IsCameraHeld = true;
        Vector2 sky = new(View.Left + 100f, View.Top + 4f);
        Vector2 before = FindInView(Vector2.Zero);

        // The view looks down, so the camera is raised first until there is sky.
        Stage.TurnCamera(new Vector2(0f, -400f), ViewSize);
        Assert.False(Stage.BeginMarks(sky - new Vector2(View.Left, View.Top), ViewSize));
        editor.Play(FormattableString.Invariant(
            $"move mouse to {sky.X:0} {sky.Y:0}\nwait 1 step\nhold press for 2 steps\nmove mouse to {sky.X + 160f:0} {sky.Y:0}\nhold press for 2 steps\nwait 2 steps"));

        Assert.True(Vector2.Distance(before, FindInView(Vector2.Zero)) > 5f);
    }

    [Fact]
    public void ASliderChangesMarksThatAreAlreadyThere()
    {
        Vector2 place = DragOver(InSand);
        float before = FindDeepestNear(place);

        ChangeControl(index: 0, value: 2f);
        Assert.Equal(before * 2f, FindDeepestNear(place), 0.01f);
        ChangeControl(index: 0, value: 1f);
        Assert.Equal(before, FindDeepestNear(place), 0.003f);
    }

    [Fact]
    public void TheBallLeavesATraceInTheSnow()
    {
        Open("weather-and-sky/soft-snow");
        Vector2 start = Stage.Meadow!.Ball.Place;
        Stage.Meadow.Ball.Target = start + new Vector2(-3f, 0f);
        Step(seconds: 2f);

        Assert.False(Stage.HasMarks);
        Assert.True(Memory.Find(start + new Vector2(-1f, 0f)).Depth > 0.05f);
    }

    [Fact]
    public void AnEffectWithoutMarksHasNoMemoryOutsideOfAMeadow()
    {
        Open("materials/soil");

        Assert.Null(Stage.Marks);
        Assert.False(Stage.HasMarks);
    }

    [Theory]
    [InlineData(0f, -1f, "walk-up")]
    [InlineData(0f, 1f, "walk-down")]
    [InlineData(1f, 0.2f, "walk-right")]
    [InlineData(-1f, 0.2f, "walk-left")]
    public void TheFigureLooksWhereItGoes(float x, float z, string movement)
    {
        Assert.Equal(movement, MarkWalker.ChooseMovement(Vector2.Normalize(new Vector2(x, z)), away: -Vector2.UnitY));
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void MarksThatPlayMakeNoGarbage(string name)
    {
        Open(name);
        Step(seconds: 5f);
        long before = GC.GetAllocatedBytesForCurrentThread();
        Step(seconds: 2f);

        Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    private ShelfEffect Find(string name)
    {
        return editor.Game.Library.Find($"effects/{name}.json")!;
    }

    private void Open(string name)
    {
        editor.Game.Open(Find(name));
        editor.Play("wait 2 steps");
    }

    /// <summary>Drags the mouse to the right, on a free spot in the middle of the circle.</summary>
    /// <returns>The X and Z of a place on the way.</returns>
    private Vector2 DragOver(string name)
    {
        Open(name);
        WalkEntry walk = Stage.Space!.Walk!;
        Vector2 middle = new(walk.X, walk.Z);
        Vector2 from = FindInView(middle - new Vector2(0.7f, 0f));
        Vector2 to = FindInView(middle + new Vector2(0.7f, 0f));
        editor.Play(FormattableString.Invariant($"move mouse to {from.X:0} {from.Y:0}\nwait 1 step\nhold press for 2 steps"));

        for (int part = 1; part <= 10; part++)
        {
            Vector2 spot = Vector2.Lerp(from, to, part / 10f);
            editor.Play(FormattableString.Invariant($"move mouse to {spot.X:0} {spot.Y:0}\nhold press for 1 step"));
        }

        return middle;
    }

    private Vector2 FindInView(Vector2 place)
    {
        Vector3 ground = Stage.Meadow?.Land.FindPlace(place.X, place.Y) ?? new Vector3(place.X, 0f, place.Y);
        return new Vector2(View.Left, View.Top) + Stage.AimSpaceCamera().WorldToScreen(ground, ViewSize)!.Value;
    }

    private float FindDeepestNear(Vector2 place)
    {
        return FindDeepest(place, reach: 0.6f);
    }

    private float FindDeepest()
    {
        return FindDeepest(Vector2.Zero, reach: 5f);
    }

    private float FindDeepest(Vector2 middle, float reach)
    {
        const float Distance = 0.025f;
        float deepest = 0f;

        for (float x = -reach; x <= reach; x += Distance)
        {
            for (float z = -reach; z <= reach; z += Distance)
            {
                deepest = MathF.Max(deepest, Memory.Find(middle + new Vector2(x, z)).Depth);
            }
        }

        return deepest;
    }

    private void ChangeControl(int index, float value)
    {
        Document.History.Change("Control", EffectEdits.SetControl(Document.History.Current, index, value));
        editor.Play("wait 1 step");
    }

    private void Step(float seconds)
    {
        for (float gone = 0f; gone < seconds; gone += 1f / 60f)
        {
            Stage.Step(speed: 1f);
        }
    }
}
