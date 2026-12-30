// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Engine;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about waves and what floats on them.</summary>
public sealed class SeaGameTests : IDisposable
{
    private readonly GuideGameData folder = new("sea-game", ("effects/water/gentle-sea.json", "effects/gentle-sea.json"));

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheCrateSplashesOnceAndThenFollowsTheWaves()
    {
        using HeadlessGame<SeaGame> game = HeadlessGame.Start(start => new SeaGame(start), data: folder.Data);
        game.Play("wait 60 steps");
        Assert.Equal(1, game.Game.SplashCount);
        game.Play("wait 400 steps");

        for (int moment = 0; moment < 30; moment++)
        {
            game.Play("wait 20 steps");
            Assert.InRange(game.Game.CratePlace.Y - game.Game.WaterAtCrate, -0.35f, 0.35f);
        }
    }

    [Fact]
    public void AButtonDropsTheCrateAgain()
    {
        using HeadlessGame<SeaGame> game = HeadlessGame.Start(start => new SeaGame(start), data: folder.Data);
        game.Play("wait 200 steps\npress drop\nwait 1 step");
        Assert.True(game.Game.CratePlace.Y > 2.5f);
        Vector3 above = game.Game.CratePlace;

        game.Play("wait 120 steps");
        Assert.True(game.Game.CratePlace.Y < above.Y - 1f);
    }
}
