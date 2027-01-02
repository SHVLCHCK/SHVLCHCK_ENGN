// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Grids;

namespace Shvlchck.Battles;

/// <summary>
/// Lets a player and the computer take turns in a battle. It does one command after the other, and waits while the picture still shows the one
/// before.
/// </summary>
/// <example>
/// <code>
/// turns.Step(input, seconds, picture.Show.IsShowing);
/// picture.Step(turns.Events, turns.Way);
/// </code>
/// </example>
public sealed class BattleTurns
{
    private readonly Queue<BattleCommand> waiting = [];
    private readonly List<GridPlace> way = [];
    private readonly BattleOpponent opponent;

    /// <summary>Begins to play a battle.</summary>
    /// <param name="battle">The battle.</param>
    /// <param name="pointing">How the tile moves that is pointed at.</param>
    /// <param name="random">Decides what the computer does when several things are equally good.</param>
    public BattleTurns(Battle battle, GridPointerSettings pointing, RandomNumbers random)
    {
        ArgumentNullException.ThrowIfNull(battle);

        Battle = battle;
        Chooser = new BattleChooser(battle, pointing);
        opponent = new BattleOpponent(battle, random);
    }

    /// <summary>Gets the battle.</summary>
    public Battle Battle { get; }

    /// <summary>Gets what the player chooses.</summary>
    public BattleChooser Chooser { get; }

    /// <summary>Gets whether the battle has ended and nothing is left to do.</summary>
    public bool AreOver => waiting.Count == 0 && Battle.End != BattleEnd.None;

    /// <summary>Gets whether the computer thinks. The game goes on meanwhile.</summary>
    public bool IsThinking { get; private set; }

    /// <summary>Gets how many commands were done, so that others notice a change.</summary>
    public int DoneCount { get; private set; }

    /// <summary>Gets what happened in the last step, in its order.</summary>
    public IReadOnlyList<BattleEvent> Events { get; private set; } = [];

    /// <summary>Gets the way of whoever went in the last step, with both ends.</summary>
    public IReadOnlyList<GridPlace> Way => way;

    /// <summary>Goes on by one step.</summary>
    /// <param name="input">What the player does.</param>
    /// <param name="stepSeconds">How long the step is.</param>
    /// <param name="isShowing">Whether the picture still shows what happened before. Then nothing new happens.</param>
    public void Step(in BattleChooserInput input, float stepSeconds, bool isShowing)
    {
        if (isShowing || AreOver)
        {
            Point(input, stepSeconds);

            if (isShowing && Battle.End == BattleEnd.None && !Chooser.IsTurn)
            {
                // The computer thinks while the player still watches, so that nobody waits for it.
                Think();
            }

            return;
        }

        Events = [];

        if (waiting.Count == 0 && Chooser.IsTurn)
        {
            AddAll(Chooser.Step(input, stepSeconds));
        }
        else
        {
            Point(input, stepSeconds);
            Think();
        }

        if (waiting.TryDequeue(out BattleCommand command))
        {
            Do(command);
        }
    }

    /// <summary>Only moves what is pointed at, such as while the player chooses a level. A button counts only when it is seen what it does.</summary>
    /// <param name="input">What the player does.</param>
    /// <param name="stepSeconds">How long the step is.</param>
    public void Point(in BattleChooserInput input, float stepSeconds)
    {
        Events = [];
        Chooser.Step(new BattleChooserInput { Pointer = input.Pointer }, stepSeconds);
    }

    private void Think()
    {
        if (waiting.Count > 0)
        {
            return;
        }

        if (!IsThinking)
        {
            opponent.Begin();
            IsThinking = true;
        }

        opponent.Step();

        if (opponent.IsReady)
        {
            IsThinking = false;
            AddAll(opponent.Commands);
        }
    }

    private void AddAll(IReadOnlyList<BattleCommand> commands)
    {
        foreach (BattleCommand command in commands)
        {
            waiting.Enqueue(command);
        }
    }

    private void Do(BattleCommand command)
    {
        way.Clear();

        if (command.Kind == BattleCommandKind.Go)
        {
            Battle.CopyWay(command.Fighter, command.Place, way);
        }

        Events = Battle.Do(command);
        DoneCount++;
    }
}
