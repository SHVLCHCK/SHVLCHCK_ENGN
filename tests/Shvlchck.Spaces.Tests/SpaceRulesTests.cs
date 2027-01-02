// 270101_code
// 270101_documentation
using System.Text.RegularExpressions;
using Shvlchck.Games.Spaces;

namespace Shvlchck.Spaces.Tests;

/// <summary>
/// The rules that keep the spaces easy to understand and to copy. Every space in <see cref="SpaceList"/> is tested without a change here.
/// </summary>
public sealed partial class SpaceRulesTests
{
    /// <summary>A subspace with more code than this has something in it that belongs in the engine.</summary>
    private const int MostLinesOfCode = 300;

    /// <summary>The engine or the frame of the game gives these files their names.</summary>
    private static readonly string[] FixedFiles =
        ["game.json", "input.json", "menus.json", "settings.json", "settings-page.json", "manual-page.json", "fonts/plain.json", "fonts/plain.png",
            "sound/voices/voices.json", "menus/buttons-for-editors/fonts/roboto-license.txt"];

    public static TheoryData<string> BuiltSpaces => [.. SpaceGames.BuiltNames];

    /// <summary>The spaces with something built in them. Each one has a page, also for its subspaces.</summary>
    public static TheoryData<string> SpacesWithPage => [.. SpaceGames.BuiltNames.Select(name => name.Split('/')[0]).Distinct()];

    [Theory]
    [MemberData(nameof(BuiltSpaces))]
    public void ASubspaceHasSmallCodeAndDataInFoldersWithItsName(string name)
    {
        string folder = FindCodeFolder(name);
        Assert.True(Directory.Exists(folder), $"The code of '{name}' has to be in {folder}.");
        Assert.True(Directory.Exists(Path.Combine(SpaceGames.Source, "data", name)), $"The data of '{name}' has to be in data/{name}.");

        int lines = FindCode(folder).Sum(CountLinesOfCode);
        Assert.InRange(lines, 1, MostLinesOfCode);
    }

    [Theory]
    [MemberData(nameof(BuiltSpaces))]
    public void ASubspaceUsesNoOtherOne(string name)
    {
        string[] others = [.. SpaceGames.BuiltNames.Where(other => other != name).Select(FindNamespace)];

        Assert.DoesNotContain(
            FindCode(FindCodeFolder(name)),
            file => others.Any(other => Regex.IsMatch(File.ReadAllText(file), $@"\b{Regex.Escape(other)}\b")));
    }

    [Theory]
    [MemberData(nameof(SpacesWithPage))]
    public void ASpaceHasAPageWithItsThreePartsAndAPicture(string name)
    {
        string page = File.ReadAllText(FindPage(name)).ReplaceLineEndings("\n");

        Assert.Contains("\n## What it does\n", page, StringComparison.Ordinal);
        Assert.Contains("\n## Which files to change\n", page, StringComparison.Ordinal);
        Assert.Contains("\n## What usually goes wrong\n", page, StringComparison.Ordinal);
        Assert.Matches(@"!\[[^\]]+\]\([^)]+\.png\)", page);
    }

