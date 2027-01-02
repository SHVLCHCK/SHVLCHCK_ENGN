// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.CardMatches.Tests;

public sealed class CardFilesTests
{
    private static readonly string RulesText = File.ReadAllText(Path.Combine(TestGames.DataFolder, "card-rules.json"));
    private static readonly string CardsText = File.ReadAllText(Path.Combine(TestGames.DataFolder, "cards.json"));

    [Fact]
    public void TheSavedSchemasAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (CardRulesFile.Format.CreateSchema(), "schemas/card-rules.schema.json"),
            (CardSetFile.Format.CreateSchema(), "schemas/card-set.schema.json"),
            (CardWordsFile.Format.CreateSchema(), "schemas/card-words.schema.json"),
            (CardDecksFile.Format.CreateSchema(), "schemas/card-decks.schema.json"));
    }

    [Fact]
    public void ACardHasWhatTheFileSays()
    {
        PrintedCard bat = TestGames.Forest.Find("bat")!;

        Assert.Equal(("Bat", "creature", "ash", 2, 2, 1), (bat.Title, bat.Kind, bat.Group, bat.Cost, bat.Attack, bat.Health));
        Assert.Equal([CardKeyword.Flies, CardKeyword.HealsPlayer], bat.Keywords.ToList());
        Assert.Equal(2, bat.Keywords.Count);
        Assert.Equal("Wings", TestGames.Forest.Rules.FindName(CardKeyword.Flies));
        Assert.Null(TestGames.Crowns.Rules.FindName(CardKeyword.Flies));
        Assert.Null(TestGames.Forest.Find("dragon"));
        Assert.Equal(2, TestGames.Forest.Find("loan")!.LocksShards);
    }

    [Fact]
    public void EveryKeywordHasANameInTheTestGame()
    {
        Assert.Equal(Enum.GetValues<CardKeyword>(), TestGames.Forest.Rules.Keywords!.Values.Order());
    }

    [Theory]
    [InlineData("\"most\": 10 },\n  \"turns\"", "\"most\": 3 },\n  \"turns\"", "Only 3 cards fit into a hand")]
    [InlineData("\"timesPutBack\": 1, ", "", "Nobody can put a hand back")]
    [InlineData("\"countsAs\": \"creature\"", "\"countsAs\": \"beast\"", "There is no kind 'beast'")]
    [InlineData("\"countsAs\": \"creature\"", "\"countsAs\": \"captain\"", "cannot count as itself")]
    [InlineData("\"countsAs\": \"creature\"", "\"countsAs\": \"tool\"", "Only one of 'captain' and 'tool' fights")]
    [InlineData("\"countsAs\": \"creature\"", "\"countsAs\": \"trick\"", "does not stay on the table")]
    [InlineData("\"trick\": { \"staysOnTable\": false }", "\"trick\": { \"staysOnTable\": false, \"most\": 2 }", "only for cards that stay")]
    [InlineData("\"trick\": { \"staysOnTable\": false }", "\"trick\": { \"staysOnTable\": false, \"cannotBeCopied\": true }", "'cannotBeCopied' is only for cards that stay")]
    [InlineData("\"fights\": true, \"most\": 7", "\"fights\": true, \"whenFull\": \"oldestLeaves\"", "there is always room")]
    [InlineData("\"Wings\": \"flies\"", "\"Wings\": \"pierces\"", "are the same keyword")]
    [InlineData("\"Twice\": 3 }", "\"Gills\": 3 }", "There is no keyword 'Gills'")]
    [InlineData("{ \"captain\": 4 }", "{ \"tool\": 4 }", "There is no kind 'tool' that fights")]
    [InlineData("\"tool\":", "\"Big Tool\":", "The name 'Big Tool' cannot be used")]
    public void RulesThatCannotWorkAreRefusedWithTheirLine(string oldText, string newText, string expected)
    {
        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => Load(Replace(RulesText, oldText, newText), CardsText));

        Assert.StartsWith("SHV42001: card-rules.json, line ", exception.Message, StringComparison.Ordinal);
        Assert.Contains(expected, exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"kind\": \"trick\", \"cost\": 0", "\"kind\": \"song\", \"cost\": 0", "There is no kind 'song'")]
    [InlineData("\"kind\": \"trick\", \"cost\": 0", "\"kind\": \"trick\", \"attack\": 1", "does not fight, so it cannot have 'attack'")]
    [InlineData("\"kind\": \"trick\", \"cost\": 0", "\"kind\": \"trick\", \"isToken\": true", "A token has to stay on the table")]
    [InlineData("\"kind\": \"trick\", \"cost\": 0", "\"kind\": \"trick\", \"cost\": 11", "nobody can have more than 10 shards")]
    [InlineData("\"attack\": 0, \"health\": 5", "\"attack\": 0", "needs 'attack' and 'health'")]
    [InlineData("[\"Ward\"]", "[\"Armor\"]", "There is no keyword 'Armor'")]
    [InlineData("[\"Ward\"]", "[\"Ward\", \"Ward\"]", "is there twice")]
    [InlineData("\"wolf\":", "\"Gray Wolf\":", "The name 'Gray Wolf' cannot be used")]
    public void CardsThatCannotWorkAreRefusedWithTheirLine(string oldText, string newText, string expected)
    {
        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => Load(RulesText, Replace(CardsText, oldText, newText)));

        Assert.StartsWith("SHV42001: cards.json, line ", exception.Message, StringComparison.Ordinal);
        Assert.Contains(expected, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void WithoutShardsNothingCanCostSomething()
    {
        string crowns = File.ReadAllText(Path.Combine(TestGames.DataFolder, "Crowns", "cards.json"));
        string rules = File.ReadAllText(Path.Combine(TestGames.DataFolder, "Crowns", "card-rules.json"));
        ShvlchckException exception = Assert.Throws<ShvlchckException>(
            () => Load(rules, Replace(crowns, "\"kind\": \"secret\"", "\"kind\": \"secret\", \"cost\": 1, \"locksShards\": 1")));

        Assert.Contains("The rules have no 'shards', so nobody could pay for it", exception.Message, StringComparison.Ordinal);
        Assert.Contains("The rules have no 'shards'. Leave it out", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TwoFilesCannotHaveTheSameCard()
    {
        using TestFolder folder = new();
        folder.Write("card-rules.json", RulesText);
        folder.Write("cards.json", CardsText);
        folder.Write("more.json", """{ "formatVersion": 1, "cards": { "mouse": { "title": "Mouse", "kind": "trick" } } }""");
        using GameData data = GameData.OpenFolder(folder.Path);
        CardRulesFile rules = CardRulesFile.Load(data, "card-rules.json");
        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => CardCatalog.Load(data, rules, "cards.json", "more.json"));

        Assert.StartsWith("SHV42001: more.json, line 1", exception.Message, StringComparison.Ordinal);
        Assert.Contains("Another file has a card 'mouse' already", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ADeckIsCheckedAgainstTheRules()
    {
        string[] right = [.. TestGames.AllCards.Concat(TestGames.AllCards).Take(40)];
        Assert.Empty(TestGames.Forest.CheckDeck(right));
        Assert.Equal([new DeckMistake(DeckMistakeKind.TooFewCards, null, 39)], TestGames.Forest.CheckDeck([.. right.Skip(1)]));
        Assert.Equal([new DeckMistake(DeckMistakeKind.TooManyCards, null, 41)], TestGames.Forest.CheckDeck([.. right, "king"]));

        string[] others = [.. TestGames.AllCards.Where(name => name != "wolf")];
        string[] wrong = [.. TestGames.Repeat("wolf", 4), "sprout", "dragon", .. others.Concat(others).Take(34)];
        Assert.Equal(
            [
                new DeckMistake(DeckMistakeKind.TooManyCopies, "wolf", 4),
                new DeckMistake(DeckMistakeKind.IsToken, "sprout", 1),
                new DeckMistake(DeckMistakeKind.UnknownCard, "dragon", 1),
            ],
            TestGames.Forest.CheckDeck(wrong));
    }

    private static string Replace(string text, string oldText, string newText)
    {
        string changed = text.ReplaceLineEndings("\n").Replace(oldText, newText, StringComparison.Ordinal);
        Assert.NotEqual(text.ReplaceLineEndings("\n"), changed);
        return changed;
    }

    private static void Load(string rules, string cards)
    {
        using TestFolder folder = new();
        folder.Write("card-rules.json", rules);
        folder.Write("cards.json", cards);
        using GameData data = GameData.OpenFolder(folder.Path);
        _ = CardCatalog.Load(data, CardRulesFile.Load(data, "card-rules.json"), "cards.json");
    }
}
