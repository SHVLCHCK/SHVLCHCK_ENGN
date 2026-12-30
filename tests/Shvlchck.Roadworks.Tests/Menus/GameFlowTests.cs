// 261230_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.Roadworks;
using Shvlchck.Games.Roadworks.Colors;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Tracks;
using Shvlchck.Menus;

namespace Shvlchck.Roadworks.Tests.Menus;

/// <summary>Goes through the menus without a game, a window or a car.</summary>
public sealed class GameFlowTests
{
    private const float StepSeconds = 1f / 60f;

    private static readonly MenuInput Select = new() { IsSelectPressed = true };
    private static readonly MenuInput Down = new() { IsDownPressed = true };
    private static readonly MenuInput Back = new() { IsBackPressed = true };

    /// <summary>The Escape key is for going back and also for the pause.</summary>
    private static readonly MenuInput Escape = new() { IsBackPressed = true, IsPausePressed = true };

    /// <summary>The Start button of a gamepad is for the pause and also for choosing.</summary>
    private static readonly MenuInput StartButton = new() { IsPausePressed = true, IsSelectPressed = true };

    private readonly GameFlow flow = Create(PlayerFiles.InMemory());

    [Fact]
    public void TheGameStartsWithTheTitleAndNoDrive()
    {
        Assert.Equal(GameScreen.Title, flow.Screen);
        Assert.False(flow.HasDrive);

        // The title is the first screen, so there is nothing to go back to.
        Assert.False(Step(Escape));
        Assert.Equal(GameScreen.Title, flow.Screen);
        Assert.False(flow.HasChosenInMenu);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ATrackIsChosenAfterTheKindOfDrive(bool isRace)
    {
        Choose(isRace ? MenuAction.Race : MenuAction.TimeTrial);
        Assert.Equal(isRace ? GameScreen.RaceTracks : GameScreen.TimeTrialTracks, flow.Screen);

        Step(Down);
        Step(Select);

        Assert.Equal((GameScreen.Driving, 1, isRace), (flow.Screen, flow.PlaceIndex, flow.IsRace));
        Assert.True(flow.HasDrive);
        Assert.True(flow.IsNewDriveRequested);
        Assert.True(Step(default));
        Assert.False(flow.IsNewDriveRequested);
    }

    [Fact]
    public void TheStartButtonOfAGamepadChoosesAndPausesAndGoesOn()
    {
        Step(StartButton);
        Assert.Equal(GameScreen.RaceTracks, flow.Screen);
        Step(StartButton);
        Assert.Equal(GameScreen.Driving, flow.Screen);
        Step(StartButton);
        Assert.Equal(GameScreen.Paused, flow.Screen);
        Step(StartButton);
        Assert.Equal(GameScreen.Driving, flow.Screen);
    }

    [Fact]
    public void TheSettingsGoBackToWhereTheyWereOpened()
    {
        Choose(MenuAction.Settings);
        Step(Back);
        Assert.Equal(GameScreen.Title, flow.Screen);
        Assert.Equal(MenuAction.Settings, flow.Menu!.SelectedItem.Action);

        StartFirstTrack(MenuAction.Race);
        Step(Escape);
        Choose(MenuAction.Settings);
        Step(Escape);
        Assert.Equal(GameScreen.Paused, flow.Screen);
        Assert.Equal(MenuAction.Settings, flow.Menu!.SelectedItem.Action);
        Assert.True(flow.HasDrive);
    }

    [Fact]
    public void AnotherTrackIsForTheSameKindOfDrive()
    {
        StartFirstTrack(MenuAction.TimeTrial);
        Step(Escape);
        Choose(MenuAction.OtherTrack);
        Assert.Equal(GameScreen.TimeTrialTracks, flow.Screen);

        Step(Back);
        Assert.Equal(GameScreen.Paused, flow.Screen);
    }

    [Fact]
    public void ThePauseMenuLeadsToTheTitleAndEndsTheDrive()
    {
        StartFirstTrack(MenuAction.Race);
        Step(Escape);
        Choose(MenuAction.Title);

        Assert.Equal(GameScreen.Title, flow.Screen);
        Assert.False(flow.HasDrive);
        Assert.True(flow.IsNewDriveRequested);
    }

    /// <summary>The gray test area is no place for a title.</summary>
    [Fact]
    public void AfterTheTestAreaTheTitleShowsTheFirstTrack()
    {
        int trackCount = TestFiles.Game.Tracks.Count;
        Choose(MenuAction.TimeTrial);
        flow.Menu!.Select(trackCount);
        Step(Select);
        Assert.Equal(trackCount, flow.PlaceIndex);

        Step(Escape);
        Choose(MenuAction.Title);
        Assert.Equal(0, flow.PlaceIndex);
    }

    /// <summary>The player is still steering at the finish, so the menu waits. The cars go on behind it.</summary>
    [Fact]
    public void TheResultsWaitForAMomentAndThenStartTheRaceAgain()
    {
        StartFirstTrack(MenuAction.Race);
        flow.ShowResults(place: 1, isNewBest: false);
        Assert.Equal(TestFiles.Game.Menus.ResultList.Won, flow.Menu!.Screen.Heading);

        Assert.True(Step(Select));
        Assert.Equal(GameScreen.Results, flow.Screen);

        for (float waited = 0f; waited < TestFiles.Game.Menus.ResultList.SecondsBeforeMenu; waited += StepSeconds)
        {
            Assert.True(Step(default));
        }

        Assert.False(Step(Select));
        Assert.Equal(GameScreen.Driving, flow.Screen);
        Assert.True(flow.IsStartAgainRequested);
    }

    [Fact]
    public void TheResultsSayThePlaceAndTheBestRace()
    {
        StartFirstTrack(MenuAction.Race);
        TrackEntry track = TestFiles.Game.Tracks[0];
        flow.BestTimes.OfferRace(track.FileName, TestFiles.Game.Race.Laps, 200.5);

        flow.ShowResults(place: 3, isNewBest: false);
        Assert.Equal("You are number 3", flow.Menu!.Screen.Heading);
        Assert.Equal("Your best race here: 3:20.50", flow.GetNote());

        flow.ShowResults(place: 3, isNewBest: true);
        Assert.Equal("Your new best race here: 3:20.50", flow.GetNote());
    }

    /// <summary>After its files changed, a race can start over. Then its results are gone, also below another menu.</summary>
    [Fact]
    public void ResultsOfARaceThatIsGoneAreLeft()
    {
        StartFirstTrack(MenuAction.Race);
        flow.ShowResults(place: 2, isNewBest: false);
        flow.LeaveResults();
        Assert.Equal(GameScreen.Driving, flow.Screen);

        flow.ShowResults(place: 2, isNewBest: false);
        Step(default, TestFiles.Game.Menus.ResultList.SecondsBeforeMenu);
        Choose(MenuAction.OtherTrack);
        flow.LeaveResults();
        Step(Back);
        Assert.Equal(GameScreen.Driving, flow.Screen);
    }

    [Fact]
    public void BothBestTimesStandBesideATrack()
    {
        TrackEntry track = TestFiles.Game.Tracks[0];
        flow.BestTimes.OfferLap(track.FileName, 61.25);
        flow.BestTimes.OfferRace(track.FileName, TestFiles.Game.Race.Laps, 190.0);

        Choose(MenuAction.Race);

        Assert.Equal((track.File.Name, "1:01.25"), (flow.Menu!.Screen.Items[0].Text, flow.Menu.Screen.Items[0].Value));
        Assert.Equal("3:10.00", flow.GetBestRaceText(0));
        Assert.Equal(TestFiles.Game.Menus.BestTimes.None, flow.GetBestRaceText(1));
        Assert.Null(flow.GetBestRaceText(TestFiles.Game.Tracks.Count));
    }

    [Fact]
    public void AColorIsShownWhileItIsSelectedAndKeptWhenItIsChosen()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        GameFlow first = Create(files);
        first.Menu!.Select(first.Menu.Screen.Items.Index().First(item => item.Item.Action == MenuAction.Colors).Index);
        first.Step(Select, StepSeconds);

        first.Step(Down, StepSeconds);
        first.Step(Down, StepSeconds);
        Assert.Equal(2, first.ShownColorIndex);
        Assert.Equal(0, first.Color.Index);
        first.Step(Back, StepSeconds);
        Assert.Equal(0, first.ShownColorIndex);

        first.Step(Select, StepSeconds);
        first.Step(Down, StepSeconds);
        first.Step(Select, StepSeconds);
        Assert.Equal(GameScreen.Title, first.Screen);
        Assert.Equal(1, first.ShownColorIndex);
        Assert.Equal(1, Create(files).Color.Index);
    }

