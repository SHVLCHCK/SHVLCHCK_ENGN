// 261231_code
// 261231_documentation
using Shvlchck.Traps;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.MapRooms;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.ActionRoguelite;

/// <summary>Says which walls of a room of this game have to stay empty, and chooses what stands and hangs around at the others.</summary>
internal static class RoomThings
{
    /// <summary>Places the things of a room. A mirrored room has others, because it should not look like the same room.</summary>
    /// <param name="room">The room.</param>
    /// <param name="look">How its tunnel looks.</param>
    public static IReadOnlyList<PlacedWallThing> Place(Room room, TunnelLook look)
    {
        // With all ways closed, every exit is a wall, and all of them stay empty.
        TileMap map = room.CreateMapForShapes(ways: 0);
        OpenHoles(map, look.Look);
        HashSet<(int Column, int Row)> pillars =
            [.. map.Marks.Where(mark => look.Look.Kinds.TryGetValue(mark.Name, out RoomKind? kind) && kind.Height is not null).Select(mark => (mark.Column, mark.Row))];
        return WallThings.Place(map, pillars, FindKeptFree(room, map), look.Things, FindChance(room));
    }

    /// <summary>Holes are solid, so that nobody walks into them, but nothing can stand on them.</summary>
    private static void OpenHoles(TileMap map, RoomLook look)
    {
        foreach (TileMark mark in map.Marks.Where(mark => look.Kinds.TryGetValue(mark.Name, out RoomKind? kind) && kind.Hole is not null))
        {
            map.SetShape(mark.Column, mark.Row, TileShape.Empty);
        }
    }

    /// <summary>
    /// Doors with their signs, torches, and what a room promises have to be seen at once, and a wall that breaks must not look like a wall with things on it.
    /// </summary>
    private static HashSet<(int Column, int Row)> FindKeptFree(Room room, TileMap map)
    {
        HashSet<(int Column, int Row)> free = [];

        foreach (RoomExit exit in room.Exits)
        {
            for (int column = exit.Left - 1; column <= exit.Left + exit.Width; column++)
            {
                free.Add((column, exit.Row));
            }
        }

        foreach (Torch torch in room.Torches.Where(torch => torch.AwayFromWall.Y < 0f))
        {
            free.Add(((int)torch.Place.X, (int)torch.Place.Y));
        }

        foreach (TileMark mark in room.SoftWalls.Concat(map.Marks.Where(mark => RoomKinds.PromisedMarks.Contains(mark.Name))))
        {
            for (int column = mark.Column - 1; column <= mark.Column + 1; column++)
            {
                free.Add((column, mark.Row));
                free.Add((column, mark.Row + 1));
            }
        }

        return free;
    }

    private static int FindChance(Room room)
    {
        // The hash of a text in .NET is different at each start.
        int chance = room.IsMirrored ? 1 : 0;

        foreach (char letter in room.Name)
        {
            chance = unchecked((chance * 31) + letter);
        }

        return chance;
    }
}
