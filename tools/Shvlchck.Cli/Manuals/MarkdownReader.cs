// 261229_code
// 261229_documentation
using System.Globalization;
using System.Text.RegularExpressions;

namespace Shvlchck.Cli.Manuals;

/// <summary>Reads a page of a manual: headings, paragraphs, lists, tables, code, quotes and the centered block at the top.</summary>
/// <remarks>It stops with a message at everything that it does not know, instead of leaving it out.</remarks>
/// <param name="file">The name of the file, for messages.</param>
internal sealed partial class MarkdownReader(string file)
{
    private const string EndOfCenteredBlock = "</div>";
    private const string EndOfComment = "-->";

    private readonly MarkdownTextReader textReader = new(file);
    private readonly HeadingNames headingNames = new();

    /// <summary>Reads a whole page.</summary>
    /// <param name="content">What is in the file.</param>
    /// <exception cref="ManualException">Thrown at the first thing that manuals do not use.</exception>
    public IReadOnlyList<MarkdownBlock> Read(string content)
    {
        string[] lines = content.ReplaceLineEndings("\n").Split('\n');
        return ReadBlocks([.. lines.Select((text, index) => new SourceLine(text, index + 1))]);
    }

    private List<MarkdownBlock> ReadBlocks(IReadOnlyList<SourceLine> lines)
    {
        List<MarkdownBlock> blocks = [];
        LineQueue rest = new(lines);

        while (rest.SkipEmptyLines())
        {
            if (ReadBlock(rest) is MarkdownBlock block)
            {
                blocks.Add(block);
            }
        }

        return blocks;
    }

    /// <summary>Reads the next part of the page. A comment is null, because GitHub does not show it either.</summary>
    private MarkdownBlock? ReadBlock(LineQueue rest)
    {
        SourceLine line = rest.Current;
        ThrowIfUnknown(line);

        return FindKind(line.Text) switch
        {
            LineKind.Comment => SkipComment(rest),
            LineKind.Centered => ReadCentered(rest),
            LineKind.Fence => ReadCode(rest),
            LineKind.Heading => ReadHeading(rest),
            LineKind.Rule => new RuleBlock(rest.Take().Number),
            LineKind.Quote => ReadQuote(rest),
            LineKind.Table => ReadTable(rest),
            LineKind.Point => ReadList(rest),
            _ => ReadParagraph(rest),
        };
    }

    private static LineKind FindKind(string text)
    {
        return text switch
        {
            _ when text.StartsWith("<!--", StringComparison.Ordinal) => LineKind.Comment,
            _ when CenteredStart().IsMatch(text) => LineKind.Centered,
            _ when Fence().IsMatch(text) => LineKind.Fence,
            _ when Heading().IsMatch(text) => LineKind.Heading,
            _ when Rule().IsMatch(text) => LineKind.Rule,
            _ when text.StartsWith('>') => LineKind.Quote,
            _ when text.StartsWith('|') => LineKind.Table,
            _ when Point().IsMatch(text) => LineKind.Point,
            _ => LineKind.Words,
        };
    }

    /// <summary>Stops at what GitHub shows in a special way and manuals do not use.</summary>
    private void ThrowIfUnknown(SourceLine line)
    {
        string? mistake = line.Text switch
        {
            _ when IndentedCode().IsMatch(line.Text) =>
                "The line begins with four spaces or more, which makes it code. Remove them, or put code between two lines with ```.",
            _ when OtherPoint().IsMatch(line.Text) => "Begin the points of a list with \"- \", or with a number and a dot.",
            _ when OtherFence().IsMatch(line.Text) =>
                "Code begins with a line that has only ``` and the name of the language, such as ```json.",
            _ when TaskPoint().IsMatch(line.Text) => "Manuals have no boxes to tick. Remove the [ ].",
            _ when HeadingWithoutSpace().IsMatch(line.Text) => "Put a space behind the # of a heading.",
            _ when NamedAddress().IsMatch(line.Text) =>
                "The address of a link has a line of its own here. Write it right behind the text of the link, in ( ).",
            _ => null,
        };

        if (mistake is not null)
        {
            throw ManualException.At(file, line.Number, mistake);
        }
    }

    private MarkdownBlock? SkipComment(LineQueue rest)
    {
        SourceLine first = rest.Current;

        while (!rest.IsEmpty)
        {
            string text = rest.Take().Text;
            int end = text.IndexOf(EndOfComment, StringComparison.Ordinal);

            if (end < 0)
            {
                continue;
            }

            return text[(end + EndOfComment.Length)..].Trim().Length == 0
                ? null
                : throw ManualException.At(file, first.Number, "There is text behind the comment. Put it on a line of its own.");
        }

        throw ManualException.At(file, first.Number, $"The comment has no end. Write {EndOfComment} behind it.");
    }