    /// <summary>For each subspace, the page leads to its data, to its code and to the engine.</summary>
    [Theory]
    [MemberData(nameof(SpacesWithPage))]
    public void EveryFileThatAPageNamesExists(string name)
    {
        string path = FindPage(name);
        string page = File.ReadAllText(path).ReplaceLineEndings("\n");
        string[] links = [.. Link().Matches(page).Select(match => match.Groups[1].Value)];
        string[] missing = [.. links.Where(link => !Path.Exists(Path.Combine(Path.GetDirectoryName(path)!, link.Split('#')[0])))];
        Assert.Empty(missing);

        Assert.All(SpaceGames.BuiltNames.Where(built => built.Split('/')[0] == name), built =>
        {
            Assert.Contains(links, link => link.Contains($"data/{built}/", StringComparison.Ordinal));
            string code = Path.GetFullPath(FindCodeFolder(built));
            Assert.Contains(links, link => link.EndsWith(".cs", StringComparison.Ordinal)
                && Path.GetDirectoryName(Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, link))) == code);
        });
        Assert.Contains(links, link => link.Contains("/src/Shvlchck.", StringComparison.Ordinal));

        // A file can also be named without a link.
        string[] all = [.. Directory.GetFiles(SpaceGames.Source, "*", SearchOption.AllDirectories).Select(file => Path.GetFileName(file))];
        Assert.All(NamedFile().Matches(page), match => Assert.Contains(Path.GetFileName(match.Groups[1].Value), all));
    }

    [Fact]
    public void EveryFileWithDataIsAPlaceholderByItsName()
    {
        string data = Path.Combine(SpaceGames.Source, "data");
        IEnumerable<string> names = Directory.GetFiles(data, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(data, file).Replace('\\', '/'))
            .Except(FixedFiles);

        Assert.All(names, name => Assert.StartsWith("placeholder_", Path.GetFileName(name)));
    }

    /// <summary>The names of files are in texts. Everything else with a name keeps it when somebody copies the code.</summary>
    [Fact]
    public void NothingInTheCodeIsAPlaceholderByItsName()
    {
        Assert.All(FindCode(SpaceGames.Source), file =>
            Assert.DoesNotContain("placeholder_", TextOrComment().Replace(File.ReadAllText(file), ""), StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void EveryNameInTheListIsThereOnceAndStartsWithItsSpace()
    {
        string[] names = [.. SpaceList.Everything.Select(space => space.Name)];
        Assert.Equal(names, names.Distinct());
        Assert.All(names, name => Assert.Matches("^[a-z0-9]+(-[a-z0-9]+)*(/[a-z0-9]+(-[a-z0-9]+)*)?$", name));
        Assert.All(SpaceList.All, space => Assert.All(
            space.Subspaces, subspace => Assert.StartsWith(space.Name + "/", subspace.Name)));
    }

    /// <summary>The code of <c>fights/from-above</c> is in <c>Fights/FromAbove</c>.</summary>
    private static string FindCodeFolder(string name)
    {
        IEnumerable<string> parts = name.Split('/').Select(part => string.Concat(
            part.Split('-').Select(word => char.ToUpperInvariant(word[0]) + word[1..])));
        return Path.Combine([SpaceGames.Source, .. parts]);
    }

    /// <summary>It is almost always the folder. The space Sound is the exception, because the engine has a class with that name.</summary>
    private static string FindNamespace(string space)
    {
        string[] names = [.. FindCode(FindCodeFolder(space)).Select(file => Namespace().Match(File.ReadAllText(file)).Groups[1].Value).Distinct()];
        return Assert.Single(names);
    }

    private static string FindPage(string space)
    {
        return Path.Combine(FindCodeFolder(space), "README.md");
    }

    private static IEnumerable<string> FindCode(string folder)
    {
        return Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Where(file => !Path.GetRelativePath(folder, file).StartsWith("obj", StringComparison.Ordinal)
                && !Path.GetRelativePath(folder, file).StartsWith("bin", StringComparison.Ordinal));
    }

    /// <summary>Empty lines and comments are free, so that nobody saves on them. The names of the libraries are free too, because using more of them is good.</summary>
    private static int CountLinesOfCode(string file)
    {
        return File.ReadLines(file).Count(line => line.Trim() is { Length: > 0 } text && !text.StartsWith("//", StringComparison.Ordinal) && !text.StartsWith("using Shvlchck.", StringComparison.Ordinal));
    }

    [GeneratedRegex(@"^namespace ([\w.]+);", RegexOptions.Multiline)]
    private static partial Regex Namespace();

    [GeneratedRegex(@"\]\((?!https?:|#)([^)]+)\)")]
    private static partial Regex Link();

    [GeneratedRegex(@"`([\w./-]+\.(?:cs|json|wav|png))`")]
    private static partial Regex NamedFile();

    [GeneratedRegex("""\"[^\"\r\n]*\"|//[^\r\n]*""")]
    private static partial Regex TextOrComment();
}
