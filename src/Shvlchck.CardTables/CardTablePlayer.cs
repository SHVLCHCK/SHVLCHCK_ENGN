// 270102_code
// 270102_documentation
using Shvlchck.CardMatches;
using Shvlchck.Core;

namespace Shvlchck.CardTables;

/// <summary>Plays a match at a table as a person does, for the tests of a card game. It only presses what a person could press, and waits for what one sees.</summary>
/// <remarks>
/// Each choice comes from a function, such as <c>Choose</c> of a computer opponent. The test says how something is pressed, so the same match can be
/// played with the mouse, with keys or with a gamepad.
/// </remarks>
public sealed class CardTablePlayer
{
    private const int MostSteps = 100_000;

    private readonly CardMatchTable table;
    private readonly Func<MatchView, MatchChoice> choose;
    private readonly Action<TableSpot> press;
    private readonly Action wait;
    private readonly Dictionary<MatchChoiceKind, int> done = [];

    /// <summary>Takes a place at the table.</summary>
    /// <param name="table">The table, with a match that began.</param>
    /// <param name="choose">Says what to do, from what the player may see.</param>
    /// <param name="press">Points at something and presses it.</param>
    /// <param name="wait">Lets one step of the game pass.</param>
    public CardTablePlayer(CardMatchTable table, Func<MatchView, MatchChoice> choose, Action<TableSpot> press, Action wait)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(choose);
        ArgumentNullException.ThrowIfNull(press);
        ArgumentNullException.ThrowIfNull(wait);
        this.table = table;
        this.choose = choose;
        this.press = press;
        this.wait = wait;
    }

    /// <summary>Gets how often each kind of choice was made.</summary>
    public IReadOnlyDictionary<MatchChoiceKind, int> Done => done;

    /// <summary>Plays until the match is over and everything was shown.</summary>
    /// <exception cref="ShvlchckException">Thrown when the table never comes to rest, or does not do what was pressed.</exception>
    public void PlayToTheEnd()
    {
        WaitForTurn();

        while (!table.View.IsOver)
        {
            Choose(choose(table.View));
            WaitForTurn();
        }
    }

    /// <summary>Waits until everything was shown and the player can choose, or until the match is over.</summary>
    /// <exception cref="ShvlchckException">Thrown when the table never comes to rest.</exception>
    public void WaitForTurn()
    {
        wait();

        for (int step = 0; !table.IsQuiet || (!table.View.IsChoosing && !table.View.IsOver); step++)
        {
            if (step >= MostSteps)
            {
                throw new ShvlchckException(CardTableErrorCodes.NotAsPressed, $"The table never comes to rest. It says: {table.Message}");
            }

            wait();
        }
    }

    /// <summary>Presses everything that one choice needs, and checks that something came of it.</summary>
    /// <param name="choice">The choice, which must be possible now.</param>
    /// <exception cref="ShvlchckException">Thrown when the table does not do what was pressed.</exception>
    public void Choose(MatchChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);

        // The computer notes that it does not want to attack in this turn. A person just ends the turn, so there is no button for it.
        if (choice is { Kind: MatchChoiceKind.Attack, Attackers.Count: 0 })
        {
            choice = MatchChoice.EndTurn();
        }

        int before = table.View.EventCount;

        switch (choice.Kind)
        {
            case MatchChoiceKind.KeepHand:
                Press(TableButtonNames.KeepHand);
                break;
            case MatchChoiceKind.PutHandBack:
                Press(TableButtonNames.PutHandBack);
                break;
            case MatchChoiceKind.EndTurn:
                Press(TableButtonNames.EndTurn);
                break;
            case MatchChoiceKind.StopReacting:
                Press(TableButtonNames.StopReacting);
                break;
            case MatchChoiceKind.Attack:
                Attack(choice.Attackers!);
                break;
            case MatchChoiceKind.Block:
                Block(choice.Blocks ?? []);
                break;
            default:
                UseCard(choice);
                break;
        }

        Check(table.View.EventCount > before || choice.Kind is MatchChoiceKind.StopReacting or MatchChoiceKind.Block, $"Nothing came of '{choice}'.");
        done[choice.Kind] = done.GetValueOrDefault(choice.Kind) + 1;
    }

    private void Check(bool isSo, string problem)
    {
        if (!isSo)
        {
            throw new ShvlchckException(CardTableErrorCodes.NotAsPressed, $"{problem} The table says: {table.Message}");
        }
    }

    private void Press(string button)
    {
        press(new TableSpot(button));
    }

    private void Attack(IReadOnlyList<int> attackers)
    {
        foreach (int attacker in attackers)
        {
            press(TableSpot.OfCard(attacker));
            PressInMenu(TableButtonNames.JoinAttack);
        }

        Check(table.Attackers.Order().SequenceEqual(attackers.Order()), $"The attackers {string.Join(", ", attackers)} were chosen, but these attack: {string.Join(", ", table.Attackers)}.");
        Press(TableButtonNames.Attack);
    }

    private void Block(IReadOnlyList<MatchBlock> blocks)
    {
        foreach (MatchBlock block in blocks)
        {
            press(TableSpot.OfCard(block.Blocker));

            if (table.IsChoosingTarget)
            {
                press(TableSpot.OfCard(block.Attacker));
            }
        }

        Check(table.Blocks.Count == blocks.Count, $"{blocks.Count} blocks were chosen, but there are {table.Blocks.Count}.");
        Press(blocks.Count > 0 ? TableButtonNames.Block : TableButtonNames.NoBlock);
    }

    private void UseCard(MatchChoice choice)
    {
        press(TableSpot.OfCard(choice.Card!.Value));
        string button = choice.Kind switch
        {
            MatchChoiceKind.Play => TableButtonNames.Play,
            MatchChoiceKind.PutShard => TableButtonNames.MakeShard,
            _ => TableButtonNames.UseAbility,
        };
        PressInMenu(button, choice.Ability ?? 0);

        if (choice.Target is MatchTarget target)
        {
            press(target.Card is int card ? TableSpot.OfCard(card) : TableSpot.OfPlayer(target.Player!.Value));
        }
    }

    /// <summary>Only a card with which one can do several things opens a small menu.</summary>
    private void PressInMenu(string button, int number = 0)
    {
        TableSpot spot = new(button, number);

        if (table.Page.Buttons.Exists(shown => shown.Spot == spot))
        {
            press(spot);
        }
    }
}
