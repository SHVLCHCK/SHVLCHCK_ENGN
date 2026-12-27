// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Commanding;
using Shvlchck.Games.TurnedEarth.Drawing;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Opponent;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.TurnedEarth.Tests;

/// <summary>Plays the battles of the game by chance, and looks at what the grain and the holes mean to everybody.</summary>
public sealed class GoalPlayTests
{
    private const int Games = 30;
    private const string Small = "battles/grain.json";

    /// <summary>A rat beside the grain, a hole beside the heroine, and another one far from her.</summary>
    private const string GrainBattle =
        """
        {
          "formatVersion": 2,
          "title": "Grain",
          "hidesAreas": false,
          "goal": { "kind": "keepTheGrain", "lastRound": 9, "sacks": 3, "text": "Keep it." },
          "legend": {
            ".": { "ground": "grass" },
            "g": { "ground": "grain" },
            "H": { "ground": "grass", "piece": "heroine", "side": "villagers" },
            "r": { "ground": "grass", "piece": "rat", "side": "raiders" },
            "1": { "ground": "grass", "hole": "one" },
            "2": { "ground": "grass", "hole": "two" }
          },
          "rows": [ "......", "H1..rg", ".....2" ]
        }
        """;

    private const int Heroine = 0;

    private static readonly GridPlace Hole = new(1, 1);

    [Theory]
    [InlineData("battles/orchard.json")]
    [InlineData("battles/mill.json")]
    [InlineData("battles/burrow.json")]
    public void EveryBattleEndsByItsLastRoundAndTheSameNumberGivesTheSameBattle(string battleName)
    {
        using GameData data = GameData.OpenFolder(TestFiles.GameFolder);

        foreach (ComputerLevel level in Enum.GetValues<ComputerLevel>())
        {
            BattleSetup setup = GameFiles.Read(data, battleName, level).Battle;

            for (int number = 0; number < Games; number++)
            {
                Battle battle = PlayByChance(setup, number);

                Assert.NotNull(battle.Winner);
                Assert.True(battle.Round <= setup.Goal!.LastRound + 1);
                Assert.True(battle.IsSameAs(PlayByChance(setup, number)));
            }
        }
    }

    [Fact]
    public void ARaiderBesideTheGrainIsToldAsSacksCarriedOff()
    {
        (GameFiles files, Battle battle) = ReadGrainBattle();
        BattleRules rules = new(battle.Setup);
        rules.Do(battle, BattleCommand.EndTurn);

        DoneCommand done = Witness.Describe(battle, rules, BattleCommand.EndTurn, Side.Villagers);

        Assert.True(done.IsSeen);
        Assert.Equal((1, 2), (done.EndOfTurn.SacksTaken, done.EndOfTurn.SacksLeft));
        Assert.Contains("Sacks of grain carried off: 1. Sacks left: 2.", WatchingText.Describe(done, files.Hud.Texts));
    }

    [Fact]
    public void TheTileWithGrainSaysWhatItIs()
    {
        (GameFiles files, Battle battle) = ReadGrainBattle();
        Commander commander = new(battle, files.Pointing.Confirm);

        Assert.Contains(files.Hud.Texts.States.Grain, StateText.ListAboutTile(commander, new GridPlace(5, 1), files.Hud.Texts.States));
    }

    [Fact]
    public void TheComputerWantsTheGrainAndTheHolesClosed()
    {
        (GameFiles files, Battle battle) = ReadGrainBattle();
        BattleJudge judge = new(battle, files.Planning.ToJudgeSettings(), goal: null);
        BattleRules rules = new(battle.Setup);
        int villagersBefore = judge.Judge(battle, Side.Villagers).Goal;

        rules.Do(battle, BattleCommand.Dig(Heroine, new GridPlace(0, 2), Hole));

        Assert.True(judge.Judge(battle, Side.Villagers).Goal > villagersBefore);
        int raidersBefore = judge.Judge(battle, Side.Raiders).Goal;
        rules.Do(battle, BattleCommand.EndTurn);
        rules.Do(battle, BattleCommand.EndTurn);
        Assert.True(judge.Judge(battle, Side.Raiders).Goal > raidersBefore);
    }

    private static (GameFiles Files, Battle Battle) ReadGrainBattle()
    {
        using TemporaryGameFolder folder = new();
        File.WriteAllText(Path.Combine(folder.Path, Small), GrainBattle);
        using GameData data = GameData.OpenFolder(folder.Path);
        GameFiles files = GameFiles.Read(data, Small);
        Battle battle = new(files.Battle);
        battle.LookAround();
        return (files, battle);
    }

    private static Battle PlayByChance(BattleSetup setup, int number)
    {
        Battle battle = new(setup);
        BattleRules rules = new(setup);
        Random random = new(number);
        List<BattleCommand> commands = [];

        for (int step = 0; step < 100_000 && battle.Winner is null; step++)
        {
            commands.Clear();
            rules.ListCommands(battle, commands);
            rules.Do(battle, commands[random.Next(commands.Count)]);
        }

        return battle;
    }
}
