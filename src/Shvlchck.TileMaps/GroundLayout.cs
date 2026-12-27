// 261227_code
// 261227_documentation
namespace Shvlchck.TileMaps;

/// <summary>
/// Finds where each ground ends, so that pictures of quarters of tiles fit together at every edge. It asks the tiles anew each time, so
/// ground that changes in the middle of a game has the right edges at once. It makes no garbage and draws nothing.
/// </summary>
/// <param name="tiles">The tiles of the game.</param>
public sealed class GroundLayout(IGroundTiles tiles)
{
    private readonly IGroundTiles tiles = tiles ?? throw new ArgumentNullException(nameof(tiles));

    /// <summary>Gives the ground that lies on a tile.</summary>
    /// <param name="column">The column. It can be outside.</param>
    /// <param name="row">The row. It can be outside.</param>
    /// <returns>The name of the ground, or null for the usual one and outside.</returns>
    public string? GetGround(int column, int row)
    {
        bool isInside = column >= 0 && column < tiles.Columns && row >= 0 && row < tiles.Rows;
        return isInside ? tiles.GetGround(column, row) : null;
    }

    /// <summary>Says whether a wall shows at a tile, as the game says it.</summary>
    /// <param name="column">The column. It can be outside.</param>
    /// <param name="row">The row. It can be outside.</param>
    /// <returns>True for a wall.</returns>
    public bool IsWall(int column, int row)
    {
        return tiles.IsWall(column, row);
    }

    /// <summary>
    /// Finds the edges of a ground in a quarter of a tile. A ground goes on below a wall and past the edge of the map, so it has no edge
    /// there.
    /// </summary>
    /// <param name="ground">The name of the ground.</param>
    /// <param name="column">The column of the tile.</param>
    /// <param name="row">The row of the tile.</param>
    /// <param name="quarter">The quarter of the tile.</param>
    /// <returns>The edges, which say which pattern to draw.</returns>
    public QuarterCase FindCaseOfGround(string ground, int column, int row, TileQuarter quarter)
    {
        return TileQuarter.FindCase(
            GoesOn(ground, column + quarter.Side, row),
            GoesOn(ground, column, row + quarter.End),
            GoesOn(ground, column + quarter.Side, row + quarter.End));
    }

    /// <summary>Finds the edges of the upper side of a wall in a quarter of a tile.</summary>
    /// <param name="column">The column of the tile.</param>
    /// <param name="row">The row of the tile.</param>
    /// <param name="quarter">The quarter of the tile.</param>
    /// <returns>The edges, which say which pattern to draw.</returns>
    public QuarterCase FindCaseOfWall(int column, int row, TileQuarter quarter)
    {
        return TileQuarter.FindCase(
            IsWall(column + quarter.Side, row),
            IsWall(column, row + quarter.End),
            IsWall(column + quarter.Side, row + quarter.End));
    }

    private bool GoesOn(string ground, int column, int row)
    {
        int nearestColumn = Math.Clamp(column, 0, tiles.Columns - 1);
        int nearestRow = Math.Clamp(row, 0, tiles.Rows - 1);
        return tiles.IsWall(column, row) || tiles.GetGround(nearestColumn, nearestRow) == ground;
    }
}
