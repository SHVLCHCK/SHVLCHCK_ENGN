// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;

namespace Shvlchck.Games.TurnedEarth.Rules;

/// <summary>Somebody who takes part in a battle, and where they begin.</summary>
/// <param name="Name">The name for the player. No two in a battle have the same.</param>
/// <param name="Kind">What they can do.</param>
/// <param name="Side">Who they belong to.</param>
/// <param name="Start">Where they stand at first. For somebody larger than a tile, this is the lower left one.</param>
internal sealed record BattlePiece(string Name, PieceKind Kind, Side Side, GridPlace Start)
{
    public GridArea StartArea => new(Start, Kind.Size);
}
