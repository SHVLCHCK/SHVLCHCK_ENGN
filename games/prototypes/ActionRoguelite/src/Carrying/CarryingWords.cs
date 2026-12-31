// 261231_code
// 261231_documentation
using System.Globalization;

namespace Shvlchck.Games.ActionRoguelite.Carrying;

/// <summary>Puts the names and numbers of things into texts.</summary>
internal static class CarryingWords
{
    /// <summary>Puts what the last news of a visit are about into a text.</summary>
    public static string Fill(string text, RoomVisit visit)
    {
        return Fill(text, visit.News, visit.Belongings);
    }

    /// <summary>Puts what a piece of news is about into a text.</summary>
    public static string Fill(string text, CarryingNews news, Belongings belongings)
    {
        string thing = news.Thing is string name ? Name(belongings.Rules, name, news.Count) : "";
        return text
            .Replace("{thing}", thing, StringComparison.Ordinal)
            .Replace("{cakes}", belongings.Cakes.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    /// <summary>Names a thing with its number when there are more of it.</summary>
    public static string Name(CarryingRules rules, string thing, int count)
    {
        string name = rules.Finds.Things[thing].Name;
        return count > 1 ? string.Create(CultureInfo.InvariantCulture, $"{name} x {count}") : name;
    }
}
