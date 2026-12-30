// 261230_code
// 261228_documentation
using Shvlchck.Editors.Shelf;
using Shvlchck.Engine;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Shelf.Tests;

/// <summary>Uses the form for an AI agent without a window, the way a person would.</summary>
public sealed class AgentFormTests : IDisposable
{
    private const string CopyButton = "Copy game generation prompt";
    private const string ExampleButton = "Fill in an example: a mini golf game";

    private static readonly string Repository = Path.TrimEndingDirectorySeparator(SavedSchema.FindRepository());

    private readonly TemporaryFolder folder = new();
    private readonly FakePrograms programs = new();
    private readonly List<string> opened = [];
    private readonly HeadlessGame<ShelfProgram> shelf;

    public AgentFormTests()
    {
        ShelfServices services = new(
            programs,
            path =>
            {
                opened.Add(path);
                return true;
            },
            Repository,
            folder.FullPath);
        shelf = HeadlessGame.Start(start => new ShelfProgram(start, services));
        shelf.Play("wait 1 step");
        Press("Make it with an AI agent");
    }

    private ShelfProgram Shelf => shelf.Game;

    private string GameFolder => folder.PathTo("StarCatch");

    public void Dispose()
    {
        shelf.Dispose();
        folder.Dispose();
    }

    [Fact]
    public void TheVersionStartsAtOne()
    {
        FillIn();
        PretendGame.Make(GameFolder);
        Press(CopyButton);

        Assert.Contains("Version: 1.0.0.0\n", shelf.CopiedText);
    }

    [Theory]
    [InlineData("Game title *", "Give your game a title")]
    [InlineData("Author *", "who the author is")]
    [InlineData("Filename *", "Write a filename")]
    public void ARequiredFieldThatIsEmptyIsNamed(string field, string message)
    {
        if (field != "Game title *")
        {
            Type("Game title *", "Star Catch");
        }

        if (field != "Author *")
        {
            Type("Author *", "Zoe");
        }

        if (field != "Filename *")
        {
            Type("Filename *", "StarCatch");
        }

        Assert.Contains(message, Shelf.Missing);
        Assert.False(Shelf.Screen.GiveKeyboardTo(CopyButton));
    }

    [Theory]
    [InlineData("Author *", "Zoe!", "The author can have")]
    [InlineData("Version *", "1.0", "three or four numbers")]
    public void AValueThatTheGameCannotHaveIsExplained(string field, string value, string message)
    {
        FillIn();

        Replace(field, value);

        Assert.Contains(message, Shelf.Missing);
    }

    [Fact]
    public void TheFilenameIsMadeFromTheTitleAndCanBeChanged()
    {
        Type("Game title *", "My Great Game!");

        Press("From title");
        Assert.Equal("MyGreatGame", Shelf.GameName);

        Type("Filename *", "2");
        Assert.Equal("MyGreatGame2", Shelf.GameName);
    }

    [Fact]
    public void TheGameIsMadeAndThenThePromptIsCopied()
    {
        FillIn();
        Type("Game subtitle", "Catch them all");

        Press(CopyButton);

        Assert.Null(shelf.CopiedText);
        Assert.Equal(["new", "StarCatch", GameFolder], programs.Last.Arguments.TakeLast(3));
        EndNewCommand();
        Assert.Null(shelf.CopiedText);
        Assert.Equal(MakingState.Checking, Shelf.Maker.State);

        programs.Last.End();
        shelf.Play("wait 1 step");

        Assert.Contains("Title: Star Catch\nSubtitle: Catch them all\nMade by: Zoe\n", shelf.CopiedText);
        Assert.Contains($"Folder for the game: {GameFolder}\n", shelf.CopiedText);
        Assert.Contains($"Folder of the engine: {Repository}\n", shelf.CopiedText);
        Assert.StartsWith("Copied.", Shelf.AgentMessage);
        Press("Open the game's folder");
        Assert.Equal([GameFolder], opened);
    }

    [Fact]
    public void TheDetailsGoIntoTheNewGameBeforeItIsPlayed()
    {
        FillIn();
        Type("Game subtitle", "Catch them all");
        Press(CopyButton);

        EndNewCommand();

        string game = ReadData("game.json");
        Assert.Contains("\"title\": \"Star Catch\"", game);
        Assert.Contains("\"publisher\": \"Zoe\"", game);
        Assert.Contains("\"version\": \"1.0.0.0\"", game);
        string menus = ReadData("menus.json");
        Assert.Contains("\"heading\": \"Star Catch\"", menus);
        Assert.Contains("\"note\": \"Catch them all\"", menus);
        Assert.Contains("\"heading\": \"Paused\"", menus);
    }

