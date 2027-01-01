// 270101_code
// 270101_documentation
namespace Shvlchck.Grids;

/// <summary>
/// What a <see cref="SideView{TTile, TPiece}"/> has to know about a game: what hides something, what the tiles are like, and who is there.
/// It is the whole truth, also what a side may not know. Make it a struct, so that asking it makes no garbage.
/// </summary>
/// <typeparam name="TTile">What a tile is like, such as its ground and whether a door there is open.</typeparam>
/// <typeparam name="TPiece">What a side may know about somebody, such as their kind and their health.</typeparam>
public interface ISightWorld<TTile, TPiece> : IGridCover
    where TTile : struct, IEquatable<TTile>
    where TPiece : struct, IEquatable<TPiece>
{
    /// <summary>Gets how many pieces there are, also those that are not on the map now.</summary>
    int PieceCount { get; }

    /// <summary>Says what a tile is like now. A side remembers it as it was when it last saw the tile.</summary>
    /// <param name="tile">A tile of the map.</param>
    /// <returns>What can be seen there, without who stands on it.</returns>
    TTile GetTile(GridPlace tile);

    /// <summary>Says where somebody is and how far they see.</summary>
    /// <param name="piece">Their number, from 0.</param>
    /// <returns>Where they are.</returns>
    SightPiece GetPiece(int piece);

    /// <summary>Says what a side may know about somebody whom it sees.</summary>
    /// <param name="piece">Their number.</param>
    /// <param name="side">The side that looks. Leave out what it cannot see on somebody of another side, such as what they carry.</param>
    /// <returns>What it may know.</returns>
    TPiece Describe(int piece, int side);
}
