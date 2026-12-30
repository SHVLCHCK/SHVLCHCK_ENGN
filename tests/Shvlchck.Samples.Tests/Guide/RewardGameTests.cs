// 261229_code
// 261229_documentation
using Shvlchck.Engine;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about rewards, with a recipe that is copied from the library into a new game.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class RewardGameTests : IDisposable
{
    private readonly GuideGameData folder = new(
        "reward-game",
        ("effects/rewards-and-signs/coin.json", "effects/coin.json"),
        ("sounds/pick-up.wav", "sounds/pick-up.wav"),
        ("sounds/coin-count.wav", "sounds/coin-count.wav"));
    private readonly HeadlessGame<RewardGame> game;

    public RewardGameTests()
    {
        game = HeadlessGame.Start(start => new RewardGame(start), data: folder.Data);
    }

    public void Dispose()
    {
        game.Dispose();
        folder.Dispose();
    }

    [Fact]
    public void ACoinIsCountedAndSoundsWhenItIsCollected()
    {
        game.Play("press collect\nwait 120 steps");

        Assert.Equal(1, game.Game.Coins);
        Assert.Equal(["sounds/pick-up.wav", "sounds/coin-count.wav"], game.PlayedSounds.Select(sound => sound.File));
    }

    [Fact]
    public void TheLateBarFollowsTheHealthAfterAHit()
    {
        game.Play("press hurt\nwait 2 steps");

        Assert.Equal(80, game.Game.Health);
        Assert.True(game.Game.LateHealth > 90f);

        game.Play("wait 200 steps");

        Assert.Equal(80f, game.Game.LateHealth, 0.1f);
    }
}
