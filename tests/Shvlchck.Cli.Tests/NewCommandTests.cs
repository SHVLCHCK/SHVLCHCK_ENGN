// 270101_code
// 270101_documentation
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Shvlchck.Cli.Data;
using Shvlchck.Cli.New;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cli.Tests;

/// <summary>Makes new games from the real games/Blank, in a temporary folder that looks like the repository.</summary>
/// <remarks>Building such a game takes long, so OutsideGameBuildTests does it once. Blank itself is built and tested, and a copy only has other names and less in it.</remarks>
public sealed class NewCommandTests : IDisposable
{
    private const string Solution = """
        <Solution>
          <Folder Name="/games/">
            <Project Path="games/Spaces/src/Spaces.csproj" />
          </Folder>
          <Folder Name="/tests/">
            <Project Path="tests/Shvlchck.Core.Tests/Shvlchck.Core.Tests.csproj" />
          </Folder>
        </Solution>
        """;

    private readonly TemporaryFolder folder = new();
    private readonly StringWriter output = new();
    private readonly StringWriter errors = new();

    public NewCommandTests()
    {
        File.WriteAllText(folder.PathTo("Shvlchck.slnx"), Solution);

        // The manual of Blank has links to the two pages of the engine.
        RepositoryCopy.Add(
            folder, "schemas", "games/Blank", "tests/Shvlchck.Blank.Tests", "docs/man/Exporting.md", "docs/dev/DEVELOPMENT.md");
        Directory.CreateDirectory(folder.PathTo("games", "Blank", "src", "bin"));
        Directory.CreateDirectory(folder.PathTo("games", "Blank", "release"));
        File.WriteAllText(folder.PathTo("games", "Blank", "src", "bin", "Blank.dll"), "");
        File.WriteAllText(folder.PathTo("games", "Blank", "release", "Blank.zip"), "");
    }

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheNewGameHasItsOwnNameEverywhere()
    {
        Assert.Equal(ExitCode.Success, Run("SpaceRocks"));

        string[] files =
        [
            .. Directory.GetFiles(folder.PathTo("games", "SpaceRocks"), "*", SearchOption.AllDirectories),
            .. Directory.GetFiles(folder.PathTo("tests", "Shvlchck.SpaceRocks.Tests"), "*", SearchOption.AllDirectories),
        ];
        Assert.DoesNotContain(files, file => Path.GetFileName(file).Contains("Blank", StringComparison.Ordinal));
        Assert.DoesNotContain(files, file => file.EndsWith(".dll", StringComparison.Ordinal));
        Assert.All(files.Where(IsText), file => Assert.DoesNotMatch("Blank|Only with the", File.ReadAllText(file)));
        Assert.Contains("namespace Shvlchck.Games.SpaceRocks;", File.ReadAllText(folder.PathTo("games", "SpaceRocks", "src", "SpaceRocksGame.cs")));
        Assert.Contains(
            "../../games/SpaceRocks/src/SpaceRocks.csproj",
            File.ReadAllText(folder.PathTo("tests", "Shvlchck.SpaceRocks.Tests", "Shvlchck.SpaceRocks.Tests.csproj")));
    }

    [Fact]
    public void TheNewGameHasGoodDataAndPictures()
    {
        Run("SpaceRocks");
        string gameFolder = folder.PathTo("games", "SpaceRocks");

        Assert.Equal(ExitCode.Success, new CheckCommand(output, errors).Run(gameFolder));
        using GameData data = GameData.OpenFolder(Path.Combine(gameFolder, "src", "data"));
        Assert.Equal(("space-rocks", "Space Rocks"), (data.ReadGameFile().Id, data.ReadGameFile().Title));
        Assert.Contains("\"heading\": \"Space Rocks\"", System.Text.Encoding.UTF8.GetString(data.ReadBytes("menus.json")));
        string font = Path.Combine("src", "data", "fonts", "plain.png");
        Assert.Equal(File.ReadAllBytes(folder.PathTo("games", "Blank", font)), File.ReadAllBytes(Path.Combine(gameFolder, font)));
    }

