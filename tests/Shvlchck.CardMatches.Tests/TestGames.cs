// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.CardMatches.Tests;

/// <summary>The two games of the tests: one with everything, and a small one without shards and without fights.</summary>
internal static class TestGames
{
    public static string DataFolder { get; } = Path.Combine(AppContext.BaseDirectory, "Data");

    public static CardCatalog Forest { get; } = Load(DataFolder);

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

    private static CardCatalog Load(string folder)
    {
        using GameData data = GameData.OpenFolder(folder);
        return CardCatalog.Load(data, CardRulesFile.Load(data, "card-rules.json"), "cards.json");
    }
}
