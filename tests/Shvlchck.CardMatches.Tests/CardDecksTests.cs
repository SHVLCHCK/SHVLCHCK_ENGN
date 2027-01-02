// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.CardMatches.Tests;

public sealed class CardDecksTests
{
    /// <summary>A deck in the rules of these tests has 3 cards, at most 2 of each.</summary>
    private static readonly CardCatalog Small = TestGames.Change(rules => rules with { Deck = new DeckRules { Cards = 3, MostCopies = 2, WhenEmpty = EmptyDeck.Loses } });

    [Fact]
    public void ADeckListsItsCardsInTheOrderOfTheFile()
    {
        DeckEntry deck = Load("""
            { "formatVersion": 1, "decks": {
              "first-deck": { "title": "First Deck", "about": "Bats at night.", "group": "ash", "cards": { "loan": 1, "bat": 2 } } } }
            """).Decks["first-deck"];

        Assert.Equal(("First Deck", "Bats at night.", "ash"), (deck.Title, deck.About, deck.Group));
        Assert.Equal(["loan", "bat", "bat"], deck.ListCards());
        Assert.Empty(Small.CheckDeck(deck.ListCards()));
    }

    [Theory]
    [InlineData("\"bat\": 1", "line 5, column 16: The rules want 3 cards, and the deck has 1. Add 2.")]
    [InlineData("\"bat\": 2, \"loan\": 2", "line 5, column 16: The rules want 3 cards, and the deck has 4. Remove 1.")]
    [InlineData("\"bat\": 3", "line 5, column 19: 'bat' is there 3 times, and the rules allow 2. Lower it.")]
    [InlineData("\"bat\": 2, \"dragon\": 1", "line 5, column 29: There is no card 'dragon' in the card files.")]
    [InlineData("\"bat\": 2, \"sprout\": 1", "line 5, column 29: 'sprout' is a token, and cannot be in a deck.")]
    public void ADeckThatCannotBePlayedIsRefusedWithItsPlace(string cards, string expected)
    {
        string file = $$"""
            { "formatVersion": 1,
              "decks": {
                "first-deck": {
                  "title": "First Deck",
                  "cards": { {{cards}} } } } }
            """;
        string message = Assert.Throws<ShvlchckException>(() => Load(file)).Message;

        Assert.StartsWith("SHV42001: decks.json, line ", message, StringComparison.Ordinal);
        Assert.Contains($"decks.json, {expected}", message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("First Deck", "ash", "The name 'First Deck' cannot be used")]
    [InlineData("first-deck", "sea", "No card has the group 'sea'. The groups are ")]
    public void AWrongNameOrGroupIsRefused(string name, string group, string expected)
    {
        string file = $$"""{ "formatVersion": 1, "decks": { "{{name}}": { "title": "A", "group": "{{group}}", "cards": { "bat": 2, "loan": 1 } } } }""";

        Assert.Contains(expected, Assert.Throws<ShvlchckException>(() => Load(file)).Message, StringComparison.Ordinal);
    }

    private static CardDecksFile Load(string file)
    {
        using TestFolder folder = new();
        folder.Write("decks.json", file);
        using GameData data = GameData.OpenFolder(folder.Path);
        return CardDecksFile.Load(data, Small, "decks.json");
    }
}
