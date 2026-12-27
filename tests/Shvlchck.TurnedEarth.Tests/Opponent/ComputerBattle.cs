// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Opponent;
using Shvlchck.Games.TurnedEarth.Planning;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.TurnedEarth.Tests.Opponent;

/// <summary>Lets the computer play both sides of a battle, each with only what it knows itself.</summary>
internal sealed class ComputerBattle
{
    private readonly BattleRules rules;
    private readonly RandomNumbers random;
    private readonly JudgeSettings judgeSettings;
    private readonly SideView[] views;
    private readonly SideNotes[] notes;

    public ComputerBattle(Battle battle, int seed = 0, JudgeSettings? judgeSettings = null)
    {
        Battle = battle;
        this.judgeSettings = judgeSettings ?? CreateJudgeSettings(battle.Setup);
        rules = new BattleRules(battle.Setup);
        random = new RandomNumbers(seed);
        views = [new SideView(battle, Side.Villagers), new SideView(battle, Side.Raiders)];
        notes = [.. views.Select(view => new SideNotes(view))];
    }

    public Battle Battle { get; }

    /// <summary>How much of a level is compared, but always the best plan is taken.</summary>
    public static PlannerSettings GetSettings(ComputerLevel level)
    {
        return TestFiles.Game.Planning.GetPlannerSettings(level) with { AlmostEqual = 0 };
    }

    /// <summary>Gives everybody of a made-up battle the same weights, which are those of the boar in the real game.</summary>
    public static JudgeSettings CreateJudgeSettings(BattleSetup setup)
    {
        PlanningFile planning = TestFiles.Game.Planning;
        PieceWeights weights = planning.Pieces["boar"].ToWeights();
        return planning.ToJudgeSettings() with { Pieces = setup.Pieces.Select(piece => piece.Kind.Key).Distinct().ToDictionary(key => key, _ => weights) };
    }

    /// <summary>Thinks about a turn and plays it. The real rules check every command, and throw when one is not allowed.</summary>
    public ComputerTurn PlayTurn(PlannerSettings settings)
    {
        int side = (int)Battle.Turn;
        ComputerTurn turn = new(Battle, notes[side], judgeSettings, settings, random);
        Battle before = Battle.Copy();

        while (!turn.IsDone)
        {
            turn.Step(500);
        }

        Assert.True(Battle.IsSameAs(before), "Thinking changed the battle.");

        foreach (BattleCommand command in turn.Commands)
        {
            rules.Do(Battle, command);
            views[1 - side].Update(Battle);
            notes[1 - side].Update(views[1 - side]);
        }

        views[side].Update(Battle);
        return turn;
    }
}
