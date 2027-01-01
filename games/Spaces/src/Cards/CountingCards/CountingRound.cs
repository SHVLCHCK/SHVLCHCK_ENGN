// 270101_code
// 270101_documentation
using Shvlchck.Cards;
using Shvlchck.Core;

namespace Shvlchck.Games.Spaces.Cards.CountingCards;

/// <summary>How a round ended for the player.</summary>
internal enum RoundEnd
{
    /// <summary>The player can still take a card.</summary>
    None,

    Won,
    Lost,
    Even,
}

/// <summary>
/// The rules of the round: whoever comes closer to the goal wins, and whoever has more than the goal loses. They know nothing about the
/// picture, and the dealer never looks at anything but their own cards.
/// </summary>
internal sealed class CountingRound
{
    public const int Deck = 0;
    public const int Player = 1;
    public const int Dealer = 2;
    public const int Used = 3;

    private readonly CountingRules rules;
    private readonly RandomNumbers random;

    public CountingRound(CardDeck deck, CountingRules rules, RandomNumbers random)
    {
        this.rules = rules;
        this.random = random;
        Table = new CardTable(
            deck,
            [
                new CardPlace("deck", CardSight.Nobody),
                new CardPlace("player", CardSight.Everybody),
                new CardPlace("dealer", CardSight.Everybody),
                new CardPlace("used", CardSight.Nobody),
            ]);
        Table.Shuffle(Deck, random);
    }

    /// <summary>All cards, also the hidden one. The picture gets only a view of it.</summary>
    public CardTable Table { get; }

    public RoundEnd End { get; private set; }

    /// <summary>Counts cards. An ace counts more as long as that does not go over the goal. Hidden cards do not count.</summary>
    public static int Count(CardDeck deck, CountingRules rules, ReadOnlySpan<int?> cards)
    {
        int sum = 0;
        bool hasAce = false;

        foreach (int? card in cards)
        {
            int number = card is int seen ? deck[seen].Number ?? 0 : 0;
            sum += Math.Min(number, rules.MostOfCard);
            hasAce |= number == 1;
        }

        // Two aces that count more would always be too much together.
        return hasAce && sum + rules.MoreForAce <= rules.Goal ? sum + rules.MoreForAce : sum;
    }

    /// <summary>Takes the cards of the last round away. When the deck gets low, everything is shuffled.</summary>
    public void Clear()
    {
        foreach (int card in (int[])[.. Table.GetCards(Player), .. Table.GetCards(Dealer)])
        {
            Table.Move(card, Used);
        }

        if (Table.Count(Deck) < rules.LeastInDeck)
        {
            Table.Gather(Deck);
            Table.Shuffle(Deck, random);
        }
    }

    /// <summary>Gives both sides two cards. The second one of the dealer lies with its back up.</summary>
    public void Deal()
    {
        End = RoundEnd.None;
        Take(Player);
        Take(Dealer);
        Take(Player);
        Take(Dealer, CardSight.Nobody);

        if (Count(Player) == rules.Goal)
        {
            Stop();
        }
    }

    /// <summary>The player takes a card. With the goal or more, the round ends by itself.</summary>
    public void TakeCard()
    {
        if (End != RoundEnd.None)
        {
            return;
        }

        Take(Player);

        if (Count(Player) >= rules.Goal)
        {
            Stop();
        }
    }

    /// <summary>The player has enough. The dealer turns their card over, and takes more when the rules say so.</summary>
    public void Stop()
    {
        if (End != RoundEnd.None)
        {
            return;
        }

        foreach (int card in Table.GetCards(Dealer))
        {
            Table.SetSight(card, CardSight.Everybody);
        }

        int own = Count(Player);

        while (own <= rules.Goal && Count(Dealer) < rules.DealerStopsAt)
        {
            Take(Dealer);
        }

        int dealer = Count(Dealer);
        End = own > rules.Goal ? RoundEnd.Lost
            : dealer > rules.Goal || own > dealer ? RoundEnd.Won
            : own < dealer ? RoundEnd.Lost
            : RoundEnd.Even;
    }

    private int Count(int side)
    {
        return Count(Table.Deck, rules, [.. Table.GetCards(side).ToArray().Select(card => (int?)card)]);
    }

    /// <summary>Takes a card from the deck. When it is empty in the middle of a round, the used cards become the new deck.</summary>
    private void Take(int side, CardSight? sight = null)
    {
        if (Table.Count(Deck) == 0)
        {
            while (Table.Draw(Used, Deck) is not null)
            {
            }

            Table.Shuffle(Deck, random);
        }

        _ = Table.Draw(Deck, side, sight);
    }
}
