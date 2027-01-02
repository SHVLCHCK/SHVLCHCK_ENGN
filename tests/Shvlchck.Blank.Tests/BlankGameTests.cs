// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Blank;
using Shvlchck.Games.Blank.Play;
using Shvlchck.Games.Blank.Shared;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Blank.Tests;

/// <summary>The title screen, the menus and the pages, with the real data and without a window.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class BlankGameTests
{
    [Fact]
    public void TheTitleScreenWaitsUntilThePlayerChoosesPlay()
    {
        using HeadlessGame<BlankGame> game = SpaceGames.Start();
        game.Play("wait 60 steps");
        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);

        game.Play("press menu-select\nwait 1 step");

        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
        _ = game.Get<PlaySpace>();
    }

    [Fact]
    public void ThePauseMenuLeadsBackToTheTitleScreen()
    {
        using HeadlessGame<BlankGame> game = SpaceGames.Start("play");
        game.Play("press pause");
        Assert.Equal(GameScreen.Paused, game.Game.Flow.Screen);

        game.Choose(MenuAction.Title);

        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);
        Assert.Null(game.Game.Space);
    }

    [Theory]
    [InlineData("pause")]
    [InlineData("menu-back")]
    public void TheButtonThatLeavesThePauseMenuGoesOnWithTheGame(string action)
    {
        using HeadlessGame<BlankGame> game = SpaceGames.Start("play");
        game.Play($"press pause\npress {action}");
        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
    }

    [Fact]
    public void APlaceBeginsAgainFromThePauseMenu()
    {
        using HeadlessGame<BlankGame> game = SpaceGames.Start("play");
        ISpace before = game.Game.Space!;
        game.Play("press pause");
        game.Choose(MenuAction.Again);

        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
        Assert.NotSame(before, game.Game.Space);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("play")]
    public void ThePagesLeadBackToTheMenuThatOpenedThem(string? place)
    {
        GameScreen menu = place is null ? GameScreen.Title : GameScreen.Paused;
        using HeadlessGame<BlankGame> game = SpaceGames.Start(place);
        game.Play(place is null ? "wait 1 step" : "press pause");

        game.Choose(MenuAction.Manual);
        Assert.Equal(GameScreen.Manual, game.Game.Flow.Screen);
        game.Play("press menu-back\nwait 1 step");
        Assert.Equal(menu, game.Game.Flow.Screen);

        game.Choose(MenuAction.Settings);
        Assert.Equal(GameScreen.Settings, game.Game.Flow.Screen);
        game.Play("press menu-back\nwait 1 step");
        Assert.Equal(menu, game.Game.Flow.Screen);
    }

    [Fact]
    public void TheTitleScreenCanQuitAndShowTheLicenses()
    {
        using HeadlessGame<BlankGame> game = SpaceGames.Start();
        game.Select(MenuAction.Licenses);
        game.Play("hold menu-select for 1 step");
        Assert.True(game.Game.Flow.AreLicensesRequested);

        game.Play("wait 1 step");
        game.Choose(MenuAction.Quit);
        Assert.True(game.IsClosed);
    }

    [Fact]
    public void AChangedSettingIsStillThereAfterARestart()
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();
        int before;

        using (HeadlessGame<BlankGame> game = SpaceGames.Start(playerFiles: playerFiles))
        {
            before = game.Game.Flow.Settings.Current.EffectsVolume;
            game.Choose(MenuAction.Settings);
            game.Game.Flow.SettingsPage!.Select("effectsVolume");
            game.Play("press menu-left\npress menu-back");
        }

        using HeadlessGame<BlankGame> restarted = SpaceGames.Start(playerFiles: playerFiles);
        Assert.True(restarted.Game.Flow.Settings.Current.EffectsVolume < before);
    }

    [Fact]
    public void EveryMenuAndPageCanBeDrawn()
    {
        _ = SavedPicture.Draw(() =>
        {
            using HeadlessGame<BlankGame> game = SpaceGames.Start(canTakeScreenshots: true);
            SpaceGames.AssertShowsSomething(game.TakeScreenshot());

            foreach (MenuAction page in (ReadOnlySpan<MenuAction>)[MenuAction.Manual, MenuAction.Settings])
            {
                game.Choose(page);
                SpaceGames.AssertShowsSomething(game.TakeScreenshot());
                game.Play("press menu-back\nwait 1 step");
            }

            return game.TakeScreenshot();
        });
    }
}
