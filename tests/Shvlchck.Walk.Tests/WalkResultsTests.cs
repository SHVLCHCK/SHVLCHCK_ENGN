// 270101_code
// 270101_documentation
using Shvlchck.Walk.Results;
using Shvlchck.Walk.Walks;

namespace Shvlchck.Walk.Tests;

/// <summary>The message at the end and the page with the pictures.</summary>
public sealed class WalkResultsTests
{
    private static readonly CheckedVisit Good = VisitCheck.Check(TestVisits.Create(), TestVisits.CreateGood());
    private static readonly CheckedVisit Bad = VisitCheck.Check(TestVisits.Create(mana: "5"), TestVisits.CreateGood());

    [Fact]
    public void AGoodWalkNeedsOneLine()
    {
        Assert.Equal("All 2 stops are as good as before.", WriteReport(Good, Good));
    }

    [Fact]
    public void TheMessageNamesTheStopWhatWasPressedAndBothPictures()
    {
        string[] lines = WriteReport(Good, Bad).ReplaceLineEndings("\n").Split('\n');

        Assert.Equal(
            [
                "1 of 2 stops are not as before:",
                "",
                "spaces/garden (The garden), played with the mouse",
                "  After 'fireball (L)', mana is 5 instead of 3.",
                "  Pressed: fireball (L)",
                "  New picture: new of spaces/garden",
                "  Good picture: good of spaces/garden",
            ],
            lines);
    }

    [Fact]
    public void ThePageShowsEachStopWithWhatItIsFor()
    {
        string page = WritePage(Good);

        Assert.Contains("<h3>The garden</h3>", page, StringComparison.Ordinal);
        Assert.Contains("Flowers &amp; bees.", page, StringComparison.Ordinal);
        Assert.Contains("Shows: Plants", page, StringComparison.Ordinal);
        Assert.Contains("✓ As before", page, StringComparison.Ordinal);
        Assert.Equal(1, page.Split("<img ").Length - 1);
    }

    [Fact]
    public void ThePageMarksWhatIsDifferentAndShowsBothPictures()
    {
        string page = WritePage(Bad);

        Assert.Contains("✗ Not as before", page, StringComparison.Ordinal);
        Assert.Contains("mana is 5 instead of 3", page, StringComparison.Ordinal);
        Assert.Contains("href=\"#spaces/garden\"", page, StringComparison.Ordinal);
        Assert.Equal(2, page.Split("<img ").Length - 1);
    }

    [Fact]
    public void ThePageNeedsNoInternet()
    {
        Assert.DoesNotContain("http", WritePage(Bad), StringComparison.OrdinalIgnoreCase);
    }

    private static string WriteReport(params CheckedVisit[] visits)
    {
        return WalkReport.Write(visits, stop => $"new of {stop.Name}", stop => $"good of {stop.Name}");
    }

    private static string WritePage(CheckedVisit visit)
    {
        return WalkPage.Write([("Common Ground", [visit])], TimeSpan.FromSeconds(3));
    }
}