    [Fact]
    public void AGameFromAnotherDayIsNotChanged()
    {
        PretendGame.Make(GameFolder);
        string before = ReadData("game.json");
        FillIn();

        Press(CopyButton);

        Assert.Empty(programs.Started);
        Assert.Equal(before, ReadData("game.json"));
        Assert.Contains("Title: Star Catch\n", shelf.CopiedText);
    }

    [Fact]
    public void AFolderThatWasFilledMeanwhileIsSaid()
    {
        FillIn();
        Directory.CreateDirectory(GameFolder);
        File.WriteAllText(Path.Combine(GameFolder, "notes.txt"), "mine");

        Press(CopyButton);

        Assert.Empty(programs.Started);
        Assert.Null(shelf.CopiedText);
        Assert.Contains("is not empty", Shelf.Missing);
    }

    [Fact]
    public void WhenTheGameCannotBeMadeNothingIsCopied()
    {
        FillIn();
        Press(CopyButton);

        programs.Last.End(1, "New failed.");
        shelf.Play("wait 1 step");

        Assert.Null(shelf.CopiedText);
        Assert.Contains("The game was not made", Shelf.AgentMessage);
        Press("Copy the details");
        Assert.Contains("New failed.", shelf.CopiedText);
    }

    [Fact]
    public void AGameThatDoesNotRunStillGetsItsPrompt()
    {
        FillIn();
        Press(CopyButton);
        EndNewCommand();

        programs.Last.End(1, "broken");
        shelf.Play("wait 1 step");

        Assert.Contains("Title: Star Catch", shelf.CopiedText);
        Assert.Contains("did not run", Shelf.AgentMessage);
    }

    [Fact]
    public void TheDescriptionHasSeveralLinesAndStaysWhenThePageIsLeft()
    {
        PretendGame.Make(GameFolder);
        FillIn();
        Type("Game description", "Ten stars");
        shelf.Play("press key enter\ntype \"Three lives\"\nwait 1 step");
        Press("Back to the shelf");
        Press("Make it with an AI agent");

        Press(CopyButton);

        Assert.Contains("DESCRIPTION:\nTen stars\nThree lives\n", shelf.CopiedText);
    }

    [Fact]
    public void DroppedFilesAreCopiedIntoTheGameAndListed()
    {
        PretendGame.Make(GameFolder);
        FillIn();
        string picture = WriteFile("art/hero.png", "picture");
        string song = WriteFile("music/boss.mp3", "song");

        shelf.Play($"drop file {picture}\ndrop file {song}\nwait 1 step");
        Type("Note##hero.png", "the main character");
        Press(CopyButton);

        Assert.Contains(
            "- hero.png: use it in the game. Note: the main character\n- boss.mp3: music or sound.\n", shelf.CopiedText);
        Assert.Equal("picture", File.ReadAllText(Path.Combine(GameFolder, "resources", "hero.png")));
        Assert.Equal("song", File.ReadAllText(Path.Combine(GameFolder, "resources", "boss.mp3")));
    }

    [Fact]
    public void NothingInTheResourcesIsWrittenOver()
    {
        PretendGame.Make(GameFolder);
        Directory.CreateDirectory(Path.Combine(GameFolder, "resources"));
        File.WriteAllText(Path.Combine(GameFolder, "resources", "hero.png"), "mine");
        FillIn();

        shelf.Play($"drop file {WriteFile("hero.png", "another")}\nwait 1 step");
        Press(CopyButton);
        Press(CopyButton);

        Assert.Equal("mine", File.ReadAllText(Path.Combine(GameFolder, "resources", "hero.png")));
        Assert.Equal("another", File.ReadAllText(Path.Combine(GameFolder, "resources", "hero 2.png")));
        Assert.Equal(2, Directory.GetFiles(Path.Combine(GameFolder, "resources")).Length);
        Assert.Contains("- hero 2.png:", shelf.CopiedText);
    }

    [Fact]
    public void AFileCanBeChosenRemovedAndIsAddedOnce()
    {
        string picture = WriteFile("idea.jpg", "picture");
        Press("Game resources");
        Assert.Equal("resource-file", Assert.Single(shelf.FileQuestions).Name);

        shelf.Play($"answer resource-file with {picture}\nwait 1 step");
        shelf.Play($"drop file {picture}\nwait 1 step");

        GameResource resource = Assert.Single(Shelf.Resources.Files);
        Assert.Equal((int)ResourcePurpose.ArtStyle, resource.Purpose);
        Press("Remove##idea.jpg");
        Assert.Empty(Shelf.Resources.Files);
    }