    private CenteredBlock ReadCentered(LineQueue rest)
    {
        int firstLine = rest.Take().Number;
        List<MarkdownBlock> blocks = [];

        while (rest.SkipEmptyLines())
        {
            SourceLine line = rest.Take();
            string text = line.Text.Trim();

            if (text == EndOfCenteredBlock)
            {
                return new CenteredBlock(blocks, firstLine);
            }

            blocks.Add(ReadCenteredLine(text, line.Number));
        }

        throw ManualException.At(file, firstLine, $"The centered block has no end. Write {EndOfCenteredBlock} behind it.");
    }

    private MarkdownBlock ReadCenteredLine(string text, int line)
    {
        if (HtmlHeading().Match(text) is { Success: true } heading)
        {
            return CreateHeading(int.Parse(heading.Groups["level"].Value, CultureInfo.InvariantCulture), heading.Groups["text"].Value, line);
        }

        if (!HtmlPicture().IsMatch(text))
        {
            throw ManualException.At(
                file, line, "A centered block can have only <img src=\"...\" alt=\"...\" width=\"...\"> and <h1>...</h1>, each on its own line.");
        }

        Dictionary<string, string> values = HtmlValue().Matches(text)
            .ToDictionary(value => value.Groups["name"].Value, value => value.Groups["value"].Value);
        string? description = values.GetValueOrDefault("alt");

        if (!values.TryGetValue("src", out string? source) || string.IsNullOrWhiteSpace(description))
        {
            throw ManualException.At(file, line, "The picture needs 'src' with its file, and 'alt' that says what it shows.");
        }

        int? width = values.TryGetValue("width", out string? pixels) ? int.Parse(pixels, CultureInfo.InvariantCulture) : null;
        return new ParagraphBlock([new PictureText(source, description, width, line)], line);
    }

    private CodeBlock ReadCode(LineQueue rest)
    {
        SourceLine first = rest.Take();
        Match fence = Fence().Match(first.Text);
        List<string> code = [];

        while (!rest.IsEmpty)
        {
            string text = rest.Take().Text;

            if (text.TrimEnd() == fence.Groups["ticks"].Value)
            {
                return new CodeBlock(fence.Groups["language"].Value, string.Join('\n', code), first.Number);
            }

            code.Add(text);
        }

        throw ManualException.At(file, first.Number, $"The code has no end. Write a line with {fence.Groups["ticks"].Value} behind it.");
    }

    private HeadingBlock ReadHeading(LineQueue rest)
    {
        SourceLine line = rest.Take();
        Match heading = Heading().Match(line.Text);
        return CreateHeading(heading.Groups["marks"].Length, heading.Groups["text"].Value, line.Number);
    }

    private HeadingBlock CreateHeading(int level, string text, int line)
    {
        IReadOnlyList<MarkdownText> texts = textReader.Read(text, line);
        return new HeadingBlock(level, headingNames.Add(MarkdownTextReader.GetWords(texts)), texts, line);
    }

    private QuoteBlock ReadQuote(LineQueue rest)
    {
        int firstLine = rest.Current.Number;
        List<SourceLine> inside = [];

        while (!rest.IsEmpty && rest.Current.Text.StartsWith('>'))
        {
            SourceLine line = rest.Take();
            inside.Add(line with { Text = line.Text.StartsWith("> ", StringComparison.Ordinal) ? line.Text[2..] : line.Text[1..] });
        }

        ThrowIfGoesOn(rest, "Begin each line of a quote with >, or put an empty line behind it.");
        return inside[0].Text.StartsWith("[!", StringComparison.Ordinal)
            ? throw ManualException.At(file, firstLine, "Manuals have no boxes such as [!NOTE]. Write it as a normal quote.")
            : new QuoteBlock(ReadBlocks(inside), firstLine);
    }

    private TableBlock ReadTable(LineQueue rest)
    {
        SourceLine heading = rest.Take();

        if (rest.IsEmpty || !TableLine().IsMatch(rest.Current.Text))
        {
            throw ManualException.At(file, heading.Number, "A table needs a line such as |---|---| below its first line.");
        }

        ColumnAlignment[] alignments = [.. SplitRow(rest.Take().Text).Select(ReadAlignment)];
        List<IReadOnlyList<IReadOnlyList<MarkdownText>>> rows = [ReadRow(heading, alignments.Length)];

        while (!rest.IsEmpty && rest.Current.Text.StartsWith('|'))
        {
            rows.Add(ReadRow(rest.Take(), alignments.Length));
        }

        ThrowIfGoesOn(rest, "Put an empty line behind the table.");
        return new TableBlock(alignments, rows, heading.Number);
    }

