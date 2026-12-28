// 261228_code
// 261228_documentation
using Shvlchck.Figures;
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Games.WellSpoken.Showing;
using Shvlchck.Scenes;
using Shvlchck.Tests.Shared;

namespace Shvlchck.WellSpoken.Tests;

/// <summary>Tests how the stage of the story becomes movement: coming, going, making room, looking and feeling.</summary>
public sealed class StageShowTests
{
    private const int StepsPerSecond = 60;
    private static readonly GameFiles Files = TestFiles.Game;

    [Fact]
    public void PeopleWalkInFromTheNearerSideAndOutAgain()
    {
        StageShow show = new(Files, StepsPerSecond);
        Stage empty = Build(new StageDirection { ChangePlace = "well" });
        show.Jump(empty, default);
        show.Step(empty.After(new StageDirection { Enter = "heroine" }, Files.Cast.ForScenes), default);
        ShownFigure heroine = show.Find("heroine")!;

        Assert.True(heroine.IsFromLeft);
        Assert.InRange(heroine.Presence.Value, 0f, 0.1f);

        Play(show, empty.After(new StageDirection { Enter = "heroine" }, Files.Cast.ForScenes), default, seconds: 3f);
        Assert.Equal(1f, heroine.Presence.Value, tolerance: 0.01f);
        Assert.Equal(Files.Stage.Spots.Left, heroine.Spot.Value, tolerance: 1f);

        show.Step(empty, default);
        Assert.NotNull(show.Find("heroine"));
        Play(show, empty, default, seconds: 4f);
        Assert.Null(show.Find("heroine"));
    }

    [Fact]
    public void AfterAJumpEverybodyIsRightAtOnce()
    {
        Stage stage = Build(
            new StageDirection { ChangePlace = "well" },
            new StageDirection { Enter = "heroine" },
            new StageDirection { Enter = "badger", At = StageSpot.Middle },
            new StageDirection { Who = "badger", Feels = "sad" });
        FigureSpeech speech = new("heroine");
        StageShow walked = new(Files, StepsPerSecond);
        Play(walked, stage, speech, seconds: 8f);
        StageShow jumped = new(Files, StepsPerSecond);

        jumped.Jump(stage, speech);

        Assert.Equal(1f, jumped.PlaceBrightness.Value);

        foreach (ShownFigure figure in jumped.Figures)
        {
            ShownFigure other = walked.Find(figure.Name)!;
            Assert.Equal(1f, figure.Presence.Value);
            Assert.Equal(other.Spot.Value, figure.Spot.Value, tolerance: 1f);
            Assert.Equal(other.Brightness.Value, figure.Brightness.Value, tolerance: 0.01f);
            Assert.Equal(other.Feeling, figure.Feeling);

            foreach (FigureValue value in new[] { FigureValue.BodyTurn, FigureValue.BrowTilt, FigureValue.MouthCurve, FigureValue.LeftArm })
            {
                Assert.InRange(figure.Movement!.GetPicture(value) - other.Movement!.GetPicture(value), -1, 1);
            }
        }
    }

    [Fact]
    public void ListenersLookAtTheSpeakerAndAreALittleDarker()
    {
        Stage stage = Build(
            new StageDirection { ChangePlace = "well" },
            new StageDirection { Enter = "child", At = StageSpot.FarLeft },
            new StageDirection { Enter = "heroine", At = StageSpot.Middle },
            new StageDirection { Enter = "smith", At = StageSpot.FarRight });
        StageShow show = new(Files, StepsPerSecond);
        show.Jump(stage, new FigureSpeech("smith"));
        ShownFigure heroine = show.Find("heroine")!;
        int middle = heroine.Movement!.GetPictureCount(FigureValue.HeadTurn) / 2;
        Assert.InRange(heroine.Movement.GetPicture(FigureValue.HeadTurn), middle + 1, int.MaxValue);
        Assert.Equal(Files.Stage.BrightnessOfListeners, heroine.Brightness.Value);
        Assert.Equal(1f, show.Find("smith")!.Brightness.Value);

        Play(show, stage, new FigureSpeech("child"), seconds: 2f);

        Assert.InRange(heroine.Movement.GetPicture(FigureValue.HeadTurn), 0, middle - 1);
        Assert.Equal(1f, show.Find("child")!.Brightness.Value, tolerance: 0.01f);

        // Nobody is dark while the story only tells something.
        Play(show, stage, default, seconds: 2f);
        Assert.All(show.Figures, figure => Assert.Equal(1f, figure.Brightness.Value, tolerance: 0.01f));
    }

