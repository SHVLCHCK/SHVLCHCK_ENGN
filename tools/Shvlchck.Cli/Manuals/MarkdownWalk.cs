// 261229_code
// 261229_documentation
namespace Shvlchck.Cli.Manuals;

/// <summary>Goes through everything on a page, also what is inside something else.</summary>
internal static class MarkdownWalk
{
    /// <summary>Lists all blocks, each before those inside it.</summary>
    public static IEnumerable<MarkdownBlock> FindBlocks(IEnumerable<MarkdownBlock> blocks)
    {
        return blocks.SelectMany(block => block switch
        {
            ListBlock list => FindBlocks(list.Points.SelectMany(point => point)).Prepend(block),
            QuoteBlock quote => FindBlocks(quote.Blocks).Prepend(block),
            CenteredBlock centered => FindBlocks(centered.Blocks).Prepend(block),
            _ => [block],
        });
    }

    /// <summary>Lists all pieces of text on a page, each before those inside it.</summary>
    public static IEnumerable<MarkdownText> FindTexts(IEnumerable<MarkdownBlock> blocks)
    {
        return FindBlocks(blocks).SelectMany(block => block switch
        {
            HeadingBlock heading => FindInside(heading.Texts),
            ParagraphBlock paragraph => FindInside(paragraph.Texts),
            TableBlock table => table.Rows.SelectMany(row => row).SelectMany(FindInside),
            _ => [],
        });
    }

    private static IEnumerable<MarkdownText> FindInside(IEnumerable<MarkdownText> texts)
    {
        return texts.SelectMany(text => text switch
        {
            BoldText bold => FindInside(bold.Texts).Prepend(text),
            ItalicText italic => FindInside(italic.Texts).Prepend(text),
            LinkText link => FindInside(link.Texts).Prepend(text),
            _ => [text],
        });
    }
}
