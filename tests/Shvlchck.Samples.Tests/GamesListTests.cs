// 270101_code
// 270101_documentation
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests;

/// <summary>
/// Visitors find the games through games/README.md and the editors through editors/README.md, so every program must be in its list,
/// and the links must work.
/// </summary>
public sealed partial class GamesListTests
{
    private static readonly string Repository = SavedSchema.FindRepository();

    /// <summary>
    /// The downloads that were committed before GitHub's Releases page took them. The old programs keep theirs until they move to the
    /// archive. Add nothing here.
    /// </summary>
    private static readonly string[] OldDownloads =
    [
        "games/prototypes/Breakout/release/Breakout.zip",
        "games/prototypes/CallASpade/release/CallASpade.zip",
        "games/prototypes/DeepSett/release/DeepSett.zip",
        "games/prototypes/Jukebox/release/Jukebox.zip",
        "games/prototypes/ManySprites/release/ManySprites.zip",
        "games/prototypes/MarbleRun/release/MarbleRun.zip",
        "games/prototypes/MixedScene/release/MixedScene.zip",
        "games/prototypes/Pong/release/Pong.zip",
        "games/prototypes/Roadworks/release/Roadworks.zip",
        "games/prototypes/Spadework/release/Spadework.zip",
        "games/prototypes/TurnedEarth/release/TurnedEarth.zip",
        "games/prototypes/WellSpoken/release/WellSpoken.zip",
        "games/prototypes/Window/release/Window.zip",
    ];

    [Theory]
    [InlineData("games")]
    [InlineData("editors")]
    public void EveryProgramIsInTheListAndHasAManual(string programs)
    {
        string folder = Path.Combine(Repository, programs);
        string list = File.ReadAllText(Path.Combine(folder, "README.md"));

        Assert.All(FindPrograms(folder), name =>
        {
            Assert.True(
                File.Exists(Path.Combine(folder, name, "docs", "man", "README.md")),
                $"{programs}/{name} has no docs/man/README.md. Write a simple one that explains the program and its controls.");
            Assert.True(
                list.Contains($"({name}/docs/man/README.md)", StringComparison.Ordinal),
                $"{programs}/{name} is not in {programs}/README.md. Add a row with what it is, and links to {name}/docs/man/README.md, "
                    + $"{name}/src and, once it is published, to its download on GitHub's Releases page.");
        });
    }

    [Theory]
    [InlineData("games")]
    [InlineData("editors")]
    public void EveryLinkInTheListAndTheManualsLeadsToAFile(string programs)
    {
        string folder = Path.Combine(Repository, programs);
        string[] documents =
        [
            Path.Combine(folder, "README.md"),
            .. FindPrograms(folder).SelectMany(program => FindManualPages(Path.Combine(folder, program))),
        ];

        Assert.All(documents.Where(File.Exists), document =>
            Assert.All(Links().Matches(File.ReadAllText(document)), link =>
            {
                string path = link.Groups["path"].Value;
                Assert.True(
                    Path.Exists(Path.Combine(Path.GetDirectoryName(document)!, path)),
                    $"{document} has a link to '{path}', which does not exist.");
            }));
    }

    /// <summary>A manual begins with docs/man/README.md, and a reader gets from there to each of its other pages.</summary>
    [Theory]
    [InlineData(".")]
    [InlineData("games")]
    [InlineData("editors")]
    public void EveryPageOfAManualIsLinkedFromItsFirstPage(string programs)
    {
        string folder = Path.Combine(Repository, programs);
        string[] owners = programs == "." ? [folder] : [.. FindPrograms(folder).Select(program => Path.Combine(folder, program))];

        Assert.All(owners, owner =>
        {
            string firstPage = Path.Combine(owner, "docs", "man", "README.md");
            HashSet<string> linked =
            [
                .. Links().Matches(File.ReadAllText(firstPage))
                    .Select(link => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(firstPage)!, link.Groups["path"].Value))),
            ];

            Assert.All(
                FindManualPages(owner).Select(Path.GetFullPath).Where(page => page != Path.GetFullPath(firstPage)),
                page => Assert.True(linked.Contains(page), $"{firstPage} has no link to {page}. Link every page of a manual there."));
        });
    }

    /// <summary>A committed zip stays in the history forever, so downloads go on GitHub's Releases page instead.</summary>
    [Fact]
    public void NoNewDownloadIsCommitted()
    {
        Assert.All(
            ListCommittedFiles().Where(path => path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && path.Contains("/release/")),
            path => Assert.True(
                OldDownloads.Contains(path),
                $"{path} is in the repository. Take it out with 'git rm --cached', and publish it on GitHub's Releases page."));
    }

    private static string[] ListCommittedFiles()
    {
        ProcessStartInfo start = new("git", ["ls-files", "-z", "--cached"])
        {
            WorkingDirectory = Repository,
            RedirectStandardOutput = true,
            StandardOutputEncoding = Encoding.UTF8,
        };

        using Process git = Process.Start(start)!;
        string output = git.StandardOutput.ReadToEnd();
        git.WaitForExit();
        Assert.Equal(0, git.ExitCode);

        return output.Split('\0', StringSplitOptions.RemoveEmptyEntries);
    }

    private static string[] FindManualPages(string owner)
    {
        string folder = Path.Combine(owner, "docs", "man");
        return Directory.Exists(folder) ? Directory.GetFiles(folder, "*.md", SearchOption.AllDirectories) : [];
    }

    /// <summary>
    /// Gets the way to every program from the folder of its list. Our own games are one folder deeper than other programs, in
    /// games/prototypes. A folder is a program once it has a project in src. IMGEDTR has only its data so far, so it is none yet.
    /// </summary>
    private static IEnumerable<string> FindPrograms(string folder)
    {
        return Directory.GetDirectories(folder)
            .SelectMany(program => Path.GetFileName(program) == "prototypes" ? Directory.GetDirectories(program) : [program])
            .Where(HasProject)
            .Select(program => Path.GetRelativePath(folder, program).Replace('\\', '/'));
    }

    private static bool HasProject(string program)
    {
        string source = Path.Combine(program, "src");
        return Directory.Exists(source) && Directory.EnumerateFiles(source, "*.csproj").Any();
    }

    /// <summary>The links to files of the repository, without the part of the page after a #.</summary>
    [GeneratedRegex(@"\]\((?!https?:|#)(?<path>[^)#]+)[^)]*\)")]
    private static partial Regex Links();
}
