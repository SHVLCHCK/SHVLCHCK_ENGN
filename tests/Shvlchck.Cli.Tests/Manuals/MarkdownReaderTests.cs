// 261229_code
// 261229_documentation
using Shvlchck.Cli.Manuals;
using Shvlchck.Manuals;

namespace Shvlchck.Cli.Tests.Manuals;

/// <summary>Reads every kind of thing that a manual has, and stops at everything else.</summary>
public sealed class MarkdownReaderTests
{
    private const string FileName = "docs/man/README.md";

    [Theory]
    [InlineData("# Large", "<h1 id=\"large\">Large</h1>")]
    [InlineData("#### Small **bold**", "<h4 id=\"small-bold\">Small <strong>bold</strong></h4>")]
    [InlineData("One\ntwo\n\nThree", "<p>One\ntwo</p>\n<p>Three</p>")]
    [InlineData("*Slanted* and ***both***", "<p><em>Slanted</em> and <strong><em>both</em></strong></p>")]
    [InlineData("2 * 3 * 4 and snake_case_name", "<p>2 * 3 * 4 and snake_case_name</p>")]
    [InlineData("`<b> & \"c\"`", "<p><code>&lt;b&gt; &amp; &quot;c&quot;</code></p>")]
    [InlineData("**Bold `a**b` words**", "<p><strong>Bold <code>a**b</code> words</strong></p>")]
    [InlineData("`` a`b ``", "<p><code>a`b</code></p>")]
    [InlineData("A \\[bracket\\] and \\*star\\*", "<p>A [bracket] and *star*</p>")]
    [InlineData("a < b & c", "<p>a &lt; b &amp; c</p>")]
    [InlineData("***", "<hr>")]
    [InlineData("<!-- from a file -->\nWords", "<p>Words</p>")]
    [InlineData("<!-- two\n\nlines -->\n\nWords", "<p>Words</p>")]
    [InlineData("> Said\n> twice\n>\n> - point", "<blockquote>\n<p>Said\ntwice</p>\n<ul>\n<li>point\n</li>\n</ul>\n</blockquote>")]
    [InlineData("See https://example.com/a. Yes", "<p>See <a href=\"https://example.com/a\">https://example.com/a</a>. Yes</p>")]
    [InlineData("[A **bold** link](https://example.com)", "<p><a href=\"https://example.com\">A <strong>bold</strong> link</a></p>")]
    [InlineData("[`List[0]`](https://example.com/a_(b))", "<p><a href=\"https://example.com/a_(b)\"><code>List[0]</code></a></p>")]
    public void EachKindBecomesHtml(string markdown, string html)
    {
        Assert.Equal(html, Convert(markdown));
    }

    [Fact]
    public void CodeStaysAsItIs()
    {
        Assert.Equal(
            "<pre><code>if (a &lt; b)\n\n    **c**\n&lt;!-- d --&gt;</code></pre>",
            Convert("```csharp\nif (a < b)\n\n    **c**\n<!-- d -->\n```"));
        Assert.Equal("<pre><code>```json\n```</code></pre>", Convert("````\n```json\n```\n````"));
    }

    [Fact]
    public void ListsCanBeInsideLists()
    {
        Assert.Equal(
            "<ol>\n<li>One\n<ul>\n<li>dot\nand more\n</li>\n<li>dot\n</li>\n</ul>\n</li>\n<li>Two\n</li>\n</ol>",
            Convert("1. One\n   - dot\n     and more\n   - dot\n2. Two"));
    }

    [Fact]
    public void AListCanBeginLaterAndHaveCodeBetweenItsPoints()
    {
        Assert.Equal(
            "<ol start=\"3\">\n<li><p>Run this:</p>\n<pre><code>dir\n  /b</code></pre>\n</li>\n<li><p>Look.</p>\n</li>\n</ol>",
            Convert("3. Run this:\n\n   ```sh\n   dir\n     /b\n   ```\n4. Look."));
    }

    [Fact]
    public void AListEndsWithTheNextParagraphOrAnotherKindOfList()
    {
        Assert.Equal("<ul>\n<li>a\n</li>\n</ul>\n<p>b</p>", Convert("- a\n\nb"));
        Assert.Equal("<ul>\n<li>a\n</li>\n</ul>\n<ol>\n<li>b\n</li>\n</ol>", Convert("- a\n\n1. b"));
        Assert.Equal("<ul>\n<li><p>a</p>\n</li>\n<li><p>b</p>\n</li>\n</ul>", Convert("- a\n\n- b"));
    }

    [Fact]
    public void ATableKeepsItsColumnsAndTheLinesInItsCells()
    {
        Assert.Equal(
            "<div class=\"table\"><table>\n<tr><th>A</th><th class=\"center\">B</th><th class=\"right\"></th></tr>\n"
                + "<tr><td><code>x|y</code></td><td class=\"center\">a|b</td><td class=\"right\">1</td></tr>\n</table></div>",
            Convert("| A | B | |\n|---|:---:|--:|\n| `x\\|y` | a\\|b | 1 |"));
    }

