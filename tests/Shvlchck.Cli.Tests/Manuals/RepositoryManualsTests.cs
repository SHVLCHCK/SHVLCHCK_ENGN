// 270101_code
// 261229_documentation
using Shvlchck.Cli.Manuals;
using Shvlchck.Cli.Setup;
using Shvlchck.Core;
using Shvlchck.Manuals;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cli.Tests.Manuals;

/// <summary>Checks the manuals of the engine, the editors and the games in this repository.</summary>
public sealed class RepositoryManualsTests
{
    private static readonly string Repository = SavedSchema.FindRepository();

    /// <summary>What has pages in docs/html. The manual of a game is only in its download, and no page of it is in the repository.</summary>
    public static TheoryData<string> ProgramsWithPages => [".", "editors/SFXEDTR", "editors/IMGEDTR", "editors/Shelf"];

    /// <summary>Lists every folder that has a manual.</summary>
    public static TheoryData<string> ProgramsWithManual =>
    [
        .. new[] { "." }
            .Concat(new[] { "editors", "games", "games/prototypes" }
                .Where(group => Directory.Exists(Path.Combine(Repository, group)))
                .SelectMany(group => Directory.GetDirectories(Path.Combine(Repository, group)).Select(path => $"{group}/{Path.GetFileName(path)}")))
            .Where(program => Manual.Exists(Manual.FindFolder(Path.Combine(Repository, program)))),
    ];

    /// <summary>This also finds links that lead nowhere, on GitHub too.</summary>
    [Theory]
    [MemberData(nameof(ProgramsWithManual))]
    public void EveryManualCanBecomeAWebPage(string program)
    {
        List<string> notes = [];

        string html = ManualBook.CreateSingle(Read(program), new Workplace(Repository, null), notes);

        Assert.Empty(notes);
        ManualCommandTests.AssertThatEveryLinkInsideHasAGoal(html);
    }

    /// <summary>
    /// The pages are made again in each round before a release, whose version ends with 0. Between two releases they may be older than the
    /// manual, so that nobody has to think of them.
    /// </summary>
    [Theory]
    [MemberData(nameof(ProgramsWithPages))]
    public void ThePagesOfAReleaseAreUpToDate(string program)
    {
        if (Version.Parse(EngineInfo.Version).Revision != 0)
        {
            Assert.Skip("Only a release needs new pages, and its version ends with 0.");
        }

        string folder = Path.Combine(Repository, program, "docs", ManualBook.PagesFolderName);
        IReadOnlyList<WebPage> pages = ManualBook.CreatePages(Read(program), new Workplace(Repository, null), folder, []);

        Assert.All(pages, page =>
        {
            string path = Path.Combine(folder, page.FileName);
            Assert.True(
                File.Exists(path) && File.ReadAllText(path).ReplaceLineEndings("\n") == page.Html,
                $"{program}/docs/html/{page.FileName} is older than its .md file. Run this in the folder of the repository: "
                    + $"dotnet run --project tools/Shvlchck.Cli -- manual {program}");
        });
    }

    private static Manual Read(string program)
    {
        return Manual.Read(Manual.FindFolder(Path.Combine(Repository, program)));
    }
}
