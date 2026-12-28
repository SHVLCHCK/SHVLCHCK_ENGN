// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about a thing that follows a goal with its place, its turn and its size.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class CoinGameTests
{
    [Fact]
    public void TheCoinJumpsOverAndCanBeCalledBack()
    {
        using GameData data = GuideTests.OpenStarterData();
        using HeadlessGame<CoinGame> game = HeadlessGame.Start(_ => new CoinGame(), data: data);

        game.Play("press menu-select\nwait 8 steps");
        Assert.InRange(game.Game.Coin.Value.Position.X, -3.9f, 3f);
        Assert.True(game.Game.Coin.Value.Position.Y > 0.3f);
        Assert.False(game.Game.Coin.IsAtGoal);

        game.Play("press menu-select\nwait 120 steps");
        Assert.True(game.Game.Coin.IsAtGoal);
        Assert.Equal(-4f, game.Game.Coin.Value.Position.X, 0.02f);

        game.Play("press menu-select\nwait 120 steps");
        Assert.Equal((4f, 1.5f), (MathF.Round(game.Game.Coin.Value.Position.X, 1), MathF.Round(game.Game.Coin.Value.Scale, 1)));
        Assert.Equal(-1f, Vector3.Transform(Vector3.UnitY, game.Game.Coin.Value.Rotation).Y, 0.001f);
    }
}
