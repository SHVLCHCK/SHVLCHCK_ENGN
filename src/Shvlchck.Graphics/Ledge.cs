// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics;

/// <summary>A piece of level ground in a flat view, on which rain splashes and snow lies. Give it to <see cref="FlatWeather.SetLedges"/>.</summary>
/// <param name="Left">Where it begins, along X.</param>
/// <param name="Right">Where it ends.</param>
/// <param name="Height">How high its top is.</param>
public readonly record struct Ledge(float Left, float Right, float Height)
{
    /// <summary>Gets how far down it is solid, in units of the world. 0 is a thin board. Nothing falls in the ground.</summary>
    public float Thickness { get; init; }

    /// <summary>Finds the tops of all solid tiles. Tiles beside each other become one ledge.</summary>
    /// <param name="columns">How many tiles the level has from left to right.</param>
    /// <param name="rows">How many it has from its lowest row to its highest.</param>
    /// <param name="isSolid">Says for a column and a row whether the tile there is solid. Row 0 is the lowest.</param>
    /// <param name="left">Where the first column begins, along X.</param>
    /// <param name="bottom">How high the lowest row begins.</param>
    /// <param name="tileSize">How wide and high a tile is.</param>
    /// <returns>The ledges, from the lowest row to the highest.</returns>
    /// <exception cref="ArgumentException">Thrown when a number is below 0 or not an ordinary one.</exception>
    public static IReadOnlyList<Ledge> FindInTiles(
        int columns, int rows, Func<int, int, bool> isSolid, float left = 0f, float bottom = 0f, float tileSize = 1f)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(columns);
        ArgumentOutOfRangeException.ThrowIfNegative(rows);
        ArgumentNullException.ThrowIfNull(isSolid);
        NumberCheck.ThrowIfNotFinite(left, nameof(left));
        NumberCheck.ThrowIfNotFinite(bottom, nameof(bottom));
        NumberCheck.ThrowIfNotAboveZero(tileSize, nameof(tileSize));
        List<Ledge> found = [];

        for (int row = 0; row < rows; row++)
        {
            int first = -1;

            for (int column = 0; column <= columns; column++)
            {
                bool isTop = column < columns && isSolid(column, row) && (row == rows - 1 || !isSolid(column, row + 1));

                if (isTop && first < 0)
                {
                    first = column;
                }
                else if (!isTop && first >= 0)
                {
                    found.Add(new Ledge(left + (first * tileSize), left + (column * tileSize), bottom + ((row + 1) * tileSize)) { Thickness = tileSize });
                    first = -1;
                }
            }
        }

        return found;
    }

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotFinite(Left, nameof(Left));
        NumberCheck.ThrowIfNotFinite(Right, nameof(Right));
        NumberCheck.ThrowIfNotFinite(Height, nameof(Height));
        NumberCheck.ThrowIfBelowZero(Thickness, nameof(Thickness));

        if (Right < Left)
        {
            throw new ArgumentException($"The ledge goes from {Left} to {Right}, but its right end must not be to the left of its left one.", nameof(Right));
        }
    }
}
