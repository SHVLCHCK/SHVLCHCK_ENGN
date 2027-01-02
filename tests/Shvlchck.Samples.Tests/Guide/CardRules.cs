// 270101_code
// 270101_documentation
using Shvlchck.Cards;
using Shvlchck.Core;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>The rules of a small card game: a card must be higher than the one below it. A crown fits always, and everything fits on it.</summary>
internal sealed class CardRules
{
    public const int Deck = 0;
    public const int Hand = 1;
    public const int OtherHand = 2;
    public const int Pile = 3;

    private readonly RandomNumbers random;

    public CardRules(CardDeck deck, RandomNumbers random)
    {
        this.random = random;
        Table = new CardTable(
            deck,
            [
                new CardPlace("deck", CardSight.Nobody),
                new CardPlace("hand", CardSight.Owner, Owner: 0),
                new CardPlace("other hand", CardSight.Owner, Owner: 1),
                new CardPlace("pile", CardSight.Everybody),
            ]);
    }

    public CardTable Table { get; }

    public void Deal()
    {
        Table.Gather(Deck);
        Table.Shuffle(Deck, random);

        for (int round = 0; round < 4; round++)
        {
            Table.Draw(Deck, Hand);
            Table.Draw(Deck, OtherHand);
        }
    }

    public bool Fits(int card)
    {
        int? below = Table.GetTop(Pile) is int top ? Table.Deck[top].Number : null;
        return below is null || Table.Deck[card].Number is not int number || number > below;
    }

    /// <summary>The player plays a card, and the other side answers at once. Whoever cannot play takes a card.</summary>
    public void Play(int card)
    {
        Table.Move(card, Pile);

        foreach (int other in Table.GetCards(OtherHand))
        {
            if (Fits(other))
            {
                Table.Move(other, Pile);
                return;
            }
        }

        Table.Draw(Deck, OtherHand);
    }
}
