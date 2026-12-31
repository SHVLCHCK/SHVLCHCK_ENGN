// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.ActionRoguelite.Rooms;

/// <summary>What stands or lies at one tile of a room.</summary>
/// <param name="Height">How high its upper side is. 0 is the ground, and a hole with corners is below it.</param>
/// <param name="Top">The picture of its upper side.</param>
/// <param name="Sides">The picture of its sides.</param>
/// <param name="Hole">The hole, or null.</param>
/// <param name="Patch">The patch of other ground, or null.</param>
/// <param name="Mark">The mark that made it different, or null.</param>
internal readonly record struct RoomTile(float Height, string Top, string Sides, RoomHole? Hole, RoomPatch? Patch, string? Mark)
{
    /// <summary>Whether it stands on the ground, such as a wall or a pillar.</summary>
    public bool IsHigh => Height > 0f;

    /// <summary>Whether it is part of a hole that is round and so does not fill its tiles.</summary>
    public bool IsRoundHole => Hole?.RoundRim is not null;
}

/// <summary>Finds out from a map what every tile of a room is.</summary>
internal sealed class RoomTiles
{
    private readonly RoomTile[,] tiles;
    private readonly RoomTile outside;

    /// <param name="map">The map, seen from above. The viewer is below its first row.</param>
    /// <param name="look">How rooms look.</param>
    public RoomTiles(TileMap map, RoomLook look)
    {
        Columns = map.Columns;
        Rows = map.Rows;
        outside = new RoomTile(0f, look.Pictures.Ground, look.Pictures.Sides, null, null, null);
        tiles = new RoomTile[Columns, Rows];
        Dictionary<(int Column, int Row), TileMark> marks = FindMarks(map, look);

        for (int column = 0; column < Columns; column++)
        {
            int frontWalls = CountFrontWalls(map, marks, column);

            for (int row = 0; row < Rows; row++)
            {
                bool isSolid = map.GetShape(column, row) == TileShape.Solid;
                RoomTile plain = isSolid
                    ? new RoomTile(row < frontWalls ? look.FrontWallHeight : look.WallHeight, look.Pictures.Top, look.Pictures.Sides, null, null, null)
                    : outside;
                tiles[column, row] = marks.TryGetValue((column, row), out TileMark? mark) ? Change(plain, mark.Name, look.Kinds[mark.Name]) : plain;
            }
        }
    }

    public int Columns { get; }

    public int Rows { get; }

    /// <summary>Gives a tile. Outside of the map there is only level ground, which nobody sees.</summary>
    public RoomTile Get(int column, int row)
    {
        return Contains(column, row) ? tiles[column, row] : outside;
    }

    public bool Contains(int column, int row)
    {
        return column >= 0 && column < Columns && row >= 0 && row < Rows;
    }

    /// <summary>Finds how far it is to the nearest wall, pillar or other high thing.</summary>
    /// <param name="place">A place in the map.</param>
    /// <returns>The distance in tiles. It is at most 1, because nothing farther away is looked at.</returns>
    public float FindDistanceToWall(Vector2 place)
    {
        int column = (int)MathF.Floor(place.X);
        int row = (int)MathF.Floor(place.Y);
        float nearest = 1f;

        for (int nearRow = row - 1; nearRow <= row + 1; nearRow++)
        {
            for (int nearColumn = column - 1; nearColumn <= column + 1; nearColumn++)
            {
                if (Get(nearColumn, nearRow).IsHigh)
                {
                    Vector2 corner = new(nearColumn, nearRow);
                    nearest = MathF.Min(nearest, Vector2.Distance(place, Vector2.Clamp(place, corner, corner + Vector2.One)));
                }
            }
        }

        return nearest;
    }

    private static Dictionary<(int Column, int Row), TileMark> FindMarks(TileMap map, RoomLook look)
    {
        return map.Marks.Where(mark => look.Kinds.ContainsKey(mark.Name)).ToDictionary(mark => (mark.Column, mark.Row));
    }

    /// <summary>
    /// Counts the walls at the lower end of a column that would hide the room behind them. When the whole column is a wall, there is nothing
    /// to hide.
    /// </summary>
    private static int CountFrontWalls(TileMap map, Dictionary<(int Column, int Row), TileMark> marks, int column)
    {
        int count = 0;

        while (count < map.Rows && map.GetShape(column, count) == TileShape.Solid && !marks.ContainsKey((column, count)))
        {
            count++;
        }

        return count < map.Rows ? count : 0;
    }

    private RoomTile Change(RoomTile plain, string mark, RoomKind kind)
    {
        // Around a hole there is ground, also when the map says that nobody can go there.
        string top = kind.Hole is null ? plain.Top : outside.Top;

        // The shape of a round hole is laid into level ground, so only one with corners changes the height of its tiles.
        float height = kind.Hole is RoomHole hole ? hole.RoundRim is null ? -hole.Depth : 0f : kind.Height ?? plain.Height;
        return new RoomTile(height, kind.Top ?? top, kind.Sides ?? plain.Sides, kind.Hole, kind.Patch, mark);
    }
}
