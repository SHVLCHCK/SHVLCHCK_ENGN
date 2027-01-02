// 270101_code
// 270101_documentation
using Shvlchck.Cli.Data;
using Shvlchck.Cli.New;
using Shvlchck.Cli.Places;
using Shvlchck.Cli.Setup;
using Shvlchck.Cli.StandIns;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cli.Tests;

/// <summary>Lists and swaps what stands in for real pictures and sounds, in a game with two places of Common Ground.</summary>
public sealed class StandInsCommandTests : IDisposable
{
    private const string FigureFile = "src/data/figures/finished-pictures/placeholder_figure.json";
    private const string FigurePlace = "src/Figures/FinishedPictures/PicturesFile.cs";

    private static readonly string Engine = SavedSchema.FindRepository();

    private readonly TemporaryFolder folder = new();
    private readonly StringWriter output = new();
    private readonly StringWriter errors = new();

    private string GameFolder => folder.PathTo("Space Rocks");

    public StandInsCommandTests()
    {
        Assert.Equal(ExitCode.Success, new NewCommand(TextWriter.Null, errors).Run(Engine, "SpaceRocks", GameFolder));
        AddPlace("fights/from-above");
        AddPlace("figures/finished-pictures");
    }

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void EveryStandInHasTheLineThatUsesIt()
    {
        Assert.Equal(ExitCode.Success, List(GameFolder));

        string list = output.ToString();
        Assert.Matches(@"placeholder_figure\.json, \S+placeholder_figure\.png\r?\n  src/Figures/FinishedPictures/PicturesFile\.cs:\d+", list);
        Assert.Matches(@"sounds/placeholder_sword\.wav\r?\n  src/data/fights/from-above/placeholder_fight\.json:\d+", list);
        Assert.Matches(@"  src/Figures/FinishedPictures/PicturesSpace\.cs:\d+  tools\.Blocks\.DrawMap\(", list);
        Assert.Matches(@"  src/Fights/FromAbove/FightFromAboveSpace\.cs:\d+  .*new FightPainter\(", list);
        Assert.Contains("fights/from-above/placeholder_moves.json", list);
        Assert.Contains("AI-Guide.md", list);
        Assert.Matches(@"Space Rocks has \d+ files that stand in for real ones and \d+ lines that draw blocks instead of pictures\.", list);
    }

    [Fact]
    public void AGameWithoutStandInsSaysSo()
    {
        string game = folder.PathTo("Done");
        string data = Path.Combine(game, "src", "data");
        Directory.CreateDirectory(data);
        File.WriteAllText(Path.Combine(data, "game.json"), PretendGame.GoodGameFile.Replace("Star", "Done"));
        File.WriteAllText(Path.Combine(game, "src", "Done.csproj"), "<Project />");
        File.WriteAllText(Path.Combine(game, Workplace.EngineFolderFileName), Engine);

        Assert.True(List(game) == ExitCode.Success, errors.ToString());

        Assert.Equal("Done has no stand-ins.", output.ToString().Trim());
    }

    [Theory]
    [InlineData("placeholder_figure")]
    [InlineData("PLACEHOLDER_Figure.png")]
    [InlineData("figure")]
    [InlineData("figures/finished-pictures/placeholder_figure.json")]
    public void APictureOfTheLibraryTakesThePlace(string name)
    {
        Assert.True(Swap(name, "smith") == ExitCode.Success, errors.ToString());

        Assert.Contains("\"pictures/smith/smith.json\"", Read(FigurePlace));
        Assert.False(File.Exists(PathTo(FigureFile)));
        Assert.False(File.Exists(PathTo(Path.ChangeExtension(FigureFile, ".png"))));
        Assert.True(File.Exists(PathTo("src/data/pictures/smith/smith.png")));
        Assert.Contains("does not have these movements, which the old one had: wave", output.ToString());
        Assert.Equal(ExitCode.Success, new CheckCommand(output, errors).Run(GameFolder));
    }

    /// <summary>The tests of the game name the sounds too, and the description would make the old sound again.</summary>
    [Fact]
    public void ASoundOfTheGameTakesThePlaceEverywhere()
    {
        File.Copy(PathTo("src/data/sounds/placeholder_hit.wav"), PathTo("src/data/sounds/my-sword.wav"));

        Assert.True(Swap("placeholder_sword", "sounds/my-sword.wav") == ExitCode.Success, errors.ToString());

        string[] texts = [.. Directory.GetFiles(GameFolder, "*", SearchOption.AllDirectories)
            .Where(path => Path.GetExtension(path) is ".cs" or ".json").Select(File.ReadAllText)];
        Assert.DoesNotContain(texts, text => text.Contains("placeholder_sword", StringComparison.Ordinal));
        Assert.Contains("\"sounds/my-sword.wav\"", Read("src/data/fights/from-above/placeholder_fight.json"));
        Assert.Contains(
            Directory.GetFiles(PathTo("tests"), "*.cs", SearchOption.AllDirectories), path => File.ReadAllText(path).Contains("\"sounds/my-sword.wav\""));
        Assert.False(File.Exists(PathTo("src/sounds/placeholder_sword.json")));
    }

