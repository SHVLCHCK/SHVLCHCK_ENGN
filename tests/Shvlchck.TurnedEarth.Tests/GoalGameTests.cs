// 261227_code
// 261227_documentation
using System.Text.Json;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.TurnedEarth;
using Shvlchck.Games.TurnedEarth.Commanding;
using Shvlchck.Games.TurnedEarth.Drawing;
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Opponent;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.TurnedEarth.Tests;

/// <summary>Plays battles with goals: what the player reads, going on to the next battle, changing the level and the mound.</summary>
public sealed class GoalGameTests
{
    private const string Small = "battles/small.json";

    /// <summary>The smith stands beside the only raider, and a mound waits to move away.</summary>
    private const string SmallBattle =
        """
        {
          "formatVersion": 2,
          "title": "Small",
          "hidesAreas": false,
          "goal": { "kind": "driveOffRaiders", "lastRound": 3, "text": "Drive them off.", "wonText": "The mound goes." },
          "moundLeaves": { "fromLine": 1, "fromCharacter": 1, "toLine": 1, "toCharacter": 5, "seconds": 1 },
          "legend": {
            ".": { "ground": "grass" },
            "H": { "ground": "grass", "piece": "heroine", "side": "villagers" },
            "S": { "ground": "grass", "piece": "smith", "side": "villagers" },
            "r": { "ground": "grass", "piece": "rat", "side": "raiders" }
          },
          "rows": [ ".....", "HSr.." ]
        }
        """;

    [Fact]
    public void TheMenuGoesThroughTheThreeBattlesAndBackToTheFirst()
    {
        using HeadlessGame<TurnedEarthGame> game = HeadlessGame.Start(start => new TurnedEarthGame(start));
        List<string> titles = [game.Game.Flow.BattleTitle];

        for (int count = 0; count < 3; count++)
        {
            GoToNextBattle(game);
            titles.Add(game.Game.Flow.BattleTitle);
        }

        Assert.Equal(["The orchard", "The mill", "The burrow", "The orchard"], titles);
    }

    [Fact]
    public void ALevelChosenBeforeAnybodyActsChangesWhoComes()
    {
        using HeadlessGame<TurnedEarthGame> game = HeadlessGame.Start(start => new TurnedEarthGame(start));
        int onNormal = CountRaiders(game);

        game.Play("press pause\npress menu-down\npress menu-down\npress menu-select\npress pause\nwait 1 step");

        Assert.Equal(ComputerLevel.Hard, game.Game.Desk.Level);
        Assert.True(CountRaiders(game) > onNormal);
    }

    [Fact]
    public void ALevelChosenInTheMiddleChangesWhoComesWhenTheBattleBeginsAgain()
    {
        using HeadlessGame<TurnedEarthGame> game = HeadlessGame.Start(start => new TurnedEarthGame(start));
        int onNormal = CountRaiders(game);
        game.Play("press next\npress finish");

        game.Play("press pause\npress menu-down\npress menu-down\npress menu-select\npress pause\nwait 1 step");

        Assert.Equal(onNormal, CountRaiders(game));
        Assert.Equal(TestFiles.Game.Menus.LevelAfterBeginning, game.Game.Notice?.Text);

        game.Play("press pause\npress menu-down\npress menu-select\nwait 1 step");

        Assert.True(CountRaiders(game) > onNormal);
    }

    [Fact]
    public void TheMoundMovesAwayBeforeTheVictoryIsShown()
    {
        using TemporaryGameFolder folder = new();
        File.WriteAllText(Path.Combine(folder.Path, Small), SmallBattle);
        using GameData data = GameData.OpenFolder(folder.Path);
        using HeadlessGame<TurnedEarthGame> game = HeadlessGame.Start(start => new TurnedEarthGame(start, Small), data: data);

        game.Play("press lead-both-sides");
        TurnedEarthGameTests.Click(game, new GridPlace(1, 0));
        TurnedEarthGameTests.Click(game, new GridPlace(2, 0));
        TurnedEarthGameTests.Click(game, new GridPlace(2, 0));

        // The mound waits until the last raider is gone in the picture, and a press ends that at once.
        Assert.True(game.Game.Desk.IsAnybodyMoving);
        Assert.Null(game.Game.MoundPlace);
        game.Play("press choose\nwait 10 steps");

        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
        Assert.InRange(game.Game.MoundPlace!.Value.X, 0.5f, 4.5f);

        game.Play("wait 90 steps");

        Assert.Null(game.Game.MoundPlace);
        Assert.Equal("All raiders are driven off. The mound goes.\nRounds: 1", game.Game.Flow.GetNote());
    }

    [Fact]
    public void TheGoalAndTheRoundsAreWrittenAndReported()
    {
        using HeadlessGame<TurnedEarthGame> game = HeadlessGame.Start(start => new TurnedEarthGame(start));
        GoToNextBattle(game);
        BattleDesk desk = game.Game.Desk;

        string panel = HudPainter.DescribeTurn(TestFiles.Game.Hud, desk.Commander.View, desk.Title, desk.Goal);

        Assert.Equal("The mill\nVillagers\nRound 1 of 10\nFill the 3 open holes with earth, or keep the grain (8 sacks left) until the end.", panel);
        using JsonDocument document = JsonDocument.Parse(game.GetState().ToJson());
        JsonElement goal = document.RootElement.GetProperty("battle").GetProperty("goal");
        Assert.Equal((10, 3, 8), (goal.GetProperty("lastRound").GetInt32(), goal.GetProperty("holesOpen").GetInt32(), goal.GetProperty("sacks").GetInt32()));
        Assert.Equal("battles/mill.json", document.RootElement.GetProperty("battleFile").GetString());
    }

    [Fact]
    public void AWatchedBattleHasTheNameAndGoalOfItsOwnFile()
    {
        RecordedBattle recorded = new(TestFiles.Burrow.Battle, [], "Over.") { BattleFile = TestFiles.BurrowMap };
        using HeadlessGame<TurnedEarthGame> game = HeadlessGame.Start(start => new TurnedEarthGame(start, battleName: null, recorded));

        Assert.Equal(("The burrow", TestFiles.Burrow.Goal), (game.Game.Desk.Title, game.Game.Desk.Goal));
    }

    private static void GoToNextBattle(HeadlessGame<TurnedEarthGame> game)
    {
        game.Play("press pause\npress menu-up\npress menu-up\npress menu-up\npress menu-select\nwait 1 step");
    }

    private static int CountRaiders(HeadlessGame<TurnedEarthGame> game)
    {
        return game.Game.Desk.Commander.Battle.Setup.Pieces.Count(piece => piece.Side == Side.Raiders);
    }
}
