// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Editors.Shelf;
using Shvlchck.Engine;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Shelf.Tests;

/// <summary>The boxes for the engine's intro, and what they do to the game and the prompt.</summary>
public sealed class IntroChoiceTests : IDisposable
{
    private readonly TemporaryFolder folder = new();
    private readonly HeadlessGame<ShelfProgram> shelf;

    public IntroChoiceTests()
    {
        ShelfServices services = new(
            new FakePrograms(), _ => true, Path.TrimEndingDirectorySeparator(SavedSchema.FindRepository()), folder.FullPath);
        shelf = HeadlessGame.Start(start => new ShelfProgram(start, services));
        shelf.Play("wait 1 step");
        Press("Use an AI Agent");
    }

    public void Dispose()
    {
        shelf.Dispose();
        folder.Dispose();
    }

    [Fact]
    public void TheShortIntroIsOfferedOnlyWithAnIntro()
    {
        Assert.Null(shelf.Game.ChosenIntro);
        Assert.False(shelf.Game.Screen.GiveKeyboardTo("Use short intro"));

        Press("Include engine intro");
        Assert.Equal(EngineIntroLength.Full, shelf.Game.ChosenIntro);

        Press("Use short intro");
        Assert.Equal(EngineIntroLength.Short, shelf.Game.ChosenIntro);

        Press("Include engine intro");
        Assert.Null(shelf.Game.ChosenIntro);
        Assert.False(shelf.Game.Screen.GiveKeyboardTo("Use short intro"));
    }

    private void Press(string control)
    {
        Assert.True(shelf.Game.Screen.GiveKeyboardTo(control), $"There is no control '{control}'.");
        shelf.Play("press key enter\nwait 1 step");
    }
}
