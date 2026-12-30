// 261230_code
// 261230_documentation
using Shvlchck.Editors.Shelf;
using Shvlchck.Engine;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Shelf.Tests;

/// <summary>The boxes for the engine's intro, which the page offers only once games can play it.</summary>
public sealed class IntroChoiceTests : IDisposable
{
    private readonly TemporaryFolder folder = new();
    private readonly HeadlessGame<ShelfProgram> shelf;

    public IntroChoiceTests()
    {
        ShelfServices services = new(
            new FakePrograms(), _ => true, Path.TrimEndingDirectorySeparator(SavedSchema.FindRepository()), folder.FullPath)
        {
            OffersEngineIntro = true,
        };
        shelf = HeadlessGame.Start(start => new ShelfProgram(start, services));
        shelf.Play("wait 1 step");
        Press("Make it with an AI agent");
    }

    public void Dispose()
    {
        shelf.Dispose();
        folder.Dispose();
    }

    [Fact]
    public void TheShortIntroIsOfferedOnlyWithAnIntro()
    {
        Assert.False(shelf.Game.Screen.GiveKeyboardTo("Use short intro"));

        Press("Include engine intro");
        Assert.Equal(EngineIntro.Full, shelf.Game.ChosenIntro);

        Press("Use short intro");
        Assert.Equal(EngineIntro.Short, shelf.Game.ChosenIntro);

        Press("Include engine intro");
        Assert.Equal(EngineIntro.None, shelf.Game.ChosenIntro);
        Assert.False(shelf.Game.Screen.GiveKeyboardTo("Use short intro"));
    }

    [Theory]
    [InlineData("None", "")]
    [InlineData("Full", "media/EngineIntroVideo/SHVLCHCK_ENGN-Intro-Full.mp4")]
    [InlineData("Short", "media/EngineIntroVideo/SHVLCHCK_ENGN-Intro-Short.mp4")]
    public void EachIntroHasItsVideo(string intro, string path)
    {
        Assert.Equal(path, EngineIntroVideos.FindPath(Enum.Parse<EngineIntro>(intro)));
    }

    private void Press(string control)
    {
        Assert.True(shelf.Game.Screen.GiveKeyboardTo(control), $"There is no control '{control}'.");
        shelf.Play("press key enter\nwait 1 step");
    }
}