    /// <summary>The name of the new game can contain the name of the template, which must not be replaced a second time.</summary>
    [Fact]
    public void ANameThatBeginsWithBlankKeepsItsTitle()
    {
        Run("BlankPages");
        string gameFolder = folder.PathTo("games", "BlankPages");

        using GameData data = GameData.OpenFolder(Path.Combine(gameFolder, "src", "data"));
        Assert.Equal(("blank-pages", "Blank Pages"), (data.ReadGameFile().Id, data.ReadGameFile().Title));
        Assert.Contains("\"heading\": \"Blank Pages\"", System.Text.Encoding.UTF8.GetString(data.ReadBytes("menus.json")));
        string manual = File.ReadAllText(Path.Combine(gameFolder, "docs", "man", "README.md"));
        Assert.StartsWith("# Blank Pages", manual);
        Assert.Contains("dotnet run --project games/BlankPages/src", manual);
        Assert.Contains("namespace Shvlchck.Games.BlankPages;", File.ReadAllText(Path.Combine(gameFolder, "src", "BlankPagesGame.cs")));
    }

    [Fact]
    public void TheNewGameHasItsSourceAndAManual()
    {
        Run("SpaceRocks");

        Assert.Equal(
            [
                folder.PathTo("games", "SpaceRocks", "docs"),
                folder.PathTo("games", "SpaceRocks", "engine-version.json"),
                folder.PathTo("games", "SpaceRocks", "src"),
            ],
            Directory.GetFileSystemEntries(folder.PathTo("games", "SpaceRocks")).Order());
        string manual = File.ReadAllText(folder.PathTo("games", "SpaceRocks", "docs", "man", "README.md"));
        Assert.StartsWith("# Space Rocks", manual);
        Assert.Contains("dotnet run --project games/SpaceRocks/src", manual);
    }

    [Fact]
    public void TheNewGameSaysWhichEngineVersionItWasStartedWith()
    {
        Run("SpaceRocks");

        using GameData data = GameData.OpenFolder(folder.PathTo("games", "SpaceRocks"));
        Assert.Equal(EngineInfo.Version, data.Read("engine-version.json", EngineVersionFile.Format).StartedWith);
        string text = File.ReadAllText(folder.PathTo("games", "SpaceRocks", "engine-version.json"));
        Assert.Contains("\"$schema\": \"../../schemas/engine-version.schema.json\"", text);
    }

    [Fact]
    public void TheSchemaOfTheEngineVersionFileIsSaved()
    {
        SavedSchema.AssertAreCurrent((EngineVersionFile.Format.CreateSchema(), "schemas/engine-version.schema.json"));
    }

    [Fact]
    public void ANewGameHasNothingThatNobodyAskedFor()
    {
        Run("SpaceRocks");

        string source = folder.PathTo("games", "SpaceRocks", "src");
        Assert.Equal(["BestTimes", "music", "pictures"], ExtraFolders().Except(FindFolders(source)).Order(StringComparer.Ordinal));
        Assert.DoesNotContain("Shvlchck.Music", File.ReadAllText(Path.Combine(source, "SpaceRocks.csproj")));
        Assert.DoesNotContain("musicVolume", File.ReadAllText(Path.Combine(source, "data", "settings-page.json")));
    }

    [Theory]
    [InlineData("music", "music")]
    [InlineData("best-times", "BestTimes")]
    [InlineData("pictures", "pictures")]
    [InlineData("music,best-times,pictures", "BestTimes", "music", "pictures")]
    public void ANewGameHasTheExtrasThatSomebodyAskedFor(string extras, params string[] expectedFolders)
    {
        Assert.Equal(ExitCode.Success, new NewCommand(output, errors).Run(folder.FullPath, "SpaceRocks", null, null, extras));

        string source = folder.PathTo("games", "SpaceRocks", "src");
        Assert.Equal(expectedFolders, ExtraFolders().Intersect(FindFolders(source)).Order(StringComparer.Ordinal));
        Assert.Equal(ExitCode.Success, new CheckCommand(output, errors).Run(source));
        Assert.Equal(extras.Contains("music"), File.ReadAllText(Path.Combine(source, "SpaceRocks.csproj")).Contains("Shvlchck.Music"));
        Assert.Equal(extras.Count(letter => letter == ',') < 2, output.ToString().Contains("A new game can also begin with"));
    }

