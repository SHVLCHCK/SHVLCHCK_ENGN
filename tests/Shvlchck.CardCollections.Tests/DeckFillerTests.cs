// 270102_code
// 270102_documentation
using Shvlchck.CardMatches;
using Shvlchck.CardMatches.Tests;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.CardCollections.Tests;

/// <summary>Filling the rest of a deck, and the file that says what is good.</summary>
public sealed class DeckFillerTests
{
    private static readonly CardCatalog Forest = TestGames.Forest;
    private static readonly DeckEntry Empty = new() { Title = "Test", Cards = new Dictionary<string, int>() };

    /// <summary>A deck of 24 cards, so that one group and the cards without one are enough.</summary>
    private static readonly CardCatalog Small = TestGames.Change(rules => rules with { Deck = rules.Deck with { Cards = 24 } });

    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((DeckFillingFile.Format.CreateSchema(), "schemas/deck-filling.schema.json"));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void AnEmptyDeckBecomesOneWithWhichSomebodyCanPlay(int seed)
    {
        DeckEntry full = new DeckFiller(Forest, new DeckFillingFile { Chance = 1 }).Fill(Empty, new RandomNumbers(seed));
        Assert.Empty(Forest.CheckDeck(full.ListCards()));
        Assert.Equal("Test", full.Title);
        Assert.Empty(Empty.Cards);
    }

    [Fact]
    public void WhatIsThereStaysAndDecidesTheGroup()
    {
        DeckEntry begun = CreateDeck(("giant", 1), ("bat", 2), ("wolf", 1));
        DeckEntry full = new DeckFiller(Small, new DeckFillingFile()).Fill(begun, new RandomNumbers(1), group: "oak");
        Assert.Equal("ash", full.Group);
        Assert.All(begun.Cards, card => Assert.True(full.Cards[card.Key] >= card.Value));
        Assert.Equal(1, full.Cards["wolf"]);
        Assert.DoesNotContain(full.Cards.Keys, name => name != "wolf" && Small.Find(name)!.Group == "oak");
    }

    [Fact]
    public void TheGameCanChooseTheGroupOfAnEmptyDeck()
    {
        DeckFiller filler = new(Small, new DeckFillingFile { ForNoGroup = 1 });
        Assert.Equal("oak", filler.Fill(Empty, new RandomNumbers(1), "oak").Group);
        Assert.Equal("ash", filler.Fill(Empty, new RandomNumbers(1), "ash").Group);
    }

    [Fact]
    public void TheCostsAreSpreadAsTheFileSays()
    {
        DeckFillingFile numbers = new() { Costs = [0, 1, 2, 1], ForCost = 10 };
        DeckEntry full = new DeckFiller(Small, numbers).Fill(Empty, new RandomNumbers(1), "oak");
        Assert.Equal([0, 6, 12, 6], new DeckDraft(Small, full).CountCosts(3));
    }

    [Fact]
    public void TheKindsAreSpreadAsTheFileSays()
    {
        DeckFillingFile numbers = new() { Kinds = new Dictionary<string, double> { ["creature"] = 20, ["captain"] = 1, ["answer"] = 3 }, ForKind = 10 };
        DeckDraft full = new(Small, new DeckFiller(Small, numbers).Fill(Empty, new RandomNumbers(1), "oak"));
        Assert.Equal((20, 1, 3, 0), (full.CountKind("creature"), full.CountKind("captain"), full.CountKind("answer"), full.CountKind("tool")));
    }

    /// <summary>A bear of 4/4 is worth more than a troll of 3/3, and a deck with wings gets more of them.</summary>
    [Fact]
    public void GoodCardsAndThoseThatFitComeFirst()
    {
        IReadOnlyDictionary<PrintedCard, double> worth = CardWorth.Compare(Forest);
        Assert.True(worth[Forest.Find("bear")!] > worth[Forest.Find("troll")!]);
        Assert.All(worth.Values, number => Assert.InRange(number, 0, 1));

        CardCatalog five = TestGames.Change(rules => rules with { Deck = rules.Deck with { Cards = 5 } });
        DeckFiller filler = new(five, new DeckFillingFile { ForCommon = 5 }, [CardTrait.ForKeywords(five.Rules)]);
        DeckEntry full = filler.Fill(CreateDeck(("bat", 1)), new RandomNumbers(1));
        Assert.Equal((3, 2), (full.Cards["bat"] + full.Cards["hawk"] - 2, full.Cards.Count));
    }

