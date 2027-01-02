// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.CardMatches.Tests;

/// <summary>
/// The games of the tests: one with everything but abilities, the same one with cards that have them, and a small one without shards and without
/// fights.
/// </summary>
internal static class TestGames
{
    public static string DataFolder { get; } = Path.Combine(AppContext.BaseDirectory, "Data");

    public static CardCatalog Forest { get; } = Load(DataFolder);

    /// <summary>The cards of the forest, and many with abilities.</summary>
    public static CardCatalog Wild { get; } = LoadWith("powers.json");

    /// <summary>The cards of the forest, and one for each form of ability that the 274 cards of a whole game have.</summary>
    public static CardCatalog Lines { get; } = LoadWith("lines.json");

    public static CardCatalog Crowns { get; } = Load(Path.Combine(DataFolder, "Crowns"));

    /// <summary>One of every card that can be in a deck, in the order of the file.</summary>
    public static IReadOnlyList<string> AllCards { get; } = [.. Forest.Cards.Where(card => !card.IsToken).Select(card => card.Name)];

    /// <summary>The same cards with other rules.</summary>
    public static CardCatalog Change(Func<CardRulesFile, CardRulesFile> change)
    {
        using GameData data = GameData.OpenFolder(DataFolder);
        return CardCatalog.Load(data, change(Forest.Rules), "cards.json");
    }

    public static IReadOnlyList<string> Repeat(string name, int count)
    {
        return [.. Enumerable.Repeat(name, count)];
    }

    /// <summary>The forest without a first hand, and with more cards that a test writes down.</summary>
    /// <param name="cards">The cards with their names, as in a card file, without the braces around all of them.</param>
    /// <param name="change">Changes the rules, or null for leaving them.</param>
    public static CardCatalog Add(string cards, Func<CardRulesFile, CardRulesFile>? change = null)
    {
        using TestFolder folder = new();
        folder.Write("more.json", $$"""{ "formatVersion": 1, "cards": { {{cards}} } }""");
        File.Copy(Path.Combine(DataFolder, "cards.json"), Path.Combine(folder.Path, "cards.json"));
        using GameData data = GameData.OpenFolder(folder.Path);
        CardRulesFile rules = Forest.Rules with { Hand = new HandRules { AtStart = 0, Most = 10 } };
        return CardCatalog.Load(data, change is null ? rules : change(rules), "cards.json", "more.json");
    }

    private static CardCatalog LoadWith(string moreCards)
    {
        using GameData data = GameData.OpenFolder(DataFolder);
        return CardCatalog.Load(data, CardRulesFile.Load(data, "card-rules.json"), "cards.json", moreCards);
    }

    private static CardCatalog Load(string folder)
    {
        using GameData data = GameData.OpenFolder(folder);
        return CardCatalog.Load(data, CardRulesFile.Load(data, "card-rules.json"), "cards.json");
    }
}
