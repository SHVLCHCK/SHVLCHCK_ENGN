// 261229_code
// 261229_documentation
using System.Text.RegularExpressions;
using Shvlchck.Cli.Manuals;
using Shvlchck.Graphics;

namespace Shvlchck.Cli.Tests.Manuals;

/// <summary>Makes the web pages of a small manual with several pages and a picture.</summary>
public sealed partial class ManualCommandTests : IDisposable
{
    private const string FirstPage = """
        # Star

        ![A red star](star.png)

        See [the keys](Keys.md), [jumping](Keys.md#jump), [below](#more), [the license](../../../../LICENSE) and [the source](../../src#a).

        ## More
        """;

    private const string KeysPage = "# Keys\n\n## Jump\n\n[Back](README.md) or [to more](README.md#more), or [up](#keys).\n\n## More\n";

    private readonly TemporaryFolder folder = new();
    private readonly StringWriter output = new();
    private readonly StringWriter errors = new();

    public ManualCommandTests()
    {
        File.WriteAllText(folder.PathTo("Shvlchck.slnx"), "");
        File.WriteAllText(folder.PathTo("LICENSE"), "");
        Directory.CreateDirectory(folder.PathTo("games", "Star", "src"));
        Write("README.md", FirstPage);
        Write("Keys.md", KeysPage);
        File.WriteAllBytes(PathTo("docs", "man", "star.png"), new Image(20, 10).ToPng());
    }

    private string GameFolder => folder.PathTo("games", "Star");

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void EachPageBecomesAWebPageBesideTheManual()
    {
        Assert.Equal(ExitCode.Success, CreateCommand().WritePages(GameFolder));

        Assert.Equal("", errors.ToString());
        Assert.Equal([PathTo("docs", "html", "Keys.html"), PathTo("docs", "html", "README.html")], FindPages());
        string first = ReadPage("README.html");
        Assert.Contains("Made by the manual command of tools/Shvlchck.Cli from docs/man/README.md. Do not change this file", first);
        Assert.Contains("<title>Star</title>", first);
        Assert.Contains("<img src=\"../man/star.png\" alt=\"A red star\" width=\"20\" height=\"10\">", first);
        Assert.Contains("<a href=\"Keys.html\">the keys</a>, <a href=\"Keys.html#jump\">jumping</a>, <a href=\"#more\">below</a>", first);
        Assert.Contains("<a href=\"README.html\">Back</a> or <a href=\"README.html#more\">to more</a>", ReadPage("Keys.html"));
    }

    [Fact]
    public void AFileOutsideTheManualIsFoundOnTheWeb()
    {
        CreateCommand().WritePages(GameFolder);

        string first = ReadPage("README.html");
        Assert.Contains("<a href=\"https://github.com/SHVLCHCK/SHVLCHCK_ENGN/blob/main/LICENSE\">the license</a>", first);
        Assert.Contains("<a href=\"https://github.com/SHVLCHCK/SHVLCHCK_ENGN/tree/main/games/Star/src#a\">the source</a>", first);
    }

    [Fact]
    public void ASinglePageHasEverythingInside()
    {
        string path = folder.PathTo("somewhere", "manual.html");

        Assert.Equal(ExitCode.Success, CreateCommand().WriteSingle(GameFolder, path));

        string html = File.ReadAllText(path);
        Assert.Contains("<img src=\"data:image/png;base64,", html);
        Assert.Contains(
            "<a href=\"#Keys\">the keys</a>, <a href=\"#Keys.jump\">jumping</a>, <a href=\"#more\">below</a>", html);
        Assert.Contains("<a href=\"#README\">Back</a> or <a href=\"#more\">to more</a>, or <a href=\"#Keys.keys\">up</a>", html);
        Assert.False(Directory.Exists(PathTo("docs", "html")));
        AssertThatEveryLinkInsideHasAGoal(html);
    }

    [Fact]
    public void AManualWithOnePageHasNoLinkToAllPages()
    {
        File.Delete(PathTo("docs", "man", "Keys.md"));
        Write("README.md", "# Star");
        string path = folder.PathTo("manual.html");

        CreateCommand().WriteSingle(GameFolder, path);

        Assert.DoesNotContain("Show all pages", File.ReadAllText(path));
    }

    /// <summary>A page must work without a connection and without a program inside it.</summary>
    [Fact]
    public void NoPageLoadsAnythingFromElsewhere()
    {
        string path = folder.PathTo("manual.html");
        CreateCommand().WriteSingle(GameFolder, path);
        CreateCommand().WritePages(GameFolder);

        Assert.All([File.ReadAllText(path), ReadPage("README.html"), ReadPage("Keys.html")], html =>
        {
            Assert.DoesNotContain("<script", html);
            Assert.DoesNotContain("<link", html);
            Assert.DoesNotContain("src=\"http", html);
            Assert.DoesNotContain("url(", html);
        });
    }

