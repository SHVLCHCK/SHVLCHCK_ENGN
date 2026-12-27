// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Roadworks;
using Shvlchck.Games.Roadworks.Drawing;
using Shvlchck.Games.Roadworks.Driving;
using Shvlchck.Games.Roadworks.Racing;
using Shvlchck.Games.Roadworks.Tracks;
using Shvlchck.Roadworks.Tests.Tracks;

namespace Shvlchck.Roadworks.Tests.Racing;

/// <summary>Plays races through the keys, the menus and the screen of the real game.</summary>
public sealed class RacingGameTests
{
    [Fact]
    public void ARaceStartsWithACountdown()
    {
        using HeadlessGame<RoadworksGame> game = HeadlessGame.Start(start => new RoadworksGame(start));
        MenuScripts.GoToRace(game);
        Race race = game.Game.Drive.Race!;
        Vector3 start = game.Game.Drive.Car.Body.Position;
        Assert.Equal("3", RaceHud.GetCountdownText(TestFiles.Game.Hud, race));

        // Neither the throttle nor the key for being put back does anything yet.
        game.Play("hold throttle for 150 steps\npress put-back");
        Assert.Equal("1", RaceHud.GetCountdownText(TestFiles.Game.Hud, race));
        Assert.Equal(0, game.Game.Drive.PutBackCount);
        Assert.All(race.Racers, racer => Assert.True(MathF.Abs(racer.Car.ForwardSpeed) < 0.1f));
        Assert.True(Vector3.Distance(start, game.Game.Drive.Car.Body.Position) < 0.2f);

        game.Play("hold throttle for 60 steps");
        Assert.Equal("Go", RaceHud.GetCountdownText(TestFiles.Game.Hud, race));
        Assert.True(game.Game.Drive.Car.ForwardSpeed > 3f);

        game.Play("wait 60 steps");
        Assert.Null(RaceHud.GetCountdownText(TestFiles.Game.Hud, race));
        Assert.All(race.Racers.Skip(1), racer => Assert.True(racer.Car.ForwardSpeed > 3f));
    }

    [Fact]
    public void ARaceOnAnotherTrackCanBeChosenAndStartedAgain()
    {
        using HeadlessGame<RoadworksGame> game = HeadlessGame.Start(start => new RoadworksGame(start));

        game.Play(MenuScripts.OpenRaceTracks);
        Assert.Equal(GameScreen.RaceTracks, game.Game.Flow.Screen);

        // The three tracks and the way back, but no test area.
        Assert.Equal(4, game.Game.Flow.Menu!.Screen.Items.Count);
        game.Play("press menu-down\npress menu-select\nwait 300 steps");
        Race race = game.Game.Drive.Race!;
        Assert.Equal(TestFiles.Game.Tracks[1].FileName, ((Track)game.Game.Drive.Place).FileName);
        Assert.True(race.HasStarted);

        game.Play("press pause\npress menu-down\npress menu-down\npress menu-select");
        Assert.NotSame(race, game.Game.Drive.Race);
        Assert.False(game.Game.Drive.Race!.HasStarted);
        Assert.Equal(4, game.Game.Drive.Race.GetPlaceOf(game.Game.Drive.Race.Player));
    }

    /// <summary>A race of one lap, driven through the keys: the list at the end, the best lap, and the next race.</summary>
    [Fact]
    public void AFinishedRaceShowsTheResultsAndEnterStartsTheNextOne()
    {
        using TemporaryGameFolder folder = new();
        folder.Replace("race.json", "\"laps\": 3", "\"laps\": 1");
        using GameData data = GameData.OpenFolder(folder.Path);
        using HeadlessGame<RoadworksGame> game = HeadlessGame.Start(start => new RoadworksGame(start), data: data);
        MenuScripts.GoToRace(game);
        Race race = game.Game.Drive.Race!;
        AutoDriver driver = new((Track)game.Game.Drive.Place, game.Game.Drive.Car);

        for (int step = 0; step < 60 * 120 && !race.Player.HasFinished; step++)
        {
            game.Play(AutoDriver.WriteScript(driver.Decide()));
        }

        double seconds = race.Player.FinishSeconds!.Value;
        ResultRow own = ResultRow.CreateAll(TestFiles.Game.Menus.ResultList, race).Single(line => line.IsPlayer);
        Assert.Equal(GameScreen.Results, game.Game.Flow.Screen);
        Assert.Equal(seconds, game.Game.Flow.BestTimes.GetRace(TestFiles.Game.Tracks[0].FileName, laps: 1));
        Assert.Contains(ClockText.Format(seconds), game.Game.Flow.GetNote(), StringComparison.Ordinal);
        Assert.Equal(ClockText.Format(seconds), own.Time);
        Assert.Equal($"{race.GetPlaceOf(race.Player)}  You", own.Name);

        // The race is a little longer than its only lap, because the cars start behind the line.
        double? best = game.Game.Flow.BestTimes.GetLap(TestFiles.Game.Tracks[0].FileName);
        Assert.InRange(seconds - best!.Value, 0.5, 6.0);
        Assert.Contains("\"finishSeconds\": ", game.GetState().ToJson(), StringComparison.Ordinal);

        // The computer drives on, and the player's pedals do nothing.
        game.Play("hold brake for 120 steps");
        Assert.True(game.Game.Drive.Car.ForwardSpeed > 5f);

        game.Play("press menu-select");
        Assert.NotSame(race, game.Game.Drive.Race);
        Assert.False(game.Game.Drive.Race!.HasStarted);
    }