    [Theory]
    [InlineData("placeholder_figure", "smiht", "There is no picture 'smiht'")]
    [InlineData("placeholder_figure", "flowers", "so the game could not read it")]
    [InlineData("placeholder_sword", "smith", "placeholder_sword is a .wav file, and 'smith' has none")]
    [InlineData("placeholder_moves", "smith", "holds only numbers and texts")]
    public void WhatDoesNotFitIsExplained(string old, string other, string expected)
    {
        AssertRefused(old, other, expected);
    }

    /// <summary>Its files would be deleted, and the game would still name them. On Windows, other letters lead to the same file.</summary>
    [Theory]
    [InlineData("placeholder_sword", "sounds/placeholder_sword.wav")]
    [InlineData("placeholder_sword", "sounds/PLACEHOLDER_sword.wav")]
    [InlineData("placeholder_figure", "figures/finished-pictures/placeholder_figure.png")]
    public void AStandInCannotTakeItsOwnPlace(string old, string itself)
    {
        Assert.SkipUnless(OperatingSystem.IsWindows() || !itself.Contains("PLACEHOLDER", StringComparison.Ordinal), "Only Windows finds this file.");

        AssertRefused(old, itself, "itself. Name another picture or file.");
    }

    /// <summary>Blocks have no file, so nobody can swap them by name. The message leads to the code and the guide.</summary>
    [Fact]
    public void ABlockLeadsToTheCodeThatDrawsIt()
    {
        AssertRefused("placeholder_Arrow", "magic-arrow", "The game has no file 'placeholder_Arrow'");

        Assert.Matches(@"FightFromAboveSpace\.cs:\d+", errors.ToString());
        Assert.Contains(StandInsCommand.GuideSection, errors.ToString());
        Assert.Contains($"### {StandInsCommand.GuideSection}", File.ReadAllText(Path.Combine(Engine, "docs", "man", "AI-Guide.md")));
    }

    [Fact]
    public void OneOfOurMainCharactersIsRefused()
    {
        using GameData library = GameData.OpenFolder(Path.Combine(Engine, PictureLibrary.LibraryPictures.DataFolder));
        string reserved = PictureLibrary.LibraryPictures.Load(library).Pictures.First(picture => picture.IsReserved).Name;

        AssertRefused("placeholder_figure", reserved, "is one of our main characters");
    }

    [Fact]
    public void OtherFilesAreReplacedOnlyOnRequest()
    {
        Directory.CreateDirectory(PathTo("src/data/pictures/smith"));
        File.WriteAllText(PathTo("src/data/pictures/smith/smith.png"), "mine");

        // The name alone would mean the file of the game.
        AssertRefused("placeholder_figure", "smith", "has other files with these names: pictures/smith/smith.png");
        Assert.Equal(ExitCode.Success, Swap("placeholder_figure", "smith", canReplace: true));

        Assert.NotEqual("mine", Read("src/data/pictures/smith/smith.png"));
    }

    [Fact]
    public void AFileOutsideTheGameIsExplained()
    {
        string path = folder.PathTo("my-sword.wav");
        File.WriteAllText(path, "mine");

        AssertRefused("placeholder_sword", path, "is not in the data folder of the game");
    }

    [Fact]
    public void AFolderWithoutAGameIsExplained()
    {
        Assert.Equal(ExitCode.Failed, List(folder.FullPath));
        Assert.Equal(ExitCode.Failed, new StandInsCommand(output, errors).Swap("placeholder_figure", "smith", folder.FullPath, canReplace: false));

        Assert.Contains("There is no game in", errors.ToString());
    }

    private void AssertRefused(string old, string other, string expected)
    {
        FolderPicture before = new(GameFolder);

        Assert.Equal(ExitCode.Failed, Swap(old, other));

        Assert.Contains(expected, errors.ToString());
        before.AssertNothingChanged();
    }

    private void AddPlace(string name)
    {
        Assert.True(new AddCommand(TextWriter.Null, errors).Add(name, GameFolder, canReplace: false) == ExitCode.Success, errors.ToString());
    }

    private int List(string gameFolder)
    {
        return new StandInsCommand(output, errors).List(gameFolder);
    }

    private int Swap(string old, string other, bool canReplace = false)
    {
        return new StandInsCommand(output, errors).Swap(old, other, GameFolder, canReplace);
    }

    private string Read(string path)
    {
        return File.ReadAllText(PathTo(path));
    }

    private string PathTo(string path)
    {
        return Path.Combine(GameFolder, path);
    }
}