    [Fact]
    public void ADirectionToLookCountsMoreThanTheSpeaker()
    {
        Stage stage = Build(
            new StageDirection { ChangePlace = "well" },
            new StageDirection { Enter = "child", At = StageSpot.FarLeft },
            new StageDirection { Enter = "heroine", At = StageSpot.Middle },
            new StageDirection { Enter = "smith", At = StageSpot.FarRight },
            new StageDirection { Who = "heroine", LookAt = "child" });
        StageShow show = new(Files, StepsPerSecond);

        show.Jump(stage, new FigureSpeech("smith"));

        FigureMovement heroine = show.Find("heroine")!.Movement!;
        Assert.InRange(heroine.GetPicture(FigureValue.HeadTurn), 0, (heroine.GetPictureCount(FigureValue.HeadTurn) / 2) - 1);
    }

    /// <summary>The fullest stage of the story. Everybody can be seen, and the giant badger stands in the middle.</summary>
    [Fact]
    public void FivePeopleMakeRoomForEachOther()
    {
        Stage stage = Build(
            new StageDirection { ChangePlace = "well" },
            new StageDirection { Enter = "heroine" },
            new StageDirection { Enter = "beekeeper" },
            new StageDirection { Enter = "child" },
            new StageDirection { Enter = "baker", At = StageSpot.FarRight },
            new StageDirection { Enter = "badger", At = StageSpot.Middle });
        StageShow show = new(Files, StepsPerSecond);

        show.Jump(stage, default);

        ShownFigure[] row = [.. show.Figures.OrderBy(figure => figure.Spot.Value)];
        Assert.Equal(["child", "heroine", "badger", "beekeeper", "baker"], row.Select(figure => figure.Name));
        Assert.All(row.Zip(row.Skip(1)), pair => Assert.InRange(pair.Second.Spot.Value - pair.First.Spot.Value, 100f, 400f));
        Assert.All(row, figure => Assert.InRange(figure.Spot.Value, 80f, Files.Stage.DesignWidth - 80f));
        Assert.Equal("badger", show.Figures[0].Name);
    }

    [Fact]
    public void AFeelingStaysForAMomentAfterItsLine()
    {
        Stage calm = Build(new StageDirection { ChangePlace = "well" }, new StageDirection { Enter = "heroine" });
        Stage sad = calm.After(new StageDirection { Who = "heroine", Feels = "sad" }, Files.Cast.ForScenes);
        StageShow show = new(Files, StepsPerSecond);
        show.Jump(sad, default);

        Play(show, calm, default, Files.Movement.Speaking.SecondsOfFeeling / 2f);
        Assert.Equal("sad", show.Find("heroine")!.Feeling);
        Play(show, calm, default, Files.Movement.Speaking.SecondsOfFeeling);
        Assert.Null(show.Find("heroine")!.Feeling);
    }

    /// <summary>The face can say something else than the voice.</summary>
    [Fact]
    public void ADirectionForTheFaceCountsMoreThanTheFeelingOfTheVoice()
    {
        Stage stageOfNextLine = Build(new StageDirection { ChangePlace = "well" }, new StageDirection { Enter = "badger" });
        Stage stage = stageOfNextLine.After(new StageDirection { Who = "badger", Feels = "touched" }, Files.Cast.ForScenes);
        StageShow show = new(Files, StepsPerSecond);

        show.Jump(stage, new FigureSpeech("badger", "proud"));
        Assert.Equal("touched", show.Find("badger")!.Feeling);
        show.Jump(stageOfNextLine, new FigureSpeech("badger", "proud"));
        Assert.Equal("proud", show.Find("badger")!.Feeling);
    }

    [Fact]
    public void ShowingTheStageMakesNoGarbage()
    {
        Stage stage = Build(
            new StageDirection { ChangePlace = "well" },
            new StageDirection { Enter = "heroine" },
            new StageDirection { Enter = "badger", At = StageSpot.Middle },
            new StageDirection { Enter = "well digger" },
            new StageDirection { Who = "badger", LookAt = "heroine" });
        StageShow show = new(Files, StepsPerSecond);
        show.Jump(stage, default);

        GarbageCheck.AssertMakesNone(() =>
        {
            Play(show, stage, new FigureSpeech("badger", "sad", 0.5f), seconds: 2f);
            Play(show, stage, default, seconds: 2f);
        });
    }

    private static Stage Build(params StageDirection[] directions)
    {
        return directions.Aggregate(Stage.Empty, (stage, direction) => stage.After(direction, Files.Cast.ForScenes));
    }

    private static void Play(StageShow show, Stage stage, in FigureSpeech speech, float seconds)
    {
        for (int step = 0; step < seconds * StepsPerSecond; step++)
        {
            show.Step(stage, speech);
        }
    }
}
