// 261229_code
// 261229_documentation
namespace Shvlchck.Manuals;

/// <summary>A part of a page, such as a paragraph.</summary>
/// <param name="Line">The line of the file where it begins, for messages about mistakes.</param>
internal abstract record MarkdownBlock(int Line);

/// <summary>A heading.</summary>
/// <param name="Level">From 1 for the largest to 6.</param>
/// <param name="Name">The name that a link uses, the same as on GitHub, such as "what-you-need".</param>
/// <param name="Texts">The words.</param>
/// <param name="Line">The line of the file.</param>
internal sealed record HeadingBlock(int Level, string Name, IReadOnlyList<MarkdownText> Texts, int Line) : MarkdownBlock(Line);

internal sealed record ParagraphBlock(IReadOnlyList<MarkdownText> Texts, int Line) : MarkdownBlock(Line);

/// <summary>A list.</summary>
/// <param name="FirstNumber">The number of the first point, or null for a list with dots.</param>
/// <param name="IsLoose">Whether there is an empty line between points, so that they are farther apart.</param>
/// <param name="Points">What is in each point. That can be another list.</param>
/// <param name="Line">The line of the file where it begins.</param>
internal sealed record ListBlock(
    int? FirstNumber, bool IsLoose, IReadOnlyList<IReadOnlyList<MarkdownBlock>> Points, int Line) : MarkdownBlock(Line);

/// <summary>A table.</summary>
/// <param name="Alignments">How each column is aligned.</param>
/// <param name="Rows">The rows with their cells. The first row is the heading, and all its cells can be empty.</param>
/// <param name="Line">The line of the file where it begins.</param>
internal sealed record TableBlock(
    IReadOnlyList<ColumnAlignment> Alignments, IReadOnlyList<IReadOnlyList<IReadOnlyList<MarkdownText>>> Rows, int Line)
    : MarkdownBlock(Line)
{
    /// <summary>Whether the table has no headings. Markdown needs a first row, so it is there without words.</summary>
    public bool HasEmptyHeading => Rows[0].All(cell => cell.Count == 0);
}

/// <summary>Code, or text that is shown as it is.</summary>
/// <param name="Language">What is behind the backticks, such as "csharp", or an empty text.</param>
/// <param name="Code">The text, with <c>\n</c> between its lines.</param>
/// <param name="Line">The line of the file where it begins.</param>
internal sealed record CodeBlock(string Language, string Code, int Line) : MarkdownBlock(Line);

internal sealed record QuoteBlock(IReadOnlyList<MarkdownBlock> Blocks, int Line) : MarkdownBlock(Line);

/// <summary>A line across the page.</summary>
/// <param name="Line">The line of the file.</param>
internal sealed record RuleBlock(int Line) : MarkdownBlock(Line);

/// <summary>What is centered at the top of a page, which is the only thing that manuals write as HTML.</summary>
/// <param name="Blocks">What is in it.</param>
/// <param name="Line">The line of the file where it begins.</param>
internal sealed record CenteredBlock(IReadOnlyList<MarkdownBlock> Blocks, int Line) : MarkdownBlock(Line);

/// <summary>How a column of a table is aligned.</summary>
internal enum ColumnAlignment
{
    None,
    Left,
    Center,
    Right,
}

/// <summary>A piece of text with one look.</summary>
/// <param name="Line">The line of the file, for messages about mistakes.</param>
internal abstract record MarkdownText(int Line);

internal sealed record PlainText(string Content, int Line) : MarkdownText(Line);

internal sealed record CodeText(string Content, int Line) : MarkdownText(Line);

internal sealed record BoldText(IReadOnlyList<MarkdownText> Texts, int Line) : MarkdownText(Line);

internal sealed record ItalicText(IReadOnlyList<MarkdownText> Texts, int Line) : MarkdownText(Line);

/// <summary>A link.</summary>
/// <param name="Target">Where it leads, as it is in the file, such as "First-Steps.md#windows".</param>
/// <param name="Texts">What players read.</param>
/// <param name="Line">The line of the file.</param>
internal sealed record LinkText(string Target, IReadOnlyList<MarkdownText> Texts, int Line) : MarkdownText(Line);

/// <summary>A picture.</summary>
/// <param name="Source">The path of the file from the page.</param>
/// <param name="Description">What the picture shows, for people who cannot see it.</param>
/// <param name="Width">How wide it is shown, in pixels, or null for its own size.</param>
/// <param name="Line">The line of the file.</param>
internal sealed record PictureText(string Source, string Description, int? Width, int Line) : MarkdownText(Line);
