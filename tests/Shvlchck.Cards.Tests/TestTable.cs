// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Cards.Tests;

/// <summary>A table with a deck, two hands and a pile, for the tests.</summary>
internal static class TestTable
{
    public const int Deck = 0;
    public const int NearHand = 1;
    public const int FarHand = 2;
    public const int Pile = 3;

    public const int Near = 0;
    public const int Far = 1;

    public static IReadOnlyList<CardPlace> Places { get; } =
    [
        new("deck", CardSight.Nobody),
        new("near hand", CardSight.Owner, Near),
        new("far hand", CardSight.Owner, Far),
        new("pile", CardSight.Everybody),
    ];

    public static CardDeck CreateDeck(int count = 52)
    {
        return new CardDeck(Enumerable.Range(1, count).Select(number => new CardKind($"card-{number}", Number: number)));
    }

    /// <param name="cardsInHand">How many cards each side gets.</param>
    /// <param name="seed">The seed for the shuffling.</param>
    public static CardTable CreateDealt(int cardsInHand = 5, int seed = 1)
    {
        CardTable table = new(CreateDeck(), Places);
        table.Shuffle(Deck, new RandomNumbers(seed));

        for (int round = 0; round < cardsInHand; round++)
        {
            _ = table.Draw(Deck, NearHand);
            _ = table.Draw(Deck, FarHand);
        }

        return table;
    }

    /// <summary>Does one of the things that a game can do, chosen at random.</summary>
    public static void DoSomething(CardTable table, RandomNumbers random)
    {
        int place = random.NextInteger(0, Places.Count - 1);
        int to = random.NextInteger(0, Places.Count - 1);

        switch (random.NextInteger(0, 9))
        {
            case 0:
                table.Shuffle(place, random);
                break;

            case 1:
                _ = table.Draw(place, to, CardSight.Nobody);
                break;

            case 2:
                table.SetSight(random.NextInteger(0, table.Deck.Count - 1), random.NextBool() ? CardSight.Everybody : CardSight.Nobody);
                break;

            case 3 when random.NextBool(0.05f):
                table.Gather(Deck);
                break;

            case 4 or 5:
                _ = table.Draw(place, to);
                break;

            default:
                int card = random.NextInteger(0, table.Deck.Count - 1);
                int most = table.Count(to) - (table.FindPlace(card) == to ? 1 : 0);
                table.Move(card, to, random.NextInteger(0, most));
                break;
        }
    }
}
