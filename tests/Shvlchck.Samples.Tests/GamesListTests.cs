// 261228_code
// 261228_documentation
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
                File.Exists(Path.Combine(folder, name, "docs", "manual.md")),
                $"{programs}/{name} has no docs/manual.md. Write a simple one that explains the program and its controls.");
            Assert.True(
                list.Contains($"({name}/docs/manual.md)", StringComparison.Ordinal),
                $"{programs}/{name} is not in {programs}/README.md. Add a row with what it is, and links to {name}/docs/manual.md, "
                    + $"{name}/src and, after the first export, {name}/release/{Path.GetFileName(name)}.zip.");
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
            .. FindPrograms(folder).Select(program => Path.Combine(folder, program, "docs", "manual.md")),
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

    /// <summary>
    /// Gets the way to every program from the folder of its list. Our own games are one folder deeper than other programs, in
    /// games/prototypes.
    /// </summary>
    private static IEnumerable<string> FindPrograms(string folder)
    {
        return Directory.GetDirectories(folder)
            .SelectMany(program => Path.GetFileName(program) == "prototypes" ? Directory.GetDirectories(program) : [program])
            .Select(program => Path.GetRelativePath(folder, program).Replace('\\', '/'));
    }

    /// <summary>The links to files of the repository, without the part of the page after a #.</summary>
    [GeneratedRegex(@"\]\((?!https?:|#)(?<path>[^)#]+)[^)]*\)")]
    private static partial Regex Links();
}
