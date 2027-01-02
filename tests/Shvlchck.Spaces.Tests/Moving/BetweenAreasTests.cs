// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Moving.BetweenAreas;

namespace Shvlchck.Spaces.Tests.Moving;

/// <summary>Goes from one area to another with the real data.</summary>
public sealed class BetweenAreasTests
{
    [Fact]
    public void AColoredTileLeadsToAnotherAreaAndBack()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("moving/between-areas");
        BetweenAreasSpace space = game.Get<BetweenAreasSpace>();
        string first = space.Area.FileName;
        game.PlayUntil("hold move-right for 1 step", () => space.IsOnTheWay);
        Assert.Equal(first, space.Area.FileName);
        game.PlayUntil("wait 1 step", () => !space.IsOnTheWay);

        Assert.NotEqual(first, space.Area.FileName);
        Assert.Contains("second area", space.TopText);

        // The player stands on the tile that leads back, and stays until they leave it and come again.
        game.Play("wait 60 steps");
        Assert.False(space.IsOnTheWay);
        game.Play("hold move-right for 40 steps");
        game.PlayUntil("hold move-left for 1 step", () => space.IsOnTheWay);
        game.PlayUntil("wait 1 step", () => !space.IsOnTheWay);
        Assert.Equal(first, space.Area.FileName);
    }

    [Fact]
    public void ThePlayerStandsStillOnTheWay()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("moving/between-areas");
        BetweenAreasSpace space = game.Get<BetweenAreasSpace>();
        game.PlayUntil("hold move-right for 1 step", () => space.IsOnTheWay);
        game.Play("hold move-right for 6 steps");
        Vector2 feet = space.Player.Feet;
        game.Play("hold move-left for 5 steps");

        Assert.Equal(feet, space.Player.Feet);
        Assert.Equal(space.Player.PreviousFeet, space.Player.Feet);
    }
}
