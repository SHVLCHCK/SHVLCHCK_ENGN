// 261229_code
// 261229_documentation
using Shvlchck.Engine;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about things that break and pictures that change.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class BreakGameTests : IDisposable
{
    private readonly GuideGameData folder = new("break-game");
    private readonly HeadlessGame<BreakGame> game;

    public BreakGameTests()
    {
        game = HeadlessGame.Start(start => new BreakGame(start), data: folder.Data);
    }

    public void Dispose()
    {
        game.Dispose();
        folder.Dispose();
    }

    [Fact]
    public void APotIsGoneAtOnceAndComesBackWhenTheGameWantsIt()
    {
        game.Play("press hit\nwait 2 steps");
        Assert.True(game.Game.IsPotBroken);

        game.Play("wait 200 steps");
        Assert.True(game.Game.IsPotBroken);

        game.Play("press restore\nwait 2 steps");
        Assert.False(game.Game.IsPotBroken);
    }

    [Fact]
    public void ALetterIsGoneOnlyWhenItHasBurned()
    {
        game.Play("press burn\nwait 60 steps");
        Assert.False(game.Game.IsLetterBurned);

        game.Play("wait 80 steps");
        Assert.True(game.Game.IsLetterBurned);
    }

    /// <summary>The game goes on at once, and only the picture takes its time.</summary>
    [Fact]
    public void AChangeEndsOnTheNewPicture()
    {
        game.Play("press cave\nwait 30 steps");
        Assert.True(game.Game.IsInCave);
        Assert.False(game.Game.IsChangeOver);

        game.Play("wait 100 steps");
        Assert.True(game.Game.IsChangeOver);
    }

    [Fact]
    public void EveryLookIsSeen()
    {
        byte[] still = TakePicture("wait 40 steps");

        Assert.NotEqual(still, TakePicture("press hit\nwait 39 steps"));
        Assert.NotEqual(still, TakePicture("press danger\nwait 39 steps"));
        Assert.NotEqual(still, TakePicture("press cave\nwait 39 steps"));
        Assert.NotEqual(still, TakePicture("wait 41 steps")); // The lamp of the ghost moves.
    }

    private static byte[] TakePicture(string script)
    {
        using GuideGameData ownFolder = new("break-game");
        using HeadlessGame<BreakGame> played = HeadlessGame.Start(start => new BreakGame(start), canTakeScreenshots: true, data: ownFolder.Data);
        played.Play(script);
        return played.TakeScreenshot().ToPng();
    }
}