    [Fact]
    public void AFileThatIsGoneStopsTheCopy()
    {
        PretendGame.Make(GameFolder);
        FillIn();
        string picture = WriteFile("hero.png", "picture");
        shelf.Play($"drop file {picture}\nwait 1 step");
        File.Delete(picture);

        Press(CopyButton);

        Assert.Null(shelf.CopiedText);
        Assert.StartsWith("The prompt was not copied.", Shelf.AgentMessage);
    }

    [Theory]
    [InlineData("hero.jpg", "UseInGame", "A game cannot use this file")]
    [InlineData("boss.mp3", "MusicOrSound", "A game cannot play this file")]
    [InlineData("hero.png", "UseInGame", "")]
    [InlineData("hero.jpg", "ArtStyle", "")]
    public void AFileThatTheGameCannotUseIsSaid(string name, string purpose, string warning)
    {
        GameResource resource = new(name) { Purpose = (int)Enum.Parse<ResourcePurpose>(purpose) };

        if (warning.Length == 0)
        {
            Assert.Equal("", resource.FindWarning());
        }
        else
        {
            Assert.StartsWith(warning, resource.FindWarning());
        }
    }

    [Fact]
    public void AFolderIsNotAResource()
    {
        GameResources resources = new();

        Assert.Contains("not folders", resources.Add(folder.FullPath));
        Assert.Contains("There is no file", resources.Add(folder.PathTo("nothing.png")));
        Assert.Empty(resources.Files);
    }

    [Fact]
    public void TheExampleFillsAnEmptyFormAndCanBeCopied()
    {
        Type("Author *", "Zoe");

        Press(ExampleButton);

        Assert.False(Shelf.Screen.HasPopup);
        Assert.Equal("WindmillGreens", Shelf.GameName);
        Assert.Equal("", Shelf.Missing);
        PretendGame.Make(folder.PathTo("WindmillGreens"));
        Press("Back to the shelf");
        Press("Make it with an AI agent");
        Press("From title");
        Press(CopyButton);
        Assert.Contains("Title: Windmill Greens\nSubtitle: Six holes and one windmill\nMade by: Zoe\n", shelf.CopiedText);
        Assert.Contains("THE GAME: A 3D mini golf game.", shelf.CopiedText);
        Assert.Contains("- A hole in one: victory", shelf.CopiedText);
    }

    [Theory]
    [InlineData("Replace", "WindmillGreens")]
    [InlineData("Keep mine", "StarCatch")]
    public void TheExampleAsksBeforeItWritesOverSomething(string answer, string name)
    {
        FillIn();

        Press(ExampleButton);

        Assert.True(Shelf.Screen.HasPopup);
        Assert.Equal("StarCatch", Shelf.GameName);
        Press(answer);
        Assert.False(Shelf.Screen.HasPopup);
        Assert.Equal(name, Shelf.GameName);
    }

    [Fact]
    public void EscapeKeepsWhatWasWrittenAndStaysOnThePage()
    {
        FillIn();
        Press(ExampleButton);

        shelf.Play("press key escape\nwait 1 step");

        Assert.Equal("StarCatch", Shelf.GameName);
        Assert.Equal(ShelfPage.Agent, Shelf.Page);
    }

    private void FillIn()
    {
        Type("Game title *", "Star Catch");
        Type("Author *", "Zoe");
        Type("Filename *", "StarCatch");
    }

    private void EndNewCommand()
    {
        PretendGame.Make(GameFolder);
        programs.Last.End();
        shelf.Play("wait 1 step");
    }

    private string ReadData(string name)
    {
        return File.ReadAllText(Path.Combine(GameFolder, "src", "data", name));
    }

    private string WriteFile(string name, string contents)
    {
        string path = folder.PathTo("from", name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, contents);
        return path;
    }

    private void Press(string control)
    {
        Assert.True(Shelf.Screen.GiveKeyboardTo(control), $"There is no control '{control}'.");
        shelf.Play("press key enter\nwait 1 step");
    }

    /// <summary>Adds text at the end of a field.</summary>
    private void Type(string field, string text)
    {
        Assert.True(Shelf.Screen.GiveKeyboardTo(field), $"There is no field '{field}'.");
        shelf.Play($"press key end\ntype \"{text}\"\nwait 1 step");
    }

    private void Replace(string field, string text)
    {
        Assert.True(Shelf.Screen.GiveKeyboardTo(field), $"There is no field '{field}'.");
        shelf.Play($"press key a with control\ntype \"{text}\"\nwait 1 step");
    }
}
