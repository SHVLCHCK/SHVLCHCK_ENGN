// 261229_code
// 261229_documentation
namespace Shvlchck.Manuals.Tests;

public sealed class PageLayouterTests
{
    [Fact]
    public void WordsBreakIntoLinesAndKeepTheirLooks()
    {
        PageLayout layout = Create("Take the **red ball**, then run.", width: 60f);

        // Twelve letters fit into a line. The comma belongs to the bold word, so it cannot begin a line.
        Assert.Equal(
            [("Take the red", 0f), ("ball, then", 10f), ("run.", 20f)],
            layout.Texts.GroupBy(text => text.Area.Top).Select(line => (JoinLine(line), line.Key)));
        Assert.Equal(["red", "ball"], layout.Texts.Where(text => text.Look == TextLook.Bold).Select(text => text.Content));
    }

    [Fact]
    public void AWordThatIsLongerThanALineIsSplit()
    {
        PageLayout layout = Create("abcdefghijklmnopq", width: 40f);

        Assert.Equal(["abcdefgh", "ijklmnop", "q"], layout.Texts.Select(text => text.Content));
    }

    [Fact]
    public void ALongLineOfCodeBreaksAtASpace()
    {
        PageLayout layout = Create("```text\n  run fast now\nend\n```", width: 60f);

        Assert.Equal(["  run fast", "now", "end"], layout.Texts.Select(text => text.Content));
        Assert.Equal(BoxKind.CodeBack, Assert.Single(layout.Boxes).Kind);
        Assert.Equal(layout.Height, layout.Boxes[0].Area.Height);
    }

    [Fact]
    public void ANarrowTableIsATable()
    {
        PageLayout layout = Create("| Key | Does |\n|---|---|\n| W | Up |\n| S | Down |", width: 200f);

        Assert.Equal(
            [("Key", 0f), ("Does", 25f), ("W", 0f), ("Up", 25f), ("S", 0f), ("Down", 25f)],
            layout.Texts.Select(text => (text.Content, text.Area.Left)));
        Assert.Equal([TextLook.Label, TextLook.Label, TextLook.Plain], layout.Texts.Take(3).Select(text => text.Look));
    }

    [Fact]
    public void AnEmptyHeadingOfATableTakesNoRoom()
    {
        PageLayout layout = Create("| | |\n|---|---|\n| W | Up |", width: 200f);

        Assert.Equal(10f, layout.Height);
    }

    /// <summary>Five columns on a small screen would each have one word in a line.</summary>
    [Fact]
    public void ATableThatIsTooWideIsShownAsLines()
    {
        PageLayout layout = Create(
            "| | Keyboard | Mouse | Gamepad |\n|---|---|---|---|\n| Move | the arrow keys | the whole mouse | the left stick |", width: 150f);

        Assert.Equal(
            ["Move", "Keyboard: the arrow keys", "Mouse: the whole mouse", "Gamepad: the left stick"],
            layout.Texts.GroupBy(text => text.Area.Top).Select(JoinLine));
        Assert.Equal(TextLook.Bold, layout.Texts[0].Look);
        Assert.Equal(TextLook.Label, layout.Texts[1].Look);
    }

    [Fact]
    public void ALinkInTwoLinesIsOneLink()
    {
        PageLayout layout = Create("Go to [the long page](https://example.com) now.", width: 60f);

        PageLink link = Assert.Single(layout.Links);
        Assert.Equal(2, link.Areas.Length);
        Assert.Equal((0f, 20f), (link.Top, link.Bottom));
    }

    [Fact]
    public void ALinkThatLeadsNowhereIsOnlyWords()
    {
        using ManualFolder folder = new("See [the data](../../src/data/game.json).\n");
        ManualReading reading = CreateReading(folder.Open());
        reading.Open(ManualGoal.ToPage(0, null));

        Assert.Empty(reading.Layout.Links);
        Assert.Equal("See the data.", JoinLine(reading.Layout.Texts));
    }

    [Fact]
    public void PicturesFitIntoThePageAndTheView()
    {
        using ManualFolder folder = new("![Wide](wide.png)\n\n![High](high.png)\n\n![Small](small.png)\n");
        folder.WritePicture("wide.png", 800, 100);
        folder.WritePicture("high.png", 100, 400);
        folder.WritePicture("small.png", 30, 20);
        ManualReading reading = CreateReading(folder.Open());
        reading.Open(ManualGoal.ToPage(0, null));

        Assert.Equal(
            [(400f, 50f), (50f, 200f), (30f, 20f)], reading.Layout.Pictures.Select(picture => (picture.Area.Width, picture.Area.Height)));
    }

    [Fact]
    public void ListsQuotesAndRulesHaveTheirSigns()
    {
        PageLayout layout = Create("- one\n- two\n  1. first\n  2. second\n\n> said\n\n***\n\nend", width: 200f);

        Assert.Equal(["one", "two", "1.", "first", "2.", "second", "said", "end"], layout.Texts.Select(text => text.Content));
        Assert.Equal([BoxKind.Dot, BoxKind.Dot, BoxKind.QuoteBar, BoxKind.Line], layout.Boxes.Select(box => box.Kind));
        Assert.True(layout.Texts[3].Area.Left > layout.Texts[1].Area.Left);
    }

    private static PageLayout Create(string markdown, float width)
    {
        IReadOnlyList<MarkdownBlock> blocks = new MarkdownReader("test.md").Read(markdown);
        PageLayouter layouter = new(new EvenLetters(), (_, _) => (10f, 10f), width, viewHeight: 200f);
        return layouter.Create(new ManualPage("test.md", "Test", blocks), blocks, link => ManualGoal.ToAddress(link.Target));
    }

    private static ManualReading CreateReading(GameManual manual)
    {
        return new ManualReading(manual, ManualReadingTests.Texts, EvenLetters.CreateLook(manual));
    }

    /// <summary>Gives the words of a line with the gaps between its pieces.</summary>
    private static string JoinLine(IEnumerable<PageText> line)
    {
        string joined = "";
        float right = float.NaN;

        foreach (PageText text in line)
        {
            joined += text.Area.Left > right + 0.01f ? " " : "";
            joined += text.Content;
            right = text.Area.Right;
        }

        return joined;
    }
}