    /// <summary>What a player does on an ordinary evening: start, race, go back to the title, and race again in another color.</summary>
    [Fact]
    public void APlayerCanStartRaceQuitAndRaceAgain()
    {
        using HeadlessGame<RoadworksGame> game = HeadlessGame.Start(start => new RoadworksGame(start));
        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);
        Assert.Null(game.Game.Drive.Race);
        Vector3 parked = game.Game.Drive.Car.Body.Position;

        MenuScripts.GoToRace(game);
        game.Play("hold throttle for 400 steps");
        Race first = game.Game.Drive.Race!;
        Assert.True(first.HasStarted);

        game.Play(MenuScripts.GoToTitle + "\nwait 5 steps");
        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);
        Assert.Null(game.Game.Drive.Race);
        Assert.Equal(parked, game.Game.Drive.Car.Body.Position);

        // The third color is that of the second driver, who gets another one.
        game.Play(MenuScripts.OpenColors + "\npress menu-down\npress menu-down\npress menu-select\npress menu-up\npress menu-up");
        MenuScripts.GoToRace(game);
        Race second = game.Game.Drive.Race!;
        Assert.NotSame(first, second);
        Assert.False(second.HasStarted);
        Assert.Equal(TestFiles.Game.Colors.Colors[2].Color, second.Player.Color);
        Assert.Equal(second.Racers.Count, second.Racers.Select(racer => racer.Color).Distinct().Count());

        game.Play("hold throttle for 400 steps");
        Assert.True(second.HasStarted);
        Assert.False(game.IsClosed);
    }

    [Fact]
    public void NewNumbersOfTheDriversCountAtOnceAndNewDriversStartTheRaceAgain()
    {
        using TemporaryGameFolder folder = new();
        using GameData data = GameData.OpenFolder(folder.Path);
        using HeadlessGame<RoadworksGame> game = HeadlessGame.Start(start => new RoadworksGame(start), data: data);
        MenuScripts.GoToRace(game);
        game.Play("wait 600 steps");
        Race before = game.Game.Drive.Race!;
        Vector3[] places = [.. before.Racers.Select(racer => racer.Car.Body.Position)];

        folder.Replace("drivers.json", "\"topSpeed\": 42", "\"topSpeed\": 12");
        game.Play("hold read-data-again for 1 step");
        Race after = game.Game.Drive.Race!;
        Assert.NotSame(before, after);
        Assert.Equal(before.Order.Select(racer => racer.Name), after.Order.Select(racer => racer.Name));
        Assert.All(after.Racers.Zip(places), pair => Assert.True(Vector3.Distance(pair.First.Car.Body.Position, pair.Second) < 1.5f));
        game.Play("wait 300 steps");
        Assert.InRange(after.Racers.Single(racer => racer.Name == "Hazel").Car.ForwardSpeed, 5f, 13f);

        folder.Replace("drivers.json", "\"Hazel\"", "\"Holly\"");
        game.Play("hold read-data-again for 1 step");
        Assert.False(game.Game.Drive.Race!.HasStarted);
    }

    [Fact]
    public void ThePlaceAndTheLapAreOnTheScreen()
    {
        RaceLab lab = new(TestFiles.Game.Tracks[0].FileName);

        Assert.Equal("Place 4 of 4", RaceHud.GetPlaceText(TestFiles.Game.Hud, lab.Race));
        Assert.Equal("Lap 1 of 3", RaceHud.GetLapText(TestFiles.Game.Hud, lab.Race));
        Assert.All(
            ResultRow.CreateAll(TestFiles.Game.Menus.ResultList, lab.Race), line => Assert.Equal("Still driving", line.Time));
    }
}