    [Fact]
    public void CopiesAndLabelsCount()
    {
        CardCatalog six = TestGames.Change(rules => rules with { Deck = rules.Deck with { Cards = 6 } });
        Assert.Equal(6, new DeckFiller(six, new DeckFillingFile { ForCopy = 1 }).Fill(Empty, new RandomNumbers(1)).Cards.Count);

        DeckFillingFile numbers = new() { Labels = new Dictionary<string, double> { ["short"] = 2 } };
        DeckFiller filler = new(six, numbers, getLabel: card => card.Name.Length == 3 ? "short" : "long");
        DeckEntry full = filler.Fill(Empty, new RandomNumbers(1), "ash");
        Assert.Equal(3, full.Cards["bat"]);

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => new DeckFiller(six, numbers));
        Assert.StartsWith("SHV46001: No card has these labels, which the file for filling decks names: short.", mistake.Message, StringComparison.Ordinal);
    }

    /// <summary>A card that the game no longer has counts, and stays for the player to take out.</summary>
    [Fact]
    public void AnUnknownCardStays()
    {
        DeckEntry full = new DeckFiller(Small, new DeckFillingFile()).Fill(CreateDeck(("dragon", 2)), new RandomNumbers(1));
        Assert.Equal((2, 24), (full.Cards["dragon"], full.Cards.Values.Sum()));
    }

    [Fact]
    public void AGameWithoutGroupsAndCostsWorksToo()
    {
        DeckFillingFile numbers = new() { Kinds = new Dictionary<string, double> { ["crown"] = 2, ["secret"] = 1 }, ForKind = 1, ForCost = 1, ForWorth = 1 };
        DeckEntry full = new DeckFiller(TestGames.Crowns, numbers).Fill(Empty, new RandomNumbers(1));
        Assert.Empty(TestGames.Crowns.CheckDeck(full.ListCards()));
        Assert.Equal((4, null), (full.Cards["whisper"], full.Group));
    }

    /// <summary>With too few different cards, the deck gets all that there are, and says what is missing.</summary>
    [Fact]
    public void TooFewCardsEndTheFilling()
    {
        CardCatalog large = TestGames.Change(rules => rules with { Deck = rules.Deck with { Cards = 100 } });
        DeckEntry full = new DeckFiller(large, new DeckFillingFile()).Fill(Empty, new RandomNumbers(1));
        Assert.Equal(72, full.Cards.Values.Sum());
    }

    [Theory]
    [InlineData("\"kinds\": { \"dragon\": 1 }", "deck-filling.json, line 1, column 35: There is no kind 'dragon' in the rules. The kinds are 'creature',")]
    [InlineData("\"costs\": [0, 0]", "deck-filling.json, line 1, column 32: No number in 'costs' is above 0")]
    [InlineData("\"kinds\": {}", "No number in 'kinds' is above 0")]
    public void AMistakeIsReportedWithItsPlace(string part, string expected)
    {
        using TestFolder folder = new();
        folder.Write("deck-filling.json", $$"""{ "formatVersion": 1, {{part}} }""");
        using GameData data = GameData.OpenFolder(folder.Path);
        string message = Assert.Throws<ShvlchckException>(() => DeckFillingFile.Load(data, Forest, "deck-filling.json")).Message;
        Assert.StartsWith("SHV46001: ", message, StringComparison.Ordinal);
        Assert.Contains(expected, message, StringComparison.Ordinal);
    }

    [Fact]
    public void AGoodFileIsRead()
    {
        using TestFolder folder = new();
        folder.Write("deck-filling.json", """{ "formatVersion": 1, "costs": [0, 1], "forCost": 2 }""");
        using GameData data = GameData.OpenFolder(folder.Path);
        DeckFillingFile file = DeckFillingFile.Load(data, Forest, "deck-filling.json");
        Assert.Equal([0, 1], file.Costs!);
        Assert.Equal(2, file.ForCost);
    }

    private static DeckEntry CreateDeck(params (string Name, int Count)[] cards)
    {
        return new DeckEntry { Title = "Test", Cards = cards.ToDictionary(card => card.Name, card => card.Count) };
    }
}
