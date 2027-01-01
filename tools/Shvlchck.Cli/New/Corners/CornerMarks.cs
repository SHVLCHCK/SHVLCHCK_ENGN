// 270101_code
// 270101_documentation
using System.Text.RegularExpressions;

namespace Shvlchck.Cli.New.Corners;

/// <summary>
/// Reads the marks in the code of Common Ground that say which corners need a paragraph, such as <c>// Only with the lane.</c>, and takes the
/// paragraphs away that a new game does not need.
/// </summary>
/// <remarks>
/// A paragraph ends at the next empty line, or where the block ends that it is in. A mark right below the two lines with dates is for the
/// whole file, and one above a line with <c>using</c> is only for that line. <c>// Only in Common Ground.</c> is for what no new game gets.
/// </remarks>
internal static partial class CornerMarks
{
    private const int LineOfFileMark = 2;

    /// <summary>Takes away what belongs to other corners, and the marks themselves.</summary>
    /// <param name="code">A C# file with line endings of a single character.</param>
    /// <param name="keptCorners">The names of the corners that the new game has.</param>
    /// <returns>The rest, or null when the whole file belongs to other corners.</returns>
    public static string? Apply(string code, IReadOnlyCollection<string> keptCorners)
    {
        string[] lines = code.Split('\n');
        List<string> kept = [];
        int index = 0;

        while (index < lines.Length)
        {
            Match mark = Mark().Match(lines[index]);

            if (!mark.Success)
            {
                kept.Add(lines[index++]);
            }
            else if (IsFor(mark, keptCorners))
            {
                AddExplanation(mark, kept);
                index++;
            }
            else if (index == LineOfFileMark)
            {
                return null;
            }
            else
            {
                index = SkipParagraph(lines, index, mark.Groups["indent"].Length, kept);
            }
        }

        // A record whose only member is gone ends with its parameters.
        return EmptyBody().Replace(string.Join('\n', kept), ");\n");
    }

    private static bool IsFor(Match mark, IReadOnlyCollection<string> keptCorners)
    {
        return CornerNames().Matches(mark.Groups["corners"].Value).Any(corner => keptCorners.Contains(corner.Value));
    }

    /// <summary>What a mark says after its first sentence is about the code, so it stays.</summary>
    private static void AddExplanation(Match mark, List<string> kept)
    {
        if (mark.Groups["explanation"].Success)
        {
            kept.Add($"{mark.Groups["indent"].Value}// {mark.Groups["explanation"].Value}");
        }
    }

    private static int SkipParagraph(string[] lines, int start, int indent, List<string> kept)
    {
        if (start + 1 < lines.Length && lines[start + 1].StartsWith("using ", StringComparison.Ordinal))
        {
            return start + 2;
        }

        int end = start;

        while (end < lines.Length && lines[end].Length > 0 && CountIndent(lines[end]) >= indent)
        {
            end++;
        }

        if (end < lines.Length && lines[end].Length == 0)
        {
            return end + 1;
        }

        if (kept.Count > 0 && kept[^1].Length == 0)
        {
            kept.RemoveAt(kept.Count - 1);
        }

        return end;
    }

    private static int CountIndent(string line)
    {
        return line.Length - line.TrimStart(' ').Length;
    }

    [GeneratedRegex(@"^(?<indent> *)// Only (with (?<corners>the [a-z]+(,? (or )?the [a-z]+)*)|in Common Ground)\.( (?<explanation>.+))?$")]
    private static partial Regex Mark();

    [GeneratedRegex("(?<=the )[a-z]+")]
    private static partial Regex CornerNames();

    [GeneratedRegex(@"(?<=\n[^\n]*)\)\n\{\n\}\n")]
    private static partial Regex EmptyBody();
}
