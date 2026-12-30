// 261230_code
// 261230_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.CommonGround.Shared;

namespace Shvlchck.CommonGround.Tests;

/// <summary>
/// The way from the title screen into every corner of <see cref="CornerList"/> and back, with the real data and without a window. A new corner is
/// tested without a change here.
/// </summary>
public sealed class CommonGroundGameTests
{
    public static TheoryData<string> Corners => [.. CornerList.All.Select(corner => corner.Name)];

    [Theory]
    [MemberData(nameof(Corners))]
    public void ACornerCanBeStartedAlone(string name)
    {
        using HeadlessGame<CommonGroundGame> game = Start(name);
        game.Play("wait 30 steps");

        Assert.Equal((GameScreen.Playing, name), (game.Game.Flow.Screen, game.Game.Flow.Corner!.Name));
        Assert.Contains($"\"{name}\": {{", game.GetState().ToJson(), StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Corners))]
    public void TheTitleScreenLeadsToEveryCorner(string name)
    {
        using HeadlessGame<CommonGroundGame> game = Start(corner: null);
        ChooseLine(game, CornerList.Find(name)!.Action);
        Assert.Equal(name, game.Game.Flow.Corner?.Name);
    }

    [Theory]
    [MemberData(nameof(Corners))]
    public void APauseStopsTheCornerUntilThePlayerGoesOn(string name)
    {
        using HeadlessGame<CommonGroundGame> game = Start(name);
        game.Play("wait 5 steps\npress pause");
        string paused = game.GetState().ToJson();

        game.Play("wait 60 steps");
        Assert.Equal(GameScreen.Paused, game.Game.Flow.Screen);
        Assert.Equal(paused, game.GetState().ToJson());

        ICorner before = game.Game.Corner!;
        game.Play("press pause\nwait 10 steps");
        Assert.Same(before, game.Game.Corner);
        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
    }

    [Fact]
    public void ACornerCanBeginAgainAndBeLeft()
    {
        using HeadlessGame<CommonGroundGame> game = StartFirst();
        ICorner before = game.Game.Corner!;
        game.Play("press pause\nwait 1 step");
        ChooseLine(game, MenuAction.Again);
        Assert.NotNull(game.Game.Corner);
        Assert.NotSame(before, game.Game.Corner);

        game.Play("press pause\nwait 1 step");
        ChooseLine(game, MenuAction.Title);
        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);
        Assert.Null(game.Game.Corner);
    }

    [Fact]
    public void ThePagesLeadBackToThePauseMenu()
    {
        using HeadlessGame<CommonGroundGame> game = StartFirst();
        game.Play("press pause\nwait 1 step");
        ChooseLine(game, MenuAction.Manual);
        Assert.Equal(GameScreen.Manual, game.Game.Flow.Screen);
        game.Play("press menu-back\nwait 1 step");
        Assert.Equal(GameScreen.Paused, game.Game.Flow.Screen);

        ChooseLine(game, MenuAction.Settings);
        Assert.Equal(GameScreen.Settings, game.Game.Flow.Screen);
        game.Play("press menu-back\nwait 1 step\npress pause\nwait 1 step");
        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
    }

    [Fact]
    public void TheMenusAreSilentWhileThePlayerReadsTheManual()
    {
        using HeadlessGame<CommonGroundGame> game = Start(corner: null);
        ChooseLine(game, MenuAction.Manual);
        Assert.Equal(GameScreen.Manual, game.Game.Flow.Screen);

        // The line that opened the manual made its sound once, and must not make it again in each step.
        int soundsBefore = CountSounds(game);
        Assert.True(soundsBefore > 0);
        game.Play("wait 120 steps\npress menu-back\nwait 60 steps");
        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);
        Assert.Equal(soundsBefore, CountSounds(game));
    }

    [Fact]
    public void TheDataCanBeCopiedTwiceIntoOneFolder()
    {
        using TemporaryFolder folder = new();
        using GameData first = GameFolder.CopyData(folder, "none", (_, _) => { });
        using GameData second = GameFolder.CopyData(folder, "none", (_, _) => { });

        Assert.Contains("game.json", second.FileNames);
    }

    private static int CountSounds(HeadlessGame<CommonGroundGame> game)
    {
        return game.PlayedSounds.Count(sound => !sound.IsMusic);
    }

    private static HeadlessGame<CommonGroundGame> StartFirst()
    {
        return Start(CornerList.All[0].Name);
    }

    private static HeadlessGame<CommonGroundGame> Start(string? corner)
    {
        return HeadlessGame.Start(start => new CommonGroundGame(start, corner is null ? null : CornerList.Find(corner)));
    }

    private static void ChooseLine(HeadlessGame<CommonGroundGame> game, MenuAction action)
    {
        GameFolder.SelectLine(game.Game.Flow, action, () => game.Play("press menu-down"));
        game.Play("press menu-select\nwait 2 steps");
    }
}
