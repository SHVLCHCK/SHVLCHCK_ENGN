// 261231_code
// 261231_documentation
using System.Globalization;

namespace Shvlchck.Games.Spaces.Shared;

/// <summary>Puts numbers and names into the texts of the data files.</summary>
internal static class SpaceTexts
{
    /// <summary>Replaces each name in braces, such as <c>{beaten}</c>, by its value. Other names in braces stay, because they are keys.</summary>
    public static string Fill(this string text, params ReadOnlySpan<(string Name, object Value)> values)
    {
        foreach ((string name, object value) in values)
        {
            text = text.Replace($"{{{name}}}", Convert.ToString(value, CultureInfo.InvariantCulture), StringComparison.Ordinal);
        }

        return text;
    }
}
