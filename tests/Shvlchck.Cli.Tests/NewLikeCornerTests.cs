// 261231_code
// 261231_documentation
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Shvlchck.Cli.Data;
using Shvlchck.Cli.Manuals;
using Shvlchck.Cli.New;

namespace Shvlchck.Cli.Tests;

/// <summary>Makes new games from the corners of Common Ground, and reads what is in them.</summary>
/// <remarks>LikeCornerBuildTests also builds and plays such games.</remarks>
public sealed partial class NewLikeCornerTests : IDisposable
{
    private static readonly string[] AllCorners = ["green", "hillside", "yard", "lane", "cellar"];

    private readonly TemporaryFolder engine = new();
    private readonly TemporaryFolder folder = new();
    private readonly StringWriter output = new();
    private readonly StringWriter errors = new();

    public NewLikeCornerTests()
    {
        RepositoryCopy.Add(
            engine,
            "Shvlchck.slnx",
            ".editorconfig",
            "global.json",
            "schemas",
            "games/README.md",
            "games/CommonGround/docs",
            "games/CommonGround/src",
            "tests/Shared",
            "tests/Shvlchck.CommonGround.Tests",
            "tests/Shvlchck.Cli.Tests/TemporaryFolder.cs",
            "tools/Shvlchck.Cli/New/OutsideGame");
    }

    private string GameFolder => folder.PathTo("Robot Farm");

    public void Dispose()
    {
        engine.Dispose();
        folder.Dispose();
    }

    [Theory]
    [InlineData("green")]
    [InlineData("hillside")]
    [InlineData("yard")]
    [InlineData("cellar")]
    [InlineData("lane")]
    public void TheNewGameHasItsOwnNameEverywhereAndNoMarks(string corner)
    {
        Create(corner);

        Assert.All(FindFiles(), file => Assert.DoesNotMatch("(?i)common.?ground", Path.GetRelativePath(GameFolder, file)));
        Assert.All(FindTexts("src", "tests", "docs"), file =>
        {
            Assert.DoesNotMatch("(?i)common.?ground", File.ReadAllText(file));
            Assert.DoesNotContain("// Only with", File.ReadAllText(file));
        });
        Assert.True(File.Exists(Path.Combine(GameFolder, "src", "data", "songs", "robot-farm.song")));
        Assert.StartsWith("# Robot Farm", File.ReadAllText(Path.Combine(GameFolder, "docs", "man", "README.md")));
    }

    [Theory]
    [InlineData("green")]
    [InlineData("hillside")]
    [InlineData("yard")]
    [InlineData("cellar")]
    public void NothingOfTheOtherCornersIsLeft(string corner)
    {
        Create(corner);

        string others = string.Join('|', AllCorners.Except([corner]));
        Regex names = new($@"\b(the ({others})|({others})[-/.""]|({others})(Corner|Field|Files|Picture)?\b(?=[.;,(]))", RegexOptions.IgnoreCase);
        Assert.All(FindTexts("src", "tests", "docs"), file => Assert.DoesNotMatch(names, File.ReadAllText(file)));
        Assert.All(FindFiles(), file => Assert.DoesNotMatch($@"(?i)[\\/]({others})", Path.GetRelativePath(GameFolder, file)));
    }

    [Theory]
    [InlineData("green")]
    [InlineData("hillside")]
    [InlineData("yard")]
    [InlineData("cellar")]
    [InlineData("lane")]
    public void TheDataHasNoProblemsAndEverySchemaIsUsedAndExists(string corner)
    {
        Create(corner);

        Assert.True(new CheckCommand(output, errors).Run(GameFolder) == ExitCode.Success, output.ToString() + errors);
        string[] dataFiles = Directory.GetFiles(Path.Combine(GameFolder, "src", "data"), "*.json", SearchOption.AllDirectories);
        string[] schemas =
        [
            .. dataFiles.Select(file => Path.GetFullPath(JsonNode.Parse(File.ReadAllText(file))!["$schema"]!.GetValue<string>(), Path.GetDirectoryName(file)!)),
        ];
        Assert.All(schemas, schema => Assert.True(File.Exists(schema), schema));
        Assert.All(Directory.GetFiles(Path.Combine(GameFolder, "src", "schemas")), schema => Assert.Contains(schema, schemas));
    }

