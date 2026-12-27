// 261227_code
// 261227_documentation
namespace Shvlchck.Grids;

/// <summary>A tile of a map, by its column and row. It may also be outside the map.</summary>
/// <param name="Column">The column, counted from 0 at the left.</param>
/// <param name="Row">The row, counted from 0 at the bottom.</param>
public readonly record struct GridPlace(int Column, int Row)
{
    /// <summary>Gets the tile next to this one.</summary>
    /// <param name="direction">On which side.</param>
    /// <returns>The other tile. It can be outside the map.</returns>
    public GridPlace Next(GridDirection direction)
    {
        return direction switch
        {
            GridDirection.Right => this with { Column = Column + 1 },
            GridDirection.Left => this with { Column = Column - 1 },
            GridDirection.Up => this with { Row = Row + 1 },
            GridDirection.Down => this with { Row = Row - 1 },
            _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, "There are four directions."),
        };
    }

    /// <summary>Counts the steps to another tile when nothing is in the way. Nobody goes diagonally.</summary>
    /// <param name="other">The other tile.</param>
    /// <returns>The number of steps, which is 0 for the same tile.</returns>
    public int GetStepsTo(GridPlace other)
    {
        return Math.Abs(other.Column - Column) + Math.Abs(other.Row - Row);
    }

    /// <summary>Writes the column and the row, such as <c>3,5</c>.</summary>
    /// <returns>The text.</returns>
    public override string ToString()
    {
        return $"{Column},{Row}";
    }
}
