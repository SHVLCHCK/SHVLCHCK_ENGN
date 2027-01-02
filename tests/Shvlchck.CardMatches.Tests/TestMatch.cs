// 270101_code
// 270101_documentation
namespace Shvlchck.CardMatches.Tests;

/// <summary>A match in the first turn of side 0, in which a test puts cards where it needs them.</summary>
internal sealed class TestMatch
{
    public TestMatch(CardCatalog? catalog = null, IMatchChance? chance = null)
    {
        CardCatalog rules = catalog ?? TestGames.Change(forest => forest with { Hand = new HandRules { AtStart = 0, Most = 10 } });

        // Three of every card, so that each test finds what it needs in the decks.
        IEnumerable<string> names = rules.Cards.Where(card => !card.IsToken).Select(card => card.Name);
        string[] deck = [.. Enumerable.Repeat(names, 3).SelectMany(cards => cards)];
        Match = new CardMatch(
            rules, new MatchStart { Deck = deck, OtherDeck = deck, Seed = 1, FirstSide = 0, AreDecksInOrder = true }, chance);
    }

    /// <summary>Begins a match that also has a few cards of the test's own.</summary>
    /// <param name="cards">The cards, as <see cref="TestGames.Add"/> wants them.</param>
    public TestMatch(string cards)
        : this(TestGames.Add(cards))
    {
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

    /// <summary>Plays a card that costs nothing.</summary>
    public int Play(int side, string name, MatchTarget? target = null)
    {
        int card = PutInHand(side, name);
        Do(MatchChoice.Play(card, target));
        return card;
    }

    /// <summary>Ends turns until it is the next turn of the same side.</summary>
    public void PassARound()
    {
        Do(MatchChoice.EndTurn());
        Do(MatchChoice.EndTurn());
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

    /// <summary>The names of the cards of a side that lie in a row, in their order.</summary>
    public IReadOnlyList<string> GetNames(int side, string row = "creature")
    {
        return [.. State.Table.GetCards(Match.Places.GetRow(side, row)).ToArray().Select(card => State.GetPrinted(card).Name)];
    }

    public int CountHand(int side)
    {
        return State.Table.Count(Match.Places.GetHand(side));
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
