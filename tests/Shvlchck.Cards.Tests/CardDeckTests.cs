// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cards.Tests;

public sealed class CardDeckTests
{
    private static readonly string DataFolder = Path.Combine(AppContext.BaseDirectory, "Data");
    private static readonly string FileText = File.ReadAllText(Path.Combine(DataFolder, "cards.json"));

    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((CardsFile.Format.CreateSchema(), "schemas/cards.schema.json"));
    }

    [Fact]
    public void AFileBecomesADeckInItsOrder()
    {
        using GameData data = GameData.OpenFolder(DataFolder);
        CardDeck deck = CardDeck.Load(data, "cards.json");

        Assert.Equal(55, deck.Count);
        Assert.Equal(new CardKind("red-1", "red", 1), deck[0]);
        Assert.Equal(new CardKind("blue-1", "blue", 1), deck[13]);
        Assert.Equal(new CardKind("joker"), deck[52]);
        Assert.Equal(deck[52], deck[53]);
        Assert.Equal(new CardKind("shovel", "red", 20), deck[54]);
    }

    [Theory]
    [InlineData("\"highestNumber\": 13", "\"highestNumber\": 0", "line 5", "below 'lowestNumber'")]
    [InlineData("\"green\"", "\"red\"", "line 5", "The group 'red' has some of these numbers already")]
    [InlineData("\"name\": \"shovel\"", "\"name\": \"joker\"", "line 9", "a card with the name 'joker' already")]
    [InlineData("\"name\": \"shovel\"", "\"name\": \"red-7\"", "line 9", "a card with the name 'red-7' already")]
    public void WhatDoesNotFitTogetherIsRefusedWithItsLine(string oldText, string newText, string line, string expected)
    {
        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => LoadText(FileText.Replace(oldText, newText, StringComparison.Ordinal)));

        Assert.Equal("SHV39001", exception.Code);
        Assert.Contains("cards.json, " + line, exception.Message, StringComparison.Ordinal);
        Assert.Contains(expected, exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{ "formatVersion": 1 }""", "The deck has no cards")]
    [InlineData(
        """{ "formatVersion": 1, "series": [{ "groups": ["a", "b"], "lowestNumber": 1, "highestNumber": 100, "copies": 6 }] }""",
        "more than 1000 cards")]
    public void ADeckNeedsCardsButNotTooMany(string text, string expected)
    {
        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => LoadText(text));
        Assert.Equal("SHV39001", exception.Code);
        Assert.Contains(expected, exception.Message, StringComparison.Ordinal);
        _ = Assert.Throws<ArgumentException>(() => new CardDeck([]));
    }

    private static CardDeck LoadText(string text)
    {
        string folder = Directory.CreateTempSubdirectory("shvlchck-cards-").FullName;

        try
        {
            File.WriteAllText(Path.Combine(folder, "cards.json"), text);
            using GameData data = GameData.OpenFolder(folder);
            return CardDeck.Load(data, "cards.json");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
