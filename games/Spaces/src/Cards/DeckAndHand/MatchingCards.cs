// 270101_code
// 270101_documentation
using Shvlchck.Cards;
using Shvlchck.Core;

namespace Shvlchck.Games.Spaces.Cards.DeckAndHand;

/// <summary>
/// The few rules of this space: a card fits on one of the same color or with the same number. It knows nothing about the picture.
/// </summary>
internal sealed class MatchingCards
{
    /// <summary>The numbers of the places on the table. The places for cards follow, as many as the file has.</summary>
    public const int Deck = 0;
    public const int Hand = 1;
    public const int OtherHand = 2;
    public const int FirstPlace = 3;

    private readonly DeckAndHandFile file;
    private readonly RandomNumbers random;

    public MatchingCards(CardDeck deck, DeckAndHandFile file, RandomNumbers random)
    {
        this.file = file;
        this.random = random;
        Table = new CardTable(
            deck,
            [
                new CardPlace("deck", CardSight.Nobody),
                new CardPlace("hand", CardSight.Owner, Owner: 0),
                new CardPlace("other hand", CardSight.Owner, Owner: 1),
                .. file.Places.Select((_, index) => new CardPlace($"place {index + 1}", CardSight.Everybody)),
            ]);
    }

    /// <summary>All cards, also the hidden ones. The picture gets only a view of it.</summary>
    public CardTable Table { get; }

    /// <summary>Collects all cards and shuffles them.</summary>
    public void Collect()
    {
        Table.Gather(Deck);
        Table.Shuffle(Deck, random);
    }

    /// <summary>Gives both sides their cards, and lays one on each place.</summary>
    public void Deal()
    {
        for (int round = 0; round < file.CardsDealt; round++)
        {
            _ = Table.Draw(Deck, Hand);
            _ = Table.Draw(Deck, OtherHand);
        }

        for (int place = FirstPlace; place < Table.Places.Count; place++)
        {
            _ = Table.Draw(Deck, place);
        }
    }

    /// <summary>Takes a card from the deck.</summary>
    /// <returns>False when the deck is empty or the hand is full.</returns>
    public bool TryDraw(int hand)
    {
        return Table.Count(hand) < file.MostInHand && Table.Draw(Deck, hand) is not null;
    }

    public bool Fits(int card, int place)
    {
        if (Table.GetTop(place) is not int top)
        {
            return true;
        }

        (CardKind kind, CardKind below) = (Table.Deck[card], Table.Deck[top]);
        return kind.Group == below.Group || kind.Number == below.Number;
    }

    /// <summary>Lays a card down. The other hand then lays one that fits too, or takes one.</summary>
    public void Lay(int card, int place)
    {
        Table.Move(card, place);

        foreach (int other in Table.GetCards(OtherHand))
        {
            for (int goal = FirstPlace; goal < Table.Places.Count; goal++)
            {
                if (Fits(other, goal))
                {
                    Table.Move(other, goal);
                    return;
                }
            }
        }

        _ = TryDraw(OtherHand);
    }
}
