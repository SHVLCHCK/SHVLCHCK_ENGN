// 270101_code
// 270101_documentation
using System.Text.Json.Nodes;
using Shvlchck.Cars;
using Shvlchck.Core;
using Shvlchck.Courses;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Races;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Plays the examples of the guide for races, and for the clock that other games can use too.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class RaceGameTests : IDisposable
{
    private const float StepSeconds = 1f / 60f;

    private readonly GuideGameData folder = new("drive-game");

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void AfterTheCountdownEverybodyDrives()
    {
        using HeadlessGame<RaceGame> game = Start();
        game.Play("hold move-up for 120 steps");
        Assert.Equal("Countdown", ReadRace(game)["state"]!.GetValue<string>());

        game.Play("hold move-up for 120 steps\npress put-back");

        JsonNode state = JsonNode.Parse(game.GetState().ToJson())!;
        Assert.Equal("Running", ReadRace(game)["state"]!.GetValue<string>());
        Assert.Equal(1, state["putBack"]!.GetValue<int>());
    }

    /// <summary>A computer drives the player's car too, so that a test can finish a whole race.</summary>
    [Fact]
    public void ARaceHasAWinner()
    {
        Race race = CreateWorld().Race;
        race.IsPlayerDrivenByComputer = true;

        for (int step = 0; step < 60 * 180 && race.State != RaceState.Over; step++)
        {
            race.Step(default, StepSeconds);
        }

        Assert.Equal(RaceState.Over, race.State);
        Assert.Equal(2, race.Order[0].Laps.Clock.LapTimes.Count);
        Assert.NotNull(race.Order[0].FinishSeconds);
    }

    [Fact]
    public void TheRaceLooksLikeTheSavedPicture()
    {
        Image picture = SavedPicture.Draw(() =>
        {
            using HeadlessGame<RaceGame> game = Start(canTakeScreenshots: true);
            game.Play("wait 190 steps\nhold move-up for 100 steps");
            return game.TakeScreenshot();
        });

        SavedPicture.AssertLooksLike("Race.png", picture);
    }

    [Fact]
    public void ARunnerWhoFallsGoesBackToTheLastFlag()
    {
        CaveRun run = new(10f, 20f, 30f);

        for (int step = 0; step < 150; step++)
        {
            run.Step(speed: 10f, StepSeconds);
        }

        run.Fall();

        Assert.Equal(20f, run.Runner);
        Assert.Equal(1, run.Clock.ReturnCount);
        Assert.Equal(CourseState.Running, run.Clock.State);
    }

    [Fact]
    public void TheLastFlagIsTheExitAndTheTimeCanRunOut()
    {
        CaveRun fast = new(10f, 20f, 30f);
        CaveRun slow = new(10f, 20f, 30f);

        for (int step = 0; step < 60 * 61; step++)
        {
            fast.Step(speed: 10f, StepSeconds);
            slow.Step(speed: 0.1f, StepSeconds);
        }

        Assert.Equal(CourseState.Finished, fast.Clock.State);
        Assert.InRange(fast.Clock.FinishSeconds!.Value, 2.9, 3.0);
        Assert.Equal(CourseState.TimeIsUp, slow.Clock.State);
    }

    private RaceWorld CreateWorld()
    {
        DriveFile drive = DriveFile.Load(folder.Data);
        RaceTrackFile file = RaceTrackFile.Load(folder.Data, drive.Road, [.. drive.Surfaces.Keys]);
        RaceSettings settings = RaceSettings.Load(folder.Data, "race.json");
        return new RaceWorld(drive, file, settings, "hard", CarSettings.Load(folder.Data, "car.json"), new RandomNumbers(1));
    }

    private HeadlessGame<RaceGame> Start(bool canTakeScreenshots = false)
    {
        return HeadlessGame.Start(start => new RaceGame(start), canTakeScreenshots: canTakeScreenshots, data: folder.Data);
    }

    private static JsonNode ReadRace(HeadlessGame<RaceGame> game)
    {
        return JsonNode.Parse(game.GetState().ToJson())!["race"]!;
    }
}
