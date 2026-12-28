// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.CallASpade;
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Opponent;
using Shvlchck.Games.CallASpade.Rules;
using static Shvlchck.CallASpade.Tests.Rules.TestDuels;

namespace Shvlchck.CallASpade.Tests.Opponent;

/// <summary>Plays one side of a duel without the game around it: the computer on a level, or somebody who plays anything.</summary>
internal sealed class SimulatedPlayer
{
    /// <summary>The computer as it is in the game, but nobody waits for its cards.</summary>
    private static readonly PlanningFile AtOnce = TestFiles.Game.Planning with
    {
        SituationsPerStep = 100_000,
        Pace = new PaceEntry { ThinkSeconds = 0f, ShowSeconds = 0f, NextSeconds = 0f },
    };

    private readonly ComputerLevel? level;
    private readonly RandomNumbers random;
    private readonly WatchedTurn turn;
    private readonly SideView view;

    /// <param name="setup">The cards and treasures.</param>
    /// <param name="side">Which side it plays.</param>
    /// <param name="level">How well it plays, or null for anything that is allowed.</param>
    /// <param name="seed">Where its guesses and choices come from.</param>
    public SimulatedPlayer(DuelSetup setup, Side side, ComputerLevel? level, int seed)
    {
        this.level = level;
        random = new RandomNumbers(seed);
        turn = new WatchedTurn(new ComputerPlayer(setup, AtOnce, seed), AtOnce.Pace);
        view = new SideView(setup, side);
    }

    /// <summary>Plays a whole duel.</summary>
    /// <returns>Everything that was played.</returns>
    public static List<DuelCommand> PlayToTheEnd(Duel duel, SimulatedPlayer near, SimulatedPlayer far)
    {
        List<DuelCommand> commands = [];

        // Each card is played once, so a duel cannot take more commands than there are cards.
        while (!duel.IsOver && commands.Count < duel.Setup.Cards.Count)
        {
            commands.AddRange((duel.Turn == Side.Near ? near : far).PlayTurn(duel));
        }

        return commands;
    }

    /// <summary>Plays all cards of a turn.</summary>
    public List<DuelCommand> PlayTurn(Duel duel)
    {
        return level is ComputerLevel computerLevel ? PlayAsComputer(duel, computerLevel) : [PlayAnything(duel)];
    }

    private DuelCommand PlayAnything(Duel duel)
    {
        DuelCommand command = random.Pick(ListCommands(duel));
        DuelRules.Play(duel, command);
        return command;
    }

    private List<DuelCommand> PlayAsComputer(Duel duel, ComputerLevel computerLevel)
    {
        List<DuelCommand> commands = [];
        int number = duel.TurnNumber;
        view.Update(duel);
        turn.Begin(view, computerLevel);

        while (true)
        {
            // The rules refuse a command that is not allowed.
            PlayOutcome outcome = DuelRules.Play(duel, WaitForCard());
            commands.Add(outcome.Command);

            if (duel.IsOver || duel.TurnNumber != number)
            {
                return commands;
            }

            view.Update(duel);
            turn.GoOn(view, computerLevel, !ComputerPlayer.HasShownSomethingNew(duel.Setup, outcome));
        }
    }

    private DuelCommand WaitForCard()
    {
        while (true)
        {
            if (turn.Step(seconds: 0f) is DuelCommand command)
            {
                return command;
            }
        }
    }
}
