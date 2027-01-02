// 270101_code
// 270101_documentation
namespace Shvlchck.Grids;

/// <summary>What a side knows about a tile.</summary>
/// <typeparam name="TTile">What a tile is like, which the game decides.</typeparam>
/// <param name="Sight">How well the side knows the tile.</param>
/// <param name="Tile">What it was like when the side last saw it. For a hidden tile it is always <c>default</c>, so it says nothing.</param>
public readonly record struct SeenTile<TTile>(TileKnowledge Sight, TTile Tile)
    where TTile : struct, IEquatable<TTile>;
