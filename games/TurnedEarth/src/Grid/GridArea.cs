// 261227_code
// 261227_documentation
namespace Shvlchck.Games.TurnedEarth.Grid;

/// <summary>The square of tiles that something stands on.</summary>
/// <param name="Place">Its lower left tile.</param>
/// <param name="Size">How many tiles it is wide and high.</param>
internal readonly record struct GridArea(GridPlace Place, int Size)
{
    public int TileCount => Size * Size;

    /// <summary>How many tiles share an edge with it.</summary>
    public int BesideCount => 4 * Size;

    private int LastColumn => Place.Column + Size - 1;

    private int LastRow => Place.Row + Size - 1;

    /// <summary>Gives one of its tiles.</summary>
    /// <param name="index">From 0 to one less than <see cref="TileCount"/>.</param>
    public GridPlace GetTile(int index)
    {
        return new GridPlace(Place.Column + (index % Size), Place.Row + (index / Size));
    }

    /// <summary>Gives one of the tiles that share an edge with it. They can be outside the map.</summary>
    /// <param name="index">From 0 to one less than <see cref="BesideCount"/>.</param>
    public GridPlace GetBeside(int index)
    {
        return GetBeside((GridDirection)(index / Size), index % Size);
    }

    /// <summary>Gives one of the tiles right beside one of its sides.</summary>
    /// <param name="side">The side.</param>
    /// <param name="index">From 0 to one less than <see cref="Size"/>.</param>
    public GridPlace GetBeside(GridDirection side, int index)
    {
        return side switch
        {
            GridDirection.Right => new GridPlace(LastColumn + 1, Place.Row + index),
            GridDirection.Left => new GridPlace(Place.Column - 1, Place.Row + index),
            GridDirection.Up => new GridPlace(Place.Column + index, LastRow + 1),
            GridDirection.Down => new GridPlace(Place.Column + index, Place.Row - 1),
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "There are four sides."),
        };
    }

    /// <summary>Gives the area one tile farther in a direction.</summary>
    public GridArea Next(GridDirection direction)
    {
        return this with { Place = Place.Next(direction) };
    }

    /// <summary>Gives the area some tiles farther in a direction.</summary>
    public GridArea Move(GridDirection direction, int steps)
    {
        GridPlace one = default(GridPlace).Next(direction);
        return this with { Place = new GridPlace(Place.Column + (one.Column * steps), Place.Row + (one.Row * steps)) };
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
        return FindStraightWayTo(other) is { Gap: 0 } way ? way.Direction : null;
    }

    /// <summary>Finds the direction in which this area would run into another one.</summary>
    /// <returns>
    /// The direction and how many tiles are between them, or null when no straight way leads there or they share a tile.
    /// </returns>
    public (GridDirection Direction, int Gap)? FindStraightWayTo(GridArea other)
    {
        bool sharesRows = other.Place.Row <= LastRow && other.LastRow >= Place.Row;
        bool sharesColumns = other.Place.Column <= LastColumn && other.LastColumn >= Place.Column;

        if (sharesRows == sharesColumns)
        {
            return null;
        }

        if (sharesRows)
        {
            return other.Place.Column > LastColumn
                ? (GridDirection.Right, other.Place.Column - LastColumn - 1)
                : (GridDirection.Left, Place.Column - other.LastColumn - 1);
        }

        return other.Place.Row > LastRow
            ? (GridDirection.Up, other.Place.Row - LastRow - 1)
            : (GridDirection.Down, Place.Row - other.LastRow - 1);
    }
}
