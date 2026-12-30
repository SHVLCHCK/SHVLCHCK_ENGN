// 261230_code
// 261230_documentation
using Shvlchck.TileMaps;

namespace Shvlchck.Tests.Shared;

/// <summary>Makes a map with marks from a drawing, such as for a test of chests and doors.</summary>
internal static class MarkedMaps
{
    /// <summary>
    /// Reads rows from the top to the bottom. <c>#</c> is solid, <c>.</c> is empty, and every other sign is the mark that
    /// <paramref name="marks"/> has for it, on an empty tile.
    /// </summary>
    public static TileMap Read(IReadOnlyDictionary<char, string> marks, params string[] rows)
    {
        TileShape[,] shapes = new TileShape[rows[0].Length, rows.Length];
        List<TileMark> found = [];

        for (int index = 0; index < rows.Length; index++)
        {
            int row = rows.Length - 1 - index;

            for (int column = 0; column < rows[index].Length; column++)
            {
                char sign = rows[index][column];
                shapes[column, row] = sign == '#' ? TileShape.Solid : TileShape.Empty;

                if (sign is not '#' and not '.')
                {
                    found.Add(new TileMark(marks[sign], column, row));
                }
            }
        }

        return new TileMap(shapes, found) { IsSolidAboveAndBelow = true };
    }
}
