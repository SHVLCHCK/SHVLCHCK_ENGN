// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Rendering;

/// <summary>
/// The square that a <see cref="GroundMemory"/> covers, cut into tiles that are fixed to the world. When the square moves on, each tile that
/// comes in takes the room of one that goes out, so nothing has to be copied.
/// </summary>
internal sealed class MemoryArea
{
    /// <summary>The square never goes farther than this many tiles, so that no number gets too large.</summary>
    private const float Farthest = 1_000_000f;

    /// <summary>Where the square is before its first move, which is away from all tiles.</summary>
    private const int Nowhere = 100_000_000;

    private readonly int[] newTiles;
    private int newTileCount;

    public MemoryArea(int tilesPerSide, float tileSize)
    {
        TilesPerSide = tilesPerSide;
        TileSize = tileSize;
        newTiles = new int[tilesPerSide * tilesPerSide];
    }

    public int TilesPerSide { get; }

    public int TileCount => TilesPerSide * TilesPerSide;

    /// <summary>The first tiles of the world that it covers.</summary>
    public int FirstColumn { get; private set; } = Nowhere;

    public int FirstRow { get; private set; } = Nowhere;

    /// <summary>How wide a tile is in the world.</summary>
    public float TileSize { get; }

    /// <summary>The tiles whose old place went out with the last move.</summary>
    public ReadOnlySpan<int> NewTiles => newTiles.AsSpan(0, newTileCount);

    /// <summary>Puts the square around a place. Returns whether it moved.</summary>
    public bool MoveTo(Vector2 middle)
    {
        int column = FindFirst(middle.X);
        int row = FindFirst(middle.Y);

        if (column == FirstColumn && row == FirstRow)
        {
            return false;
        }

        newTileCount = 0;

        for (int tileRow = row; tileRow < row + TilesPerSide; tileRow++)
        {
            for (int tileColumn = column; tileColumn < column + TilesPerSide; tileColumn++)
            {
                if (!HasTile(tileColumn, tileRow))
                {
                    newTiles[newTileCount++] = FindTile(tileColumn, tileRow);
                }
            }
        }

        FirstColumn = column;
        FirstRow = row;
        return true;
    }

    /// <summary>Whether the square covers a tile of the world.</summary>
    public bool HasTile(int column, int row)
    {
        int fromFirstColumn = column - FirstColumn;
        int fromFirstRow = row - FirstRow;
        return fromFirstColumn >= 0 && fromFirstColumn < TilesPerSide && fromFirstRow >= 0 && fromFirstRow < TilesPerSide;
    }

    /// <summary>Gives the room of a tile of the world.</summary>
    public int FindTile(int column, int row)
    {
        return (Wrap(row, TilesPerSide) * TilesPerSide) + Wrap(column, TilesPerSide);
    }

    /// <summary>Gives what is left of a number after taking away all whole rounds, which is never below 0.</summary>
    public static int Wrap(int value, int round)
    {
        int left = value % round;
        return left < 0 ? left + round : left;
    }

    private int FindFirst(float middle)
    {
        return (int)MathF.Round(Math.Clamp((middle / TileSize) - (TilesPerSide / 2f), -Farthest, Farthest));
    }
}