    [Fact]
    public void TwoGamesGetTwoSongs()
    {
        new NewCommand(output, errors).Run(folder.FullPath, "SpaceRocks", null, null, "music");
        new NewCommand(output, errors).Run(folder.FullPath, "StarCatch", null, null, "music");

        Assert.NotEqual(ReadSong("SpaceRocks"), ReadSong("StarCatch"));

        string ReadSong(string game)
        {
            return File.ReadAllText(folder.PathTo("games", game, "src", "data", "music", "theme.song"));
        }
    }

    [Fact]
    public void AnUnknownExtraIsExplainedAndNothingIsMade()
    {
        Assert.Equal(ExitCode.Failed, new NewCommand(output, errors).Run(folder.FullPath, "SpaceRocks", null, null, "music,dragons"));

        Assert.Contains("dragons", errors.ToString());
        Assert.Contains("best-times", errors.ToString());
        Assert.False(Directory.Exists(folder.PathTo("games", "SpaceRocks")));
        Assert.Equal(Solution, File.ReadAllText(folder.PathTo("Shvlchck.slnx")));
    }

    [Fact]
    public void ThePathsOfTheNewGameLeadToTheEngine()
    {
        Run("SpaceRocks");

        string project = File.ReadAllText(folder.PathTo("games", "SpaceRocks", "src", "SpaceRocks.csproj"));
        Assert.Contains("\"../../../src/Shvlchck.Engine/Shvlchck.Engine.csproj\"", project);

        string play = File.ReadAllText(folder.PathTo("games", "SpaceRocks", "src", "data", "play", "play.json"));
        Assert.Contains("\"../../schemas/play.schema.json\"", play);
    }

    [Fact]
    public void EverySchemaThatTheNewGameNamesExists()
    {
        Run("SpaceRocks");

        string[] files = Directory.GetFiles(folder.PathTo("games", "SpaceRocks", "src"), "*.json", SearchOption.AllDirectories);
        (string File, string Schema)[] named =
        [
            .. files.SelectMany(file => Regex.Matches(File.ReadAllText(file), "\"\\$schema\": \"(?<path>\\.[^\"]+)\"")
                .Select(match => (file, match.Groups["path"].Value))),
        ];
        Assert.Contains(named, found => found.Schema.EndsWith("/game.schema.json", StringComparison.Ordinal));
        Assert.All(named, found => Assert.True(
            File.Exists(Path.Combine(Path.GetDirectoryName(found.File)!, found.Schema)),
            $"{found.File} names the schema '{found.Schema}', which does not exist."));
    }

    [Fact]
    public void TheManualOfTheNewGameLinksToTheDocumentsOfTheEngine()
    {
        Run("SpaceRocks");

        string manual = File.ReadAllText(folder.PathTo("games", "SpaceRocks", "docs", "man", "README.md"));
        Assert.Contains("](../../../../docs/man/Exporting.md", manual);
        Assert.DoesNotContain("../../../../../", manual);
    }

    [Fact]
    public void ANameCanEndInGame()
    {
        Assert.Equal(ExitCode.Success, Run("MyGreatGame"));

        string game = folder.PathTo("games", "MyGreatGame", "src");
        Assert.True(File.Exists(Path.Combine(game, "MyGreatGameGame.cs")));
        Assert.Contains("\"title\": \"My Great Game\"", File.ReadAllText(Path.Combine(game, "data", "game.json")));
    }

    [Fact]
    public void ANameThatAPrototypeHasIsRefused()
    {
        Directory.CreateDirectory(folder.PathTo("games", "prototypes", "ActionRoguelite"));

        Assert.Equal(ExitCode.Failed, Run("ActionRoguelite"));

        Assert.Contains("games/prototypes/ActionRoguelite already exists.", errors.ToString());
        Assert.False(Directory.Exists(folder.PathTo("games", "ActionRoguelite")));
        Assert.Equal(Solution, File.ReadAllText(folder.PathTo("Shvlchck.slnx")));
    }

