// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Says where the cells of one layer of a <see cref="GroundMemory"/> are. Layers of the same area can have cells of different sizes.</summary>
/// <param name="area">The square of the memory.</param>
/// <param name="cellsPerTile">How many cells a tile has along one side.</param>
internal sealed class MemoryGrid(MemoryArea area, int cellsPerTile)
{
    public MemoryArea Area => area;

    public int CellsPerTile => cellsPerTile;

    public int CellsPerSide { get; } = area.TilesPerSide * cellsPerTile;

    public float CellSize { get; } = area.TileSize / cellsPerTile;

    /// <summary>Gives the number of the cell of the world in which a place is, along one direction.</summary>
    public int FindCell(float place)
    {
        return (int)MathF.Floor(place / CellSize);
    }

    /// <summary>Gives the cells that a box touches. Those that the square does not cover are left out.</summary>
    public CellArea FindCells(Vector2 low, Vector2 high)
    {
        int firstColumn = area.FirstColumn * cellsPerTile;
        int firstRow = area.FirstRow * cellsPerTile;
        return new CellArea(
            Math.Max(FindCell(low.X), firstColumn),
            Math.Max(FindCell(low.Y), firstRow),
            Math.Min(FindCell(high.X), firstColumn + CellsPerSide - 1),
            Math.Min(FindCell(high.Y), firstRow + CellsPerSide - 1));
    }

    /// <summary>Gives the X and Z of the middle of a cell of the world.</summary>
    public Vector2 FindMiddle(int column, int row)
    {
        return new Vector2(column + 0.5f, row + 0.5f) * CellSize;
    }

    /// <summary>Gives the room of a cell of the world and that of its tile. Returns false when the square does not cover it.</summary>
    public bool TryFind(int column, int row, out int index, out int tile)
    {
        int tileColumn = FloorDivide(column);
        int tileRow = FloorDivide(row);
        tile = area.FindTile(tileColumn, tileRow);
        index = (MemoryArea.Wrap(row, CellsPerSide) * CellsPerSide) + MemoryArea.Wrap(column, CellsPerSide);
        return area.HasTile(tileColumn, tileRow);
    }

    /// <summary>Gives the room of the first cell in a row of a tile. The others of that row follow it.</summary>
    public int FindRowOfTile(int tile, int row)
    {
        int tileColumn = tile % area.TilesPerSide;
        int tileRow = tile / area.TilesPerSide;
        return (((tileRow * cellsPerTile) + row) * CellsPerSide) + (tileColumn * cellsPerTile);
    }

    private int FloorDivide(int cell)
    {
        return (cell - MemoryArea.Wrap(cell, cellsPerTile)) / cellsPerTile;
    }
}

/// <summary>Cells of the world from the first to the last one. It is empty when the last one comes before the first.</summary>
internal readonly record struct CellArea(int FirstColumn, int FirstRow, int LastColumn, int LastRow);
