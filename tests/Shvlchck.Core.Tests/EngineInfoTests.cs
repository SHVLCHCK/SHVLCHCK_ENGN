// 261231_code
// 261231_documentation
using System.Text.RegularExpressions;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Core.Tests;

/// <summary>
/// The engine's version is set in the Directory.Build.props at the top of the engine. The places that show it to visitors must have
/// the same, so that raising it cannot be forgotten in one of them.
/// </summary>
public sealed partial class EngineInfoTests
{
    private static readonly string Repository = SavedSchema.FindRepository();

    [Fact]
    public void TheVersionHasFourNumbers()
    {
        Assert.Matches(@"^\d+\.\d+\.\d+\.\d+$", EngineInfo.Version);
    }

    /// <summary>In both texts, {0} is the version, and {1} is its year and month, such as 27.1. Each month has a page of release notes.</summary>
    [Theory]
    [InlineData("README.md", "[![Release {0}](https://img.shields.io/badge/Release-{0}-teal)]")]
    [InlineData("docs/rn/rn{1}.md", "These notes describe version {0}.")]
    [InlineData("docs/rn/README.md", "[{1}](rn{1}.md)")]
    public void EveryPageThatShowsTheVersionHasTheSame(string path, string expected)
    {
        string yearAndMonth = string.Join('.', EngineInfo.Version.Split('.').Take(2));
        string text = File.ReadAllText(Path.Combine(Repository, string.Format(path, EngineInfo.Version, yearAndMonth))).ReplaceLineEndings("\n");

        Assert.Contains(string.Format(expected, EngineInfo.Version, yearAndMonth), text);
    }

    // Before a release the version ends a "Versions" line under "Unreleased". The commit of a release gives it a heading of its own.
    [Fact]
    public void TheChangelogNamesThisVersion()
    {
        string text = ReadChangelog();

        Assert.True(
            text.Contains($" to {EngineInfo.Version}.\n") || text.Contains($"\n## [{EngineInfo.Version}] - "),
            $"docs/CHANGELOG.md names {EngineInfo.Version} neither at the end of a 'Versions' line nor as a release.");
    }

    [Fact]
    public void TheChangelogHasUnreleasedFirstAndThenDatedReleasesNewestFirst()
    {
        string[] headings = ChangelogLinesStartingWith("## ");

        Assert.Equal("## [Unreleased]", headings[0]);
        Assert.All(headings[1..], heading => Assert.Matches(ReleaseHeading(), heading));
        Version[] releases = headings[1..].Select(heading => Version.Parse(ReleaseHeading().Match(heading).Groups["version"].Value)).ToArray();
        Assert.Equal(releases.OrderDescending(), releases);
    }

    [Fact]
    public void TheChangelogUsesOnlyTheHeadingsOfKeepAChangelog()
    {
        string[] allowed = ["### Added", "### Changed", "### Deprecated", "### Removed", "### Fixed", "### Security"];

        Assert.All(ChangelogLinesStartingWith("### "), heading => Assert.Contains(heading, allowed));
    }

    [Fact]
    public void TheNewestMakingOfNotesAreOfThisVersion()
    {
        Version newest = Directory.GetFiles(Path.Combine(Repository, "docs", "dev", "makingof"), "R*.md")
            .Select(path => MakingOfName().Match(Path.GetFileName(path)))
            .Where(match => match.Success)
            .Select(match => Version.Parse(match.Groups["version"].Value))
            .Max()!;

        Assert.Equal(Version.Parse(EngineInfo.Version), newest);
    }

    [Fact]
    public void TheMakingOfPageListsEveryMakingOfFile()
    {
        string folder = Path.Combine(Repository, "docs", "dev", "makingof");
        string page = File.ReadAllText(Path.Combine(folder, "README.md"));

        string[] missing = Directory.GetFiles(folder, "R*.md")
            .Select(path => Path.GetFileName(path))
            .Where(name => MakingOfName().IsMatch(name) && !page.Contains($"]({name})"))
            .Order()
            .ToArray();

        Assert.True(missing.Length == 0, $"docs/dev/makingof/README.md has no line for: {string.Join(", ", missing)}");
    }

    private static string ReadChangelog()
    {
        return File.ReadAllText(Path.Combine(Repository, "docs", "CHANGELOG.md")).ReplaceLineEndings("\n");
    }

    private static string[] ChangelogLinesStartingWith(string start)
    {
        return ReadChangelog().Split('\n').Where(line => line.StartsWith(start, StringComparison.Ordinal)).ToArray();
    }

    [GeneratedRegex(@"^## \[(?<version>\d+\.\d+\.\d+\.\d+)\] - \d{4}-\d\d-\d\d$")]
    private static partial Regex ReleaseHeading();

    [GeneratedRegex(@"^R(?<version>\d\d\.\d\d\.\d\d\.\d\d)\.md$")]
    private static partial Regex MakingOfName();
}
