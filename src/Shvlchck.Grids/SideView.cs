// 270101_code
// 270101_documentation
namespace Shvlchck.Grids;

/// <summary>
/// A game on a grid as one side knows it: what it sees now, what it remembers, and nothing else. Whoever draws for a player or plans for the
/// computer gets this and never the game itself, so no secret can get out by mistake.
/// </summary>
/// <remarks>
/// Call <see cref="Look"/> after each change, also after each step of somebody who walks. It makes no garbage once everybody has been in
/// sight, and neither do <see cref="CopyFrom"/> and <see cref="IsSameAs"/>, so a planner can keep one in each situation that it imagines.
/// </remarks>
/// <typeparam name="TTile">What a tile is like, which the game decides.</typeparam>
/// <typeparam name="TPiece">What a side may know about somebody, which the game decides.</typeparam>
public sealed class SideView<TTile, TPiece>
    where TTile : struct, IEquatable<TTile>
    where TPiece : struct, IEquatable<TPiece>
{
    private readonly SeenTile<TTile>[] tiles;

    /// <summary>Room to work in. It says nothing between two looks.</summary>
    private readonly bool[] seenNow;

    private SeenPiece<TPiece>[] pieces = [];
    private int pieceCount;

    /// <summary>Makes the view of a side that has not seen anything yet.</summary>
    /// <param name="side">The side, by the number that <see cref="SightPiece.Side"/> uses.</param>
    /// <param name="columns">How many tiles the map is wide.</param>
    /// <param name="rows">How many tiles the map is high.</param>
    public SideView(int side, int columns, int rows)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(columns);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rows);
        Side = side;
        Columns = columns;
        Rows = rows;
        tiles = new SeenTile<TTile>[columns * rows];
        seenNow = new bool[columns * rows];
    }

    /// <summary>Gets the side whose view it is.</summary>
    public int Side { get; }

    /// <summary>Gets how many tiles the map is wide.</summary>
    public int Columns { get; }

    /// <summary>Gets how many tiles the map is high.</summary>
    public int Rows { get; }

    /// <summary>Gets or sets whether the side sees the whole map, such as for a game without hidden areas. It counts from the next look on.</summary>
    public bool SeesEverything { get; set; }

    /// <summary>
    /// Gets everybody who is here and whom the side knows about now: all of its own, those of whom everybody knows, and the others of whom it
    /// sees at least one tile. Do not keep them, because they change with the next look.
    /// </summary>
    public ReadOnlySpan<SeenPiece<TPiece>> Pieces => pieces.AsSpan(0, pieceCount);

    /// <summary>Lets everybody of the side look around, and remembers what they see.</summary>
    /// <typeparam name="TWorld">The struct of the game that knows everything.</typeparam>
    /// <param name="world">The game as it is now. The view does not keep it.</param>
    /// <returns>
    /// True when the side sees a tile that it did not see just before. A game can stop somebody there who walks into the unknown.
    /// </returns>
    public bool Look<TWorld>(TWorld world)
        where TWorld : ISightWorld<TTile, TPiece>
    {
        MarkWhatIsSeen(world);
        bool hasUncovered = false;

        for (int index = 0; index < tiles.Length; index++)
        {
            if (seenNow[index])
            {
                hasUncovered |= tiles[index].Sight != TileKnowledge.Seen;
                tiles[index] = new SeenTile<TTile>(TileKnowledge.Seen, world.GetTile(new GridPlace(index % Columns, index / Columns)));
            }
            else if (tiles[index].Sight == TileKnowledge.Seen)
            {
                tiles[index] = tiles[index] with { Sight = TileKnowledge.Remembered };
            }
        }

        ListPieces(world);
        return hasUncovered;
    }

    /// <summary>Says whether a tile is on the map.</summary>
    /// <param name="tile">Any tile.</param>
    public bool Contains(GridPlace tile)
    {
        return tile.Column >= 0 && tile.Column < Columns && tile.Row >= 0 && tile.Row < Rows;
    }

    /// <summary>Gets what the side knows about a tile.</summary>
    /// <param name="tile">A tile of the map.</param>
    /// <returns>What it knows. For a tile that it never saw, that is nothing.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the tile is not on the map.</exception>
    public SeenTile<TTile> GetTile(GridPlace tile)
    {
        return tiles[GetIndex(tile)];
    }

    /// <summary>Says whether the side sees at least one tile of an area now.</summary>
    /// <param name="area">The area. Tiles outside the map are never seen.</param>
    public bool Sees(GridArea area)
    {
        for (int index = 0; index < area.TileCount; index++)
        {
            GridPlace tile = area.GetTile(index);

            if (Contains(tile) && tiles[GetIndex(tile)].Sight == TileKnowledge.Seen)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds who stands on a tile, as far as the side knows.</summary>
    /// <param name="tile">Any tile.</param>
    /// <returns>Who stands there, or null. For a tile that the side does not see, null means that it does not know.</returns>
    public SeenPiece<TPiece>? FindPieceAt(GridPlace tile)
    {
        for (int index = 0; index < pieceCount; index++)
        {
            if (pieces[index].Area.Contains(tile))
            {
                return pieces[index];
            }
        }

        return null;
    }

    /// <summary>Finds somebody by their number.</summary>
    /// <param name="number">Their number in the game.</param>
    /// <returns>The piece, or null when the side does not know about them now.</returns>
    public SeenPiece<TPiece>? FindPiece(int number)
    {
        for (int index = 0; index < pieceCount; index++)
        {
            if (pieces[index].Number == number)
            {
                return pieces[index];
            }
        }

        return null;
    }

    /// <summary>
    /// Lets the side know a tile that it does not see now, such as from a saved game or from a map that it found. A tile that it sees stays as
    /// it is.
    /// </summary>
    /// <param name="tile">A tile of the map.</param>
    /// <param name="remembered">What the side remembers of it.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the tile is not on the map.</exception>
    public void Remember(GridPlace tile, TTile remembered)
    {
        ref SeenTile<TTile> known = ref tiles[GetIndex(tile)];

        if (known.Sight != TileKnowledge.Seen)
        {
            known = new SeenTile<TTile>(TileKnowledge.Remembered, remembered);
        }
    }

    /// <summary>Forgets everything, such as for a new game.</summary>
    public void Clear()
    {
        Array.Clear(tiles);
        pieceCount = 0;
    }

    /// <summary>Becomes the same as another view of the same side, for a planner that tries something out.</summary>
    /// <param name="other">The other view.</param>
    /// <exception cref="ArgumentException">Thrown when it belongs to another side or to a map of another size.</exception>
    public void CopyFrom(SideView<TTile, TPiece> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (other.Side != Side || other.Columns != Columns || other.Rows != Rows)
        {
            throw new ArgumentException(
                $"That is the view of side {other.Side} on a map of {other.Columns} x {other.Rows} tiles, and this one of side {Side} on {Columns} x {Rows}.",
                nameof(other));
        }

        other.tiles.AsSpan().CopyTo(tiles);
        MakeRoom(other.pieceCount);
        other.Pieces.CopyTo(pieces);
        pieceCount = other.pieceCount;
        SeesEverything = other.SeesEverything;
    }

    /// <summary>Says whether two views say the same. Then the side cannot tell the two situations apart.</summary>
    /// <param name="other">The other view.</param>
    public bool IsSameAs(SideView<TTile, TPiece> other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Side == other.Side
            && Columns == other.Columns
            && tiles.AsSpan().SequenceEqual(other.tiles)
            && Pieces.SequenceEqual(other.Pieces);
    }

    private void MarkWhatIsSeen<TWorld>(TWorld world)
        where TWorld : ISightWorld<TTile, TPiece>
    {
        Array.Fill(seenNow, SeesEverything);

        for (int number = 0; number < world.PieceCount && !SeesEverything; number++)
        {
            SightPiece piece = world.GetPiece(number);

            if (piece.Side == Side && piece.IsHere)
            {
                GridSight.MarkSeen(world, piece.Area, piece.Distance, Columns, seenNow);
            }
        }
    }

    private void ListPieces<TWorld>(TWorld world)
        where TWorld : ISightWorld<TTile, TPiece>
    {
        pieceCount = 0;

        for (int number = 0; number < world.PieceCount; number++)
        {
            SightPiece piece = world.GetPiece(number);

            if (piece.IsHere && (piece.Side == Side || piece.IsKnownToAll || Sees(piece.Area)))
            {
                MakeRoom(pieceCount + 1);
                pieces[pieceCount++] = new SeenPiece<TPiece>(number, piece.Side, piece.Area, world.Describe(number, Side));
            }
        }
    }

    private void MakeRoom(int count)
    {
        if (count > pieces.Length)
        {
            Array.Resize(ref pieces, Math.Max(count, 2 * pieces.Length));
        }
    }

    private int GetIndex(GridPlace tile)
    {
        return Contains(tile)
            ? (tile.Row * Columns) + tile.Column
            : throw new ArgumentOutOfRangeException(nameof(tile), tile, $"The map has {Columns} columns and {Rows} rows, counted from 0.");
    }
}
