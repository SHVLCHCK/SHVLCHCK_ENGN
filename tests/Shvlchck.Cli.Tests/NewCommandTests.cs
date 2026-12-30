// 261229_code
// 261229_documentation
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Shvlchck.Cli.Data;
using Shvlchck.Cli.New;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cli.Tests;

/// <summary>Makes new games from the real games/prototypes/Starter, in a temporary folder that looks like the repository.</summary>
/// <remarks>Building such a game takes long, so no test does it. Starter itself is built and tested, and a copy only has other names.</remarks>
public sealed class NewCommandTests : IDisposable
{
    private const string Solution = """
        <Solution>
          <Folder Name="/games/">
            <Project Path="games/prototypes/Breakout/src/Breakout.csproj" />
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

        // The manual of Starter has links to the two pages of the engine.
        RepositoryCopy.Add(
            folder, "schemas", "games/prototypes/Starter", "tests/Shvlchck.Starter.Tests", "docs/man/Exporting.md", "docs/dev/DEVELOPMENT.md");
        Directory.CreateDirectory(folder.PathTo("games", "prototypes", "Starter", "src", "bin"));
        Directory.CreateDirectory(folder.PathTo("games", "prototypes", "Starter", "release"));
        File.WriteAllText(folder.PathTo("games", "prototypes", "Starter", "src", "bin", "Starter.dll"), "");
        File.WriteAllText(folder.PathTo("games", "prototypes", "Starter", "release", "Starter.zip"), "");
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
        Assert.DoesNotContain(files, file => file.Contains("Starter", StringComparison.Ordinal));
        Assert.DoesNotContain(files, file => file.EndsWith(".dll", StringComparison.Ordinal));
        Assert.All(files.Where(IsText), file =>
            Assert.DoesNotContain("starter", File.ReadAllText(file), StringComparison.OrdinalIgnoreCase));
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
        Assert.Equal(
            File.ReadAllBytes(folder.PathTo("games", "prototypes", "Starter", "src", "data", "art", "parts.png")), data.ReadBytes("art/parts.png"));
    }

    /// <summary>The name of the new game can contain the name of Starter, which must not be replaced a second time.</summary>
    [Fact]
    public void ANameThatBeginsWithStarterKeepsItsTitle()
    {
        Run("StarterKit");
        string gameFolder = folder.PathTo("games", "StarterKit");

        using GameData data = GameData.OpenFolder(Path.Combine(gameFolder, "src", "data"));
        Assert.Equal(("starter-kit", "Starter Kit"), (data.ReadGameFile().Id, data.ReadGameFile().Title));
        Assert.Contains("\"heading\": \"Starter Kit\"", System.Text.Encoding.UTF8.GetString(data.ReadBytes("menus.json")));
        string manual = File.ReadAllText(Path.Combine(gameFolder, "docs", "man", "README.md"));
        Assert.StartsWith("# Starter Kit", manual);
        Assert.Contains("dotnet run --project games/StarterKit/src", manual);
        Assert.Contains("namespace Shvlchck.Games.StarterKit;", File.ReadAllText(Path.Combine(gameFolder, "src", "StarterKitGame.cs")));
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
    public void TheCartridgeOfStarterStaysWithStarter()
    {
        string starterManualPath = folder.PathTo("games", "prototypes", "Starter", "docs", "man", "README.md");
        string starterManual = File.ReadAllText(starterManualPath);

        Run("SpaceRocks");

        string gameFolder = folder.PathTo("games", "SpaceRocks");
        Assert.DoesNotContain(
            Directory.GetFiles(gameFolder, "*", SearchOption.AllDirectories),
            file => file.Contains("Cartridge", StringComparison.OrdinalIgnoreCase));
        string manual = File.ReadAllText(Path.Combine(gameFolder, "docs", "man", "README.md"));
        Assert.DoesNotContain("<div", manual);
        Assert.DoesNotContain("<img", manual);
        Assert.Contains("## Controls", manual);
        Assert.Equal(starterManual, File.ReadAllText(starterManualPath));
        Assert.True(File.Exists(folder.PathTo("games", "prototypes", "Starter", "img", "Starter-Cartridge.png")));
    }

    [Fact]
    public void ThePathsOfTheNewGameLeadToTheEngine()
    {
        Run("SpaceRocks");

        string project = File.ReadAllText(folder.PathTo("games", "SpaceRocks", "src", "SpaceRocks.csproj"));
        Assert.Contains("\"../../../src/Shvlchck.Engine/Shvlchck.Engine.csproj\"", project);

        string look = File.ReadAllText(folder.PathTo("games", "SpaceRocks", "src", "data", "art", "look.json"));
        Assert.Contains("\"../../schemas/look.schema.json\"", look);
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
        Directory.CreateDirectory(folder.PathTo("games", "prototypes", "Pong"));

        Assert.Equal(ExitCode.Failed, Run("Pong"));

        Assert.Contains("games/prototypes/Pong already exists.", errors.ToString());
        Assert.False(Directory.Exists(folder.PathTo("games", "Pong")));
        Assert.Equal(Solution, File.ReadAllText(folder.PathTo("Shvlchck.slnx")));
    }

    [Fact]
    public void BothProjectsAreAddedToTheSolution()
    {
        Run("SpaceRocks");

        string solution = File.ReadAllText(folder.PathTo("Shvlchck.slnx"));
        Assert.Equal(
            [
                "games/prototypes/Breakout/src/Breakout.csproj", "games/SpaceRocks/src/SpaceRocks.csproj",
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
    }

    [Theory]
    [InlineData("spaceRocks", "cannot be the name of a game")]
    [InlineData("Space Rocks", "cannot be the name of a game")]
    [InlineData("../Rocks", "cannot be the name of a game")]
    [InlineData("Rocks\n", "cannot be the name of a game")]
    [InlineData("", "cannot be the name of a game")]
    [InlineData("Game", "'Game' is already the name of something")]
    [InlineData("Sprite", "'Sprite' is already the name of something")]
    [InlineData("Starter", "games/prototypes/Starter already exists.")]
    public void ANameThatCannotBeUsedIsExplained(string name, string expected)
    {
        Assert.Equal(ExitCode.Failed, Run(name));

        Assert.Contains(expected, errors.ToString());
        Assert.Equal([folder.PathTo("games", "prototypes")], Directory.GetDirectories(folder.PathTo("games")));
        Assert.Equal([folder.PathTo("games", "prototypes", "Starter")], Directory.GetDirectories(folder.PathTo("games", "prototypes")));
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

    private static bool IsText(string path)
    {
        return Path.GetExtension(path) is ".cs" or ".csproj" or ".json" or ".md";
    }

    private int Run(string name)
    {
        return new NewCommand(output, errors).Run(folder.FullPath, name);
    }
}
