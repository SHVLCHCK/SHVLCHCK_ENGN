// 261230_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.TurnPlanning;

namespace Shvlchck.Battles;

/// <summary>
/// Plays a side of a battle. It thinks a little in each step of the game, so that the picture never stops, and then has the commands for the
/// whole turn.
/// </summary>
/// <remarks>
/// It counts situations and not time. So the same battle and the same random numbers give the same commands on every computer. How far it looks
/// and how careful it is comes from <see cref="FightersFile.Opponent"/>, or from the usual numbers.
/// </remarks>
public sealed class BattleOpponent
{
    /// <summary>How many situations it looks at in one step when the game does not say another number.</summary>
    public const int UsualSituationsPerStep = 500;

    private readonly Battle battle;
    private readonly RandomNumbers random;
    private readonly ThinkingSettings thinking;
    private readonly BattleTurnGame game;
    private readonly TurnPlanner<BattleState, PlannedMove> planner;
    private readonly List<BattleCommand> commands = [];
    private bool hasBegun;

    /// <summary>Creates somebody who can play any side of a battle.</summary>
    /// <param name="battle">The battle.</param>
    /// <param name="random">Chooses between plans that are almost equally good.</param>
    /// <param name="level">How well it plays, or null for the level of the battle.</param>
    public BattleOpponent(Battle battle, RandomNumbers random, BattleLevel? level = null)
    {
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(random);
        this.battle = battle;
        this.random = random;
        OpponentSettings? settings = battle.Setup.FightersFile.Opponent;
        thinking = OpponentSettings.GetThinking(settings, level ?? battle.Level);
        game = new BattleTurnGame(battle.Setup, new BattleJudge(battle.Setup, settings?.Worth ?? BattleWorth.Usual, thinking.CautionPercent));
        planner = new TurnPlanner<BattleState, PlannedMove>(game);
    }

    /// <summary>Gets whether it has finished thinking. Then <see cref="Commands"/> has its turn.</summary>
    public bool IsReady { get; private set; }

    /// <summary>Gets everything that it does in its turn, in the right order. Give them to <see cref="Battle.Do"/> one after the other.</summary>
    /// <exception cref="InvalidOperationException">Thrown when <see cref="IsReady"/> is false.</exception>
    public IReadOnlyList<BattleCommand> Commands => IsReady
        ? commands
        : throw new InvalidOperationException("The turn is not thought through yet. Call Begin, and then Step until IsReady is true.");

    /// <summary>Gets how many situations it has looked at in this turn.</summary>
    public int SituationCount => planner.SituationCount;

    /// <summary>Begins to think about the turn of the side whose turn it is. Nothing may be done in the battle until it is ready.</summary>
    /// <exception cref="InvalidOperationException">Thrown when the battle is over.</exception>
    public void Begin()
    {
        if (battle.End != BattleEnd.None)
        {
            throw new InvalidOperationException("The battle is over, so there is nothing to think about. Ask Battle.End first.");
        }

        IsReady = false;
        hasBegun = true;
        planner.Begin(battle.State, thinking.Planning, random);
    }

    /// <summary>Goes on thinking. Call it once in each step of the game until <see cref="IsReady"/> is true.</summary>
    /// <param name="mostSituations">How many situations it may look at now. More is done sooner, but each step takes longer.</param>
    /// <exception cref="InvalidOperationException">Thrown when <see cref="Begin"/> was not called before.</exception>
    public void Step(int mostSituations = UsualSituationsPerStep)
    {
        if (!hasBegun)
        {
            throw new InvalidOperationException("Call Begin before Step, at the beginning of each turn of the computer.");
        }

        if (IsReady)
        {
            return;
        }

        planner.Step(mostSituations);

        if (planner.IsDone)
        {
            WriteCommands(planner.ChosenPlan.Moves);
            IsReady = true;
        }
    }

    /// <summary>Turns the plan into commands. When somebody of the side could still do something afterward, it ends the turn.</summary>
    private void WriteCommands(IReadOnlyList<PlannedMove> moves)
    {
        commands.Clear();
        BattleState rehearsal = battle.State.Copy();

        foreach (PlannedMove move in moves)
        {
            FighterSetup fighter = rehearsal.Setup.Fighters[move.Fighter];

            if (rehearsal[move.Fighter].Place != move.Place)
            {
                commands.Add(BattleCommand.Go(move.Fighter, move.Place));
            }

            commands.Add(move.Action == PlannedMove.NoAction
                ? BattleCommand.Finish(move.Fighter)
                : BattleCommand.Act(move.Fighter, fighter.Actions[move.Action].Name, move.Target));
            game.TryMove(rehearsal, move);
        }

        if (BattleRules.FindEnd(rehearsal) == BattleEnd.None && rehearsal.Turn == battle.Turn && rehearsal.Round == battle.State.Round)
        {
            commands.Add(BattleCommand.EndTurn());
        }
    }
}
