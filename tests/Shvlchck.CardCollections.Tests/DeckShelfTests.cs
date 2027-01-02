// 270102_code
// 270102_documentation
using Shvlchck.CardMatches;
using Shvlchck.CardMatches.Tests;
using Shvlchck.Core;

namespace Shvlchck.CardCollections.Tests;

/// <summary>The saved decks of a player. Every test writes into a folder of its own.</summary>
public sealed class DeckShelfTests : IDisposable
{
    private static readonly IReadOnlyDictionary<string, DeckEntry> ReadyMade = new Dictionary<string, DeckEntry>
    {
        ["wolves"] = CreateFullDeck("Wolves"),
        ["bears"] = CreateFullDeck("Bears"),
    };

    private readonly TestFolder folder = new();
    private readonly StringWriter warnings = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void AnOwnDeckIsFoundAgainAfterANewStart()
    {
        DeckShelf shelf = Open();
        ShelfDeck made = shelf.Add(CreateFullDeck("My deck"))!;
        Assert.True(made is { IsOwn: true, IsReady: true });
        Assert.True(shelf.Save(made.Name, made.Deck with { Title = "My better deck", Cards = new Dictionary<string, int> { ["wolf"] = 2 } }));

        DeckShelf again = Open();
        Assert.Equal(["My better deck", "Wolves", "Bears"], again.Decks.Select(deck => deck.Deck.Title));
        ShelfDeck found = again.Find(made.Name)!;
        Assert.Equal(2, found.Deck.Cards["wolf"]);

        // An unfinished deck is there, and says why nobody can play with it.
        Assert.False(found.IsReady);
        Assert.Equal(DeckMistakeKind.TooFewCards, Assert.Single(found.Mistakes).Kind);
        Assert.Equal((PlayerFileProblem.None, ""), (again.Problem, warnings.ToString()));
    }

    [Fact]
    public void AnEmptyDeckCanBeSaved()
    {
        string name = Open().Add(new DeckEntry { Title = "New", Cards = new Dictionary<string, int>() })!.Name;
        Assert.Empty(Open().Find(name)!.Deck.Cards);
    }

    [Theory]
    [InlineData("../../evil: a/b\\c?*<>|\"")]
    [InlineData("デッキ 🐺 ünïcödé")]
    [InlineData("CON")]
    public void ATitleCanHaveAnySigns(string title)
    {
        string name = Open().Add(CreateFullDeck(title))!.Name;
        Assert.Equal(title, Open().Find(name)!.Deck.Title);
        Assert.Equal(["deck-1.json"], Directory.GetFiles(folder.Path, "*", SearchOption.AllDirectories).Select(Path.GetFileName));
    }

    [Fact]
    public void ALongTitleAndTwoDecksWithTheSameOneAreFine()
    {
        string title = new('w', 5000);
        DeckShelf shelf = Open();
        string first = shelf.Add(CreateFullDeck(title))!.Name;
        string second = shelf.Add(CreateFullDeck(title))!.Name;
        Assert.NotEqual(first, second);
        Assert.Equal(2, Open().Decks.Count(deck => deck.Deck.Title == title));

        Assert.Equal("Wolves 2", shelf.FindFreeTitle("Wolves"));
        shelf.Add(CreateFullDeck("wolves 2"));
        Assert.Equal(("Wolves 3", "Foxes"), (shelf.FindFreeTitle("Wolves"), shelf.FindFreeTitle("Foxes")));
    }

    [Fact]
    public void ADeletedDeckIsGoneAndItsPlaceIsUsedAgain()
    {
        DeckShelf shelf = Open();
        string first = shelf.Add(CreateFullDeck("One"))!.Name;
        string second = shelf.Add(CreateFullDeck("Two"))!.Name;
        Assert.True(shelf.Delete(first));
        Assert.Null(shelf.Find(first));
        Assert.Equal(["Two", "Wolves", "Bears"], Open().Decks.Select(deck => deck.Deck.Title));
        Assert.Equal(first, shelf.Add(CreateFullDeck("Three"))!.Name);
        Assert.Equal("Two", shelf.Find(second)!.Deck.Title);
    }

    [Fact]
    public void ADamagedFileIsKeptAndReported()
    {
        DeckShelf shelf = Open();
        shelf.Add(CreateFullDeck("One"));
        shelf.Add(CreateFullDeck("Two"));
        string damaged = Path.Combine(folder.Path, "decks", "deck-1.json");
        File.WriteAllText(damaged, "{ damaged");

        DeckShelf again = Open();
        Assert.Equal(["Two", "Wolves", "Bears"], again.Decks.Select(deck => deck.Deck.Title));
        Assert.Equal(["decks/deck-1.json"], again.UnreadableFiles);
        Assert.Equal(PlayerFileProblem.Unreadable, again.Problem);
        Assert.Contains("deck-1.json", warnings.ToString(), StringComparison.Ordinal);

        // The next deck gets another file.
        again.Add(CreateFullDeck("Three"));
        Assert.Equal("{ damaged", File.ReadAllText(damaged));
        Assert.Equal(4, Open().Decks.Count);
    }

    [Fact]
    public void ACardThatIsNoLongerThereStaysInItsDeck()
    {
        Dictionary<string, int> cards = new(CreateFullDeck("").Cards) { ["dragon"] = 1 };
        string name = Open().Add(new DeckEntry { Title = "Old", Cards = cards })!.Name;
        ShelfDeck old = Open().Find(name)!;
        Assert.Equal(1, old.Deck.Cards["dragon"]);
        Assert.Contains(old.Mistakes, mistake => mistake.Kind == DeckMistakeKind.UnknownCard);
    }

