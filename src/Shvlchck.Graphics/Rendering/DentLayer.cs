// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Rendering;

/// <summary>How far the ground is pressed down or pushed up in each cell of a <see cref="GroundMemory"/>.</summary>
/// <remarks>
/// Marks fill so slowly that nobody sees a single step, so each tile is worked out only in each eighth step, and always for the whole time since
/// then.
/// </remarks>
internal sealed class DentLayer
{
    public const int CellsPerTile = 64;

    /// <summary>In how many steps each tile gets its turn once.</summary>
    private const int StepsPerTurn = 8;

    /// <summary>A mark that is as deep as this part of the deepest one looks fully trodden.</summary>
    private const float DepthOfTrodden = 0.2f;

    private readonly MemoryGrid grid;

    /// <summary>What each cell was when it was last pressed.</summary>
    private readonly float[] depths;
    private readonly float[] rises;

    /// <summary>How much of that is left, from 1 to 0.</summary>
    private readonly float[] lefts;
    private readonly bool[] isUsed;

    /// <summary>How much had filled up in all when each tile was last worked out.</summary>
    private readonly double[] filledBefore;
    private readonly long[] changes;
    private double filled;
    private int turn;
    private int usedCount;
    private long lastChange;
    private float mostDepth = 1f;

    public DentLayer(MemoryArea area)
    {
        grid = new MemoryGrid(area, CellsPerTile);
        int count = grid.CellsPerSide * grid.CellsPerSide;
        depths = new float[count];
        rises = new float[count];
        lefts = new float[count];
        isUsed = new bool[area.TileCount];
        filledBefore = new double[area.TileCount];
        changes = new long[area.TileCount];
    }

    public MemoryGrid Grid => grid;

    public bool IsEmpty => usedCount == 0;

    /// <summary>Goes up with each change of any tile.</summary>
    public long LastChange => lastChange;

    /// <summary>Gives when a tile changed last, to compare it with an earlier <see cref="LastChange"/>.</summary>
    public long GetChange(int tile)
    {
        return changes[tile];
    }

    public void Press(in GroundPress press, float newMostDepth, float edge)
    {
        mostDepth = newMostDepth;
        float depth = MathF.Min(press.Depth, mostDepth);

        // Nothing is steeper or narrower than the cells can show.
        float wall = MathF.Max(depth * 0.5f, grid.CellSize);
        float rim = MathF.Max(depth * 1.3f, grid.CellSize * 3f);
        (Vector2 low, Vector2 high) = press.Bounds;
        CellArea cells = grid.FindCells(low - new Vector2(rim), high + new Vector2(rim));

        for (int row = cells.FirstRow; row <= cells.LastRow; row++)
        {
            for (int column = cells.FirstColumn; column <= cells.LastColumn; column++)
            {
                Vector2 place = grid.FindMiddle(column, row);
                float distance = press.FindDistance(place);

                if (distance < rim && grid.TryFind(column, row, out int index, out int tile))
                {
                    WorkOut(tile);
                    float inside = SteadyNoise.Soften(Math.Clamp(((grid.CellSize * 0.5f) - distance) / wall, 0f, 1f));
                    float pressed = inside > 0f ? depth * inside * press.FindShareOfDepth(place) : 0f;
                    float raised = depth * edge * FindRim(distance / rim) * (0.55f + (0.45f * SteadyNoise.FindNumber(column, row)));
                    Change(index, tile, pressed, raised, inside, depth);
                }
            }
        }
    }

    /// <summary>Lets the marks fill up a little.</summary>
    /// <param name="share">Which part of the whole time went by.</param>
    public void Fill(float share)
    {
        if (usedCount == 0)
        {
            return;
        }

        filled += share;
        turn = (turn + 1) % StepsPerTurn;

        for (int tile = turn; tile < isUsed.Length; tile += StepsPerTurn)
        {
            WorkOut(tile);
        }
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
            Array.Clear(depths, first, CellsPerTile);
            Array.Clear(rises, first, CellsPerTile);
            Array.Clear(lefts, first, CellsPerTile);
        }

        isUsed[tile] = false;
        usedCount--;
        changes[tile] = ++lastChange;
    }

    public (float Depth, float Rise) Find(Vector2 place)
    {
        if (!grid.TryFind(grid.FindCell(place.X), grid.FindCell(place.Y), out int index, out int tile))
        {
            return (0f, 0f);
        }

        WorkOut(tile);
        return (depths[index] * lefts[index], rises[index] * lefts[index]);
    }

    /// <summary>Writes a tile row by row: how high the ground is, and how trodden it is from 0 to 1.</summary>
    public void WriteTile(int tile, Span<HalfVector2> cells)
    {
        float troddenPerUnit = 1f / (mostDepth * DepthOfTrodden);

        for (int row = 0; row < CellsPerTile; row++)
        {
            int first = grid.FindRowOfTile(tile, row);
            Span<HalfVector2> line = cells.Slice(row * CellsPerTile, CellsPerTile);

            for (int column = 0; column < line.Length; column++)
            {
                int index = first + column;
                float depth = depths[index] * lefts[index];
                float height = (rises[index] * lefts[index]) - depth;
                line[column] = new HalfVector2((Half)height, (Half)MathF.Min(depth * troddenPerUnit, 1f));
            }
        }
    }

    /// <summary>The ground is highest right beside the shape, and gets flat at the end of the rim.</summary>
    private static float FindRim(float part)
    {
        if (part is <= 0f or >= 1f)
        {
            return 0f;
        }

        float down = 1f - part;
        return MathF.Min(part * 5f, 1f) * down * down * 1.3f;
    }

    private void Change(int index, int tile, float pressed, float raised, float inside, float depthOfPress)
    {
        float depthBefore = depths[index] * lefts[index];
        float riseBefore = rises[index] * lefts[index];

        // The rim does not fill what was pressed down before, such as the last piece of the same track.
        float rise = MathF.Max(riseBefore, raised * (1f - MathF.Min(depthBefore / depthOfPress, 1f))) * (1f - inside);
        float depth = MathF.Max(depthBefore, pressed);

        if (depth == depthBefore && rise == riseBefore && inside == 0f)
        {
            return;
        }

        depths[index] = MathF.Min(depth, mostDepth);
        rises[index] = rise;
        lefts[index] = 1f;
        changes[tile] = ++lastChange;

        if (!isUsed[tile])
        {
            isUsed[tile] = true;
            usedCount++;
        }
    }

    /// <summary>Brings a tile up to now.</summary>
    private void WorkOut(int tile)
    {
        float share = (float)(filled - filledBefore[tile]);
        filledBefore[tile] = filled;

        if (!isUsed[tile] || share <= 0f)
        {
            return;
        }

        bool hasMarks = false;

        for (int row = 0; row < CellsPerTile; row++)
        {
            int first = grid.FindRowOfTile(tile, row);

            foreach (ref float left in lefts.AsSpan(first, CellsPerTile))
            {
                left = MathF.Max(left - share, 0f);
                hasMarks |= left > 0f;
            }
        }

        changes[tile] = ++lastChange;

        if (!hasMarks)
        {
            Forget(tile);
        }
    }
}
