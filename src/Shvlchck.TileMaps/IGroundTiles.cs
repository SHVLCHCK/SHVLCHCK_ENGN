// 261227_code
// 261227_documentation
namespace Shvlchck.TileMaps;

/// <summary>What a <see cref="GroundLayout"/> must know about the tiles of a game. The game implements it.</summary>
public interface IGroundTiles
{
    /// <summary>Gets how many tiles there are beside each other, at least 1.</summary>
    int Columns { get; }

    /// <summary>Gets how many tiles there are above each other, at least 1.</summary>
    int Rows { get; }

    /// <summary>Gives the ground that lies on a tile, or null when it shows only what is everywhere below.</summary>
    /// <param name="column">The column, from 0 to below <see cref="Columns"/>.</param>
    /// <param name="row">The row, from 0 for the lowest one to below <see cref="Rows"/>.</param>
    /// <returns>The name of the ground.</returns>
    string? GetGround(int column, int row);

    /// <summary>Says whether a wall shows at a tile. This is also asked for tiles outside.</summary>
    /// <param name="column">The column, which can be below 0 or too large.</param>
    /// <param name="row">The row, which can be below 0 or too large.</param>
    /// <returns>True for a wall.</returns>
    bool IsWall(int column, int row);
}
