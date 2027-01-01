// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Moving.FromAbove;

namespace Shvlchck.Spaces.Tests.Moving;

/// <summary>Walks around with the real data.</summary>
public sealed class FromAboveTests
{
    [Fact]
    public void ThePlayerWalksAndIsSlowerWithTheKeyForIt()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("moving/from-above");
        FromAboveSpace space = game.Get<FromAboveSpace>();
        float start = space.Player.Feet.X;
        game.Play("hold move-right for 30 steps");
        float fast = space.Player.Feet.X - start;
        game.Play("wait 30 steps");
        start = space.Player.Feet.X;
        game.Play("hold move-right and walk-slowly for 30 steps");

        Assert.True(fast > 1f);
        Assert.InRange(space.Player.Feet.X - start, 0.1f, fast * 0.7f);
    }

    [Fact]
    public void WallsStopThePlayer()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("moving/from-above");
        FromAboveSpace space = game.Get<FromAboveSpace>();
        game.Play("hold move-down for 300 steps");

        Assert.Equal(1f, space.Player.Feet.Y);
        Assert.True(space.Player.IsFree);
    }

    [Fact]
    public void TheFollowerFindsItsWayAroundTheWalls()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("moving/from-above");
        FromAboveSpace space = game.Get<FromAboveSpace>();

        // To the left and through the gap into the upper rooms.
        game.PlayUntil("hold move-left for 1 step", () => space.Player.Feet.X <= 7.6f);
        game.Play("hold move-up for 120 steps");
        Assert.True(space.Player.Feet.Y > 8f, $"{space.Player.Feet}");
        game.Play("wait 300 steps");

        Assert.InRange(Vector2.Distance(space.Player.Feet, space.Follower.Feet), 0f, 2f);
    }
}
