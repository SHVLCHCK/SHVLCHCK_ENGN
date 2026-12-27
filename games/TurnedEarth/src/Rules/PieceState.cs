// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;

namespace Shvlchck.Games.TurnedEarth.Rules;

/// <summary>What changes about somebody during a battle.</summary>
/// <param name="Place">Where they stand, or where they stood last when they are out.</param>
/// <param name="PlaceBefore">Where they stood before they went in this turn. It is the same as the place while they have not gone.</param>
/// <param name="Hearts">How many hearts they have left. Whoever has none is out.</param>
/// <param name="HasGone">True when they have gone somewhere in this turn.</param>
/// <param name="IsFinished">True when they can do nothing more in this turn.</param>
internal readonly record struct PieceState(GridPlace Place, GridPlace PlaceBefore, int Hearts, bool HasGone, bool IsFinished)
{
    public bool IsOut => Hearts == 0;
}
