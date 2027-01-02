// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Levels.MapsFromTiles;

namespace Shvlchck.Spaces.Tests.Levels;

/// <summary>Changes the map while the game runs, with the real data.</summary>
public sealed class MapsFromTilesTests
{
    private const string Name = "levels/maps-from-tiles";

    [Fact]
    public void AWallCanBeBuiltAndStopsThePlayer()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        TilesSpace space = game.Get<TilesSpace>();
        game.Play("hold move-up for 2 steps\nwait 20 steps");
        (int column, int row) = space.Goal;
        Assert.False(space.IsWall(column, row));
        game.Play("press use");
        Assert.True(space.IsWall(column, row));
        game.AssertPlayed("sounds/placeholder_open.wav");

        game.Play("hold move-up for 60 steps");
        Assert.True(space.Player.Feet.Y < row);

        game.Play("press use\nhold move-up for 60 steps");
        Assert.False(space.IsWall(column, row));
        Assert.True(space.Player.Feet.Y > row);
    }

    /// <summary>A wall on top of the player would hold them forever.</summary>
    [Theory]
    [InlineData("move-up")]
    [InlineData("move-down")]
    [InlineData("move-left")]
    [InlineData("move-right")]
    public void NobodyIsStuckInAWallOfTheirOwn(string direction)
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        TilesSpace space = game.Get<TilesSpace>();

        for (int place = 0; place < 8; place++)
        {
            game.Play($"hold {direction} for 3 steps\nwait 10 steps\npress use");
            Vector2 feet = space.Player.Feet;
            game.Play("hold move-left for 2 steps\nhold move-right for 4 steps\nhold move-down for 2 steps\nhold move-up for 4 steps");
            Assert.NotEqual(feet, space.Player.Feet);
            game.Play("press use");
        }
    }

    [Fact]
    public void WaterStopsThePlayerAndNobodyBuildsOnIt()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        TilesSpace space = game.Get<TilesSpace>();
        game.WalkTo(() => space.Player.Feet, new Vector2(7.5f, 8.2f), within: 0.3f);
        game.Play("hold move-left for 60 steps");

        Assert.Equal("water", space.GetGround(space.Goal.Column, space.Goal.Row));
        Assert.True(space.Player.Feet.X > space.Goal.Column + 1);
        Assert.False(space.CanBuild);
        game.Play("press use");
        Assert.Equal("water", space.GetGround(space.Goal.Column, space.Goal.Row));
    }
}
