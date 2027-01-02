// 270101_code
// 270101_documentation
namespace Shvlchck.CardMatches.Tests;

/// <summary>A match in the first turn of side 0, in which a test puts cards where it needs them.</summary>
internal sealed class TestMatch
{
    public TestMatch(CardCatalog? catalog = null, IMatchPowers? powers = null)
    {
        // Three of every card, so that each test finds what it needs in the decks.
        string[] deck = [.. Enumerable.Repeat(TestGames.AllCards, 3).SelectMany(cards => cards)];
        CardCatalog rules = catalog ?? TestGames.Change(forest => forest with { Hand = new HandRules { AtStart = 0, Most = 10 } });
        Match = new CardMatch(
            rules, new MatchStart { Deck = deck, OtherDeck = deck, Seed = 1, FirstSide = 0, AreDecksInOrder = true }, chance: null, powers ?? new NoPowers());
    }

    public CardMatch Match { get; }

    public MatchState State => Match.State;

    public int LifeOfAttacker => State.Sides[0].Life;

    public int LifeOfDefender => State.Sides[1].Life;

    /// <summary>Puts a card of its deck onto the table of a side, ready to fight.</summary>
    public int PutOnTable(int side, string name, params ReadOnlySpan<CardKeyword> keywords)
    {
        int card = Find(side, name);
        Match.Table.Enter(card, side);
        State.Cards[card].EnteredTurn = -1;
        State.Cards[card].AddedKeywords = new KeywordSet(keywords);
        return card;
    }

    public int PutInHand(int side, string name)
    {
        int card = Find(side, name);
        State.Table.Move(card, Match.Places.GetHand(side));
        return card;
    }

    public void PutShards(int side, string name, int count)
    {
        for (int shard = 0; shard < count; shard++)
        {
            State.Table.Move(Find(side, name), Match.Places.GetShards(side));
        }
    }

    public void Do(MatchChoice choice)
    {
        Match.Do(choice);
    }

    /// <summary>Attacks, and lets the other side block when somebody can.</summary>
    public void Fight(int[] attackers, params MatchBlock[] blocks)
    {
        Do(MatchChoice.Attack(attackers));

        if (Match.Phase == MatchPhase.Block)
        {
            Do(MatchChoice.Block(blocks));
        }
        else
        {
            Assert.Empty(blocks);
        }
    }

    /// <summary>Lets one card attack, and any number of others block it.</summary>
    public void Fight(int attacker, params int[] blockers)
    {
        Fight([attacker], [.. blockers.Select(blocker => new MatchBlock(blocker, attacker))]);
    }

    public bool IsOnTable(int card)
    {
        return State.IsOnTable(card);
    }

    public bool IsInGraveyard(int card, int side)
    {
        return State.Table.FindPlace(card) == Match.Places.GetGraveyard(side);
    }

    public MatchCard Look(int card)
    {
        return Match.CreateView(State.FindSide(card)).GetCard(card)!.Value;
    }

    public IReadOnlyList<MatchEvent> GetEvents()
    {
        return [.. Match.Events.Select(written => written.Event)];
    }

    private int Find(int side, string name)
    {
        foreach (int card in State.Table.GetCards(Match.Places.GetDeck(side)))
        {
            if (State.GetPrinted(card).Name == name)
            {
                return card;
            }
        }

        throw new InvalidOperationException($"No {name} is left in the deck of side {side}.");
    }
}
