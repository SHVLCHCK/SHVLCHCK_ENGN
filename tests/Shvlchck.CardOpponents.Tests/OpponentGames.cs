// 270101_code
// 270101_documentation
using System.Text.RegularExpressions;
using Shvlchck.CardMatches;
using Shvlchck.CardMatches.Tests;
using Shvlchck.Core;

namespace Shvlchck.CardOpponents.Tests;

/// <summary>The cards of the forest in a game in which cards cost nothing.</summary>
internal static class OpponentGames
{
    public static CardCatalog WithoutShards { get; } = LoadWithoutShards();

    private static CardCatalog LoadWithoutShards()
    {
        using TestFolder folder = new();
        string cards = File.ReadAllText(Path.Combine(TestGames.DataFolder, "cards.json"));
        folder.Write("cards.json", Regex.Replace(cards, ", \"(cost|locksShards)\": [0-9]+", ""));
        using GameData data = GameData.OpenFolder(folder.Path);
        return CardCatalog.Load(data, TestGames.Forest.Rules with { Shards = null }, "cards.json");
    }
}
