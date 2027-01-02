// 270102_code
// 270102_documentation
using Shvlchck.CardMatches;
using Shvlchck.CardMatches.Tests;

namespace Shvlchck.CardCollections.Tests;

/// <summary>Changing a deck, card by card.</summary>
public sealed class DeckDraftTests
{
    private static readonly CardCatalog Forest = TestGames.Forest;

    private readonly DeckDraft draft = new(Forest, CreateDeck());

    [Fact]
    public void ADeckIsBuiltCardByCard()
    {
        Assert.Equal([new DeckMistake(DeckMistakeKind.TooFewCards, null, 0)], draft.Mistakes);

        foreach (PrintedCard card in Forest.Cards.Where(card => !card.IsToken).Take(14))
        {
            while (draft.Add(card))
            {
            }
        }

        Assert.Equal((40, true), (draft.CardCount, draft.IsReady));
        Assert.Equal(DeckMistakeKind.TooManyCards, draft.FindObstacle(Forest.Find("queen")!));
        Assert.Empty(Forest.CheckDeck(draft.Deck.ListCards()));
    }

    [Fact]
    public void ACardCannotComeTooOftenAndATokenNever()
    {
        PrintedCard wolf = Forest.Find("wolf")!;
        Assert.Equal([true, true, true, false], Enumerable.Range(0, 4).Select(_ => draft.Add(wolf)));
        Assert.Equal((3, DeckMistakeKind.TooManyCopies), (draft.Count(wolf), draft.FindObstacle(wolf)));

        Assert.False(draft.Add(Forest.Find("sprout")!));
        Assert.Equal(DeckMistakeKind.IsToken, draft.FindObstacle(Forest.Find("sprout")!));
    }

    [Fact]
    public void EveryChangeCanBeUndone()
    {
        Add("wolf", "wolf", "bear");
        Assert.True(draft.Remove("bear"));
        draft.Rename("Wolves");
        Assert.Equal(("Wolves", 2), (draft.Deck.Title, draft.CardCount));

        Assert.True(draft.Undo());
        Assert.Equal("Test", draft.Deck.Title);
        Assert.True(draft.Undo());
        Assert.Equal(3, draft.CardCount);
        Assert.True(draft.Redo());
        Assert.Equal(2, draft.CardCount);

        // Something new takes the place of what was undone.
        Add("mouse");
        Assert.False(draft.CanRedo);

        while (draft.Undo())
        {
        }

        Assert.Equal((0, null), (draft.CardCount, draft.Deck.Group));
        Assert.False(draft.Undo());
    }

    /// <summary>Undoing should never do nothing, so a change that changes nothing does not count.</summary>
    [Fact]
    public void TheSameDeckIsNoChange()
    {
        Add("wolf");
        draft.Change(draft.Deck with { Cards = new Dictionary<string, int> { ["wolf"] = 1 } });
        draft.Rename("Test");
        Assert.False(draft.Remove("bear"));
        Assert.True(draft.Undo());
        Assert.False(draft.CanUndo);
    }

    [Fact]
    public void TheLinesAreInTheOrderOfCostAndTitle()
    {
        Add("queen", "wolf", "feast", "hawk", "wolf");
        Assert.Equal(["feast 1", "wolf 2", "hawk 1", "queen 1"], draft.Lines.Select(line => $"{line.Name} {line.Count}"));
        Assert.Equal([1, 0, 4], draft.CountCosts(2));
        Assert.Equal((1, 3, 0), (draft.CountKind("captain"), draft.CountKind("creature"), draft.CountKind("place")));
    }

    [Fact]
    public void TheGroupIsTheOneWithTheMostCards()
    {
        Add("feast");
        Assert.Null(draft.Deck.Group);
        Add("hawk");
        Assert.Equal("ash", draft.Deck.Group);
        Add("wolf", "wolf");
        Assert.Equal("oak", draft.Deck.Group);
    }

    /// <summary>A card that a new version of the game no longer has stays until the player takes it out.</summary>
    [Fact]
    public void AnUnknownCardIsNeverLost()
    {
        DeckDraft old = new(Forest, CreateDeck(("dragon", 2), ("wolf", 1)));
        Assert.Equal([new DeckLine("wolf", Forest.Find("wolf"), 1), new DeckLine("dragon", null, 2)], old.Lines);
        Assert.Contains(old.Mistakes, mistake => mistake is { Kind: DeckMistakeKind.UnknownCard, Card: "dragon" });

        Assert.True(old.Add(Forest.Find("bear")!));
        Assert.Equal(2, old.Deck.Cards["dragon"]);
        Assert.Equal([0, 0, 1, 1], old.CountCosts(3));

        Assert.True(old.Remove("dragon"));
        Assert.True(old.Remove("dragon"));
        Assert.False(old.Remove("dragon"));
        Assert.DoesNotContain(old.Mistakes, mistake => mistake.Kind == DeckMistakeKind.UnknownCard);
    }

    private static DeckEntry CreateDeck(params (string Name, int Count)[] cards)
    {
        return new DeckEntry { Title = "Test", Cards = cards.ToDictionary(card => card.Name, card => card.Count) };
    }

    private void Add(params string[] names)
    {
        Assert.All(names, name => Assert.True(draft.Add(Forest.Find(name)!)));
    }
}
