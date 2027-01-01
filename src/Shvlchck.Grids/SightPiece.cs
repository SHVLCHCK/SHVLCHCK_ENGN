// 270101_code
// 270101_documentation
namespace Shvlchck.Grids;

/// <summary>Where somebody is and how far they see, as a <see cref="SideView{TTile, TPiece}"/> has to know it.</summary>
/// <param name="Side">The side to which they belong. Any number will do.</param>
/// <param name="Area">The tiles on which they stand.</param>
/// <param name="Distance">How many tiles far they see, from 0 to <see cref="GridSight.MostDistance"/>.</param>
public readonly record struct SightPiece(int Side, GridArea Area, int Distance)
{
    /// <summary>Gets whether they are on the map now. Somebody who is not sees nothing, and no side sees them.</summary>
    public bool IsHere { get; init; } = true;

    /// <summary>Gets whether every side always knows where they are, such as somebody so loud that nobody can miss them.</summary>
    public bool IsKnownToAll { get; init; }
}
