// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Levels.RoomsIn3d;

namespace Shvlchck.Spaces.Tests.Levels;

/// <summary>Walks through the room in 3D, with the real data.</summary>
public sealed class RoomsIn3dTests
{
    private const string Name = "levels/rooms-in-3d";

    [Fact]
    public void TheRoomAndTheMapAreTheSamePlace()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        RoomSpace space = game.Get<RoomSpace>();
        string inRoom = space.TopText;
        Vector2 feet = space.Player.Feet;
        game.Play("press use");

        Assert.True(space.IsFlat);
        Assert.Equal(feet, space.Player.Feet);
        Assert.NotEqual(inRoom, space.TopText);
    }

    /// <summary>The table is two tiles below the player, and the map has an empty tile there.</summary>
    [Fact]
    public void ATableStopsThePlayer()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        RoomSpace space = game.Get<RoomSpace>();
        float start = space.Player.Feet.Y;
        game.Play("hold move-down for 120 steps");
        Assert.InRange(space.Player.Feet.Y, start - 3f, start - 0.5f);
    }
}
