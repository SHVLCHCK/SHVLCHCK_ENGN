// 270101_code
// 270101_documentation
namespace Shvlchck.Grids;

/// <summary>Somebody whom a side knows about.</summary>
/// <typeparam name="TPiece">What the side knows about somebody, which the game decides.</typeparam>
/// <param name="Number">Their number in the game.</param>
/// <param name="Side">The side to which they belong.</param>
/// <param name="Area">The tiles on which they stand.</param>
/// <param name="What">What the game says about them.</param>
public readonly record struct SeenPiece<TPiece>(int Number, int Side, GridArea Area, TPiece What)
    where TPiece : struct, IEquatable<TPiece>;
