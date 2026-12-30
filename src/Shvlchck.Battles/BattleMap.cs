// 261230_code
// 261230_documentation
using Shvlchck.Grids;

namespace Shvlchck.Battles;

/// <summary>The ground of a battle, which never changes.</summary>
internal sealed class BattleMap
{
    private readonly BattleTile[] tiles;

    /// <summary>What it costs to enter each tile, or <see cref="GridWays.Closed"/>.</summary>
    private readonly int[] steps;
    private readonly bool[] stopsThrows;

    /// <param name="file">A battle whose drawing was checked.</param>
    public BattleMap(BattleFile file)
    {
        Columns = file.Rows[0].Length;
        Rows = file.Rows.Count;
        tiles = new BattleTile[Columns * Rows];

        for (int index = 0; index < tiles.Length; index++)
        {
            (int column, int row) = (index % Columns, index / Columns);
            tiles[index] = file.Legend[file.Rows[Rows - 1 - row][column].ToString()];
        }

        steps = [.. tiles.Select(tile => tile.IsClosed == true ? GridWays.Closed : tile.Steps ?? 1)];
        stopsThrows = [.. tiles.Select(tile => tile.StopsThrows == true)];
    }

    public int Columns { get; }

    public int Rows { get; }

    public int TileCount => tiles.Length;

    public bool Contains(GridPlace tile)
    {
        return tile.Column >= 0 && tile.Column < Columns && tile.Row >= 0 && tile.Row < Rows;
    }

    public int GetIndex(GridPlace tile)
    {
        return (tile.Row * Columns) + tile.Column;
    }

    public BattleTile GetTile(GridPlace tile)
    {
        return tiles[GetIndex(tile)];
    }

    /// <summary>Says what it costs to enter a tile of the map, or <see cref="GridWays.Closed"/>.</summary>
    public int GetSteps(GridPlace tile)
    {
        return steps[GetIndex(tile)];
    }

    /// <summary>Says whether nothing gets through a tile of the map.</summary>
    public bool StopsThrows(GridPlace tile)
    {
        return stopsThrows[GetIndex(tile)];
    }

    /// <summary>Says whether nobody can stand on a tile. That is also so outside the map.</summary>
    public bool IsClosed(GridPlace tile)
    {
        return !Contains(tile) || steps[GetIndex(tile)] < 0;
    }

    /// <summary>Says whether every tile of an area is open ground, whoever stands there.</summary>
    public bool HasRoom(GridArea area)
    {
        for (int index = 0; index < area.TileCount; index++)
        {
            if (IsClosed(area.GetTile(index)))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Lists all tiles in reading order: from the top to the bottom, and each row from the left to the right.</summary>
    public IEnumerable<(GridPlace Place, BattleTile Tile)> ListTiles()
    {
        for (int row = Rows - 1; row >= 0; row--)
        {
            for (int column = 0; column < Columns; column++)
            {
                GridPlace place = new(column, row);
                yield return (place, GetTile(place));
            }
        }
    }

    /// <summary>Finds the tiles with a mark, in reading order.</summary>
    public IReadOnlyList<GridPlace> FindMarks(string mark)
    {
        return [.. ListTiles().Where(tile => tile.Tile.Mark == mark).Select(tile => tile.Place)];
    }
}

/// <summary>What stops a throw on the map.</summary>
internal readonly struct ThrowCover(BattleMap map) : IGridCover
{
    public bool Contains(GridPlace tile)
    {
        return map.Contains(tile);
    }

    public bool Hides(GridPlace tile)
    {
        return map.StopsThrows(tile);
    }
}
