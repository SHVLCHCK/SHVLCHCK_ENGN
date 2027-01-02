// 270102_code
// 270102_documentation
using Shvlchck.CardMatches;
using Shvlchck.CardMatches.Tests;

namespace Shvlchck.CardCollections.Tests;

/// <summary>Looking for cards by what they are and by words.</summary>
public sealed class CardSearchTests
{
    private static readonly CardOrder ByCost = new("cost", CardOrder.ByCost);

    private readonly CardSearch search = Create(TestGames.Forest);

    [Fact]
    public void AtFirstAllCardsAreThere()
    {
        Assert.Equal((24, 24, false), (search.CardCount, search.Found.Count, search.IsNarrowed));
        Assert.Equal(["Feast", "Bridge", "Fast Hound", "Field Mouse"], search.Found.Take(4).Select(card => card.Title));
    }

    /// <summary>Each value of each trait finds exactly the cards that have it, which the test finds in its own way.</summary>
    [Fact]
    public void EachValueFindsItsCards()
    {
        AssertFinds("kind", "trick", card => card.Kind == "trick");
        AssertFinds("group", "oak", card => card.Group == "oak");
        AssertFinds("group", "none", card => card.Group is null);
        AssertFinds("cost", "0", card => card.Cost == 0);
        AssertFinds("cost", "4", card => card.Cost >= 4);
        AssertFinds("keyword", "Wings", card => card.Keywords.Contains(CardKeyword.Flies));
    }

    [Fact]
    public void TwoValuesOfOneTraitGiveTheCardsOfBoth()
    {
        search.Toggle("kind", "trick");
        search.Toggle("kind", "answer");
        Assert.Equal(["feast", "fog", "loan"], Names());

        search.Toggle("kind", "trick");
        Assert.Equal(["fog"], Names());
    }

    /// <summary>Who looks for two keywords wants a card with both of them.</summary>
    [Fact]
    public void ACardNeedsAllChosenKeywords()
    {
        search.Toggle("keyword", "Wings");
        Assert.Equal(["bat", "hawk"], Names());
        Assert.Equal((1, 0), (search.Count("keyword", "Leech"), search.Count("keyword", "Rush")));
        search.Toggle("keyword", "Leech");
        Assert.Equal(["bat"], Names());
    }

    [Fact]
    public void TraitsAndWordsGoTogether()
    {
        search.Toggle("group", "oak");
        search.Toggle("cost", "2");
        search.LookFor("UN");
        Assert.Equal(["hunter"], Names());
        Assert.Equal(["2"], search.GetChosen("cost"));
        Assert.Empty(search.GetChosen("kind"));
        Assert.True(search.IsNarrowed);

        // The number of a button ignores what is chosen of the same trait, because both would count then.
        Assert.Equal((1, 0), (search.Count("cost", "2"), search.Count("cost", "3")));
        search.LookFor("");
        Assert.Equal((3, 2), (search.Count("cost", "3"), search.Count("cost", "1")));

        search.Clear();
        Assert.Equal((24, false, ""), (search.Found.Count, search.IsNarrowed, search.Words));
    }

    [Theory]
    [InlineData("the", "king queen")]
    [InlineData("queen the", "queen")]
    [InlineData("  WOLF ", "wolf")]
    [InlineData("volê", "")]
    [InlineData("wólf", "wolf")]
    [InlineData("rush", "hound")]
    public void WordsAreFoundInTitlesAndTexts(string words, string expected)
    {
        search.LookFor(words);
        Assert.Equal(expected, string.Join(' ', Names()));
    }

    [Fact]
    public void CardsWithTheWordsInTheirTitlesComeFirst()
    {
        CardSearch titles = new(
            TestGames.Forest.Cards.Where(card => !card.IsToken), [], ByCost, card => card.Name == "mouse" ? "It fears a hawk." : "");
        titles.LookFor("hawk");
        Assert.Equal(["hawk", "mouse"], titles.Found.Select(card => card.Name));
    }

    [Fact]
    public void AnOrderPutsEqualCardsByTheirTitles()
    {
        search.Toggle("cost", "3");
        search.SortBy(new CardOrder("title"));
        Assert.Equal(["Boar", "Fencer", "Juggler", "Monk", "The King", "The Queen", "Turtle"], search.Found.Select(card => card.Title));

        string[] groups = ["oak", "ash"];
        search.SortBy(new CardOrder("group", CardOrder.By(card => card.Group is null ? groups.Length : Array.IndexOf(groups, card.Group)), CardOrder.ByCost));
        Assert.Equal(["Boar", "Juggler", "The Queen", "Fencer", "The King", "Monk", "Turtle"], search.Found.Select(card => card.Title));
        Assert.Equal("group", search.Order.Name);
    }

    [Fact]
    public void AWrongNameIsExplained()
    {
        Assert.Contains(
            "There is no trait 'color'. The traits are 'group', 'kind', 'cost', 'keyword'.",
            Assert.Throws<ArgumentException>(() => search.Toggle("color", "red")).Message,
            StringComparison.Ordinal);
        _ = Assert.Throws<ArgumentException>(() => new CardSearch([], [CardTrait.ForKind(), CardTrait.ForKind()], ByCost));
    }

    /// <summary>A game without groups, costs and keywords only looks for what it has.</summary>
    [Fact]
    public void ASmallGameHasOnlyItsKinds()
    {
        CardSearch crowns = new(TestGames.Crowns.Cards, [CardTrait.ForKind()], new CardOrder("title"));
        crowns.Toggle("kind", "crown");
        Assert.Equal(["Gold Crown", "Iron Crown"], crowns.Found.Select(card => card.Title));
        Assert.Empty(CardTrait.ForKeywords(TestGames.Crowns.Rules).GetValues(crowns.Found[0]));
    }

    private static CardSearch Create(CardCatalog catalog)
    {
        CardTrait keywords = CardTrait.ForKeywords(catalog.Rules);
        return new CardSearch(
            catalog.Cards.Where(card => !card.IsToken),
            [CardTrait.ForGroup(withoutGroup: "none"), CardTrait.ForKind(), CardTrait.ForCost(4), keywords],
            ByCost,
            card => string.Join(' ', keywords.GetValues(card)));
    }

    private void AssertFinds(string trait, string value, Func<PrintedCard, bool> isRight)
    {
        int count = search.Count(trait, value);
        search.Toggle(trait, value);
        string[] expected = [.. TestGames.Forest.Cards.Where(card => !card.IsToken && isRight(card)).Select(card => card.Name).Order()];
        Assert.NotEmpty(expected);
        Assert.Equal(expected, Names());
        Assert.Equal(expected.Length, count);
        Assert.True(search.IsChosen(trait, value));
        search.Toggle(trait, value);
        Assert.False(search.IsChosen(trait, value));
    }

    private string[] Names()
    {
        return [.. search.Found.Select(card => card.Name).Order()];
    }
}
