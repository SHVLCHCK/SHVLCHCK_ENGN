// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Racing.ARace;
using Shvlchck.Races;

namespace Shvlchck.Spaces.Tests.Racing;

/// <summary>A whole race of the space Racing with its real data.</summary>
public sealed class RaceTests
{
    private const string Name = "racing/a-race";

    [Fact]
    public void AfterTheCountdownTheKeysDriveThePlayersCar()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        RaceSpace space = game.Get<RaceSpace>();
        game.Play("hold move-up for 170 steps");
        Assert.Equal(RaceState.Countdown, space.Race.State);
        Assert.InRange(space.Race.Player.Car.ForwardSpeed, -0.5f, 0.5f);
        game.AssertPlayed("sounds/placeholder_menu-move.wav");

        game.Play("hold move-up for 120 steps");
        Assert.Equal(RaceState.Running, space.Race.State);
        Assert.True(space.Race.Player.Car.ForwardSpeed > 8f);
        game.AssertPlayed("sounds/placeholder_open.wav");
    }

    [Fact]
    public void AKeyBringsTheCarBackOntoTheRoad()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        RaceSpace space = game.Get<RaceSpace>();
        game.Play("wait 200 steps");
        game.PlayUntil("hold move-up and move-right for 1 step", () => !space.Race.Player.PlaceOnRoad.IsOnRoad);
        game.Play("press use\nwait 30 steps");

        Assert.True(space.Race.Player.PlaceOnRoad.IsOnRoad);
        Assert.Equal(1, space.Race.Player.PutBackCount);
    }

    /// <summary>A computer drives the player's car with the easy level, against the others. Whoever wins, the page has all times.</summary>
    [Fact]
    public void ARaceEndsWithItsTimesAndTheNextOneBegins()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name, files);
        RaceSpace space = game.Get<RaceSpace>();
        Race race = space.Race;
        race.IsPlayerDrivenByComputer = true;
        game.PlayUntil("wait 60 steps", () => space.AreResultsOpen, mostTimes: 200);

        Assert.All(race.Racers, racer => Assert.Equal((true, 0), (racer.HasFinished, racer.PutBackCount)));
        Assert.Contains("\"results\": 4", game.GetState().ToJson(), StringComparison.Ordinal);
        Assert.Empty(space.TopText + space.HelpText);
        string expectedLevel = race.GetPlaceOf(race.Player) == 1 ? "medium" : "easy";

        // The lists of the best times come after the list of this race.
        game.Play("press menu-right");
        Assert.Contains("\"results\": 1", game.GetState().ToJson(), StringComparison.Ordinal);
        game.Play("press menu-right");
        Assert.Contains("\"results\": 2", game.GetState().ToJson(), StringComparison.Ordinal);

        game.Play("press menu-select\nwait 2 steps");
        Assert.False(space.AreResultsOpen);
        Assert.NotSame(race, space.Race);
        Assert.Equal((RaceState.Countdown, expectedLevel), (space.Race.State, space.Level));

        using HeadlessGame<SpacesGame> restarted = SpaceGames.Start(Name, files);
        Assert.Contains("\"races\"", restarted.GetState().ToJson(), StringComparison.Ordinal);
    }

    /// <summary>The player stands still. The others finish, and soon after the winner the race is over.</summary>
    [Fact]
    public void ThePlayerCanLose()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        RaceSpace space = game.Get<RaceSpace>();
        game.PlayUntil("wait 60 steps", () => space.AreResultsOpen, mostTimes: 200);

        Assert.Equal((4, false), (space.Race.GetPlaceOf(space.Race.Player), space.Race.Player.HasFinished));
        Assert.Equal("easy", space.Level);
    }
}