    private IReadOnlyList<IReadOnlyList<MarkdownText>> ReadRow(SourceLine line, int columns)
    {
        IReadOnlyList<string> cells = SplitRow(line.Text);

        return cells.Count == columns
            ? [.. cells.Select(cell => textReader.Read(cell, line.Number))]
            : throw ManualException.At(
                file,
                line.Number,
                $"This row has {cells.Count} cells, and the table has {columns} columns. Write \\| for a line inside a cell, also in code.");
    }

    /// <summary>Splits a row at its lines. One with a backslash belongs to the cell, also inside code.</summary>
    private static IReadOnlyList<string> SplitRow(string row)
    {
        string inside = row.Trim()[1..];
        inside = inside.EndsWith('|') && !inside.EndsWith("\\|", StringComparison.Ordinal) ? inside[..^1] : inside;
        return [.. CellBorder().Split(inside).Select(cell => cell.Trim().Replace("\\|", "|", StringComparison.Ordinal))];
    }

    private static ColumnAlignment ReadAlignment(string cell)
    {
        return (cell.StartsWith(':'), cell.EndsWith(':')) switch
        {
            (true, true) => ColumnAlignment.Center,
            (true, false) => ColumnAlignment.Left,
            (false, true) => ColumnAlignment.Right,
            _ => ColumnAlignment.None,
        };
    }

    private ListBlock ReadList(LineQueue rest)
    {
        int firstLine = rest.Current.Number;
        int? firstNumber = ReadNumber(rest.Current.Text);
        bool isLoose = false;
        List<IReadOnlyList<MarkdownBlock>> points = [];

        while (!rest.IsEmpty && Point().IsMatch(rest.Current.Text) && ReadNumber(rest.Current.Text) is null == firstNumber is null)
        {
            ThrowIfUnknown(rest.Current);
            List<SourceLine> inside = TakePoint(rest);
            List<MarkdownBlock> blocks = ReadBlocks(inside);
            points.Add(blocks);
            isLoose |= blocks.Skip(1).Any(block => IsBehindEmptyLine(inside, block));

            if (rest.SkipEmptyLines() && inside[^1].Number + 1 < rest.Current.Number && Point().IsMatch(rest.Current.Text))
            {
                isLoose |= ReadNumber(rest.Current.Text) is null == firstNumber is null;
            }
        }

        return new ListBlock(firstNumber, isLoose, points, firstLine);
    }

    /// <summary>Takes the lines of one point: the first one, and all below it that begin at least as far to the right as its words.</summary>
    private List<SourceLine> TakePoint(LineQueue rest)
    {
        SourceLine first = rest.Take();
        int indent = Point().Match(first.Text).Length;
        List<SourceLine> inside = [first with { Text = first.Text[indent..] }];

        while (!rest.IsEmpty)
        {
            SourceLine line = rest.Current;

            if (line.IsEmpty)
            {
                // The empty line belongs to the point only when more of it follows.
                if (!rest.IsNextFullLineIndented(indent))
                {
                    break;
                }
            }
            else if (line.Indent < indent)
            {
                if (line.Indent > 0 || FindKind(line.Text) == LineKind.Words)
                {
                    throw ManualException.At(
                        file,
                        line.Number,
                        $"The line belongs to the point above it. Begin it with {indent} spaces, or put an empty line before it.");
                }

                break;
            }

            rest.Take();
            inside.Add(line with { Text = line.IsEmpty ? "" : line.Text[indent..] });
        }

        return inside;
    }

    private ParagraphBlock ReadParagraph(LineQueue rest)
    {
        int firstLine = rest.Current.Number;
        List<string> lines = [rest.Take().Text.TrimStart()];

        while (!rest.IsEmpty && !rest.Current.IsEmpty)
        {
            SourceLine line = rest.Current;

            if (Underline().IsMatch(line.Text))
            {
                throw ManualException.At(file, line.Number, "A line below words makes them a heading. Put an empty line before it, or use #.");
            }

            LineKind kind = FindKind(line.Text);

            if (kind == LineKind.Point && ReadNumber(line.Text) is int and not 1)
            {
                throw ManualException.At(file, line.Number, "Put an empty line before the list.");
            }

            if (kind != LineKind.Words)
            {
                break;
            }

            rest.Take();
            lines.Add(line.Text.TrimStart());
        }

        return new ParagraphBlock(textReader.Read(string.Join('\n', lines).TrimEnd(), firstLine), firstLine);
    }

