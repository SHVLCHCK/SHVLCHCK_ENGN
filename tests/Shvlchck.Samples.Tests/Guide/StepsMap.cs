// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Grids;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A map of tiles. The file begins with its top row, and the engine counts rows from the bottom.</summary>
internal sealed class StepsMap
{
    private readonly IReadOnlyList<string> rows;

    public StepsMap(IReadOnlyList<string> rows)
    {
        if (rows.Count == 0 || rows.Any(row => row.Length != rows[0].Length) || rows.Sum(row => row.Count(tile => tile == '@')) != 1)
        {
            throw new ShvlchckException("STEPS1", $"{StepsFile.FileName}: all rows must be equally long, and '@' must be there once.");
        }

        this.rows = rows;
        Start = ListTiles().First(tile => this[tile] == '@');
    }

    public int Columns => rows[0].Length;

    public int Rows => rows.Count;

    public GridPlace Start { get; }

    public char this[GridPlace tile] => rows[Rows - 1 - tile.Row][tile.Column];

    public bool Contains(GridPlace tile)
    {
        return tile.Column >= 0 && tile.Column < Columns && tile.Row >= 0 && tile.Row < Rows;
    }

    public IEnumerable<GridPlace> ListTiles()
    {
        return Enumerable.Range(0, Columns * Rows).Select(index => new GridPlace(index % Columns, index / Columns));
    }
}

/// <summary>What it takes to walk over the map.</summary>
internal readonly struct StepsGround(StepsMap map) : IGridGround
{
    public int GetSteps(GridPlace tile)
    {
        return map[tile] switch
        {
            '#' => GridWays.Closed,
            'm' => 2,
            _ => 1,
        };
    }

    public bool EndsWay(GridPlace tile)
    {
        return false;
    }
}

/// <summary>What nobody can look past.</summary>
internal readonly struct StepsCover(StepsMap map) : IGridCover
{
    public bool Contains(GridPlace tile)
    {
        return map.Contains(tile);
    }

    public bool Hides(GridPlace tile)
    {
        return map[tile] == '#';
    }
}
