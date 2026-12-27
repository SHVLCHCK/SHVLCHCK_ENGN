// 261227_code
// 261227_documentation
namespace Shvlchck.Games.TurnedEarth.Grid;

/// <summary>The square of tiles that something stands on.</summary>
/// <param name="Place">Its lower left tile.</param>
/// <param name="Size">How many tiles it is wide and high.</param>
internal readonly record struct GridArea(GridPlace Place, int Size)
{
    public int TileCount => Size * Size;

    private int LastColumn => Place.Column + Size - 1;

    private int LastRow => Place.Row + Size - 1;

    /// <summary>Gives one of its tiles.</summary>
    /// <param name="index">From 0 to one less than <see cref="TileCount"/>.</param>
    public GridPlace GetTile(int index)
    {
        return new GridPlace(Place.Column + (index % Size), Place.Row + (index / Size));
    }

    public bool Contains(GridPlace tile)
    {
        return tile.Column >= Place.Column && tile.Column <= LastColumn && tile.Row >= Place.Row && tile.Row <= LastRow;
    }

    /// <summary>
    /// Says on which side of this area another one lies, when a tile of one is right beside a tile of the other.
    /// </summary>
    /// <returns>The side, or null when they touch only at a corner, share a tile or are apart.</returns>
    public GridDirection? FindSideOf(GridArea other)
    {
        bool sharesRows = other.Place.Row <= LastRow && other.LastRow >= Place.Row;
        bool sharesColumns = other.Place.Column <= LastColumn && other.LastColumn >= Place.Column;

        if (sharesRows && other.Place.Column == LastColumn + 1)
        {
            return GridDirection.Right;
        }

        if (sharesRows && other.LastColumn == Place.Column - 1)
        {
            return GridDirection.Left;
        }

        if (sharesColumns && other.Place.Row == LastRow + 1)
        {
            return GridDirection.Up;
        }

        return sharesColumns && other.LastRow == Place.Row - 1 ? GridDirection.Down : null;
    }
}
