// 261227_code
// 261227_documentation
namespace Shvlchck.Games.TurnedEarth.Grid;

/// <summary>
/// What <see cref="GridSight"/> and <see cref="GridLine"/> have to know about a map. Make it a struct, so that asking it makes no
/// garbage.
/// </summary>
internal interface IGridView
{
    bool Contains(GridPlace tile);

    /// <summary>Says whether nobody can look past a tile. The tile itself can be seen.</summary>
    /// <param name="tile">A tile of the map, never one outside it.</param>
    bool Hides(GridPlace tile);
}
