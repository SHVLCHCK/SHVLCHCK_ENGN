// 261229_code
// 261229_documentation
namespace Shvlchck.Manuals;

/// <summary>One page on the screen: a main heading of a manual with everything up to the next one.</summary>
/// <param name="File">The .md file that it is from.</param>
/// <param name="Title">The words of its heading, or the title of the file for what stands before the first one.</param>
/// <param name="IsTop">Whether it is the beginning of its file.</param>
/// <param name="Blocks">What is on it.</param>
internal sealed record ScreenPage(ManualPage File, string Title, bool IsTop, IReadOnlyList<MarkdownBlock> Blocks)
{
    /// <summary>The names of all headings on it, which links use.</summary>
    public IReadOnlySet<string> HeadingNames { get; } =
        MarkdownWalk.FindBlocks(Blocks).OfType<HeadingBlock>().Select(heading => heading.Name).ToHashSet();
}

/// <summary>Splits a manual into pages for a screen. Nobody has to mark anything, because the main headings do it.</summary>
internal static class ScreenPages
{
    /// <summary>The level of the headings that begin a page, which is ## in Markdown.</summary>
    private const int PageLevel = 2;

    /// <summary>
    /// A paragraph that begins with this sign leads to the page before, on GitHub and in the web pages. A program has a button for that.
    /// </summary>
    private const char SignOfWay = '❰';

    /// <summary>Splits all files, in the order of the manual.</summary>
    public static IReadOnlyList<ScreenPage> Split(Manual manual)
    {
        return [.. manual.Pages.SelectMany(Split)];
    }

    /// <summary>Leaves out the links back to other pages, together with the lines that set them apart.</summary>
    public static IReadOnlyList<MarkdownBlock> LeaveOutWaysOfWebPages(IReadOnlyList<MarkdownBlock> blocks)
    {
        List<MarkdownBlock> kept = [.. blocks.Where(block => !IsWayOfWebPage(block))];

        while (kept is [RuleBlock, ..])
        {
            kept.RemoveAt(0);
        }

        while (kept is [.., RuleBlock])
        {
            kept.RemoveAt(kept.Count - 1);
        }

        return kept;
    }

    private static List<ScreenPage> Split(ManualPage file)
    {
        List<ScreenPage> pages = [];
        List<MarkdownBlock> blocks = [];
        string title = file.Title;

        foreach (MarkdownBlock block in LeaveOutWaysOfWebPages(file.Blocks))
        {
            if (block is HeadingBlock { Level: PageLevel } heading)
            {
                // A file can begin with nothing but its title, which is no page of its own.
                if (pages.Count > 0 || blocks.Any(HasMoreThanTitle))
                {
                    AddPage();
                    blocks = [];
                }

                title = MarkdownTextReader.GetWords(heading.Texts);
            }

            blocks.Add(block);
        }

        AddPage();
        return pages;

        void AddPage()
        {
            pages.Add(new ScreenPage(file, title, pages.Count == 0, LeaveOutWaysOfWebPages(blocks)));
        }
    }

    private static bool IsWayOfWebPage(MarkdownBlock block)
    {
        return block is ParagraphBlock { Texts: [PlainText first, ..] } && first.Content.StartsWith(SignOfWay);
    }

    private static bool HasMoreThanTitle(MarkdownBlock block)
    {
        return block switch
        {
            HeadingBlock => false,
            CenteredBlock centered => centered.Blocks.Any(HasMoreThanTitle),
            _ => true,
        };
    }
}
