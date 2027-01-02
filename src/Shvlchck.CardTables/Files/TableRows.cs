// 270102_code
// 270102_documentation
using Shvlchck.CardMatches;

namespace Shvlchck.CardTables;

/// <summary>Lists the rows on the table that the rules of a game need.</summary>
internal static class TableRows
{
    /// <summary>Lists the kinds of cards with a row of their own, as the rules have them one after the other.</summary>
    public static IEnumerable<string> List(CardRulesFile rules)
    {
        return rules.Kinds.Where(kind => kind.Value is { StaysOnTable: true, CountsAs: null }).Select(kind => kind.Key);
    }

    /// <summary>Lists those of them that attack and block.</summary>
    public static IEnumerable<string> ListFighting(CardRulesFile rules)
    {
        return List(rules).Where(kind => rules.Kinds[kind].Fights == true);
    }
}
