// 270101_code
// 270101_documentation
using Shvlchck.CardMatches;
using Shvlchck.CardMatches.Tests;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.CardOpponents.Tests;

/// <summary>The file with what an opponent likes, and what somebody is told who makes a mistake in it.</summary>
public sealed class CardOpponentFileTests
{
    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((CardOpponentFile.Format.CreateSchema(), "schemas/card-opponent.schema.json"));
    }

    [Fact]
    public void EverythingCanBeLeftOut()
    {
        Assert.Equal(new CardOpponentFile(), Load("", TestGames.Crowns));
    }

    [Theory]
    [InlineData("\"shards\": { \"cards\": { \"kinds\": { \"dragon\": 1 } } }", "line 2, column 36: There is no kind 'dragon' in the rules. The kinds are 'creature',")]
    [InlineData("\"plays\": { \"kinds\": { \"dragon\": {} } }", "line 2, column 24: There is no kind 'dragon' in the rules.")]
    [InlineData("\"plays\": { \"kinds\": { \"answer\": {} } }", "'answer' is never played in the own turn. Its numbers are in 'reactions'.")]
    [InlineData("\"plays\": { \"kinds\": { \"trick\": { \"forAttack\": 1 } } }", "'trick' does not fight")]
    [InlineData("\"plays\": { \"kinds\": { \"trick\": { \"forReplacing\": 1 } } }", "'trick' is used up")]
    [InlineData("\"firstHand\": { \"cheapCost\": 4, \"expensiveCost\": 4 }", "A card that costs 4 would be cheap and expensive at once.")]
    [InlineData("\"shards\": { \"alwaysBelow\": 6, \"mostlyBelow\": 5 }", "With fewer than 6 shards, the opponent always wants one more, so 5 says nothing.")]
    public void AMistakeIsReportedWithItsPlace(string part, string expected)
    {
        string message = Assert.Throws<ShvlchckException>(() => Load($",\n{part}", TestGames.Forest)).Message;

        Assert.StartsWith("SHV43001: card-opponent.json, line 2, column ", message, StringComparison.Ordinal);
        Assert.Contains(expected, message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("shards", "The rules have no shards")]
    [InlineData("fights", "No kind in the rules fights")]
    [InlineData("reactions", "No kind in the rules is a reaction")]
    public void NumbersForSomethingThatTheGameDoesNotHaveAreRefused(string part, string expected)
    {
        string message = Assert.Throws<ShvlchckException>(() => Load($", \"{part}\": {{}}", TestGames.Crowns)).Message;
        Assert.Contains($"{expected}", message, StringComparison.Ordinal);
        Assert.Contains($"Remove '{part}'.", message, StringComparison.Ordinal);
    }

    [Fact]
    public void LabelsNeedAFunctionAndCardsThatHaveThem()
    {
        CardOpponentFile numbers = Load(""", "shards": { "cards": { "labels": { "rare": 3 } } }""", TestGames.Forest);

        _ = Assert.Throws<ArgumentException>(() => new CardOpponent(TestGames.Forest, numbers));
        string message = Assert.Throws<ShvlchckException>(() => new CardOpponent(TestGames.Forest, numbers, _ => "common")).Message;
        Assert.Contains("No card has these labels, which the file of the opponent names: rare. The cards have common.", message, StringComparison.Ordinal);
    }

    private static CardOpponentFile Load(string parts, CardCatalog catalog)
    {
        using TestFolder folder = new();
        folder.Write("card-opponent.json", $$"""{ "formatVersion": 1{{parts}} }""");
        using GameData data = GameData.OpenFolder(folder.Path);
        return CardOpponentFile.Load(data, catalog, "card-opponent.json");
    }
}