    [Fact]
    public void AMenuTellsWhenItNeedsASound()
    {
        Step(Down);
        Assert.Equal((true, false), (flow.HasMovedInMenu, flow.HasChosenInMenu));
        Step(Select);
        Assert.Equal((false, true), (flow.HasMovedInMenu, flow.HasChosenInMenu));
        Step(default);
        Assert.Equal((false, false), (flow.HasMovedInMenu, flow.HasChosenInMenu));

        Step(Select);
        Step(new MenuInput { WasFocusLost = true });
        Assert.Equal(GameScreen.Paused, flow.Screen);
        Assert.False(flow.HasChosenInMenu);
    }

    private static GameFlow Create(PlayerFiles playerFiles)
    {
        SafePlayerFiles files = new(playerFiles);
        using GameData data = GameData.OpenFolder(TestFiles.GameFolder);
        PlayerSettings settings = new() { MusicVolume = 60, EffectsVolume = 80, IsFullScreen = false };
        return new GameFlow(
            TestFiles.Game, new SettingsKeeper(files, settings), new BestTimes(data, files), new PlayerColor(files, TestFiles.Game.Colors.Colors));
    }

    private bool Step(in MenuInput input, float seconds = StepSeconds)
    {
        return flow.Step(input, seconds);
    }

    private void Choose(MenuAction action)
    {
        flow.Menu!.Select(flow.Menu.Screen.Items.Index().First(item => item.Item.Action == action).Index);
        Step(Select);
    }

    private void StartFirstTrack(MenuAction action)
    {
        Choose(action);
        Step(Select);
        Assert.Equal(GameScreen.Driving, flow.Screen);
    }
}
