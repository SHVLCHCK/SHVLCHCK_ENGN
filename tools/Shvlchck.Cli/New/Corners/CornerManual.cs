// 261230_code
// 261230_documentation
using System.Text.RegularExpressions;

namespace Shvlchck.Cli.New.Corners;

/// <summary>Makes the manual of Common Ground into one for a game with a single corner.</summary>
/// <remarks>
/// The manual says "the green" or another corner wherever something belongs only there. A paragraph or a row of a table that names corners, but not the
/// one that stays, is left out.
/// </remarks>
internal static partial class CornerManual
{
    private const string Results = "Best results";

    /// <summary>Changes the manual.</summary>
    /// <param name="manual">The manual, with line endings of a single character.</param>
    /// <param name="corner">The corner that stays.</param>
    /// <param name="others">The other corners.</param>
    /// <param name="hasResults">Whether the game has lists of the best results.</param>
    public static string KeepOnly(string manual, Corner corner, IReadOnlyList<Corner> others, bool hasResults)
    {
        List<string> kept = ["# Common Ground", "A small game that has only just begun."];

        // What stands before the first heading describes Common Ground.
        foreach (string section in Sections().Split(manual).Skip(1))
        {
            string heading = section[3..section.IndexOf('\n')];

            if (heading.Equals("The " + corner.Name, StringComparison.OrdinalIgnoreCase))
            {
                kept.Add($"## How to play{section[section.IndexOf('\n')..]}".Trim());
            }
            else if (!others.Any(other => heading.Equals("The " + other.Name, StringComparison.OrdinalIgnoreCase))
                && (hasResults || heading != Results))
            {
                kept.AddRange(section.Trim().Split("\n\n").Select(block => KeepLines(block, corner, others)).OfType<string>());
            }
        }

        return RemovePlaces(string.Join("\n\n", kept)) + "\n";
    }

    /// <summary>In a game with a single corner, nobody needs to read that something is only there.</summary>
    private static string RemovePlaces(string manual)
    {
        string withoutBeginnings = PlacesAtBeginning().Replace(manual, place => place.Groups["next"].Value.ToUpperInvariant());
        return PlacesAtEnd().Replace(withoutBeginnings, "");
    }

    private static string? KeepLines(string block, Corner corner, IReadOnlyList<Corner> others)
    {
        bool hasRows = block.StartsWith('|') || block.StartsWith("```", StringComparison.Ordinal);

        if (!hasRows)
        {
            return IsOnlyForOthers(block, corner, others) ? null : block.Trim();
        }

        string[] rows = [.. block.Trim().Split('\n').Where(row => !IsOnlyForOthers(row, corner, others))];

        // Code without any line in it says nothing.
        return rows.Length == 2 && rows[0].StartsWith("```", StringComparison.Ordinal) ? null : string.Join('\n', rows);
    }

    private static bool IsOnlyForOthers(string text, Corner corner, IReadOnlyList<Corner> others)
    {
        return !Names(text, corner) && others.Any(other => Names(text, other));
    }

    /// <summary>A corner is named in a sentence, or in the command that starts it.</summary>
    private static bool Names(string text, Corner corner)
    {
        return Regex.IsMatch(text, $@"\b[Tt]he {corner.Name}\b|-- {corner.Name}\b");
    }

    /// <summary>Such as "On the green and the hillside, " with the first letter after it.</summary>
    [GeneratedRegex(@"(?m)^(On|In) the [a-z]+( and the [a-z]+)*, (?<next>.)")]
    private static partial Regex PlacesAtBeginning();

    /// <summary>Such as ", on the green" in the first column of a table.</summary>
    [GeneratedRegex(@"(?m)(?<=^\| [^|\n]*), (on|in|for) the [a-z]+( and the [a-z]+)*(?= \|)")]
    private static partial Regex PlacesAtEnd();

    [GeneratedRegex("(?m)^(?=## )")]
    private static partial Regex Sections();
}