    [Fact]
    public void ANewRunReplacesOldPagesAndLeavesOtherFilesAlone()
    {
        CreateCommand().WritePages(GameFolder);
        string ownPage = PathTo("docs", "html", "mine.html");
        File.WriteAllText(ownPage, "<!DOCTYPE html>\n<p>Made by hand</p>");
        File.Delete(PathTo("docs", "man", "Keys.md"));
        Write("README.md", "# Another star");

        CreateCommand().WritePages(GameFolder);

        Assert.Equal([PathTo("docs", "html", "README.html"), ownPage], FindPages());
        Assert.Contains("Another star", ReadPage("README.html"));
    }

    [Theory]
    [InlineData("[a](Kes.md)", "leads to 'Kes.md', which does not exist")]
    [InlineData("[a](Keys.md#run)", "Keys.md has no heading with the name 'run'")]
    [InlineData("[a](#run)", "README.md has no heading with the name 'run'")]
    [InlineData("![a](moon.png)", "There is no picture 'moon.png'")]
    [InlineData("![a](Keys.md)", "is not a PNG, a GIF or a JPEG")]
    public void AWayThatLeadsNowhereIsAMistake(string text, string message)
    {
        Write("README.md", $"# Star\n\n{text}");

        Assert.Equal(ExitCode.Failed, CreateCommand().WritePages(GameFolder));

        Assert.Contains("docs/man/README.md, line 3: ", errors.ToString());
        Assert.Contains(message, errors.ToString());
        Assert.False(Directory.Exists(PathTo("docs", "html")));
    }

    /// <summary>A game with a folder of its own is not on the web, as far as the command knows.</summary>
    [Fact]
    public void ALinkToAFileOfAGameElsewhereKeepsItsWordsAndIsNamed()
    {
        using TemporaryFolder elsewhere = new();
        File.WriteAllText(elsewhere.PathTo("engine-folder.txt"), folder.FullPath);
        File.WriteAllText(elsewhere.PathTo("notes.txt"), "");
        Directory.CreateDirectory(elsewhere.PathTo("docs", "man"));
        File.WriteAllText(elsewhere.PathTo("docs", "man", "README.md"), "# Moon\n\nSee [my notes](../../notes.txt).");

        Assert.Equal(ExitCode.Success, CreateCommand().WritePages(elsewhere.FullPath));

        Assert.Contains("'../../notes.txt' is not in the manual and not on the web", output.ToString());
        Assert.Contains("<p>See my notes.</p>", File.ReadAllText(elsewhere.PathTo("docs", "html", "README.html")));
    }

    [Fact]
    public void AFolderWithoutAManualIsExplained()
    {
        Assert.Equal(ExitCode.Failed, CreateCommand().WritePages(folder.PathTo("games")));
        Assert.Contains("There is no manual", errors.ToString());
    }

    [Fact]
    public void ASinglePageMustEndWithHtml()
    {
        Assert.Equal(ExitCode.Failed, CreateCommand().WriteSingle(GameFolder, folder.PathTo("manual.pdf")));
        Assert.Contains("must end with .html", errors.ToString());
    }

    /// <summary>Checks that no link inside a page leads nowhere, and that no two places have the same name.</summary>
    internal static void AssertThatEveryLinkInsideHasAGoal(string html)
    {
        List<string> ids = [.. Ids().Matches(html).Select(found => found.Groups["id"].Value)];

        Assert.Equal(ids.Distinct(), ids);
        Assert.All(InnerLinks().Matches(html).Select(found => found.Groups["id"].Value), id => Assert.Contains(id, ids));
    }

    private ManualCommand CreateCommand()
    {
        return new ManualCommand(output, errors);
    }

    private string PathTo(params string[] parts)
    {
        return Path.Combine([GameFolder, .. parts]);
    }

    private void Write(string page, string text)
    {
        Directory.CreateDirectory(PathTo("docs", "man"));
        File.WriteAllText(PathTo("docs", "man", page), text);
    }

    private string ReadPage(string name)
    {
        return File.ReadAllText(PathTo("docs", "html", name));
    }

    private string[] FindPages()
    {
        return [.. Directory.GetFiles(PathTo("docs", "html")).Order(StringComparer.Ordinal)];
    }

    [GeneratedRegex(" id=\"(?<id>[^\"]+)\"")]
    private static partial Regex Ids();

    [GeneratedRegex(" href=\"#(?<id>[^\"]+)\"")]
    private static partial Regex InnerLinks();
}
