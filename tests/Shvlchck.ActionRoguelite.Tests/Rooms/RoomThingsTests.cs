// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.TileMaps;

namespace Shvlchck.ActionRoguelite.Tests.Rooms;

/// <summary>What only makes a room look lived in must never be in the way of playing.</summary>
public sealed class RoomThingsTests
{
    [Fact]
    public void NothingBlocksAWayOrHidesWhatARoomPromises()
    {
        int count = 0;

        ForEachRoomInEachTunnel((room, tunnel) =>
        {
            TileMap map = room.CreateMap();

            foreach (PlacedThing placed in RoomThings.Place(room, tunnel))
            {
                for (int column = placed.FirstColumn; column < placed.FirstColumn + placed.Thing.CountTiles(); column++)
                {
                    count++;
                    string what = $"{placed.Thing.Model} in {room.Name} at {column}, {placed.Row}";
                    Assert.True(map.GetShape(column, placed.Row) == TileShape.Solid, $"{what} stands where she walks.");
                    Assert.False(IsHole(map, tunnel, column, placed.Row), $"{what} stands in a hole.");
                    Assert.False(room.Exits.Any(exit => exit.Row == placed.Row && column >= exit.Left - 1 && column <= exit.Left + exit.Width), $"{what} is at a door.");
                    Assert.False(room.SoftWalls.Any(mark => (mark.Column, mark.Row) == (column, placed.Row)), $"{what} is at a wall that breaks.");
                }
            }
        });

        Assert.True(count > 200, $"There are only {count} tiles with things in all rooms.");
    }

    /// <summary>A thing on a wall may only hide more wall, because somebody could stand behind it.</summary>
    [Fact]
    public void BehindAThingOnAWallNobodyCanStand()
    {
        ForEachRoomInEachTunnel((room, tunnel) =>
        {
            TileMap map = room.CreateMap();

            foreach (PlacedThing placed in RoomThings.Place(room, tunnel).Where(placed => placed.IsOnWall))
            {
                Assert.True(
                    placed.Row == map.Rows - 1 || map.GetShape(placed.FirstColumn, placed.Row + 1) == TileShape.Solid,
                    $"{placed.Thing.Model} in {room.Name} can hide somebody.");
            }
        });
    }

    [Fact]
    public void TheSameRoomAlwaysHasTheSameThings()
    {
        using GameData data = TestRoom.OpenGame();
        TunnelLook tunnel = RoomLookFile.Load(data).Tunnels["sunken-cellar"];
        Room room = TestRoom.Load(data);

        Assert.Equal(RoomThings.Place(room, tunnel), RoomThings.Place(room, tunnel));
        Assert.NotEqual(RoomThings.Place(room, tunnel), RoomThings.Place(room.Mirror(), tunnel));
    }

    /// <summary>Two tiles are free beside each other, so the wide thing fits there and nowhere else.</summary>
    [Fact]
    public void AWideThingNeedsAllItsTiles()
    {
        TileShape[,] shapes = new TileShape[7, 3];

        for (int column = 0; column < 7; column++)
        {
            shapes[column, 2] = TileShape.Solid;
        }

        WallThing shelf = new() { Model = "shelf", At = WallThingPlace.BackWall, TilesWide = 2, Share = 1f };

        IReadOnlyList<PlacedThing> placed = WallThings.Place(
            new TileMap(shapes), new HashSet<(int, int)>(), new HashSet<(int, int)> { (0, 2), (1, 2), (4, 2), (5, 2), (6, 2) }, [shelf], chance: 1);

        PlacedThing only = Assert.Single(placed);
        Assert.Equal((new Vector2(3f, 2f), false), (only.Place, only.IsOnWall));
    }

    private static void ForEachRoomInEachTunnel(Action<Room, TunnelLook> check)
    {
        using GameData data = TestRoom.OpenGame();
        RoomLookFile look = RoomLookFile.Load(data);

        foreach (Room room in TestRoom.LoadTunnels(data).Rooms)
        {
            foreach (TunnelLook tunnel in look.Tunnels.Values)
            {
                check(room, tunnel);
                check(room.Mirror(), tunnel);
            }
        }
    }

    private static bool IsHole(TileMap map, TunnelLook tunnel, int column, int row)
    {
        return map.Marks.Any(
            mark => (mark.Column, mark.Row) == (column, row) && tunnel.Look.Kinds.TryGetValue(mark.Name, out RoomKind? kind) && kind.Hole is not null);
    }
}
