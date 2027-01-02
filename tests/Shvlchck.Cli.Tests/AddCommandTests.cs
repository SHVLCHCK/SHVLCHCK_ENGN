// 270101_code
// 270101_documentation
using System.Text.RegularExpressions;
using Shvlchck.Cli.Data;
using Shvlchck.Cli.New;
using Shvlchck.Cli.Places;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cli.Tests;

/// <summary>Copies places of the real Common Ground into new games. The command only reads the engine's folder.</summary>
/// <remarks>AllPlacesInOneGameTests also builds such a game and runs its tests.</remarks>
public sealed partial class AddCommandTests : IDisposable
{
    private const string Fight = "fights/from-above";
    private const string Quest = "quests-and-things/quests-keys-and-chests";
    private const string SharedSound = "src/data/sounds/placeholder_sword.wav";

    private static readonly string Engine = SavedSchema.FindRepository();

    private readonly TemporaryFolder folder = new();
    private readonly StringWriter output = new();
    private readonly StringWriter errors = new();

    private string GameFolder => folder.PathTo("Space Rocks");

    /// <summary>Gets every place that somebody has built, so a new one is tested without a change here.</summary>
    public static TheoryData<string> AllPlaces => [.. new CommonGround(Engine).Places.Select(place => place.Name)];

    public AddCommandTests()
    {
        Assert.Equal(ExitCode.Success, new NewCommand(TextWriter.Null, errors).Run(Engine, "SpaceRocks", GameFolder));
    }

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheListHasASentenceForEveryPlace()
    {
        Assert.Equal(ExitCode.Success, new AddCommand(output, errors).List(Engine));

        Assert.Matches(@"(?m)^  fights/from-above +\S.*\.\r?$", output.ToString());
        Assert.All(AllPlaces, place => Assert.Contains($"  {place.Data} ", output.ToString()));
    }

    [Fact]
    public void TheNeedsOfAPlaceAreShownAndNothingIsCopied()
    {
        FolderPicture before = new(GameFolder);

        Assert.Equal(ExitCode.Success, new AddCommand(output, errors).ShowNeeds(Engine, Fight));

        Assert.Contains("FightFromAboveSpace.cs", output.ToString());
        Assert.Contains("sounds/placeholder_sword.wav", output.ToString());
        Assert.Contains("Shvlchck.Fights", output.ToString());
        before.AssertNothingChanged();
    }

