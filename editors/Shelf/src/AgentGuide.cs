// 261228_code
// 261228_documentation
using System.Text;
using System.Text.RegularExpressions;

namespace Shvlchck.Editors.Shelf;

/// <summary>What goes into the blanks of the prompt. Texts that the player left empty leave their lines out.</summary>
internal sealed record PromptValues
{
    public required string Title { get; init; }

    public string Subtitle { get; init; } = "";

    /// <summary>Gets a sentence or two about the game.</summary>
    public string Summary { get; init; } = "";

    /// <summary>Gets more about the game, in as many lines as it needs.</summary>
    public string Description { get; init; } = "";

    /// <summary>Gets a line about each file in the game's folder "resources".</summary>
    public IReadOnlyList<string> Resources { get; init; } = [];

    public required string Author { get; init; }

    public required string Version { get; init; }

    /// <summary>Gets the name of the game's folder and program.</summary>
    public required string Name { get; init; }

    public required string EngineFolder { get; init; }

    public required string GameFolder { get; init; }
}

/// <summary>A finished game idea that fills the form, from a section of the document.</summary>
/// <param name="Label">What it is, such as "a mini golf game".</param>
internal sealed record PromptExample(string Label, string Title, string Subtitle, string Summary, string Name, string Description);

/// <summary>
/// The steps, the examples and the prompt of docs/man/New-Game-Prompt.md. They are read from the document while the program runs, and written nowhere
/// else, so the two cannot drift apart.
/// </summary>
internal sealed partial class AgentGuide
{
    /// <summary>The heading above the numbered list that leads from nothing to a game that runs.</summary>
    public const string StepsHeading = "## From nothing to a game";

    public const string PromptHeading = "## The prompt";

    /// <summary>Each heading that begins so has an example in the block of text below it.</summary>
    public const string ExampleHeadingStart = "## Example: ";

    private const string SummaryStart = "THE GAME:";
    private const string DescriptionStart = "DESCRIPTION:";
    private const string ResourcesStart = "RESOURCES:";

    /// <summary>What stands for the game when the player said nothing about it.</summary>
    internal const string NotDescribed =
        "Not described yet. Ask me what happens in it, how it is won or lost and how it is steered, and wait for my answer before you "
            + "write code.";

    internal const string SeeDescription = "See the description below.";

    public const string RelativePath = "docs/man/New-Game-Prompt.md";

    private AgentGuide(IReadOnlyList<string> steps, string prompt, IReadOnlyList<PromptExample> examples)
    {
        Steps = steps;
        Prompt = prompt;
        Examples = examples;
    }

    /// <summary>Gets the finished game ideas of the document, in its order.</summary>
    public IReadOnlyList<PromptExample> Examples { get; }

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