    [Fact]
    public void AnEmptyFirstRowOfATableIsLeftOut()
    {
        Assert.Equal("<div class=\"table\"><table>\n<tr><td>a</td><td>b</td></tr>\n</table></div>", Convert("| | |\n|---|---|\n| a | b |"));
    }

    [Fact]
    public void HeadingsHaveTheNamesOfGitHub()
    {
        const string Page = """
            # What's new?
            ## What's new?
            ## `game.json` & "files"
            ## Größe_und 2. Teil - Ende
            <div align="center">

              <h1>In the middle</h1>

            </div>
            """;

        IEnumerable<string> names = MarkdownWalk.FindBlocks(new MarkdownReader(FileName).Read(Page))
            .OfType<HeadingBlock>().Select(heading => heading.Name);

        Assert.Equal(["whats-new", "whats-new-1", "gamejson--files", "größe_und-2-teil---ende", "in-the-middle"], names);
    }

    /// <summary>Everything that GitHub shows in a special way and the reader does not know has to stop it, or it would be lost.</summary>
    [Theory]
    [InlineData("a\n\nb <br> c", 3, "is HTML")]
    [InlineData("a\nb <span>c</span>", 2, "is HTML")]
    [InlineData("<table>", 1, "is HTML")]
    [InlineData("a &nbsp; b", 1, "is a code for a character")]
    [InlineData("a ~~b~~", 1, "crosses words out")]
    [InlineData("a[^1]", 1, "is a footnote")]
    [InlineData("[a][b]", 1, "address is somewhere else")]
    [InlineData("[b]: https://example.com", 1, "line of its own")]
    [InlineData("a  \nb", 1, "breaks a line")]
    [InlineData("a\\\nb", 1, "breaks a line")]
    [InlineData("    code", 1, "four spaces")]
    [InlineData("* a", 1, "Begin the points")]
    [InlineData("1) a", 1, "Begin the points")]
    [InlineData("- [ ] a", 1, "boxes to tick")]
    [InlineData("a\n---", 2, "makes them a heading")]
    [InlineData("a\n===", 2, "makes them a heading")]
    [InlineData("#a", 1, "Put a space")]
    [InlineData("~~~\na\n~~~", 1, "Code begins with")]
    [InlineData("```c sharp\na\n```", 1, "Code begins with")]
    [InlineData("a\n```json\nb", 2, "has no end")]
    [InlineData("<!-- a", 1, "has no end")]
    [InlineData("<!-- a --> b", 1, "text behind the comment")]
    [InlineData("<div align=\"center\">\na", 2, "centered block can have only")]
    [InlineData("<div align=\"center\">\n<img src=\"a.png\">\n</div>", 2, "'alt'")]
    [InlineData("<div align=\"center\">\n<h1>a</h1>", 1, "has no end")]
    [InlineData("> [!NOTE]\n> a", 1, "no boxes")]
    [InlineData("> a\nb", 2, "Begin each line of a quote")]
    [InlineData("- a\nb", 2, "belongs to the point")]
    [InlineData("1. a\n - b", 2, "belongs to the point")]
    [InlineData("a\n2. b", 2, "empty line before the list")]
    [InlineData("| a |\n| b |", 1, "|---|---|")]
    [InlineData("| a |\n|---|\n| b | c |", 3, "2 cells")]
    [InlineData("| a |\n|---|\nb", 3, "empty line behind the table")]
    [InlineData("| a |\n|---|\n| <br> |", 3, "is HTML")]
    [InlineData("![](a.png)", 1, "no text that says what it shows")]
    public void AnythingElseIsAMistakeWithItsLine(string markdown, int line, string message)
    {
        ManualException mistake = Assert.Throws<ManualException>(() => new MarkdownReader(FileName).Read(markdown));

        Assert.StartsWith($"{FileName}, line {line}: ", mistake.Message);
        Assert.Contains(message, mistake.Message);
    }

    [Fact]
    public void WhatLooksUnknownInsideCodeIsFine()
    {
        Assert.Equal(
            "<p><code>&lt;br&gt;</code> <code>&amp;nbsp;</code> <code>[a][b]</code> &lt;br&gt;</p>",
            Convert("`<br>` `&nbsp;` `[a][b]` \\<br>"));
    }

    private static string Convert(string markdown)
    {
        ManualPage page = new(Manual.FirstPageName, "Test", new MarkdownReader(FileName).Read(markdown));
        Manual manual = new(Path.GetTempPath(), [page]);
        return new HtmlWriter(manual, new LinkFinder(manual, Path.GetTempPath()), new NoPlaces()).Write(page).TrimEnd();
    }

    private sealed class NoPlaces : IHtmlPlaces
    {
        public string GetId(ManualPage page, string? headingName)
        {
            return headingName ?? "";
        }

        public string GetAddress(ManualPage from, ManualPage to, string? headingName)
        {
            return $"#{headingName}";
        }

        public string GetAddress(ManualPage from, PictureFile picture)
        {
            return "";
        }
    }
}
