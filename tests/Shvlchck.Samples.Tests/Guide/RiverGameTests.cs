// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about rivers.</summary>
public sealed class RiverGameTests : IDisposable
{
    private readonly GuideGameData folder = new(
        "sea-game", ("effects/water/quiet-river.json", "effects/quiet-river.json"), ("effects/water/waterfall.json", "effects/waterfall.json"), ("sounds/waterfall.wav", "sounds/waterfall.wav"));

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheWaterFlowsToTheViewerAndIsLowerBelowTheFall()
    {
        using HeadlessGame<RiverGame> game = HeadlessGame.Start(start => new RiverGame(start), data: folder.Data);
        game.Play("wait 30 steps");
        WaterPoint above = game.Game.FindWater(new Vector2(0f, -7f))!.Value;
        WaterPoint below = game.Game.FindWater(new Vector2(0f, -1f))!.Value;

        Assert.InRange(above.Height - below.Height, 1.6f, 1.9f);
        Assert.True(above.Velocity.Z > 0.2f && below.Velocity.Z > 0.2f);
        Assert.Null(game.Game.FindWater(new Vector2(9f, -5f)));
    }
}