    /// <summary>The parts for drawing are in the engine. The pictures come along, but not the program that draws them.</summary>
    [Theory]
    [InlineData("green")]
    [InlineData("hillside")]
    [InlineData("yard")]
    [InlineData("cellar")]
    [InlineData("lane")]
    public void TheNewGameHasThePicturesAndNoPartsForDrawing(string corner)
    {
        Create(corner);

        Assert.False(Directory.Exists(Path.Combine(GameFolder, "src", "Shared", "Drawing")));
        Assert.False(Directory.Exists(Path.Combine(GameFolder, "art")));
        Assert.All(FindTexts("tests"), file => Assert.DoesNotContain(".Art.csproj", File.ReadAllText(file), StringComparison.Ordinal));
        Assert.Equal(corner is not ("hillside" or "cellar"), File.Exists(Path.Combine(GameFolder, "src", "data", "ground", "fences.png")));
    }

    [Fact]
    public void AGameLikeTheLaneHasAllCornersAndTheOthersHaveOne()
    {
        Create("lane");
        Assert.All(AllCorners, corner => Assert.True(Directory.Exists(Path.Combine(GameFolder, "src", "data", corner))));

        Create("yard", folder.PathTo("yard"));
        Assert.Equal(["Shared", "Yard"], FindCodeFolders(folder.PathTo("yard", "src")));
    }

    /// <summary>The keys of the page with the bag are read by the engine, so no code of the game names them.</summary>
    [Fact]
    public void AGameLikeTheCellarHasAllKeysOfTheBagAndWhatItsPlaceholdersAreMadeFrom()
    {
        Create("cellar");
        Create("green", folder.PathTo("green"));

        string source = Path.Combine(GameFolder, "src");
        Assert.All(["bag", "bag-use", "bag-use-at-mouse", "bag-sort"], key => Assert.Contains($"\"{key}\"", File.ReadAllText(Path.Combine(source, "data", "input.json"))));
        Assert.DoesNotContain("\"bag", File.ReadAllText(folder.PathTo("green", "src", "data", "input.json")));
        Assert.True(File.Exists(Path.Combine(source, "figures", "cellar", "placeholder_person.json")));
        Assert.True(File.Exists(Path.Combine(source, "sounds", "cellar", "placeholder_step.json")));
        Assert.False(File.Exists(folder.PathTo("green", "src", "figures", "cellar", "placeholder_person.json")));
        Assert.False(File.Exists(folder.PathTo("green", "src", "sounds", "cellar", "placeholder_step.json")));
        Assert.Contains("placeholder_look.json", File.ReadAllText(Path.Combine(GameFolder, "AGENTS.md")));
    }

    [Fact]
    public void TheMenuStartsTheOnlyCornerAndKnowsNoOther()
    {
        Create("yard");

        string menus = File.ReadAllText(Path.Combine(GameFolder, "src", "data", "menus.json"));
        Assert.Contains("{ \"text\": \"Play\", \"action\": \"yard\" }", menus);
        Assert.DoesNotContain("\"results\"", menus);
        Assert.False(File.Exists(Path.Combine(GameFolder, "src", "data", "records.json")));
    }

