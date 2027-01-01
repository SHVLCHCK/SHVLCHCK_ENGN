// 270101_code
// 270101_documentation
using System.Text.RegularExpressions;

namespace Shvlchck.Cli.New.Corners;

/// <summary>Common Ground with one of its corners, without everything that only the others need.</summary>
/// <remarks>
/// It is made from the real game each time, so there is no second copy that could grow old. The lane keeps all corners, because its quest
/// leads through them.
/// </remarks>
internal sealed partial class CornerTemplate : IGameTemplate
{
    private const string TestsFolder = "tests/Shvlchck.CommonGround.Tests";
    private const string TestProject = "Shvlchck.CommonGround.Tests.csproj";
    private const string Manual = "docs/man/README.md";

    private readonly string engineFolder;
    private readonly GameFiles all;
    private readonly Corner corner;
    private readonly IReadOnlyList<Corner> others;

    /// <param name="engineFolder">The engine's repository.</param>
    /// <param name="cornerName">The name of the corner, such as green.</param>
    /// <exception cref="NewGameException">There is no such corner. The message lists all of them.</exception>
    public CornerTemplate(string engineFolder, string cornerName)
    {
        this.engineFolder = engineFolder;
        all = ReadGame();
        IReadOnlyList<Corner> corners = Corner.FindAll(all);
        corner = corners.FirstOrDefault(corner => corner.Name == cornerName)
            ?? throw new NewGameException(
                $"'{cornerName}' is not a corner of Common Ground. A new game can be like one of these: "
                    + $"{string.Join(", ", corners.Select(corner => corner.Name))}.");
        others = corner.NeedsAllCorners ? [] : [.. corners.Where(other => other != corner)];
    }

    public string Folder => "games/CommonGround";

    public string HelpFile => new[] { "look.json", "placeholder_look.json" }.Select(file => $"src/data/{corner.Name}/{file}").First(all.Texts.ContainsKey);

    public string? Origin => corner.NeedsAllCorners
        ? $"It began as a copy of Common Ground with all of its corners, because the quest of the {corner.Name} leads through them."
        : $"It began as the {corner.Name} of Common Ground.";

    public void CopyGame(string target, GameName name, Func<string, string, string>? adapt = null)
    {
        CreateGame().Write(target, text => ReplaceName(text, name), adapt);
    }

    public void CopyTests(string target, GameName name, Func<string, string, string>? adapt = null)
    {
        GameFiles tests = GameFiles.Read(Path.Combine(engineFolder, TestsFolder));
        CornerCode.ApplyMarks(tests, FindKeptNames());

        if (others.Count > 0)
        {
            CornerCode.RemoveLinesOf(tests, others);
            RemoveTestsOfOthers(tests);
        }

        RemoveUnusedLinks(tests);

        // The pictures come along, and the program that draws them stays with Common Ground.
        tests.Change(TestProject, project => ArtReference().Replace(project, ""));
        tests.Write(target, text => ReplaceName(text, name), adapt);
    }

    private GameFiles CreateGame()
    {
        GameFiles files = ReadGame();

        if (others.Count == 0)
        {
            CornerCode.ApplyMarks(files, FindKeptNames());
            files.Change(Manual, manual => TitleBlock().Replace(manual, "# Common Ground"));
        }
        else
        {
            CornerCode.KeepOnly(files, corner, others);
            new CornerData(all, files, corner, others).RemoveUnused();
            bool hasResults = files.Texts.ContainsKey("src/data/records.json");
            files.Change(Manual, manual => CornerManual.KeepOnly(manual, corner, others, hasResults));
        }

        foreach (string path in files.Texts.Keys.Where(path => path.StartsWith("src/", StringComparison.Ordinal) && path.EndsWith("/README.md", StringComparison.Ordinal)).ToList())
        {
            files.Change(path, text => HowToTakeIt().Replace(text, ""));
        }

        return files;
    }

    private static string ReplaceName(string text, GameName name)
    {
        // All of them in one go, because the new name can contain the old one.
        return Names().Replace(text, found => found.Value switch
        {
            "Common Ground" => name.Title,
            "common-ground" => name.Id,
            "COMMONGROUND" => name.Code.ToUpperInvariant(),
            _ => name.Code,
        });
    }

    private GameFiles ReadGame()
    {
        return GameFiles.Read(Path.Combine(engineFolder, Folder), "docs", "src");
    }

    private string[] FindKeptNames()
    {
        return [corner.Name, .. corner.NeedsAllCorners ? Corner.FindAll(all).Select(other => other.Name) : []];
    }

    /// <summary>A test stays when everything that it names is in the new game.</summary>
    private void RemoveTestsOfOthers(GameFiles tests)
    {
        GameFiles files = CreateGame();
        HashSet<string> kept = [.. files.FindCode().SelectMany(path => CornerCode.FindTypes(files.Texts[path]))];
        string[] lost = [.. all.FindCode().SelectMany(path => CornerCode.FindTypes(all.Texts[path])).Where(type => !kept.Contains(type))];
        string[] unneeded = [.. tests.FindCode().Where(path => CornerCode.FindWords(tests.Texts[path]).Overlaps(lost))];
        tests.RemoveWhere(unneeded.Contains);
    }

    /// <summary>The project of the tests takes some classes from other tests. Those go that neither the tests nor one of these classes uses.</summary>
    private void RemoveUnusedLinks(GameFiles tests)
    {
        HashSet<string> words = [.. tests.FindCode().SelectMany(path => CornerCode.FindWords(tests.Texts[path]))];
        List<Match> unused = Links().Matches(tests.Texts[TestProject]).ToList();

        while (unused.Find(link => words.Contains(link.Groups["type"].Value)) is Match used)
        {
            unused.Remove(used);
            words.UnionWith(CornerCode.FindWords(File.ReadAllText(Path.Combine(engineFolder, TestsFolder, used.Groups["path"].Value))));
        }

        foreach (Match link in unused)
        {
            tests.Change(TestProject, project => project.Replace(link.Value, "", StringComparison.Ordinal));
        }
    }

    [GeneratedRegex("CommonGround|Common Ground|common-ground|COMMONGROUND")]
    private static partial Regex Names();

    [GeneratedRegex(@"(?m)^ *<Compile Include=""(?<path>[^""]*/(?<type>\w+)\.cs)"" .*\n")]
    private static partial Regex Links();

    [GeneratedRegex(@"(?m)^ *<ProjectReference Include=""[^""]*\.Art\.csproj"" />\n")]
    private static partial Regex ArtReference();

    /// <summary>The paragraph in the README.md of a corner that says how to take it into a game, which has happened now.</summary>
    [GeneratedRegex(@"(?m)^To use it in a game of your own,.*\n\n")]
    private static partial Regex HowToTakeIt();

    [GeneratedRegex(@"\A<div align=""center"">[\s\S]*?</div>")]
    private static partial Regex TitleBlock();
}