    [Fact]
    public void BothProjectsAreAddedToTheSolution()
    {
        Run("SpaceRocks");

        string solution = File.ReadAllText(folder.PathTo("Shvlchck.slnx"));
        Assert.Equal(
            [
                "games/Spaces/src/Spaces.csproj", "games/SpaceRocks/src/SpaceRocks.csproj",
                "tests/Shvlchck.Core.Tests/Shvlchck.Core.Tests.csproj", "tests/Shvlchck.SpaceRocks.Tests/Shvlchck.SpaceRocks.Tests.csproj",
            ],
            XDocument.Parse(solution).Descendants("Project").Select(project => project.Attribute("Path")!.Value));
        Assert.Equal(Solution.Split('\n').Length + 2, solution.Split('\n').Length);
    }

    [Fact]
    public void TheNextCommandsAreShown()
    {
        Run("SpaceRocks");

        Assert.Contains("dotnet run --project games/SpaceRocks/src", output.ToString());
        Assert.Contains("dotnet test --project tests/Shvlchck.SpaceRocks.Tests", output.ToString());
        Assert.Contains("docs/man/AI-Guide.md", output.ToString());
        Assert.Contains("--with music,best-times,pictures", output.ToString());
    }

    [Theory]
    [InlineData("spaceRocks", "cannot be the name of a game")]
    [InlineData("Space Rocks", "cannot be the name of a game")]
    [InlineData("../Rocks", "cannot be the name of a game")]
    [InlineData("Rocks\n", "cannot be the name of a game")]
    [InlineData("", "cannot be the name of a game")]
    [InlineData("Game", "'Game' is already the name of something")]
    [InlineData("Sprite", "'Sprite' is already the name of something")]
    [InlineData("Blank", "games/Blank already exists.")]
    public void ANameThatCannotBeUsedIsExplained(string name, string expected)
    {
        Assert.Equal(ExitCode.Failed, Run(name));

        Assert.Contains(expected, errors.ToString());
        Assert.Equal([folder.PathTo("games", "Blank")], Directory.GetDirectories(folder.PathTo("games")));
        Assert.Equal(Solution, File.ReadAllText(folder.PathTo("Shvlchck.slnx")));
    }

    [Fact]
    public void TheCSharpFilesOfTheNewGameAreDatedToday()
    {
        string dayBefore = DateTime.Now.ToString("yyMMdd", CultureInfo.InvariantCulture);

        Run("SpaceRocks");

        string dayAfter = DateTime.Now.ToString("yyMMdd", CultureInfo.InvariantCulture);
        string[] files = Directory.GetFiles(folder.PathTo("games", "SpaceRocks"), "*.cs", SearchOption.AllDirectories);
        Assert.NotEmpty(files);
        Assert.All(files, file =>
        {
            string[] lines = File.ReadAllLines(file);
            Assert.Contains(lines[0], new[] { $"// {dayBefore}_code", $"// {dayAfter}_code" });
            Assert.Contains(lines[1], new[] { $"// {dayBefore}_documentation", $"// {dayAfter}_documentation" });
        });
    }

    [Fact]
    public void AnExistingGameIsNeverReplaced()
    {
        Run("SpaceRocks");
        string programPath = folder.PathTo("games", "SpaceRocks", "src", "Program.cs");
        File.WriteAllText(programPath, "changed");

        Assert.Equal(ExitCode.Failed, Run("SpaceRocks"));

        Assert.Contains("games/SpaceRocks already exists.", errors.ToString());
        Assert.Equal("changed", File.ReadAllText(programPath));
    }

    [Theory]
    [InlineData("Pong", "Pong", "pong")]
    [InlineData("SpaceRocks2", "Space Rocks2", "space-rocks2")]
    [InlineData("Level42Boss", "Level42 Boss", "level42-boss")]
    [InlineData("UFO", "UFO", "ufo")]
    public void TheOtherWaysToWriteANameFollowFromIt(string code, string title, string id)
    {
        GameName name = new(code);

        Assert.Equal((title, id), (name.Title, name.Id));
    }

    private static string[] ExtraFolders()
    {
        return ["BestTimes", "music", "pictures"];
    }

    private static IEnumerable<string> FindFolders(string source)
    {
        return Directory.EnumerateDirectories(source, "*", SearchOption.AllDirectories).Select(path => Path.GetFileName(path)).Distinct();
    }

    private static bool IsText(string path)
    {
        return Path.GetExtension(path) is ".cs" or ".csproj" or ".json" or ".md";
    }

    private int Run(string name)
    {
        return new NewCommand(output, errors).Run(folder.FullPath, name);
    }
}
