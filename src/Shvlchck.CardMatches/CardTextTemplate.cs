// 270101_code
// 270101_documentation
using System.Text.RegularExpressions;

namespace Shvlchck.CardMatches;

/// <summary>Puts values into a text at the names in braces, such as <c>{amount}</c>.</summary>
internal static partial class CardTextTemplate
{
    /// <param name="template">The text. Its names are known, because the file was checked.</param>
    /// <param name="values">What comes in the place of each name.</param>
    public static string Fill(string template, params ReadOnlySpan<(string Name, string Value)> values)
    {
        Dictionary<string, string> byName = new(StringComparer.OrdinalIgnoreCase);

        foreach ((string name, string value) in values)
        {
            byName.Add(name, value);
        }

        return NameInBraces().Replace(template, match =>
        {
            string name = match.Groups[1].Value;
            return char.IsUpper(name[0]) ? BeginBig(byName[name]) : byName[name];
        });
    }

    public static string BeginBig(string text)
    {
        return text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];
    }

    /// <summary>Finds what is wrong with the names in braces.</summary>
    /// <param name="template">The text.</param>
    /// <param name="names">All names that it can have.</param>
    /// <param name="optional">One of them that it does not need, or null.</param>
    /// <returns>What is wrong, or null.</returns>
    public static string? FindMistake(string template, IReadOnlyList<string> names, string? optional = null)
    {
        string[] used = [.. NameInBraces().Matches(template).Select(match => char.ToLowerInvariant(match.Groups[1].Value[0]) + match.Groups[1].Value[1..])];
        string? unknown = used.FirstOrDefault(name => !names.Contains(name));
        string? missing = names.FirstOrDefault(name => name != optional && !used.Contains(name));

        return unknown is not null && names.Count == 0 ? $"There is nothing to put in the place of {{{unknown}}}. Leave it out."
            : unknown is not null ? $"There is nothing to put in the place of {{{unknown}}}. This text can have {ListNames(names)}."
            : missing is not null ? $"The text '{template}' does not say {{{missing}}}. It needs {ListNames(names.Where(name => name != optional))}."
            : null;
    }

    private static string ListNames(IEnumerable<string> names)
    {
        return string.Join(" and ", names.Select(name => $"{{{name}}}"));
    }

    [GeneratedRegex(@"\{([A-Za-z]+)\}", RegexOptions.CultureInvariant)]
    private static partial Regex NameInBraces();
}
