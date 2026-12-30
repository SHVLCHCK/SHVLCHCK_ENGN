// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Where the grass lies to in each cell of a <see cref="GroundMemory"/>, and how flat. A blade is longer than a print, so its cells are larger.</summary>
internal sealed class TroddenLayer
{
    public const int CellsPerTile = 16;

    /// <summary>For this part of its time, the grass lies still before it gets up.</summary>
    private const float LyingStill = 0.4f;

    private readonly MemoryGrid grid;

    /// <summary>Where the blades of each cell fell when something went over them, with a length from 0 to 1.</summary>
    private readonly Vector2[] falls;

    /// <summary>How much of its time is left for each cell, from 1 to 0.</summary>
    private readonly float[] lefts;
    private readonly bool[] isUsed;
    private int usedCount;

    public TroddenLayer(MemoryArea area)
    {
        grid = new MemoryGrid(area, CellsPerTile);
        falls = new Vector2[grid.CellsPerSide * grid.CellsPerSide];
        lefts = new float[falls.Length];
        isUsed = new bool[area.TileCount];
    }

    public MemoryGrid Grid => grid;

    public bool IsEmpty => usedCount == 0;

    public long LastChange { get; private set; }

    public void Press(in GroundPress press)
    {
        float soft = grid.CellSize;
        (Vector2 low, Vector2 high) = press.Bounds;
        CellArea cells = grid.FindCells(low - new Vector2(soft), high + new Vector2(soft));

        for (int row = cells.FirstRow; row <= cells.LastRow; row++)
        {
            for (int column = cells.FirstColumn; column <= cells.LastColumn; column++)
            {
                Vector2 place = grid.FindMiddle(column, row);
                float share = Math.Clamp((soft - press.FindDistance(place)) / (soft * 1.5f), 0f, 1f) * press.Flattens;

                if (share > 0f && grid.TryFind(column, row, out int index, out int tile))
                {
                    Change(index, tile, press.FindFall(place), share);
                }
            }
        }
    }

    /// <summary>Lets the grass get up a little.</summary>
    /// <param name="share">Which part of the whole time went by.</param>
    public void Rise(float share)
    {
        if (usedCount == 0)
        {
            return;
        }

        for (int tile = 0; tile < isUsed.Length; tile++)
        {
            if (isUsed[tile])
            {
                RiseInTile(tile, share);
            }
        }

        LastChange++;
    }

    public void Forget(int tile)
    {
        if (!isUsed[tile])
        {
            return;
        }

        for (int row = 0; row < CellsPerTile; row++)
        {
            int first = grid.FindRowOfTile(tile, row);
            Array.Clear(falls, first, CellsPerTile);
            Array.Clear(lefts, first, CellsPerTile);
        }

        isUsed[tile] = false;
        usedCount--;
        LastChange++;
    }

    public Vector2 Find(Vector2 place)
    {
        return grid.TryFind(grid.FindCell(place.X), grid.FindCell(place.Y), out int index, out _) ? FindFallNow(index) : Vector2.Zero;
    }

    /// <summary>Writes all cells row by row.</summary>
    public void Write(Span<HalfVector2> cells)
    {
        for (int index = 0; index < cells.Length; index++)
        {
            Vector2 fall = lefts[index] > 0f ? FindFallNow(index) : Vector2.Zero;
            cells[index] = new HalfVector2((Half)fall.X, (Half)fall.Y);
        }
    }

    private Vector2 FindFallNow(int index)
    {
        return falls[index] * SteadyNoise.Soften(MathF.Min(lefts[index] / (1f - LyingStill), 1f));
    }

    private void Change(int index, int tile, Vector2 direction, float share)
    {
        Vector2 before = FindFallNow(index);
        float lengthBefore = before.Length();

        // The last one who came through decides, but nobody lifts grass that lies flatter already.
        Vector2 mixed = Vector2.Lerp(before, direction, share);
        float length = mixed.Length();
        falls[index] = length > 0.001f ? mixed * (MathF.Max(share, lengthBefore) / length) : direction * share;
        lefts[index] = 1f;
        LastChange++;

        if (!isUsed[tile])
        {
            isUsed[tile] = true;
            usedCount++;
        }
    }

    private void RiseInTile(int tile, float share)
    {
        bool hasMarks = false;

        for (int row = 0; row < CellsPerTile; row++)
        {
            foreach (ref float left in lefts.AsSpan(grid.FindRowOfTile(tile, row), CellsPerTile))
            {
                left = MathF.Max(left - share, 0f);
                hasMarks |= left > 0f;
            }
        }

        if (!hasMarks)
        {
            Forget(tile);
        }
    }
}
