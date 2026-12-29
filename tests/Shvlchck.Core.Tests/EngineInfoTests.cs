// 261228_code
// 261228_documentation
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

    [Theory]
    [InlineData("README.md", "[![Release {0}](https://img.shields.io/badge/Release-{0}-teal)]")]
    [InlineData("docs/CHANGELOG.md", "to {0}.")]
    [InlineData("docs/CHANGELOG.md", "|---|---|\n| {0} |")]
    [InlineData("docs/rn/rn26.12.md", "These notes describe version {0}.")]
    public void EveryPageThatShowsTheVersionHasTheSame(string path, string expected)
    {
        string text = File.ReadAllText(Path.Combine(Repository, path)).ReplaceLineEndings("\n");

        Assert.Contains(string.Format(expected, EngineInfo.Version), text);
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

    [GeneratedRegex(@"^R(?<version>\d\d\.\d\d\.\d\d\.\d\d)\.md$")]
    private static partial Regex MakingOfName();
}
