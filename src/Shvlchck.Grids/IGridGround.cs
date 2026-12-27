// 261227_code
// 261227_documentation
namespace Shvlchck.Grids;

/// <summary>What <see cref="GridWays"/> has to know about a map. Make it a struct, so that asking it makes no garbage.</summary>
public interface IGridGround
{
    /// <summary>Says how many steps it takes to enter a tile.</summary>
    /// <param name="tile">A tile of the map, never one outside it.</param>
    /// <returns>The steps, or <see cref="GridWays.Closed"/> when it cannot be entered.</returns>
    int GetSteps(GridPlace tile);

    /// <summary>
    /// Says whether nobody goes on from a tile in the same turn once they have entered it, such as mud. Whoever begins there can go on.
    /// </summary>
    /// <param name="tile">A tile of the map, never one outside it.</param>
    /// <returns>True when the way ends there. Most games always return false.</returns>
    bool EndsWay(GridPlace tile);
}