    /// <summary>Somebody can put a file with several decks there, such as from a friend.</summary>
    [Fact]
    public void AFileWithSeveralDecksKeepsAllOfThem()
    {
        Directory.CreateDirectory(Path.Combine(folder.Path, "decks"));
        folder.Write("decks/deck-7.json", """
            { "formatVersion": 1, "decks": { "a": { "title": "A", "cards": { "wolf": 3 } }, "b": { "title": "B", "cards": { "bear": 1 } } } }
            """);
        DeckShelf shelf = Open();
        ShelfDeck first = shelf.Decks[0];
        Assert.Equal("A", first.Deck.Title);
        shelf.Save(first.Name, first.Deck with { Title = "C" });
        Assert.Equal(["B", "C", "Wolves", "Bears"], Open().Decks.Select(deck => deck.Deck.Title));
        Assert.True(shelf.Delete(first.Name));
        Assert.Equal(["B", "Wolves", "Bears"], Open().Decks.Select(deck => deck.Deck.Title));
    }

    [Fact]
    public void ReadyMadeDecksNeverChange()
    {
        DeckShelf shelf = Open();
        Assert.Contains(
            "Ready-made decks never change", Assert.Throws<ArgumentException>(() => shelf.Save("wolves", CreateFullDeck("X"))).Message, StringComparison.Ordinal);
        _ = Assert.Throws<ArgumentException>(() => shelf.Delete("wolves"));
        Assert.False(shelf.Find("wolves")!.IsOwn);
    }

    [Fact]
    public void TheLastChoiceIsRemembered()
    {
        DeckShelf shelf = Open();
        Assert.Null(shelf.GetChoice("own"));
        string name = shelf.Add(CreateFullDeck("One"))!.Name;
        shelf.Choose("own", name);
        shelf.Choose("enemy", "bears");

        DeckShelf again = Open();
        Assert.Equal(("One", "Bears"), (again.GetChoice("own")!.Deck.Title, again.GetChoice("enemy")!.Deck.Title));
        again.Delete(name);
        Assert.Null(again.GetChoice("own"));

        File.WriteAllText(Path.Combine(folder.Path, "decks", "choices.json"), "[]");
        DeckShelf damaged = Open();
        Assert.Null(damaged.GetChoice("enemy"));
        Assert.Equal(PlayerFileProblem.None, damaged.Problem);
    }

    /// <summary>The new deck gets the number of the old one, also when somebody deleted the file of that one by hand.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ANewDeckIsNotChosenInPlaceOfADeletedOne(bool isDeletedByHand)
    {
        DeckShelf shelf = Open();
        string name = shelf.Add(CreateFullDeck("One"))!.Name;
        shelf.Choose("own", name);
        shelf.Choose("enemy", "bears");

        if (isDeletedByHand)
        {
            File.Delete(Path.Combine(folder.Path, "decks", "deck-1.json"));
            shelf = Open();
        }
        else
        {
            Assert.True(shelf.Delete(name));
        }

        Assert.Equal(name, shelf.Add(CreateFullDeck("Two"))!.Name);
        Assert.Null(shelf.GetChoice("own"));
        Assert.Null(Open().GetChoice("own"));
        Assert.Equal("Bears", Open().GetChoice("enemy")!.Deck.Title);
    }

    [Fact]
    public void WhenNothingCanBeWrittenTheDeckStaysUntilTheGameEnds()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows keeps a file that a program has open.");
        DeckShelf shelf = Open();
        ShelfDeck made = shelf.Add(CreateFullDeck("One"))!;

        using (File.Open(Path.Combine(folder.Path, "decks", "deck-1.json"), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.False(shelf.Save(made.Name, made.Deck with { Title = "Two" }));
            Assert.Equal(("Two", PlayerFileProblem.NotSaved), (shelf.Find(made.Name)!.Deck.Title, shelf.Problem));
            Assert.False(shelf.Delete(made.Name));
            Assert.NotNull(shelf.Find(made.Name));
        }

        Assert.True(shelf.Save(made.Name, made.Deck with { Title = "Three" }));
        Assert.Equal(PlayerFileProblem.None, shelf.Problem);
        Assert.Equal("Three", Open().Find(made.Name)!.Deck.Title);
    }

    [Fact]
    public void AFullShelfTakesNoMoreDecks()
    {
        DeckShelf shelf = new(TestGames.Forest, ReadyMade, PlayerFiles.InMemory(), most: 2, warnings);
        Assert.NotNull(shelf.Add(CreateFullDeck("One")));
        Assert.True(shelf.HasRoom);
        Assert.NotNull(shelf.Add(CreateFullDeck("Two")));
        Assert.False(shelf.HasRoom);
        Assert.Null(shelf.Add(CreateFullDeck("Three")));
        Assert.Equal(4, shelf.Decks.Count);
    }

    private static DeckEntry CreateFullDeck(string title)
    {
        Dictionary<string, int> cards = TestGames.AllCards.Take(13).ToDictionary(name => name, _ => 3);
        cards[TestGames.AllCards[13]] = 1;
        return new DeckEntry { Title = title, Cards = cards };
    }

    private DeckShelf Open()
    {
        return new DeckShelf(TestGames.Forest, ReadyMade, PlayerFiles.InFolder(folder.Path), warnings: warnings);
    }
}
