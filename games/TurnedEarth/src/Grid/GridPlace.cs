// 261227_code
// 261227_documentation
namespace Shvlchck.Games.TurnedEarth.Grid;

/// <summary>A tile of a map. It is also the place of something larger, which is then its lower left tile.</summary>
/// <param name="Column">The column, counted from 0 at the left.</param>
/// <param name="Row">The row, counted from 0 at the bottom.</param>
internal readonly record struct GridPlace(int Column, int Row)
{
    /// <summary>Gives the tile next to this one.</summary>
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

    /// <summary>Counts the steps to another tile when nothing is in the way.</summary>
    public int GetStepsTo(GridPlace other)
    {
        return Math.Abs(other.Column - Column) + Math.Abs(other.Row - Row);
    }

    public override string ToString()
    {
        return $"{Column},{Row}";
    }
}