    [Theory]
    [InlineData("green")]
    [InlineData("hillside")]
    [InlineData("yard")]
    [InlineData("cellar")]
    [InlineData("lane")]
    public void TheManualCanBecomeAWebPageAndItsLinksWork(string corner)
    {
        Create(corner);

        Assert.Equal(ExitCode.Success, new ManualCommand(output, errors).WriteSingle(GameFolder, folder.PathTo("manual.html")));

        Assert.DoesNotContain("not on the web", output.ToString());
        string[] pages = FindTexts("src", "docs").Where(file => file.EndsWith("README.md", StringComparison.Ordinal)).ToArray();
        Assert.All(pages, page => Assert.All(LocalLinks().Matches(File.ReadAllText(page)), link =>
        {
            string target = Path.GetFullPath(link.Value, Path.GetDirectoryName(page)!);
            Assert.True(Path.Exists(target), $"{page} links to {link.Value}, which does not exist.");
        }));
    }

    [Fact]
    public void TheInstructionsNameTheFileWithTheTextsForKeys()
    {
        Create("hillside");

        string instructions = File.ReadAllText(Path.Combine(GameFolder, "AGENTS.md"));
        Assert.Contains("the texts in `src/data/hillside/look.json` that name keys", instructions);
        Assert.True(File.Exists(Path.Combine(GameFolder, "src", "data", "hillside", "look.json")));
    }

    [Fact]
    public void AGameInTheRepositoryIsBesideCommonGroundWhichStaysAsItIs()
    {
        FolderPicture commonGroundBefore = new(engine.PathTo("games", "CommonGround"));

        Assert.Equal(ExitCode.Success, new NewCommand(output, errors).Run(engine.FullPath, "RobotFarm", null, "green"));

        Assert.Contains("It began as the green of Common Ground.", output.ToString());
        string project = File.ReadAllText(engine.PathTo("games", "RobotFarm", "src", "RobotFarm.csproj"));
        Assert.Contains("Shvlchck.Enemies.csproj", project);
        Assert.DoesNotContain("Shvlchck.Battles.csproj", project);
        Assert.Contains("games/RobotFarm/src/RobotFarm.csproj", File.ReadAllText(engine.PathTo("tests", "Shvlchck.RobotFarm.Tests", "Shvlchck.RobotFarm.Tests.csproj")));
        commonGroundBefore.AssertNothingChanged();
    }

    [Fact]
    public void AnUnknownCornerIsRefusedWithTheListOfAll()
    {
        Assert.Equal(ExitCode.Failed, new NewCommand(output, errors).Run(engine.FullPath, "RobotFarm", GameFolder, "meadow"));

        Assert.Contains("'meadow' is not a corner of Common Ground.", errors.ToString());
        Assert.Contains("cellar, green, hillside, lane, yard", errors.ToString());
        Assert.False(Directory.Exists(GameFolder));
    }

    /// <summary>The namespace of a game ends with its name, so a game named Story would hide the class Story of the lane.</summary>
    [Fact]
    public void ANameThatWouldHideAClassIsRefused()
    {
        Assert.Equal(ExitCode.Failed, new NewCommand(output, errors).Run(engine.FullPath, "Story", GameFolder, "lane"));

        Assert.Contains("'Story' is already the name of something", errors.ToString());
    }

    private void Create(string corner, string? gameFolder = null)
    {
        int exitCode = new NewCommand(output, errors).Run(engine.FullPath, "RobotFarm", gameFolder ?? GameFolder, corner);
        Assert.True(exitCode == ExitCode.Success, errors.ToString());
    }

    private string[] FindFiles()
    {
        return Directory.GetFiles(GameFolder, "*", SearchOption.AllDirectories);
    }

    private IEnumerable<string> FindTexts(params string[] folders)
    {
        return folders.SelectMany(part => Directory.GetFiles(Path.Combine(GameFolder, part), "*", SearchOption.AllDirectories))
            .Where(path => Path.GetExtension(path) is ".cs" or ".csproj" or ".json" or ".md");
    }

    private static IEnumerable<string?> FindCodeFolders(string sourceFolder)
    {
        return Directory.GetDirectories(sourceFolder).Select(Path.GetFileName).Except(["data", "schemas", "sounds"]).Order(StringComparer.Ordinal);
    }

    [GeneratedRegex(@"(?<=\]\()(?!https?:|#)[^)#]+")]
    private static partial Regex LocalLinks();
}
