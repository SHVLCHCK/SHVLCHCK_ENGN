// 270101_code
// 270101_documentation
// Only with the times.
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Blank;
using Shvlchck.Games.Blank.BestTimes;
using Shvlchck.Games.Blank.Shared;

namespace Shvlchck.Blank.Tests;

public sealed class BestTimesTests
{
    [Fact]
    public void TheClockStopsAndTheTimeIsOnThePage()
    {
        using HeadlessGame<BlankGame> game = SpaceGames.Start("play");
        game.Play("wait 119 steps\npress use\nwait 60 steps");
        Assert.Contains("\"isClockRunning\": false", game.GetState().ToJson());
        Assert.Contains("best", game.Game.Space!.HelpText);

        game.Play("press use\nwait 300 steps\npress use\nwait 1 step");
        Assert.DoesNotContain("best", game.Game.Space.HelpText);

        game.Play("press pause\npress menu-up\npress menu-select\npress menu-down\npress menu-select\nwait 1 step");
        _ = game.Get<BestTimesSpace>();
        Assert.Contains("\"results\": 2", game.GetState().ToJson());
    }

    [Fact]
    public void ThePageLeadsBackToTheTitleScreen()
    {
        using HeadlessGame<BlankGame> game = SpaceGames.Start("best-times");
        game.Play("press menu-back\nwait 1 step");
        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);
        Assert.Null(game.Game.Space);
    }
}
