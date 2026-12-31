// 261231_code
// 261231_documentation
using System.Text.RegularExpressions;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests;

/// <summary>Compares the page of each system in docs/dev/systems with the engine's libraries.</summary>
/// <remarks>An AI model that plans a change reads these pages first, so an old name on them costs it much time.</remarks>
public sealed partial class SystemPagesTests
{
    private const string PagesFolder = "docs/dev/systems";
    private const string DesignPage = "docs/dev/Engine-Design.md";

    [Fact]
    public void EveryLibraryIsOnThePageOfASystem()
    {
        string allPages = string.Join('\n', GetPages().Select(File.ReadAllText));
        string[] libraries =
        [
            .. Directory.GetDirectories(FindFolder("src"), "Shvlchck.*").Select(folder => Path.GetFileName(folder)!),
        ];
        string[] missingLibraries = [.. libraries.Where(library => !allPages.Contains($"| `{library}` |", StringComparison.Ordinal))];

        Assert.NotEmpty(libraries);
        Assert.True(
            missingLibraries.Length == 0,
            $"No page in {PagesFolder} lists {string.Join(", ", missingLibraries)}. Add a row to the table \"Libraries\" of its system.");
    }

    [Fact]
    public void EveryPublicNameOnAPageExists()
    {
        HashSet<string> publicNames = FindPublicNames();
        List<string> unknownNames = [];
        foreach (string page in GetPages())
        {
            string names = PublicNamesPart().Match(File.ReadAllText(page).ReplaceLineEndings("\n")).Value;
            unknownNames.AddRange(
                NamesInCode().Matches(names)
                    .Select(match => match.Groups["name"].Value)
                    .Where(name => !publicNames.Contains(name) && !IsPartOfAName(name, publicNames))
                    .Select(name => $"{Path.GetFileName(page)}: {name}"));
        }

        Assert.True(
            unknownNames.Count == 0,
            $"The part \"Public names\" of a page in {PagesFolder} has names that nothing public has. Correct them: "
                + string.Join(", ", unknownNames));
    }

    [Fact]
    public void TheEngineDesignLeadsToEveryPage()
    {
        string design = File.ReadAllText(FindFolder(DesignPage));

        Assert.NotEmpty(GetPages());
        Assert.All(GetPages(), page => Assert.Contains($"](systems/{Path.GetFileName(page)})", design));
    }

    /// <summary>A page may say how a group of names begins or ends, such as "types that end in <c>Look</c>".</summary>
    private static bool IsPartOfAName(string name, HashSet<string> publicNames)
    {
        return publicNames.Any(
            publicName => publicName.EndsWith(name, StringComparison.Ordinal) || publicName.StartsWith(name, StringComparison.Ordinal));
    }

    /// <summary>Finds each word on the first line of a public type or member. A name that was removed is on none of them.</summary>
    private static HashSet<string> FindPublicNames()
    {
        IEnumerable<string> files = Directory.GetDirectories(FindFolder("src"), "Shvlchck.*")
            .SelectMany(folder => Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories))
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal));
        IEnumerable<string> publicLines = files.SelectMany(File.ReadLines)
            .Where(line => line.TrimStart().StartsWith("public ", StringComparison.Ordinal));
        return [.. publicLines.SelectMany(line => Words().Matches(line)).Select(match => match.Value)];
    }

    private static string[] GetPages()
    {
        return Directory.GetFiles(FindFolder(PagesFolder), "*.md");
    }

    private static string FindFolder(string path)
    {
        return Path.Combine(SavedSchema.FindRepository(), path);
    }

    [GeneratedRegex(@"## Public names\n.*?(?=\n## )", RegexOptions.Singleline)]
    private static partial Regex PublicNamesPart();

    /// <summary>Names begin with a capital letter and have a small one after it, unlike codes of errors.</summary>
    [GeneratedRegex("`(?<name>[A-Z][A-Za-z0-9]*[a-z][A-Za-z0-9]*)`")]
    private static partial Regex NamesInCode();

    [GeneratedRegex("[A-Za-z0-9]+")]
    private static partial Regex Words();
}
