// 261230_code
// 261230_documentation
using Shvlchck.Engine;
using Shvlchck.Games.CommonGround.Green;
using Shvlchck.Games.CommonGround.Shared;

namespace Shvlchck.CommonGround.Tests;

/// <summary>The way from the title screen into a corner and back, with the real data and without a window.</summary>
public sealed class CommonGroundGameTests
{
    [Fact]
    public void APauseStopsTheCornerUntilThePlayerGoesOn()
    {
        using HeadlessGame<CommonGroundGame> game = StartGreen();
        game.Play("press swing\nwait 5 steps\npress pause");
        string paused = game.GetState().ToJson();

        game.Play("wait 60 steps");
        Assert.Equal(GameScreen.Paused, game.Game.Flow.Screen);
        Assert.Equal(paused, game.GetState().ToJson());

        ICorner before = game.Game.Corner!;
        game.Play("press pause\nwait 10 steps");
        Assert.Same(before, game.Game.Corner);
        Assert.NotEqual(paused, game.GetState().ToJson());
    }

    [Fact]
    public void ACornerCanBeginAgainAndBeLeft()
    {
        using HeadlessGame<CommonGroundGame> game = StartGreen();
        ICorner before = game.Game.Corner!;
        game.Play("press more\nwait 1 step\npress pause\npress menu-down\npress menu-select\nwait 1 step");
        Assert.NotSame(before, game.Game.Corner);
        Assert.Equal("normal", Assert.IsType<GreenCorner>(game.Game.Corner).Field.Choice.Difficulty);

        // The last line is the title screen.
        game.Play("press pause\npress menu-up\npress menu-select\nwait 1 step");
        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);
        Assert.Null(game.Game.Corner);
    }

    [Fact]
    public void ThePagesLeadBackToThePauseMenu()
    {
        using HeadlessGame<CommonGroundGame> game = StartGreen();

        // How to play is the third line of the pause menu, and the settings are the fourth one.
        game.Play("press pause\npress menu-down\npress menu-down\npress menu-select\nwait 2 steps");
        Assert.Equal(GameScreen.Manual, game.Game.Flow.Screen);
        game.Play("press menu-back\nwait 1 step");
        Assert.Equal(GameScreen.Paused, game.Game.Flow.Screen);

        game.Play("press menu-down\npress menu-select\nwait 2 steps");
        Assert.Equal(GameScreen.Settings, game.Game.Flow.Screen);
        game.Play("press menu-back\nwait 1 step\npress pause\nwait 1 step");
        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
    }

    [Fact]
    public void TheMenusAreSilentWhileThePlayerReadsTheManual()
    {
        using HeadlessGame<CommonGroundGame> game = HeadlessGame.Start(start => new CommonGroundGame(start));

        // How to play is the fourth line from the bottom of the title screen.
        game.Play("press menu-up\npress menu-up\npress menu-up\npress menu-up\npress menu-select\nwait 2 steps");
        Assert.Equal(GameScreen.Manual, game.Game.Flow.Screen);

        // The line that opened the manual made its sound once, and must not make it again in each step.
        int soundsBefore = game.PlayedSounds.Count(sound => !sound.IsMusic);
        game.Play("wait 120 steps\npress menu-back\nwait 60 steps");
        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);
        Assert.Equal((5, 5), (soundsBefore, game.PlayedSounds.Count(sound => !sound.IsMusic)));
    }

    private static HeadlessGame<CommonGroundGame> StartGreen()
    {
        return HeadlessGame.Start(start => new CommonGroundGame(start, CornerList.Find("green")));
    }
}
