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

/// <summary>What floats on the sea and on the river: balls that somebody throws in, a buoy, a boat and logs.</summary>
public sealed class FloatingTests : IDisposable
{
    private const string Folder = "effects/water/";
    private const int StepsPerSecond = 60;

    private readonly HeadlessGame<EffectsEditor> editor =
        HeadlessGame.Start(start => new EffectsEditor(start), screenSize: new ScreenSize(1440, 860));

    private readonly EditorHand hand;

    public FloatingTests()
    {
        hand = new EditorHand(editor);
        hand.Play("wait 2 steps");
    }

    private EffectStage Stage => editor.Game.EffectPage.Stage;

    private FloatingThings Things => Stage.FloatingThings!;

    private Vector2 MiddleOfView
    {
        get
        {
            ScreenArea view = editor.Game.EffectPage.ViewArea;
            return new Vector2(view.Left + (view.Width / 2f), view.Top + (view.Height * 0.62f));
        }
    }

    public void Dispose()
    {
        editor.Dispose();
    }

    [Theory]
    [InlineData("gentle-sea")]
    [InlineData("stormy-sea")]
    [InlineData("quiet-river")]
    public void AClickDropsABallThatFloatsAndMakesARing(string name)
    {
        Open(name);
        Assert.True(Stage.HasBalls);

        hand.ClickAt(MiddleOfView);
        Assert.Equal(1, Things.BallCount);

        Step(seconds: 1.5f);
        Assert.True(Stage.HasRings);
        Step(seconds: 3f);
        Vector3 ball = Things.Places.Last();
        float water = Stage.FindWater(new Vector2(ball.X, ball.Z))!.Value.Height;

        // It swims high, because it is light.
        Assert.InRange(ball.Y - water, -FloatingShapes.BallRadius, FloatingShapes.BallRadius * 1.5f);
    }

    [Theory]
    [InlineData("mountain-lake")]
    [InlineData("swimming-pool")]
    [InlineData("puddle")]
    public void NothingFloatsInTheOtherPlaces(string name)
    {
        Open(name);

        Assert.False(Stage.HasBalls);
        Assert.Null(Stage.FloatingThings);
    }

    [Fact]
    public void AfterTheLastBallTheOldestOneIsThrownAgain()
    {
        Open("gentle-sea");
        int others = Things.Places.Count();

        for (int ball = 0; ball < FloatingThings.MostBalls + 3; ball++)
        {
            Assert.True(Stage.TouchWaterInMiddle());
            Step(seconds: 0.2f);
        }

        Assert.Equal(FloatingThings.MostBalls, Things.BallCount);
        Assert.Equal(others + FloatingThings.MostBalls, Things.Places.Count());
    }

    [Fact]
    public void AStormThrowsNothingOutOfTheWorldOrUnderIt()
    {
        const float FarthestWithAnchor = 9f;
        Open("stormy-sea");
        Vector3[] start = [.. Things.Places];

        for (int second = 0; second < 90; second++)
        {
            Step(seconds: 1f);
            Vector3[] now = [.. Things.Places];

            for (int index = 0; index < now.Length; index++)
            {
                float water = Stage.FindWater(new Vector2(now[index].X, now[index].Z))!.Value.Height;
                Assert.InRange(now[index].Y - water, -2f, 2f);
                Assert.True(Vector2.Distance(new Vector2(now[index].X, now[index].Z), new Vector2(start[index].X, start[index].Z)) < FarthestWithAnchor);
            }
        }
    }

    [Theory]
    [InlineData("quiet-river", 150f)]
    [InlineData("rapids", 60f)]
    public void TheRiverCarriesEveryLogAwayAndBringsNewOnes(string name, float seconds)
    {
        const float Farther = 12f;
        Open(name);
        Vector3[] before = [.. Things.Places];
        bool[] cameAgain = new bool[before.Length];

        for (float second = 0f; second < seconds; second++)
        {
            Step(seconds: 1f);
            Vector3[] now = [.. Things.Places];

            for (int index = 0; index < now.Length; index++)
            {
                cameAgain[index] |= Vector3.Distance(now[index], before[index]) > Farther * 2f;
                Assert.True(now[index].Y > -2f, $"Log {index} fell out of the world.");
            }

            before = now;
        }

        Assert.True(cameAgain.Count(came => came) >= before.Length - 1, $"Only {cameAgain.Count(came => came)} of {before.Length} logs came to the end.");
    }

    [Fact]
    public void TheSameClicksGiveTheSamePicture()
    {
        Vector3[] first = Play();
        Vector3[] second = Play();

        Assert.Equal(first, second);

        Vector3[] Play()
        {
            Open("mountain-lake");
            Open("rapids");
            Stage.TouchWaterInMiddle();
            Step(seconds: 6f);
            return [.. Things.Places];
        }
    }

    [Fact]
    public void ASliderLeavesTheBallsAndPlayingAgainTakesThemAway()
    {
        Open("gentle-sea");
        Stage.TouchWaterInMiddle();
        Step(seconds: 1f);
        Vector3 before = Things.Places.Last();

        hand.Document.History.Change("Wave height", EffectEdits.SetControl(hand.Document.History.Current, 0, 1.1f));
        editor.Play("wait 2 steps");
        Assert.Equal(1, Things.BallCount);
        Assert.True(Vector3.Distance(before, Things.Places.Last()) < 0.6f);

        Stage.Restart();
        Assert.Equal(0, Things.BallCount);
    }

    [Theory]
    [InlineData("small-splash")]
    [InlineData("large-splash")]
    public void ASplashBeginsWithARingOnTheWater(string name)
    {
        Open(name);
        Stage.Restart();

        Assert.True(Stage.HasRings);
    }

    [Fact]
    public void EverythingThatFloatsIsClosedAndLooksOutward()
    {
        FloatingPlan[] plans = [FloatingShapes.CreateBall(), FloatingShapes.CreateLog(1.6f, 0.14f, new RandomNumbers(1)), FloatingShapes.CreateBuoy(), FloatingShapes.CreateBoat()];

        // The volume of a closed shape is above 0 only when its front sides look out.
        Assert.All(plans, plan => Assert.True(MeasureVolume(plan.Mesh) > 0.01f));
        Assert.Equal(4f / 3f * MathF.PI * MathF.Pow(FloatingShapes.BallRadius, 3f), MeasureVolume(plans[0].Mesh), 0.004f);
    }

    private static float MeasureVolume(MeshData mesh)
    {
        float volume = 0f;

        for (int corner = 0; corner < mesh.Indices.Length; corner += 3)
        {
            volume += Vector3.Dot(FindCorner(corner), Vector3.Cross(FindCorner(corner + 1), FindCorner(corner + 2))) / 6f;
        }

        return volume;

        Vector3 FindCorner(int index) => mesh.Vertices[mesh.Indices[index]].Position;
    }

    private void Step(float seconds)
    {
        for (int step = 0; step < seconds * StepsPerSecond; step++)
        {
            Stage.Step(speed: 1f);
        }
    }

    private void Open(string name)
    {
        editor.Game.Open(editor.Game.Library.Find($"{Folder}{name}.json")!);
        editor.Play("wait 3 steps");
    }
}
