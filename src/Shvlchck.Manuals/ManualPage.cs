// 261229_code
// 261229_documentation
namespace Shvlchck.Manuals;

/// <summary>One .md file of a manual.</summary>
/// <param name="FileName">Its path from the folder <c>docs/man</c>, with / between folders, such as "First-Steps.md".</param>
/// <param name="Title">What the tab of a browser shows.</param>
/// <param name="Blocks">What is on the page.</param>
internal sealed record ManualPage(string FileName, string Title, IReadOnlyList<MarkdownBlock> Blocks)
{
    /// <summary>The text of the file, from which the pack of an exported program is made.</summary>
    public string Source { get; init; } = "";

    /// <summary>The path without the ending, such as "First-Steps".</summary>
    public string Name { get; } = Path.ChangeExtension(FileName, null);

    /// <summary>The names of all headings.</summary>
    public IReadOnlySet<string> HeadingNames { get; } =
        MarkdownWalk.FindBlocks(Blocks).OfType<HeadingBlock>().Select(heading => heading.Name).ToHashSet();

    /// <summary>Lists where the links of the page lead, from top to bottom.</summary>
    public IEnumerable<string> LinkTargets => MarkdownWalk.FindTexts(Blocks).OfType<LinkText>().Select(link => link.Target);
}
