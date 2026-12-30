// 261229_code
// 261229_documentation
using System.Globalization;
using System.Text;
using Shvlchck.Manuals;

namespace Shvlchck.Cli.Manuals;

/// <summary>Where the parts of a manual are in the web pages that are made from it.</summary>
internal interface IHtmlPlaces
{
    /// <summary>Gives the id of a heading, or of the top of a page when there is no heading.</summary>
    string GetId(ManualPage page, string? headingName);

    /// <summary>Gives the address of a heading, or of the top of a page, as a link on another page needs it.</summary>
    string GetAddress(ManualPage from, ManualPage to, string? headingName);

    /// <summary>Gives the address of a picture.</summary>
    string GetAddress(ManualPage from, PictureFile picture);
}

/// <summary>Writes what is on a page of a manual as HTML.</summary>
/// <param name="manual">The manual.</param>
/// <param name="links">Finds where links and pictures lead.</param>
/// <param name="places">Where the parts of the manual are.</param>
internal sealed class HtmlWriter(Manual manual, LinkFinder links, IHtmlPlaces places)
{
    private readonly List<string> notes = [];

    /// <summary>What the user should know, although the pages were made.</summary>
    public IReadOnlyList<string> Notes => notes;

    /// <summary>Writes the content of a page, without anything around it.</summary>
    /// <exception cref="ManualException">Thrown when a link or a picture leads nowhere.</exception>
    public string Write(ManualPage page)
    {
        StringBuilder html = new();
        WriteBlocks(html, page, page.Blocks);
        return html.ToString();
    }

    /// <summary>Replaces the characters that have a meaning in HTML.</summary>
    public static string Escape(string text)
    {
        return text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
    }

    private void WriteBlocks(StringBuilder html, ManualPage page, IReadOnlyList<MarkdownBlock> blocks)
    {
        foreach (MarkdownBlock block in blocks)
        {
            WriteBlock(html, page, block);
        }
    }

    private void WriteBlock(StringBuilder html, ManualPage page, MarkdownBlock block)
    {
        switch (block)
        {
            case HeadingBlock heading:
                html.Append(
                    CultureInfo.InvariantCulture,
                    $"<h{heading.Level} id=\"{Escape(places.GetId(page, heading.Name))}\">{WriteTexts(page, heading.Texts)}</h{heading.Level}>\n");
                break;

            case ParagraphBlock paragraph:
                html.Append($"<p>{WriteTexts(page, paragraph.Texts)}</p>\n");
                break;

            case ListBlock list:
                WriteList(html, page, list);
                break;

            case TableBlock table:
                WriteTable(html, page, table);
                break;

            case CodeBlock code:
                html.Append($"<pre><code>{Escape(code.Code)}</code></pre>\n");
                break;

            case QuoteBlock quote:
                WriteInside(html, page, "<blockquote>", quote.Blocks, "</blockquote>");
                break;

            case CenteredBlock centered:
                WriteInside(html, page, "<header>", centered.Blocks, "</header>");
                break;

            case RuleBlock:
                html.Append("<hr>\n");
                break;

            default:
                throw new InvalidOperationException($"There is no HTML for {block.GetType().Name}.");
        }
    }

    private void WriteInside(StringBuilder html, ManualPage page, string start, IReadOnlyList<MarkdownBlock> blocks, string end)
    {
        html.Append(start).Append('\n');
        WriteBlocks(html, page, blocks);
        html.Append(end).Append('\n');
    }

    private void WriteList(StringBuilder html, ManualPage page, ListBlock list)
    {
        string kind = list.FirstNumber is null ? "ul" : "ol";
        string start = list.FirstNumber is int number and not 1 ? $" start=\"{number}\"" : "";
        html.Append($"<{kind}{start}>\n");

        foreach (IReadOnlyList<MarkdownBlock> point in list.Points)
        {
            html.Append("<li>");

            foreach (MarkdownBlock block in point)
            {
                // Points without gaps between them have only words, because a paragraph would keep its distance.
                if (block is ParagraphBlock paragraph && !list.IsLoose)
                {
                    html.Append(WriteTexts(page, paragraph.Texts)).Append('\n');
                }
                else
                {
                    WriteBlock(html, page, block);
                }
            }

            html.Append("</li>\n");
        }

        html.Append($"</{kind}>\n");
    }

    /// <summary>The box around a table scrolls to the side when the table is wider than the screen.</summary>
    private void WriteTable(StringBuilder html, ManualPage page, TableBlock table)
    {
        html.Append("<div class=\"table\"><table>\n");

        for (int row = 0; row < table.Rows.Count; row++)
        {
            // A first row without words is only there because Markdown needs one.
            if (row == 0 && table.Rows[0].All(cell => cell.Count == 0))
            {
                continue;
            }

            string kind = row == 0 ? "th" : "td";
            html.Append("<tr>");

            for (int column = 0; column < table.Alignments.Count; column++)
            {
                string look = table.Alignments[column] == ColumnAlignment.None
                    ? ""
                    : $" class=\"{table.Alignments[column].ToString().ToLowerInvariant()}\"";
                html.Append($"<{kind}{look}>{WriteTexts(page, table.Rows[row][column])}</{kind}>");
            }

            html.Append("</tr>\n");
        }

        html.Append("</table></div>\n");
    }

    private string WriteTexts(ManualPage page, IReadOnlyList<MarkdownText> texts)
    {
        return string.Concat(texts.Select(text => WriteText(page, text)));
    }

    private string WriteText(ManualPage page, MarkdownText text)
    {
        return text switch
        {
            PlainText plain => Escape(plain.Content),
            CodeText code => $"<code>{Escape(code.Content)}</code>",
            BoldText bold => $"<strong>{WriteTexts(page, bold.Texts)}</strong>",
            ItalicText italic => $"<em>{WriteTexts(page, italic.Texts)}</em>",
            LinkText link => WriteLink(page, link),
            PictureText picture => WritePicture(page, picture),
            _ => throw new InvalidOperationException($"There is no HTML for {text.GetType().Name}."),
        };
    }

    private string WriteLink(ManualPage page, LinkText link)
    {
        LinkGoal goal = links.Find(page, link);
        string? address = goal.Page is null ? goal.Address : places.GetAddress(page, goal.Page, goal.HeadingName);
        string words = WriteTexts(page, link.Texts);

        if (address is null)
        {
            notes.Add(
                $"{manual.Describe(page)}, line {link.Line}: '{link.Target}' is not in the manual and not on the web, so players see only the "
                    + "words of the link.");
            return words;
        }

        return $"<a href=\"{Escape(address)}\">{words}</a>";
    }

    private string WritePicture(ManualPage page, PictureText picture)
    {
        PictureFile file = PictureFile.Read(links.FindPicture(page, picture)) ?? throw ManualException.At(
            manual.Describe(page), picture.Line, $"'{picture.Source}' is not a PNG, a GIF or a JPEG. Manuals have only these.");
        int width = picture.Width ?? file.Width;
        int height = (int)Math.Round((double)width * file.Height / file.Width);
        return $"<img src=\"{Escape(places.GetAddress(page, file))}\" alt=\"{Escape(picture.Description)}\" width=\"{width}\" height=\"{height}\">";
    }
}
