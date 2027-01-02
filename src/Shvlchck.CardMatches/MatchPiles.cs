// 270101_code
// 270101_documentation
using Shvlchck.Cards;

namespace Shvlchck.CardMatches;

/// <summary>What abilities do with hands, decks and graveyards, beyond drawing a card.</summary>
internal sealed class MatchPiles(MatchTable table)
{
    private readonly MatchState state = table.State;

    private CardTable Cards => state.Table;

    /// <summary>Puts cards of a hand away. Chance takes one after the other.</summary>
    public void Discard(int side, int count)
    {
        int hand = state.Places.GetHand(side);

        for (int done = 0; done < count && Cards.Count(hand) > 0; done++)
        {
            int card = Cards.GetCards(hand)[table.Choose(Cards.Count(hand))];
            Cards.Move(card, state.Places.GetGraveyard(side));
            table.Write(MatchEventKind.CardDiscarded, side, card);
        }
    }

    /// <summary>Puts the top cards of a deck into the graveyard. An empty deck ends no match here.</summary>
    public void PutAwayFromDeck(int side, int count)
    {
        for (int done = 0; done < count && Cards.GetTop(state.Places.GetDeck(side)) is int card; done++)
        {
            Cards.Move(card, state.Places.GetGraveyard(side));
            table.Write(MatchEventKind.CardPutAwayFromDeck, side, card);
        }
    }

    /// <summary>Brings a card of the deck that fits into the hand. Chance takes one, and the rest is shuffled, also when nothing fits.</summary>
    public void FindInDeck(int side, PreparedEffect wanted, string? group)
    {
        int fitting = 0;

        foreach (int card in Cards.GetCards(state.Places.GetDeck(side)))
        {
            fitting += Fits(card, wanted, group) ? 1 : 0;
        }

        if (fitting > 0)
        {
            TakeFromDeck(side, FindFitting(side, wanted, group, table.Choose(fitting)));
        }

        table.Shuffle(state.Places.GetDeck(side));
        table.Write(MatchEventKind.DeckShuffled, side);
    }

    /// <summary>Puts cards from the top of the deck down as shards, until there are as many as the rules allow.</summary>
    public void AddShardsFromDeck(int side, int count)
    {
        int shards = state.Places.GetShards(side);

        for (int done = 0; done < count && Cards.Count(shards) < state.Catalog.Rules.Shards!.Most; done++)
        {
            if (Cards.GetTop(state.Places.GetDeck(side)) is not int card)
            {
                return;
            }

            Cards.Move(card, shards);
            state.Cards[card].Set(CardMarks.IsSpent, false);
            table.WriteForOwner(MatchEventKind.ShardAddedFromDeck, side, card, state.GetPrinted(card).Group);
        }
    }

    public void BringBackToHand(int side, PreparedEffect wanted)
    {
        if (FindInGraveyard(side, wanted) is int card && !(Cards.Count(state.Places.GetHand(side)) >= state.Catalog.Rules.Hand.Most))
        {
            Cards.Move(card, state.Places.GetHand(side));
            table.Write(MatchEventKind.BroughtBackToHand, side, card);
        }
    }

    public void BringBackToTable(int side, PreparedEffect wanted)
    {
        if (FindInGraveyard(side, wanted) is int card && table.HasRoom(state.GetPrinted(card), side))
        {
            table.Write(MatchEventKind.BroughtBackToTable, side, card);
            table.Enter(card, side);
        }
    }

    private static bool Fits(PrintedCard printed, PreparedEffect wanted, string? group)
    {
        return wanted.Fits(printed) && (!wanted.NeedsSameGroup || printed.Group == group);
    }

    private bool Fits(int card, PreparedEffect wanted, string? group)
    {
        return Fits(state.GetPrinted(card), wanted, group);
    }

    private int FindFitting(int side, PreparedEffect wanted, string? group, int number)
    {
        foreach (int card in Cards.GetCards(state.Places.GetDeck(side)))
        {
            if (Fits(card, wanted, group) && number-- == 0)
            {
                return card;
            }
        }

        throw new InvalidOperationException("The deck has fewer cards that fit than were counted.");
    }

    private void TakeFromDeck(int side, int card)
    {
        if (Cards.Count(state.Places.GetHand(side)) >= state.Catalog.Rules.Hand.Most)
        {
            Cards.Move(card, state.Places.GetGraveyard(side));
            table.Write(MatchEventKind.CardFoundTooMany, side, card);
        }
        else
        {
            Cards.Move(card, state.Places.GetHand(side));
            table.WriteForOwner(MatchEventKind.CardFound, side, card);
        }
    }

    /// <summary>Of all that fit, the one that costs the most. Of several, it is the one that came into the match first.</summary>
    private int? FindInGraveyard(int side, PreparedEffect wanted)
    {
        int? best = null;

        foreach (int card in Cards.GetCards(state.Places.GetGraveyard(side)))
        {
            if (wanted.Fits(state.GetPrinted(card)) && (best is not int other || IsBetter(card, other)))
            {
                best = card;
            }
        }

        return best;
    }

    private bool IsBetter(int card, int other)
    {
        int difference = state.GetPrinted(card).Cost - state.GetPrinted(other).Cost;
        return difference > 0 || (difference == 0 && state.Cards[card].Serial < state.Cards[other].Serial);
    }
}
