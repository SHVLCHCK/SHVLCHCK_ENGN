// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.ActionRoguelite.Rooms;

/// <summary>Lets left and right of a map change sides, so that one drawing gives two rooms.</summary>
internal static class MapMirror
{
    /// <summary>Makes the mirrored map, with all of its marks.</summary>
    /// <param name="map">A map seen from above, which has no slopes.</param>
    public static TileMap Mirror(TileMap map)
    {
        TileShape[,] shapes = new TileShape[map.Columns, map.Rows];

        for (int column = 0; column < map.Columns; column++)
        {
            for (int row = 0; row < map.Rows; row++)
            {
                shapes[map.Columns - 1 - column, row] = map.GetShape(column, row);
            }
        }

        return new TileMap(shapes, [.. map.Marks.Select(mark => mark with { Column = map.Columns - 1 - mark.Column })])
        {
            IsSolidAboveAndBelow = map.IsSolidAboveAndBelow,
        };
    }

    /// <summary>Finds where a place of a map is in the mirrored one.</summary>
    /// <param name="place">The place, in tiles.</param>
    /// <param name="columns">How many columns the map has.</param>
    public static Vector2 Mirror(Vector2 place, int columns)
    {
        return place with { X = columns - place.X };
    }
}
