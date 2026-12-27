// 261227_code
// 261227_documentation
using Shvlchck.Games.CallASpade.Rules;

namespace Shvlchck.CallASpade.Tests.Rules;

/// <summary>Makes up situations in which a test knows every card.</summary>
internal static class TestDuels
{
    public const int HandSize = 4;

    public static readonly Card Heap = new(CardKind.Heap);
    public static readonly Card Cake = new(CardKind.HoneyCake);
    public static readonly Card Bees = new(CardKind.Bees);
    public static readonly Card Hammer = new(CardKind.Hammer);
    public static readonly Card Spectacles = new(CardKind.Spectacles);
    public static readonly Card Claw = new(CardKind.Claw);

    public static readonly CardNumbers Numbers = new(HeapDepth: 4, CakeHoney: 3, HammerDepth: 2, ClawLeast: 1, ClawMost: 6);

    /// <summary>Four treasures for the holes and one that comes later, each worth something else.</summary>
    private static readonly Treasure[] FiveTreasures =
    [
        new("A", Depth: 7, Worth: 2),
        new("B", Depth: 8, Worth: 3),
        new("C", Depth: 9, Worth: 4),
        new("D", Depth: 10, Worth: 5),
        new("E", Depth: 11, Worth: 6),
    ];

    public static Card Shovel(int number)
    {
        return new Card(CardKind.Digging, number, Tool.Shovel);
    }

    public static Card Pick(int number)
    {
        return new Card(CardKind.Digging, number, Tool.Pick);
    }

    public static Card Hoe(int number)
    {
        return new Card(CardKind.Digging, number, Tool.Hoe);
    }

    /// <summary>
    /// Starts a duel that the near side begins. The cards have the numbers 0 to 3 in the near hand, 4 to 7 in the far hand, and those
    /// from 8 are drawn one after the other.
    /// </summary>
    public static Duel Start(Card[] near, Card[] far, Card[]? deck = null, Treasure[]? treasures = null)
    {
        Assert.Equal(HandSize, near.Length);
        Assert.Equal(HandSize, far.Length);
        DuelSetup setup = new([.. near, .. far, .. deck ?? []], treasures ?? FiveTreasures, Numbers, HandSize);
        return Duel.DealInOrder(setup, Side.Near);
    }

    /// <summary>Makes the deck of the game with three cards of a guest.</summary>
    public static DuelSetup CreateFullSetup(CardKind guestCard)
    {
        List<Card> cards = [];

        foreach (Tool tool in (Tool[])[Tool.Shovel, Tool.Pick, Tool.Hoe])
        {
            for (int number = 1; number <= 6; number++)
            {
                cards.Add(new Card(CardKind.Digging, number, tool));
                cards.Add(new Card(CardKind.Digging, number, tool));
            }
        }

        cards.AddRange(Enumerable.Repeat(Heap, 3));
        cards.AddRange(Enumerable.Repeat(new Card(guestCard), 3));
        int[] depths = [7, 7, 8, 8, 9, 9, 9, 10, 10, 11, 11, 11, 12, 12, 13, 13];
        Treasure[] treasures = [.. depths.Select((depth, index) => new Treasure($"Treasure {index}", depth, 2 + ((depth - 7) / 2)))];
        return new DuelSetup(cards, treasures, Numbers, HandSize);
    }

    public static PlayOutcome Play(Duel duel, int card, int hole, int digs = 0)
    {
        return DuelRules.Play(duel, new DuelCommand(card, hole, digs));
    }

    public static List<DuelCommand> ListCommands(Duel duel)
    {
        List<DuelCommand> commands = [];
        DuelRules.ListCommands(duel, commands);
        return commands;
    }

    public static Duel Copy(Duel duel)
    {
        Duel copy = new(duel.Setup);
        copy.CopyFrom(duel);
        return copy;
    }
}
