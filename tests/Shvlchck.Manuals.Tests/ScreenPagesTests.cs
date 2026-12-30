// 261229_code
// 261229_documentation
namespace Shvlchck.Manuals.Tests;

public sealed class ScreenPagesTests
{
    [Fact]
    public void EachMainHeadingBeginsAPage()
    {
        using ManualFolder folder = new("# Game\n\nCatch the ball.\n\n## Controls\n\nUse the keys.\n\n### Mouse\n\nMove it.\n\n## Tips\n\nBe quick.\n");
        GameManual manual = folder.Open();

        Assert.Equal(["Game", "Controls", "Tips"], manual.PageTitles);
        Assert.Contains("mouse", manual.Pages[1].HeadingNames);
        Assert.IsType<HeadingBlock>(manual.Pages[1].Blocks[0]);
    }

    [Fact]
    public void AManualWithoutMainHeadingsIsOnePage()
    {
        using ManualFolder folder = new("# Game\n\nCatch the ball.\n\n### Mouse\n\nMove it.\n");

        Assert.Equal(["Game"], folder.Open().PageTitles);
    }

    /// <summary>A file that begins with nothing but its title would give an empty page.</summary>
    [Fact]
    public void ATitleAloneIsOnTheNextPage()
    {
        using ManualFolder folder = new("<div align=\"center\">\n\n<h1>Game</h1>\n\n</div>\n\n## Controls\n\nUse the keys.\n");
        GameManual manual = folder.Open();

        Assert.Equal(["Controls"], manual.PageTitles);
        Assert.IsType<CenteredBlock>(manual.Pages[0].Blocks[0]);
    }

    [Fact]
    public void APictureAloneIsAPage()
    {
        using ManualFolder folder = new("<div align=\"center\">\n\n<img src=\"a.png\" alt=\"Box\" width=\"20\">\n\n</div>\n\n## Controls\n\nUse the keys.\n");
        folder.WritePicture("a.png", 40, 20);

        Assert.Equal(["Box", "Controls"], folder.Open().PageTitles);
    }

    [Fact]
    public void SeveralFilesAreInTheOrderOfTheirLinks()
    {
        using ManualFolder folder = new("# Game\n\nSee [the keys](Keys.md) and [tips](Best-Tips.md).\n\n## Start\n\nGo.\n");
        folder.WritePage("Best-Tips.md", "Be quick.\n\n## Early\n\nWait.\n\n## Late\n\nRun.\n");
        folder.WritePage("Keys.md", "# Keys\n\n## Mouse\n\nMove it.\n");
        GameManual manual = folder.Open();

        Assert.Equal(["Game", "Start", "Mouse", "Best Tips", "Early", "Late"], manual.PageTitles);
        Assert.Equal(["README.md", "README.md", "Keys.md", "Best-Tips.md", "Best-Tips.md", "Best-Tips.md"], manual.Pages.Select(page => page.File.FileName));
        Assert.Equal(ManualGoal.ToPage(5, "late"), manual.FindPage("Best-Tips.md#late"));
        Assert.True(manual.HasPage("Keys.md"));
        Assert.True(manual.HasPage("#start"));
        Assert.False(manual.HasPage("Keys.md#wheel"));
        Assert.False(manual.HasPage("Wheel.md"));
    }

    [Fact]
    public void AHeadingInsideCodeOrAQuoteBeginsNoPage()
    {
        using ManualFolder folder = new("# Game\n\n```text\n## Not a heading\n```\n\n> ## Quoted\n\n## Controls\n\nUse the keys.\n");

        Assert.Equal(["Game", "Controls"], folder.Open().PageTitles);
    }

    /// <summary>GitHub has no button for going back, so the files have a link for it. A program has a button.</summary>
    [Fact]
    public void LinksBackToTheListOfPagesAreLeftOut()
    {
        using ManualFolder folder = new("# Game\n\nSee [the keys](Keys.md).\n");
        folder.WritePage("Keys.md", "❰ [Back to the manual](README.md)\n\n***\n\n# Keys\n\nMove it.\n\n***\n\n❰ [Back to the manual](README.md)\n");
        ScreenPage page = folder.Open().Pages[1];

        Assert.Equal([typeof(HeadingBlock), typeof(ParagraphBlock)], page.Blocks.Select(block => block.GetType()));
    }
}
