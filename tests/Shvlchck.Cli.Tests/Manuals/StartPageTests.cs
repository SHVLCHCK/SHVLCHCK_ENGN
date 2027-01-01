// 270101_code
// 270101_documentation
using System.Text.RegularExpressions;
using Shvlchck.Cli.Manuals;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Manuals;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cli.Tests.Manuals;

/// <summary>Checks docs/index.html, the page that links to every manual: that of the repository, and one made from a small repository.</summary>
public sealed partial class StartPageTests : IDisposable
{
    private const string Texts = """
        {
          "title": "Manuals",
          "intro": "All of them.",
          "startHeading": "Start here",
          "start": [ { "manual": ".", "title": "The <engine>", "about": "Begin." } ],
          "engineHeading": "The engine",
          "enginePages": { "Voices": "Let them speak." },
          "editorHeadings": { "Draw": "Draw, the editor" },
          "morePagesHeading": "More pages",
          "gamesHeading": "Games",
          "gamesNote": "On the web.",
          "repositoryLink": "The repository"
        }
        """;

    private static readonly string Repository = SavedSchema.FindRepository();
    private readonly TemporaryFolder folder = new();

    public StartPageTests()
    {
        Write("Shvlchck.slnx", "");
        Write("docs/index.json", Texts);
        Write("docs/man/README.md", "# Engine\n\n[Voices](Voices.md)\n");
        Write("docs/man/Voices.md", "# Voices\n");
        Write("editors/Draw/docs/man/README.md", "# Draw\n\n## Begin here\n\n1. [First steps](First.md) and more.\n\n## Look up\n\n| Page | About |\n|---|---|\n| [The keys](Keys.md#all) | All |\n");
        Write("editors/Draw/docs/man/First.md", "# First\n");
        Write("editors/Draw/docs/man/Keys.md", "# Keys\n\n## All\n");
        Write("editors/Draw/docs/man/Lost.md", "# A page in no list\n");
        Write("editors/Draw/docs/html/README.html", "");
        Write("editors/Sing/docs/man/README.md", "# Sing\n");
        Write("games/README.md", "| <a href=\"prototypes/Hop/README.md\"><img src=\"prototypes/Hop/img/Hop-Cartridge.png\" alt=\"Hop!\" width=\"192\"></a> |\n");
        WritePicture(".github/logo/SHVLCHCK-Logo-Small.png");
        WritePicture("games/prototypes/Hop/img/Hop-Cartridge.png");
    }

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void ThePageLinksToTheEnginesPagesWithTheirSentences()
    {
        string html = StartPage.Create(folder.FullPath);

        Assert.Contains("<a class=\"card\" href=\"html/README.html\"><strong>The &lt;engine&gt;</strong><span>Begin.</span></a>", html);
        Assert.Contains("<a class=\"card\" href=\"html/Voices.html\"><strong>Voices</strong><span>Let them speak.</span></a>", html);
    }

    [Fact]
    public void AnEditorsPagesStandUnderTheHeadingsOfItsManual()
    {
        string html = StartPage.Create(folder.FullPath);

        Assert.Contains("<h2><a href=\"../editors/Draw/docs/html/README.html\">Draw, the editor</a></h2>", html);
        AssertInOrder(
            html,
            "<h3>Begin here</h3>",
            "<a href=\"../editors/Draw/docs/html/First.html\">First steps</a>",
            "<h3>Look up</h3>",
            "<a href=\"../editors/Draw/docs/html/Keys.html\">The keys</a>",
            "<h3>More pages</h3>",
            "<a href=\"../editors/Draw/docs/html/Lost.html\">A page in no list</a>");
    }

    /// <summary>An editor that is still being built has a manual before it has web pages.</summary>
    [Fact]
    public void AnEditorWithoutWebPagesIsLeftOut()
    {
        Assert.DoesNotContain("Sing", StartPage.Create(folder.FullPath));
    }

    [Fact]
    public void AGameOfTheListLeadsToItsManualOnTheWeb()
    {
        string html = StartPage.Create(folder.FullPath);

        Assert.Contains("<a href=\"https://github.com/SHVLCHCK/SHVLCHCK_ENGN/blob/main/games/prototypes/Hop/docs/man/README.md\">", html);
        Assert.Contains("<img src=\"../games/prototypes/Hop/img/Hop-Cartridge.png\" alt=\"\" width=\"20\" height=\"10\"><span>Hop!</span>", html);
    }

    [Fact]
    public void TheLogoIsInsideThePageBecauseAWebsiteWouldLackIt()
    {
        string html = StartPage.Create(folder.FullPath);

        Assert.Contains("<img src=\"data:image/png;base64,", html);
        Assert.DoesNotContain(".github/", html);
    }

