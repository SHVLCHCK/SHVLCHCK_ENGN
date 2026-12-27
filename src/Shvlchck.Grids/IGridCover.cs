// 261227_code
// 261227_documentation
namespace Shvlchck.Grids;

/// <summary>
/// What <see cref="GridSight"/> and <see cref="GridLine"/> have to know about a map: what nobody can look past. Make it a struct, so
/// that asking it makes no garbage.
/// </summary>
public interface IGridCover
{
    /// <summary>Says whether a tile is in the map.</summary>
    /// <param name="tile">Any tile.</param>
    /// <returns>True when it is.</returns>
    bool Contains(GridPlace tile);

    /// <summary>Says whether a tile hides what is behind it, such as a wall. The tile itself can be seen.</summary>
    /// <param name="tile">A tile of the map, never one outside it.</param>
    /// <returns>True when nobody can look past it.</returns>
    bool Hides(GridPlace tile);
}
