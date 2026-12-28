// 261228_code
// 261228_documentation
using Shvlchck.Editors.Shelf;
using Shvlchck.Engine;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Shelf.Tests;

/// <summary>Uses the whole shelf without a window, the way a person would.</summary>
public sealed class ShelfProgramTests : IDisposable
{
    private static readonly string Repository = Path.TrimEndingDirectorySeparator(SavedSchema.FindRepository());

    private readonly TemporaryFolder folder = new();
    private readonly FakePrograms programs = new();
    private readonly List<string> opened = [];
    private readonly HeadlessGame<ShelfProgram> shelf;

    public ShelfProgramTests()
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
    }

    private ShelfProgram Shelf => shelf.Game;

    public void Dispose()
    {
        shelf.Dispose();
        folder.Dispose();
    }

    [Fact]
    public void ItStartsWithTheCartridgesAndTheirPictures()
    {
        Assert.Equal(ShelfPage.Cartridges, Shelf.Page);
        Assert.All(Shelf.Cartridges.Cartridges, cartridge => Assert.NotNull(cartridge.Picture));
    }

    [Fact]
    public void TheCartridgeOfTheEditorStartsItOnce()
    {
        Press("SFXEDTR");
        Press("SFXEDTR");

        Assert.Single(programs.Started);
        Assert.Contains("open already or about to open", Shelf.Cartridges.Message);

        programs.Last.End(1, "error CS1002");
        shelf.Play("wait 1 step");

        Assert.Contains("did not start", Shelf.Cartridges.Message);
        Press("Copy the details");
        Assert.Contains("CS1002", shelf.CopiedText);
    }

    [Fact]
    public void AGameIsMadeAndThenOffered()
    {
        Press("Starter");
        Assert.Equal(ShelfPage.NewGame, Shelf.Page);
        Assert.Contains("Give the game a name", Shelf.Problem);

        Type("Name", "StarCatch");
        Assert.Equal("", Shelf.Problem);
        Press("Make the game");
        programs.Last.End();
        shelf.Play("wait 1 step");
        programs.Last.End();
        shelf.Play("wait 1 step");

        Assert.Equal(MakingState.Done, Shelf.Maker.State);
        Press("Open its folder");
        Assert.Equal([folder.PathTo("StarCatch")], opened);

        Press("Play it");
        Assert.Equal(["build", folder.PathTo("StarCatch", "src")], programs.Last.Arguments);
    }

    [Fact]
    public void TheNameIsForgottenOnlyWhenItChanges()
    {
        Press("Starter");
        Type("Name", "StarCatch");
        Press("Make the game");
        programs.Last.End(1, "broken");
        shelf.Play("wait 1 step");
        Assert.Equal(MakingState.NotMade, Shelf.Maker.State);

        Type("Name", "2");

        Assert.Equal(MakingState.Idle, Shelf.Maker.State);
    }

    [Fact]
    public void AFolderCanBeChosenWithTheSystem()
    {
        Press("Starter");
        Press("Choose a folder");
        Assert.Equal("game-folder", Assert.Single(shelf.FileQuestions).Name);

        shelf.Play($"answer game-folder with {folder.PathTo("Spiele")}\nwait 1 step");

        Assert.Equal(folder.PathTo("Spiele"), Shelf.ParentFolder);
    }

    [Fact]
    public void ThePromptIsCopiedOnceEverythingIsFilledIn()
    {
        Press("Make it with an AI agent");
        Assert.Equal(ShelfPage.Agent, Shelf.Page);
        Type("The idea", "Catch stars");
        Type("Made by", "Zoe");
        Type("Name", "StarCatch");

        Press("Copy the prompt");

        Assert.Contains($"Folder for the game: {folder.PathTo("StarCatch")}", shelf.CopiedText);
        Assert.Contains($"Folder of the engine: {Repository}", shelf.CopiedText);
        Assert.Contains("THE GAME: Catch stars", shelf.CopiedText);
    }

    [Fact]
    public void TheDetailsGoIntoThePromptAndStayWhenThePageIsLeft()
    {
        Press("Make it with an AI agent");
        Type("The idea", "Catch stars");
        Type("The details, if you like", "Ten stars");
        shelf.Play("press key enter\ntype \"Three lives\"\nwait 1 step");
        Type("Made by", "Zoe");
        Type("Name", "StarCatch");
        Press("Back to the shelf");
        Press("Make it with an AI agent");

        Press("Copy the prompt");

        Assert.Contains("DETAILS:\nTen stars\nThree lives\n", shelf.CopiedText);
    }

    [Fact]
    public void ThePromptCannotBeCopiedWithoutAnIdea()
    {
        Press("Make it with an AI agent");
        Type("Name", "StarCatch");

        Assert.False(Shelf.Screen.GiveKeyboardTo("Copy the prompt"));
        Assert.Null(shelf.CopiedText);
    }

    [Fact]
    public void TheAgentPageOpensTheDocument()
    {
        Press("Make it with an AI agent");

        Press("Open the whole page");

        Assert.Equal([Path.Combine(Repository, AgentGuide.RelativePath)], opened);
    }

    [Fact]
    public void EscapeGoesBackToTheShelf()
    {
        Press("Starter");

        shelf.Play("press key escape\nwait 1 step");

        Assert.Equal(ShelfPage.Cartridges, Shelf.Page);
    }

    private void Press(string control)
    {
        Assert.True(Shelf.Screen.GiveKeyboardTo(control), $"There is no control '{control}'.");
        shelf.Play("press key enter\nwait 1 step");
    }

    private void Type(string field, string text)
    {
        Assert.True(Shelf.Screen.GiveKeyboardTo(field), $"There is no field '{field}'.");
        shelf.Play($"press key end\ntype \"{text}\"\nwait 1 step");
    }
}