    /// <summary>GitHub adds a line that follows without a gap to what is above it, which the writer hardly ever means.</summary>
    private void ThrowIfGoesOn(LineQueue rest, string advice)
    {
        if (!rest.IsEmpty && !rest.Current.IsEmpty && FindKind(rest.Current.Text) == LineKind.Words)
        {
            throw ManualException.At(file, rest.Current.Number, advice);
        }
    }

    private static bool IsBehindEmptyLine(List<SourceLine> lines, MarkdownBlock block)
    {
        int index = lines.FindIndex(line => line.Number == block.Line);
        return index > 0 && lines[index - 1].IsEmpty;
    }

    /// <summary>Gives the number of a point, or null for a point with a hyphen.</summary>
    private static int? ReadNumber(string text)
    {
        return Point().Match(text).Groups["number"] is { Success: true } number
            ? int.Parse(number.Value, CultureInfo.InvariantCulture)
            : null;
    }

    [GeneratedRegex("""^<div align="center">\s*$""")]
    private static partial Regex CenteredStart();

    [GeneratedRegex(@"^<h(?<level>[1-6])>(?<text>.+)</h\k<level>>$")]
    private static partial Regex HtmlHeading();

    [GeneratedRegex("""^<img( (src|alt|width)="[^"]*")+ ?/?>$""")]
    private static partial Regex HtmlPicture();

    [GeneratedRegex("(?<name>src|alt|width)=\"(?<value>[^\"]*)\"")]
    private static partial Regex HtmlValue();

    [GeneratedRegex("^(?<ticks>`{3,})(?<language>[a-zA-Z0-9]*) *$")]
    private static partial Regex Fence();

    [GeneratedRegex(@"^(~~~|`{3,}(?![a-zA-Z0-9]* *$)[^`]*$)")]
    private static partial Regex OtherFence();

    [GeneratedRegex(@"^(?<marks>#{1,6}) +(?<text>.*?)( +#+)? *$")]
    private static partial Regex Heading();

    [GeneratedRegex(@"^#{1,6}[^#\s]")]
    private static partial Regex HeadingWithoutSpace();

    [GeneratedRegex(@"^(\*{3,}|-{3,}|_{3,}) *$")]
    private static partial Regex Rule();

    [GeneratedRegex(@"^ *(-+|=+) *$")]
    private static partial Regex Underline();

    [GeneratedRegex(@"^(-|(?<number>[0-9]{1,9})\.) {1,4}(?=\S)")]
    private static partial Regex Point();

    [GeneratedRegex(@"^([*+]|[0-9]{1,9}\)) ")]
    private static partial Regex OtherPoint();

    [GeneratedRegex(@"^(-|[0-9]{1,9}\.) +\[[ xX]\] ")]
    private static partial Regex TaskPoint();

    [GeneratedRegex(@"^(    |\t| {0,3}\t)")]
    private static partial Regex IndentedCode();

    [GeneratedRegex(@"^\[[^\]]+\]:")]
    private static partial Regex NamedAddress();

    [GeneratedRegex(@"^\|( *:?-+:? *\|)+ *$")]
    private static partial Regex TableLine();

    [GeneratedRegex(@"(?<!\\)\|")]
    private static partial Regex CellBorder();

    /// <summary>What a line begins.</summary>
    private enum LineKind
    {
        Words,
        Comment,
        Centered,
        Fence,
        Heading,
        Rule,
        Quote,
        Table,
        Point,
    }

    private readonly record struct SourceLine(string Text, int Number)
    {
        public bool IsEmpty => string.IsNullOrWhiteSpace(Text);

        public int Indent => Text.Length - Text.TrimStart(' ').Length;
    }

    /// <summary>The lines that were not read yet.</summary>
    private sealed class LineQueue(IReadOnlyList<SourceLine> lines)
    {
        private int next;

        public bool IsEmpty => next == lines.Count;

        public SourceLine Current => lines[next];

        public SourceLine Take()
        {
            return lines[next++];
        }

        /// <summary>Returns false when nothing follows.</summary>
        public bool SkipEmptyLines()
        {
            while (!IsEmpty && Current.IsEmpty)
            {
                next++;
            }

            return !IsEmpty;
        }

        public bool IsNextFullLineIndented(int indent)
        {
            return lines.Skip(next).FirstOrDefault(line => !line.IsEmpty) is { Number: > 0 } line && line.Indent >= indent;
        }
    }
}
