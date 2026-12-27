// 261227_code
// 261227_documentation
namespace Shvlchck.Games.TurnedEarth.Grid;

/// <summary>What <see cref="GridWays"/> has to know about a map. Make it a struct, so that asking it makes no garbage.</summary>
internal interface IGridGround
{
    /// <summary>Says how many steps it takes to enter a tile.</summary>
    /// <param name="tile">A tile of the map, never one outside it.</param>
    /// <returns>The steps, or <see cref="GridWays.Closed"/> when it cannot be entered.</returns>
    int GetSteps(GridPlace tile);

    /// <summary>Says whether nobody goes on from a tile once they have entered it. Whoever begins there can go on.</summary>
    /// <param name="tile">A tile of the map, never one outside it.</param>
    bool EndsWay(GridPlace tile);
}