    [Fact]
    public void ANewPageAppearsByItself()
    {
        Write("docs/man/Water.md", "# Water\n");

        Assert.Contains("<a class=\"card\" href=\"html/Water.html\"><strong>Water</strong></a>", StartPage.Create(folder.FullPath));
    }

    [Fact]
    public void AMistakeInTheSentencesIsSaid()
    {
        Write("docs/index.json", Texts.Replace("\"intro\"", "\"intor\""));

        ManualException exception = Assert.Throws<ManualException>(() => StartPage.Create(folder.FullPath));

        Assert.StartsWith("docs/index.json has a mistake", exception.Message);
    }

    [Fact]
    public void TheManualCommandMakesTheStartPageToo()
    {
        StringWriter output = new();
        StringWriter errors = new();

        int result = new ManualCommand(output, errors).WritePages(Path.Combine(folder.FullPath, "editors", "Draw"));

        Assert.Equal(ExitCode.Success, result);
        Assert.Contains("Made docs/index.html", output.ToString());
        Assert.Equal(StartPage.Create(folder.FullPath), File.ReadAllText(folder.PathTo("docs", "index.html")));
    }

    /// <summary>The first run makes the web pages of a manual, and the start page already leads to them.</summary>
    [Fact]
    public void ANewManualIsOnTheStartPageAtOnce()
    {
        new ManualCommand(new StringWriter(), new StringWriter()).WritePages(Path.Combine(folder.FullPath, "editors", "Sing"));

        Assert.Contains("../editors/Sing/docs/html/README.html", File.ReadAllText(folder.PathTo("docs", "index.html")));
    }

    [Fact]
    public void EveryPageOfTheEngineHasASentenceInIndexJson()
    {
        StartPageTexts texts = StartPageTexts.Read(Path.Combine(Repository, StartPage.TextsPath));
        Manual manual = Manual.Read(Manual.FindFolder(Repository));

        Assert.All(manual.Pages.Skip(1), page => Assert.True(
            texts.EnginePages.ContainsKey(page.Name),
            $"Add a sentence about {page.FileName} to \"enginePages\" in docs/index.json."));
        Assert.All(texts.EnginePages.Keys, name => Assert.NotNull(manual.FindPage($"{name}.md")));
    }

    [Fact]
    public void EveryWebPageOfAManualIsLinkedAndEveryLinkLeadsSomewhere()
    {
        string docs = Path.Combine(Repository, "docs");
        HashSet<string> linked = [.. FindLocalAddresses(File.ReadAllText(Path.Combine(Repository, StartPage.PagePath)))
            .Select(address => Path.GetFullPath(Path.Combine(docs, Uri.UnescapeDataString(address))))];
        IEnumerable<string> pageFolders = Directory.GetDirectories(Path.Combine(Repository, "editors"))
            .Select(editor => Path.Combine(editor, "docs", ManualBook.PagesFolderName))
            .Append(Path.Combine(docs, ManualBook.PagesFolderName))
            .Where(Directory.Exists);

        Assert.All(linked, path => Assert.True(File.Exists(path), $"docs/index.html leads to {path}, which does not exist."));
        Assert.All(
            pageFolders.SelectMany(pages => Directory.GetFiles(pages, "*.html", SearchOption.AllDirectories)),
            page => Assert.Contains(Path.GetFullPath(page), linked));
    }

    /// <summary>Like the pages of the manuals, it is compared only in the round before a release.</summary>
    [Fact]
    public void TheStartPageOfAReleaseIsUpToDate()
    {
        if (Version.Parse(EngineInfo.Version).Revision != 0)
        {
            Assert.Skip("Only a release needs new pages, and its version ends with 0.");
        }

        Assert.True(
            File.ReadAllText(Path.Combine(Repository, StartPage.PagePath)).ReplaceLineEndings("\n") == StartPage.Create(Repository),
            "docs/index.html is older than the manuals. Run: dotnet run --project tools/Shvlchck.Cli -- manual .");
    }

    private static IEnumerable<string> FindLocalAddresses(string html)
    {
        return Address().Matches(html)
            .Select(match => match.Groups[1].Value)
            .Where(address => !address.StartsWith("https://", StringComparison.Ordinal) && !address.StartsWith("data:", StringComparison.Ordinal));
    }

    private static void AssertInOrder(string text, params string[] parts)
    {
        int position = 0;

        foreach (string part in parts)
        {
            position = text.IndexOf(part, position, StringComparison.Ordinal);
            Assert.True(position >= 0, $"'{part}' is missing or in the wrong place.");
        }
    }

    private void Write(string path, string content)
    {
        string fullPath = folder.PathTo(path.Split('/'));
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, content);
    }

    private void WritePicture(string path)
    {
        Write(path, "");
        File.WriteAllBytes(folder.PathTo(path.Split('/')), new Image(20, 10).ToPng());
    }

    [GeneratedRegex("(?:href|src)=\"([^\"]+)\"")]
    private static partial Regex Address();
}
