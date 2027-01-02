// 270101_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Editors.Shelf;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Shelf.Tests;

/// <summary>Uses the form for an AI agent without a window, the way a person would.</summary>
public sealed class AgentFormTests : IDisposable
{
    private const string CopyButton = "Copy game generation prompt";
    private const string CreateButton = "Create";
    private const string ExampleButton = "Example game";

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
        Press("Use an AI Agent");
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
        PretendGame.Make(GameFolder);
        FillIn();
        Press(CopyButton);

        Assert.Contains("Version: 1.0.0.0\n", shelf.CopiedText);
    }

    [Fact]
    public void TheLocationStartsBlankAndNothingCanBeMadeOpenedOrCopied()
    {
        Assert.Equal("", Shelf.AgentLocation);
        AssertCannotBeUsed(CreateButton);
        AssertCannotBeUsed("Open");
        AssertCannotBeUsed(CopyButton);
    }

    [Theory]
    [InlineData("Title *", "Give your game a title")]
    [InlineData("Author *", "who the author is")]
    [InlineData("Filename *", "Write a filename")]
    public void ARequiredFieldThatIsEmptyIsNamed(string field, string message)
    {
        if (field != "Title *")
        {
            Type("Title *", "Star Catch");
        }

        if (field != "Author *")
        {
            Type("Author *", "Zoe");
        }

        if (field != "Filename *")
        {
            Type("Filename *", "StarCatch");
        }

        ChooseLocation(folder.FullPath);

        Press(CreateButton);

        Assert.Contains(message, Shelf.Missing);
        Assert.Contains(message, Shelf.CreateProblem);
        Assert.Empty(programs.Started);
        AssertCannotBeUsed(CopyButton);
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
        Type("Title *", "My Great Game!");

        Press("From title");
        Assert.Equal("MyGreatGame", Shelf.AgentFileName);

        Type("Filename *", "2");
        Assert.Equal("MyGreatGame2", Shelf.AgentFileName);
    }

    [Fact]
    public void ALocationThatCannotBeUsedLeavesCreateAndOpenPale()
    {
        FillIn();

        ChooseLocation(Path.Combine(Repository, "games"));

        AssertCannotBeUsed(CreateButton);
        AssertCannotBeUsed("Open");
        Assert.Contains("engine's folder", Shelf.Missing);
    }

    [Fact]
    public void CreateMakesTheGameAndThenThePromptCanBeCopied()
    {
        FillIn();
        Type("Subtitle", "Catch them all");
        AssertCannotBeUsed(CopyButton);

        Press(CreateButton);

        Assert.Equal(["new", "StarCatch", GameFolder], programs.Last.Arguments.TakeLast(3));
        EndNewCommand();
        AssertCannotBeUsed(CopyButton);
        Assert.Equal(MakingState.Checking, Shelf.Maker.State);
        programs.Last.End();
        shelf.Play("wait 1 step");
        Assert.Null(shelf.CopiedText);

        Press(CopyButton);

        Assert.Contains("Title: Star Catch\nSubtitle: Catch them all\nMade by: Zoe\n", shelf.CopiedText);
        Assert.Contains($"Folder for the game: {GameFolder}\n", shelf.CopiedText);
        Assert.Contains($"Folder of the engine: {Repository}\n", shelf.CopiedText);
        Assert.StartsWith("Copied.", Shelf.AgentMessage);
        Press("Open");
        Assert.Equal([GameFolder], opened);
    }

    [Fact]
    public void OpenShowsTheLocationWhileTheGameHasNoFolder()
    {
        FillIn();

        Press("Open");

        Assert.Equal([folder.FullPath], opened);
    }

    [Fact]
    public void TheDetailsGoIntoTheNewGameBeforeItIsPlayed()
    {
        FillIn();
        Type("Subtitle", "Catch them all");
        Press(CreateButton);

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
    public void ATitleThatChangedAfterCreateGoesIntoTheGameWithThePrompt()
    {
        FillIn();
        Press(CreateButton);
        EndNewCommand();
        programs.Last.End();
        shelf.Play("wait 1 step");

        Replace("Title *", "Moon Catch");
        Press(CopyButton);

        Assert.Contains("\"title\": \"Moon Catch\"", ReadData("game.json"));
    }

    [Fact]
    public void TheIntroGoesIntoTheGameAndThePrompt()
    {
        FillIn();
        Press("Include engine intro");
        Press("Use short intro");
        Press(CreateButton);
        EndNewCommand();
        Assert.Equal(EngineIntroLength.Short, ReadIntro());

        programs.Last.End();
        shelf.Play("wait 1 step");
        Press("Use short intro");
        Press(CopyButton);
        Assert.Equal(EngineIntroLength.Full, ReadIntro());
        Assert.Contains("\nEngine intro: full\n", shelf.CopiedText);

        Press("Include engine intro");
        Press(CopyButton);
        Assert.Null(ReadIntro());
        Assert.Contains("\nEngine intro: none\n", shelf.CopiedText);

        EngineIntroLength? ReadIntro()
        {
            using GameData data = GameData.OpenFolder(Path.Combine(GameFolder, "src", "data"));
            return data.ReadGameFile().EngineIntro;
        }
    }

    [Fact]
    public void AnotherFilenameAfterCreateNeedsCreateAgain()
    {
        FillIn();
        Press(CreateButton);
        EndNewCommand();
        programs.Last.End();
        shelf.Play("wait 1 step");

        Type("Filename *", "2");

        AssertCannotBeUsed(CopyButton);
    }

    [Fact]
    public void AGameFromAnotherDayIsNotChangedAndCannotBeMadeAgain()
    {
        PretendGame.Make(GameFolder);
        string before = ReadData("game.json");
        FillIn();

        AssertCannotBeUsed(CreateButton);
        Press(CopyButton);

        Assert.Empty(programs.Started);
        Assert.Equal(before, ReadData("game.json"));
        Assert.Contains("Title: Star Catch\n", shelf.CopiedText);
    }

    [Fact]
    public void AFolderWithOtherFilesIsSaid()
    {
        FillIn();
        Directory.CreateDirectory(GameFolder);
        File.WriteAllText(Path.Combine(GameFolder, "notes.txt"), "mine");

        Press(CreateButton);

        Assert.Empty(programs.Started);
        Assert.Contains("is not empty", Shelf.CreateProblem);
    }

    [Fact]
    public void AGameThatWasRemovedMeanwhileStopsTheCopy()
    {
        PretendGame.Make(GameFolder);
        FillIn();
        Directory.Delete(GameFolder, recursive: true);

        Press(CopyButton);

        Assert.Null(shelf.CopiedText);
        Assert.StartsWith("The prompt was not copied.", Shelf.AgentMessage);
    }

    [Fact]
    public void WhenTheGameCannotBeMadeTheDetailsCanBeCopied()
    {
        FillIn();
        Press(CreateButton);

        programs.Last.End(1, "New failed.");
        shelf.Play("wait 1 step");

        AssertCannotBeUsed(CopyButton);
        Press("Copy the details");
        Assert.Contains("New failed.", shelf.CopiedText);
    }

    [Fact]
    public void AGameThatDoesNotRunStillGetsItsPrompt()
    {
        FillIn();
        Press(CreateButton);
        EndNewCommand();

        programs.Last.End(1, "broken");
        shelf.Play("wait 1 step");
        Press(CopyButton);

        Assert.Contains("Title: Star Catch", shelf.CopiedText);
    }

    [Fact]
    public void TheDescriptionHasSeveralLinesAndStaysWhenThePageIsLeft()
    {
        PretendGame.Make(GameFolder);
        FillIn();
        Type("Description", "Ten stars");
        shelf.Play("press key enter\ntype \"Three lives\"\nwait 1 step");
        Press("Back to the shelf");
        Press("Use an AI Agent");

        Press(CopyButton);

        Assert.Contains("DESCRIPTION:\nTen stars\nThree lives\n", shelf.CopiedText);
    }

    [Theory]
    [InlineData("here", "https://shvlchck.github.io/SHVLCHCK_ENGN/docs/html/New-Game-Prompt.html")]
    [InlineData(".NET 11 SDK", "https://dotnet.microsoft.com/en-us/download/dotnet/11.0")]
    [InlineData("export games", "https://shvlchck.github.io/SHVLCHCK_ENGN/docs/html/Exporting.html#what-you-need")]
    public void ALinkOpensItsPageInTheBrowser(string link, string address)
    {
        Press(link);

        Assert.Equal([address], shelf.OpenedWebPages);
    }

    [Fact]
    public void TheTitleBarNamesThePageWhileItIsOpen()
    {
        Assert.Equal("SHVLCHCK: Create a new game", Shelf.TitleBarText);

        Press("Back to the shelf");

        Assert.Null(Shelf.TitleBarText);
    }

    [Fact]
    public void TheCircleWithAnIListsTheKindsOfResources()
    {
        Press("About resources");
        Assert.True(Shelf.Screen.HasPopup);

        Press("Close");

        Assert.False(Shelf.Screen.HasPopup);
    }

    [Theory]
    [InlineData(1280)]
    [InlineData(900)]
    public void TheBoxesGrowWithTheWindowAndTheTitlesStayEqual(int width)
    {
        ShelfServices services = new(programs, _ => true, Repository, folder.FullPath);
        using HeadlessGame<ShelfProgram> sized = HeadlessGame.Start(
            start => new ShelfProgram(start, services), screenSize: new ScreenSize(width, 720));
        sized.Play("wait 1 step");
        Assert.True(sized.Game.Screen.GiveKeyboardTo("Use an AI Agent"));
        sized.Play("press key enter\nwait 2 steps");

        ScreenArea Find(string name) => Assert.NotNull(sized.Game.Screen.FindControl(name)).Area;
        ScreenArea titleBox = Find("Title *");
        ScreenArea subtitleBox = Find("Subtitle");

        Assert.InRange(titleBox.Width - subtitleBox.Width, -1f, 1f);
        Assert.InRange(subtitleBox.Right, width - 40, width);
        Assert.Equal(Find("Summary").Left, titleBox.Left);
        Assert.InRange(Find("Version *").Right, subtitleBox.Right - 1f, subtitleBox.Right + 1f);
        Assert.InRange(Find("Version *").Width, 120f, 180f);
    }

    [Theory]
    [InlineData("notes.txt")]
    [InlineData("design.pdf")]
    public void ATextOrPdfFileIsADesignDocument(string name)
    {
        Assert.Equal((int)ResourcePurpose.DesignDocument, new GameResource(name).Purpose);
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
        Press("Resources");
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
    [InlineData("hero.jpg", "UseInGame", "")]
    [InlineData("hero.webp", "UseInGame", "A game cannot use this file")]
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
        Assert.Equal("WindmillGreens", Shelf.AgentFileName);
        ChooseLocation(folder.FullPath);
        PretendGame.Make(folder.PathTo("WindmillGreens"));
        Press("Back to the shelf");
        Press("Use an AI Agent");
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
        Assert.Equal("StarCatch", Shelf.AgentFileName);
        Press(answer);
        Assert.False(Shelf.Screen.HasPopup);
        Assert.Equal(name, Shelf.AgentFileName);
    }

    [Fact]
    public void EscapeKeepsWhatWasWrittenAndStaysOnThePage()
    {
        FillIn();
        Press(ExampleButton);

        shelf.Play("press key escape\nwait 1 step");

        Assert.Equal("StarCatch", Shelf.AgentFileName);
        Assert.Equal(ShelfPage.Agent, Shelf.Page);
    }

    private void FillIn()
    {
        Type("Title *", "Star Catch");
        Type("Author *", "Zoe");
        Type("Filename *", "StarCatch");
        ChooseLocation(folder.FullPath);
    }

    private void ChooseLocation(string path)
    {
        Press("Choose a folder");
        shelf.Play($"answer agent-folder with {path}\nwait 1 step");
        Assert.Equal(path, Shelf.AgentLocation);
    }

    /// <summary>A pale control cannot get the keyboard.</summary>
    private void AssertCannotBeUsed(string control)
    {
        shelf.Play("wait 1 step");
        Assert.False(Shelf.Screen.GiveKeyboardTo(control), $"'{control}' can be used.");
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
