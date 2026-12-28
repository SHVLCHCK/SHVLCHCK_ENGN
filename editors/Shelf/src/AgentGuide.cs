// 261228_code
// 261228_documentation
using System.Text;
using System.Text.RegularExpressions;

namespace Shvlchck.Editors.Shelf;

/// <summary>
/// The steps and the prompt of docs/man/New-Game-Prompt.md. They are read from the document while the program runs, and written nowhere
/// else, so the two cannot drift apart.
/// </summary>
internal sealed partial class AgentGuide
{
    /// <summary>The heading above the numbered list that leads from nothing to a game that runs.</summary>
    public const string StepsHeading = "## From nothing to a game";

    public const string PromptHeading = "## The prompt";

    /// <summary>How the line of the prompt begins that has more about the game, and that is left out when there is nothing more.</summary>
    private const string DetailsStart = "DETAILS:";

    public const string RelativePath = "docs/man/New-Game-Prompt.md";

    private AgentGuide(IReadOnlyList<string> steps, string prompt)
    {
        Steps = steps;
        Prompt = prompt;
    }

    /// <summary>Gets the steps as plain sentences, without the marks of the document.</summary>
    public IReadOnlyList<string> Steps { get; }

    /// <summary>Gets the prompt with its blanks, such as &lt;GameName&gt;.</summary>
    public string Prompt { get; }

    /// <exception cref="InvalidDataException">The document lacks a part that the page needs.</exception>
    public static AgentGuide Read(string document)
    {
        string[] lines = document.ReplaceLineEndings("\n").Split('\n');
        List<string> steps = ReadSteps(lines);

        if (steps.Count == 0)
        {
            throw new InvalidDataException($"{RelativePath} has no numbered list under \"{StepsHeading}\".");
        }

        return new AgentGuide(steps, ReadPrompt(lines));
    }

    /// <summary>Puts what is known into the blanks of the prompt.</summary>
    /// <param name="idea">What the game is.</param>
    /// <param name="maker">Who made it.</param>
    /// <param name="name">The name of the game.</param>
    /// <param name="engineFolder">The folder of the engine.</param>
    /// <param name="gameFolder">The folder of the game.</param>
    /// <param name="details">More about the game, in as many lines as it needs, or an empty text.</param>
    /// <exception cref="ArgumentException">One of them is empty, apart from the details.</exception>
    public string Fill(string idea, string maker, string name, string engineFolder, string gameFolder, string details = "")
    {
        ArgumentNullException.ThrowIfNull(details);
        ArgumentException.ThrowIfNullOrWhiteSpace(idea);
        ArgumentException.ThrowIfNullOrWhiteSpace(maker);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(engineFolder);
        ArgumentException.ThrowIfNullOrWhiteSpace(gameFolder);

        Dictionary<string, string> lines = new(StringComparer.Ordinal)
        {
            ["THE GAME:"] = idea.Trim(),
            ["Name:"] = name.Trim(),
            ["Made by:"] = maker.Trim(),
            ["Folder of the engine:"] = engineFolder,
            ["Folder for the game:"] = gameFolder,
        };

        StringBuilder filled = new();
        bool isLeftOut = false;

        foreach (string line in Prompt.Split('\n'))
        {
            // The empty line after a part that is left out goes with it.
            if (isLeftOut && line.Length == 0)
            {
                isLeftOut = false;
                continue;
            }

            isLeftOut = false;

            if (line.StartsWith(DetailsStart, StringComparison.Ordinal))
            {
                if (details.Trim().Length == 0)
                {
                    isLeftOut = true;
                }
                else
                {
                    filled.Append(DetailsStart).Append('\n').Append(details.ReplaceLineEndings("\n").Trim()).Append('\n');
                }

                continue;
            }

            string? start = lines.Keys.FirstOrDefault(key => line.StartsWith(key, StringComparison.Ordinal));
            string result = start is not null
                ? $"{start} {lines[start]}"
                : line.Replace("<GameName>", name.Trim()).Replace("<folder for the game>", gameFolder);
            filled.Append(result).Append('\n');
        }

        return filled.ToString().TrimEnd('\n');
    }

    private static List<string> ReadSteps(string[] lines)
    {
        List<string> steps = [];
        bool isInList = false;

        foreach (string line in lines)
        {
            if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                isInList = line == StepsHeading;
                continue;
            }

            if (!isInList)
            {
                continue;
            }

            Match numbered = NumberedItem().Match(line);

            if (numbered.Success)
            {
                steps.Add(ToPlainText(numbered.Groups["text"].Value));
            }
        }

        return steps;
    }

    private static string ReadPrompt(string[] lines)
    {
        int heading = Array.IndexOf(lines, PromptHeading);
        int start = heading < 0 ? -1 : Array.IndexOf(lines, "```text", heading);
        int end = start < 0 ? -1 : Array.IndexOf(lines, "```", start + 1);

        return end < 0
            ? throw new InvalidDataException($"{RelativePath} has no block of text under \"{PromptHeading}\".")
            : string.Join('\n', lines[(start + 1)..end]);
    }

    /// <summary>Leaves out the marks for links, bold words and code.</summary>
    private static string ToPlainText(string markdown)
    {
        return Links().Replace(markdown, "${text}").Replace("**", "").Replace("`", "");
    }

    [GeneratedRegex(@"^\d+\. (?<text>.+)$")]
    private static partial Regex NumberedItem();

    [GeneratedRegex(@"\[(?<text>[^\]]*)\]\([^)]*\)")]
    private static partial Regex Links();
}
