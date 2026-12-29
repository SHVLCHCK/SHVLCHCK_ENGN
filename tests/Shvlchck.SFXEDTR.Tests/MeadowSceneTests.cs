// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>The meadow: its wind, its ball, and the effects that are shown there.</summary>
[Collection(GraphicsCardTests.CollectionName)]
public sealed class MeadowSceneTests : IDisposable
{
    private readonly HeadlessGame<EffectsEditor> editor =
        HeadlessGame.Start(start => new EffectsEditor(start), canTakeScreenshots: true, screenSize: new ScreenSize(1280, 720));

    private EffectStage Stage => editor.Game.EffectPage.Stage;

    private EffectDocument Document => editor.Game.EffectPage.Document!;

    private MeadowScene Meadow => Stage.Meadow!;

    private ScreenSize ViewSize => new((int)editor.Game.EffectPage.ViewArea.Width, (int)editor.Game.EffectPage.ViewArea.Height);

    public void Dispose()
    {
        editor.Dispose();
    }

    [Theory]
    [InlineData("meadow")]
    [InlineData("dry-grass")]
    public void EveryControlOfTheGrassIsSeen(string name)
    {
        const int Steps = 60;
        const int Seen = 2000;
        ShelfEffect grass = editor.Game.Library.Find($"effects/nature-and-ground/{name}.json")!;
        IReadOnlyList<EffectControl> controls = grass.File.Controls!;
        ControlPictures pictures = new(editor);
        pictures.Open(grass);

        for (int index = 0; index < controls.Count; index++)
        {
            int changes = pictures.CountChanges(
                pictures.TakeWith(index, value: 0f, Steps), pictures.TakeWith(index, controls[index].Most ?? 2f, Steps));
            Assert.True(changes > Seen, $"The control '{controls[index].Name}' of {name} can hardly be seen. It changes {changes} pixels.");
        }
    }

    [Fact]
    public void ThePlaceTakesTheWindOfTheEffect()
    {
        Open("weather-and-sky/storm");

        Assert.True(Stage.CanPlay);
        Assert.Equal(EffectDocument.Read(Document.History.Current).Wind!.Speed, Meadow.Wind.Speed);
        Assert.Null(Meadow.Dust);
    }

    [Fact]
    public void GrassHasTheUsualWindAndAWindHasTheUsualGrass()
    {
        Open("nature-and-ground/dry-grass");
        Assert.True(Meadow.Wind.Speed > 0f);
        float dryness = Meadow.GrassLook.Dryness;

        Open("weather-and-sky/gusts");
        Assert.NotEqual(dryness, Meadow.GrassLook.Dryness);
    }

    [Fact]
    public void ASliderDoesNotPutTheGustsBack()
    {
        Open("weather-and-sky/gusts");
        Step(seconds: 3f);
        Wind before = Meadow.Wind;

        Document.History.Change("Strength", EffectEdits.SetControl(Document.History.Current, 0, 0.5f));
        editor.Play("wait 1 step");

        Assert.Same(before, Meadow.Wind);
        Assert.Equal(4f, before.Speed, 0.01f);
    }

    [Fact]
    public void OnlyTheSandstormBringsDust()
    {
        Open("weather-and-sky/sandstorm");

        Assert.Equal(BackdropKind.DryPlain, Stage.Backdrop);
        Assert.NotNull(Meadow.Dust);
        Assert.False(Stage.CanMove);
    }

    [Fact]
    public void TheMouseRollsTheBall()
    {
        Open("nature-and-ground/meadow");
        ScreenArea view = editor.Game.EffectPage.ViewArea;
        Vector3 before = Meadow.Ball.Position;
        Vector2 ball = new Vector2(view.Left, view.Top) + Stage.AimSpaceCamera().WorldToScreen(before, ViewSize)!.Value;

        editor.Play(FormattableString.Invariant(
            $"move mouse to {ball.X:0} {ball.Y:0}\nwait 1 step\nhold press for 2 steps\nmove mouse to {ball.X - 200f:0} {ball.Y:0}\nhold press for 40 steps"));
        Vector3 rolled = Meadow.Ball.Position;
        editor.Play("wait 2 steps");

        Assert.True(Vector3.Distance(rolled, before) > 1f);
        Assert.Null(Meadow.Ball.Target);
    }

    [Fact]
    public void BesideTheBallTheMouseTurnsTheCamera()
    {
        Open("nature-and-ground/meadow");
        ScreenArea view = editor.Game.EffectPage.ViewArea;
        Vector2 aside = new(view.Left + 60f, view.Top + 60f);
        Vector3 ball = Meadow.Ball.Position;
        Vector2 before = Stage.AimSpaceCamera().WorldToScreen(Vector3.Zero, ViewSize)!.Value;

        editor.Play(FormattableString.Invariant(
            $"move mouse to {aside.X:0} {aside.Y:0}\nwait 1 step\nhold press for 2 steps\nmove mouse to {aside.X + 160f:0} {aside.Y:0}\nhold press for 2 steps\nwait 2 steps"));

        Assert.True(Vector2.Distance(before, Stage.AimSpaceCamera().WorldToScreen(Vector3.Zero, ViewSize)!.Value) > 5f);
        Assert.True(Vector3.Distance(ball, Meadow.Ball.Position) < 0.3f);
    }

    [Fact]
    public void ABallComesToRestAndNeverLeavesTheMeadow()
    {
        MeadowLand land = new(hillHeight: 9f);
        MeadowBall ball = new(land, Vector2.Zero, radius: 0.35f);
        ball.Kick(new Vector2(14f, 3f));

        for (int step = 0; step < 60 * 30; step++)
        {
            ball.Step(1f / 60f);
            Assert.True(new Vector2(ball.Position.X, ball.Position.Z).Length() <= MeadowBall.Farthest + 0.01f);
        }

        Assert.True(ball.Velocity.Length() < 0.3f);
        Assert.Equal(land.FindHeight(new Vector2(ball.Position.X, ball.Position.Z)) + ball.Radius, ball.Position.Y, 0.001f);
    }

    [Fact]
    public void ARollingBallLeavesATraceThatFades()
    {
        MeadowBall ball = new(new MeadowLand(hillHeight: 0f), Vector2.Zero, radius: 0.35f);
        GrassPush[] pushes = new GrassPush[Grass.MostPushes];
        ball.Target = new Vector2(5f, 0f);

        for (int step = 0; step < 60; step++)
        {
            ball.Step(1f / 60f);
        }

        // One place stays free for something else, such as a whirlwind.
        int count = ball.FindPushes(pushes, blend: 1f);
        Assert.InRange(count, 3, Grass.MostPushes - 1);
        Assert.Equal(1f, pushes[0].Strength);
        Assert.All(pushes[1..count], push => Assert.InRange(push.Strength, 0f, 0.8f));

        for (int step = 0; step < 180; step++)
        {
            ball.Step(1f / 60f);
        }

        Assert.InRange(ball.FindPushes(pushes, blend: 1f), 1, 2);
    }

    [Fact]
    public void AMeadowThatPlaysMakesNoGarbage()
    {
        Open("weather-and-sky/whirlwind");
        Step(seconds: 5f);
        long before = GC.GetAllocatedBytesForCurrentThread();
        Step(seconds: 2f);

        Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    private void Open(string name)
    {
        editor.Game.Open(editor.Game.Library.Find($"effects/{name}.json")!);
        editor.Play("wait 2 steps");
    }

    private void Step(float seconds)
    {
        for (float gone = 0f; gone < seconds; gone += 1f / 60f)
        {
            Stage.Step(speed: 1f);
        }
    }
}