        return new AgentGuide(steps, ReadPrompt(lines), ReadExamples(lines));
    }

    /// <summary>Puts what is known into the blanks of the prompt.</summary>
    /// <exception cref="ArgumentException">A value that every game has is empty.</exception>
    public string Fill(PromptValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentException.ThrowIfNullOrWhiteSpace(values.Title);
        ArgumentException.ThrowIfNullOrWhiteSpace(values.Author);
        ArgumentException.ThrowIfNullOrWhiteSpace(values.Version);
        ArgumentException.ThrowIfNullOrWhiteSpace(values.Name);
        ArgumentException.ThrowIfNullOrWhiteSpace(values.EngineFolder);
        ArgumentException.ThrowIfNullOrWhiteSpace(values.GameFolder);

        Dictionary<string, string> texts = new(StringComparer.Ordinal)
        {
            [SummaryStart] = FindSummary(values),
            ["Title:"] = values.Title.Trim(),
            ["Subtitle:"] = values.Subtitle.Trim(),
            ["Made by:"] = values.Author.Trim(),
            ["Version:"] = values.Version.Trim(),
            ["Name:"] = values.Name.Trim(),
            ["Folder of the engine:"] = values.EngineFolder,
            ["Folder for the game:"] = values.GameFolder,
        };
        Dictionary<string, string> blocks = new(StringComparer.Ordinal)
        {
            [DescriptionStart] = values.Description.ReplaceLineEndings("\n").Trim(),
            [ResourcesStart] = string.Join('\n', values.Resources),
        };

        StringBuilder filled = new();
        bool isLeftOut = false;

        foreach (string line in Prompt.Split('\n'))
        {
            // The empty line after a part that is left out goes with it.
            bool isGapOfLeftOut = isLeftOut && line.Length == 0;
            isLeftOut = false;

            if (isGapOfLeftOut)
            {
                continue;
            }

            string? result = FillLine(line, texts, blocks, values);
            isLeftOut = result is null;

            if (result is not null)
            {
                filled.Append(result).Append('\n');
            }
        }

        return filled.ToString().TrimEnd('\n');
    }

    private static string FindSummary(PromptValues values)
    {
        if (values.Summary.Trim().Length > 0)
        {
            return values.Summary.Trim();
        }

        return values.Description.Trim().Length > 0 ? SeeDescription : NotDescribed;
    }

    /// <returns>The line with its blank filled in, or null when it is left out because there is nothing for it.</returns>
    private static string? FillLine(
        string line, Dictionary<string, string> texts, Dictionary<string, string> blocks, PromptValues values)
    {
        if (blocks.Keys.FirstOrDefault(key => line.StartsWith(key, StringComparison.Ordinal)) is string block)
        {
            return blocks[block].Length == 0 ? null : $"{block}\n{blocks[block]}";
        }

        if (texts.Keys.FirstOrDefault(key => line.StartsWith(key, StringComparison.Ordinal)) is string start)
        {
            return texts[start].Length == 0 ? null : $"{start} {texts[start]}";
        }

        return line.Replace("<GameName>", values.Name.Trim()).Replace("<folder for the game>", values.GameFolder);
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
        return string.Join('\n', ReadTextBlock(lines, Array.IndexOf(lines, PromptHeading), PromptHeading));
    }

    /// <returns>The lines of the first block of text after the heading.</returns>
    private static string[] ReadTextBlock(string[] lines, int heading, string headingText)
    {
        int start = heading < 0 ? -1 : Array.IndexOf(lines, "```text", heading);
        int end = start < 0 ? -1 : Array.IndexOf(lines, "```", start + 1);

        return end < 0
            ? throw new InvalidDataException($"{RelativePath} has no block of text under \"{headingText}\".")
            : lines[(start + 1)..end];
    }

    private static List<PromptExample> ReadExamples(string[] lines)
    {
        List<PromptExample> examples = [];

        for (int index = 0; index < lines.Length; index++)
        {
            if (lines[index].StartsWith(ExampleHeadingStart, StringComparison.Ordinal))
            {
                string label = lines[index][ExampleHeadingStart.Length..].Trim();
                examples.Add(ReadExample(label, ReadTextBlock(lines, index, lines[index])));
            }
        }

        return examples;
    }

    /// <summary>An example has the lines of the prompt: the summary, the description, and after it the title and the rest.</summary>
    private static PromptExample ReadExample(string label, string[] block)
    {
        int description = Array.IndexOf(block, DescriptionStart);
        int title = Array.FindIndex(block, line => line.StartsWith("Title:", StringComparison.Ordinal));

        if (description < 0 || title < description)
        {
            throw new InvalidDataException(
                $"The example \"{label}\" in {RelativePath} needs a line \"{DescriptionStart}\" and after it a line \"Title:\".");
        }

        return new PromptExample(
            label,
            FindValue(label, block, "Title:"),
            FindValue(label, block, "Subtitle:"),
            FindValue(label, block, SummaryStart),
            FindValue(label, block, "Name:"),
            string.Join('\n', block[(description + 1)..title]).Trim());
    }

    private static string FindValue(string label, string[] block, string start)
    {
        string? line = block.FirstOrDefault(line => line.StartsWith(start, StringComparison.Ordinal));
        return line is null
            ? throw new InvalidDataException($"The example \"{label}\" in {RelativePath} has no line \"{start}\".")
            : line[start.Length..].Trim();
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