    /// <summary>Alone in an empty game, a place has nothing that another one brought.</summary>
    [Theory]
    [MemberData(nameof(AllPlaces))]
    public void EveryPlaceBringsWhatItNeeds(string name)
    {
        AssertAdded(name);

        Assert.Contains($"\"{name}\"", Read("src/SpaceList.cs"));
        Assert.True(new CheckCommand(output, errors).Run(GameFolder) == ExitCode.Success, errors.ToString() + output);

        string[] code = [.. Directory.GetFiles(GameFolder, "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText)];
        Assert.All(code, text => Assert.DoesNotContain("Shvlchck.Games.Spaces", text));
        string[] sounds = [.. code.SelectMany(text => DataFiles().Matches(text)).Select(file => file.Value).Distinct()];
        Assert.All(sounds, file => Assert.True(File.Exists(PathTo("src/data/" + file)), $"The code names {file}, which was not copied."));
    }

    [Fact]
    public void ThePlaceSaysWhatToDoNext()
    {
        AssertAdded(Fight);

        Assert.Contains($"dotnet run --project src -- {Fight}", output.ToString());
        Assert.Contains("dotnet test", output.ToString());
        Assert.Contains("dotnet run --project engine -- placeholders", output.ToString());
        Assert.Contains(Path.Combine("Fights", "README.md"), output.ToString());
    }

    [Fact]
    public void ThePlaceHasItsKeysOnThePageForKeys()
    {
        Assert.DoesNotContain("\"sword\"", Read("src/data/input.json"));

        AssertAdded(Fight);

        Assert.Contains("\"sword\"", Read("src/data/input.json"));
        Assert.Contains("\"action\": \"sword\"", Read("src/data/menus.json"));
        Assert.DoesNotContain("back-to-map", Read("src/data/input.json"));
    }

    /// <summary>A game can have changed a sound that the next place uses too.</summary>
    [Fact]
    public void ASecondPlaceKeepsWhatTheGameHas()
    {
        AssertAdded(Fight);
        File.WriteAllText(PathTo(SharedSound), "mine");
        string input = Read("src/data/input.json");

        AssertAdded("fights/from-the-side");
        AssertAdded(Quest);

        Assert.Equal("mine", Read(SharedSound));
        Assert.Single(Regex.Matches(Read("src/data/input.json"), "\"sword\":"));
        Assert.StartsWith(input[..input.IndexOf("menu-up", StringComparison.Ordinal)].TrimEnd('"', ' ', '\r', '\n'), Read("src/data/input.json"));
        Assert.All([Fight, "fights/from-the-side", Quest], place => Assert.Single(Regex.Matches(Read("src/SpaceList.cs"), $"\"{place}\"")));
    }

    [Theory]
    [InlineData("fights/from-abov", "Did you mean fights/from-above")]
    [InlineData("dragons", "Common Ground has no place 'dragons'")]
    public void AWrongNameIsExplained(string name, string expected)
    {
        AssertRefused(expected, name, GameFolder);
    }

    [Fact]
    public void AFolderWithoutAGameIsExplained()
    {
        AssertRefused("There is no game in", Fight, folder.FullPath);
    }

    [Fact]
    public void AGameWithoutAListOfPlacesIsExplained()
    {
        File.Delete(PathTo("src/SpaceList.cs"));

        AssertRefused("has no src/SpaceList.cs", Fight, GameFolder);
    }

    [Fact]
    public void APlaceThatIsThereIsReplacedOnlyOnRequest()
    {
        AssertAdded(Fight);
        string moves = Read("src/data/fights/from-above/placeholder_moves.json");
        File.WriteAllText(PathTo("src/data/fights/from-above/placeholder_moves.json"), "{}");

        AssertRefused("has the place fights/from-above already", Fight, GameFolder);
        Assert.Equal(ExitCode.Success, Add(Fight, canReplace: true));

        Assert.Equal(moves, Read("src/data/fights/from-above/placeholder_moves.json"));
        Assert.Single(Regex.Matches(Read("src/SpaceList.cs"), $"\"{Fight}\""));
    }

    [Fact]
    public void AnotherFileOfTheGameIsInTheWay()
    {
        string path = PathTo("src/Fights/FromAbove/FightFromAboveSpace.cs");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "// mine");

        AssertRefused("FightFromAboveSpace.cs", Fight, GameFolder);
        Assert.Contains("--replace", errors.ToString());
    }

    /// <summary>A folder with the name of a file cannot be written, and that is found out after other files are there.</summary>
    [Fact]
    public void NothingIsHalfDoneAfterAnError()
    {
        Directory.CreateDirectory(PathTo("src/data/fights/from-above/placeholder_moves.json"));

        AssertRefused("placeholder_moves.json", Fight, GameFolder);
    }

    /// <summary>A copied place is built against these files of the new game, so they have to say the same there.</summary>
    [Theory]
    [InlineData("ISpace.cs")]
    [InlineData("SpaceTools.cs")]
    [InlineData("SpaceEntry.cs")]
    public void WhatPlacesRelyOnIsTheSameInANewGameAndInCommonGround(string file)
    {
        Assert.Equal(ReadWithoutNames("Spaces", file), ReadWithoutNames("Blank", file));
    }

    /// <summary>A game in the engine's folder names each library of the engine that it uses.</summary>
    [Fact]
    public void AGameInTheEnginesFolderGetsTheLibraries()
    {
        using TemporaryFolder engine = new();
        RepositoryCopy.Add(
            engine, "Shvlchck.slnx", "schemas", "src", "games/Blank", "games/Spaces", "tests/Shvlchck.Blank.Tests", "tests/Shvlchck.Spaces.Tests",
            "docs/man/Exporting.md", "docs/dev/DEVELOPMENT.md");
        Assert.Equal(ExitCode.Success, new NewCommand(output, errors).Run(engine.FullPath, "SpaceRocks"));
        string game = engine.PathTo("games", "SpaceRocks");

        Assert.Equal(ExitCode.Success, new AddCommand(output, errors).Add(Fight, game, canReplace: false));

        string project = File.ReadAllText(Path.Combine(game, "src", "SpaceRocks.csproj"));
        string[] libraries = [.. Regex.Matches(project, @"Shvlchck\.\w+(?=\.csproj)").Select(library => library.Value)];
        Assert.Contains("Shvlchck.Fights", libraries);
        Assert.Equal(libraries.Distinct(), libraries);
        Assert.Contains("\"../../../../../../schemas/", File.ReadAllText(Path.Combine(game, "src", "data", "fights", "from-above", "placeholder_moves.json")));
        Assert.True(Directory.Exists(engine.PathTo("tests", "Shvlchck.SpaceRocks.Tests", "Fights")));
        Assert.Contains($"dotnet run --project games/SpaceRocks/src -- {Fight}", output.ToString());
        Assert.Equal(ExitCode.Success, new CheckCommand(output, errors).Run(game));
    }

    /// <summary>Leaves out the two lines with dates and the name of the game.</summary>
    private static string ReadWithoutNames(string game, string file)
    {
        string[] lines = File.ReadAllLines(Path.Combine(Engine, "games", game, "src", "Shared", file));
        return string.Join('\n', lines[2..]).Replace($"Shvlchck.Games.{game}", "", StringComparison.Ordinal);
    }

    private void AssertAdded(string name)
    {
        Assert.True(Add(name, canReplace: false) == ExitCode.Success, errors.ToString());
    }

    private void AssertRefused(string expected, string name, string gameFolder)
    {
        FolderPicture before = new(GameFolder);

        Assert.Equal(ExitCode.Failed, new AddCommand(output, errors).Add(name, gameFolder, canReplace: false));

        Assert.Contains(expected, errors.ToString());
        before.AssertNothingChanged();
    }

    private int Add(string name, bool canReplace)
    {
        return new AddCommand(output, errors).Add(name, GameFolder, canReplace);
    }

    private string Read(string path)
    {
        return File.ReadAllText(PathTo(path));
    }

    private string PathTo(string path)
    {
        return Path.Combine(GameFolder, path);
    }

    /// <summary>The paths of pictures, sounds and data in quotes.</summary>
    [GeneratedRegex("""(?<=")[a-z0-9-]+(/[\w-]+)+\.(png|wav|json|song|ttf)(?=")""")]
    private static partial Regex DataFiles();
}
