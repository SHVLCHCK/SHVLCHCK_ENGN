// 270101_code
// 270101_documentation
using System.Globalization;

namespace Shvlchck.Core;

/// <summary>Puts numbers and names into the texts of data files.</summary>
public static class FilledText
{
    /// <summary>
    /// Replaces names in braces by their values, such as <c>{beaten}</c> in <c>Beaten: {beaten}</c>. Other names in braces stay, because they
    /// can be the names of keys.
    /// </summary>
    /// <param name="text">The text from a data file.</param>
    /// <param name="values">The names without their braces, each with its value. Numbers have a dot and not a comma.</param>
    /// <returns>The text with the values.</returns>
    public static string Fill(this string text, params ReadOnlySpan<(string Name, object Value)> values)
    {
        ArgumentNullException.ThrowIfNull(text);

        foreach ((string name, object value) in values)
        {
            text = text.Replace($"{{{name}}}", Convert.ToString(value, CultureInfo.InvariantCulture), StringComparison.Ordinal);
        }

        return text;
    }
}
