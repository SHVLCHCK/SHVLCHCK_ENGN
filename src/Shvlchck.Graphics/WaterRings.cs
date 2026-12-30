// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics;

/// <summary>Rings that run over water, cross each other and come back from the shore. Give them to <see cref="Water.Rings"/>.</summary>
/// <remarks>
/// They are waves on a grid of heights that lies flat in the world. Call <see cref="Step"/> in every step of the game and
/// <see cref="Touch"/> when something hits the water. They are the same in each run and make no garbage. Calm water costs nothing.
/// </remarks>
public sealed class WaterRings
{
    /// <summary>The most cells along one side.</summary>
    public const int MostCells = 512;

    /// <summary>A wave that runs farther than this part of a cell in one go would grow without end.</summary>
    private const float LongestWayInCells = 0.6f;

    /// <summary>How much neighbors pull at each other's speed. It takes away waves that are too short for the grid.</summary>
    private const float Smoothing = 0.02f;

    /// <summary>Rings that are flatter than this are gone, because nobody can see them.</summary>
    private const float FlattestSlope = 0.0004f;

    /// <summary>The columns and rows with a border around the grid, so that every cell has four neighbors.</summary>
    private readonly int columnsWithBorder;
    private readonly int rowsWithBorder;

    /// <summary>1 for a cell with water and 0 for one without.</summary>
    private readonly float[] hasWater;
    private readonly float[] speeds;
    private float[] heights;
    private float[] heightsBefore;

    /// <summary>How far a wave ran in the last part of a step, in cells. The speeds of the cells are for that way.</summary>
    private float lastWay;

    /// <param name="corner">The corner of the grid with the smallest X and Z, as X and Z of the world.</param>
    /// <param name="size">How far the grid reaches along X and along Z, in units of the world.</param>
    /// <param name="cellSize">How large a cell is. Rings are smooth when they are at least six cells wide.</param>
    /// <param name="isWater">
    /// Says for the X and Z of a place whether there is water. Rings come back from everything else. It is asked once for each cell.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when a size is not above 0.</exception>
    /// <exception cref="ArgumentException">Thrown when the grid would have more than <see cref="MostCells"/> cells along one side.</exception>
    public WaterRings(Vector2 corner, Vector2 size, float cellSize, Func<Vector2, bool> isWater)
    {
        ArgumentNullException.ThrowIfNull(isWater);
        NumberCheck.ThrowIfNotFinite(corner, nameof(corner));
        NumberCheck.ThrowIfNotAboveZero(size.X, nameof(size));
        NumberCheck.ThrowIfNotAboveZero(size.Y, nameof(size));
        NumberCheck.ThrowIfNotAboveZero(cellSize, nameof(cellSize));

        Corner = corner;
        CellSize = cellSize;
        Columns = CountCells(size.X, cellSize);
        Rows = CountCells(size.Y, cellSize);
        columnsWithBorder = Columns + 2;
        rowsWithBorder = Rows + 2;

        int count = columnsWithBorder * rowsWithBorder;
        hasWater = new float[count];
        speeds = new float[count];
        heights = new float[count];
        heightsBefore = new float[count];
        FindWater(isWater);
    }

    /// <summary>Gets or sets how fast the rings run, in units of the world for each second.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float Speed
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(Speed));
            field = value;
        }
    } = 1.5f;

    /// <summary>Gets or sets after how many seconds rings are half as high.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float HalfSeconds
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(HalfSeconds));
            field = value;
        }
    } = 1.2f;

    /// <summary>Gets whether there are no rings.</summary>
    public bool IsCalm { get; private set; } = true;

    /// <summary>The corner of the grid with the smallest X and Z.</summary>
    internal Vector2 Corner { get; }

    internal float CellSize { get; }

    internal int Columns { get; }

    internal int Rows { get; }

    /// <summary>Lets something hit the water, which starts a ring. Where there is no water, nothing happens.</summary>
    /// <remarks>
    /// Something that swims makes a wake when it touches the water a little in every step. The number of touches makes no difference to how
    /// long a step takes, but a wide one takes longer than a small one.
    /// </remarks>
    /// <param name="place">The X and Z of the place in the world.</param>
    /// <param name="radius">How wide the thing is, from its middle to its edge.</param>
    /// <param name="depth">How far it pushes the water down in its middle, in units of the world. Below 0, it lifts the water.</param>
    /// <exception cref="ArgumentException">Thrown when one of the numbers is not possible.</exception>
    public void Touch(Vector2 place, float radius, float depth)
    {
        NumberCheck.ThrowIfNotFinite(place, nameof(place));
        NumberCheck.ThrowIfNotAboveZero(radius, nameof(radius));
        NumberCheck.ThrowIfNotFinite(depth, nameof(depth));

        // Something smaller than a cell could fall between their middles, and nobody would see it.
        float reach = MathF.Max(radius / CellSize, 1.5f);
        Vector2 middle = (place - Corner) / CellSize;
        int firstColumn = (int)Math.Clamp(MathF.Floor(middle.X - reach), 0f, Columns);
        int lastColumn = (int)Math.Clamp(MathF.Ceiling(middle.X + reach), -1f, Columns - 1);
        int firstRow = (int)Math.Clamp(MathF.Floor(middle.Y - reach), 0f, Rows);
        int lastRow = (int)Math.Clamp(MathF.Ceiling(middle.Y + reach), -1f, Rows - 1);

        for (int row = firstRow; row <= lastRow; row++)
        {
            for (int column = firstColumn; column <= lastColumn; column++)
            {
                float squaredPart = Vector2.DistanceSquared(new Vector2(column + 0.5f, row + 0.5f), middle) / (reach * reach);
                int index = FindIndex(column, row);

                if (squaredPart < 1f && hasWater[index] > 0f)
                {
                    // A round hollow whose edge is level.
                    float share = 1f - squaredPart;
                    heights[index] -= depth * share * share;
                    IsCalm = false;
                }
            }
        }
    }

    /// <summary>Moves the rings on. Call it once in every step.</summary>
    /// <param name="stepSeconds">The length of the step. A shorter one is slow motion, and with 0 they stand still.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number from 0 up.</exception>
    public void Step(float stepSeconds)
    {
        NumberCheck.ThrowIfBelowZero(stepSeconds, nameof(stepSeconds));

        if (IsCalm)
        {
            return;
        }

        heights.CopyTo(heightsBefore, 0);

        if (stepSeconds == 0f)
        {
            return;
        }

        float wayInCells = Speed * stepSeconds / CellSize;
        int parts = Math.Max(1, (int)MathF.Ceiling(wayInCells / LongestWayInCells));
        float way = wayInCells / parts;
        float pull = way * way;
        ChangeWay(way);

        // A wave is half of the time at its highest and half of it at its fastest, and only the speed gets less here. So it takes twice as much.
        float keep = MathF.Exp(-2f * MathF.Log(2f) * stepSeconds / HalfSeconds / parts);

        for (int part = 0; part < parts; part++)
        {
            ChangeSpeeds(pull, keep);
            Move();
        }

        if (FindSteepest() < FlattestSlope * CellSize)
        {
            Clear();
        }
    }

    /// <summary>Makes the water calm at once.</summary>
    public void Clear()
    {
        Array.Clear(heights);
        Array.Clear(heightsBefore);
        Array.Clear(speeds);
        IsCalm = true;
        lastWay = 0f;
    }

    /// <summary>Gets how high the rings lift the water at a place, in units of the world, for something that swims.</summary>
    /// <param name="place">The X and Z of the place in the world.</param>
    /// <returns>The height above the calm water. It is 0 where there is no water.</returns>
    public float GetHeight(Vector2 place)
    {
        Vector2 onGrid = (place - Corner) / CellSize;

        if (!(onGrid.X >= 0f && onGrid.Y >= 0f && onGrid.X < Columns && onGrid.Y < Rows))
        {
            return 0f;
        }

        return heights[FindIndex((int)onGrid.X, (int)onGrid.Y)];
    }

    /// <summary>Writes how steep the water is in each cell, along X and along Z.</summary>
    /// <param name="slopes">Room for all cells, row by row.</param>
    /// <param name="blend">How far the picture is between the last two steps.</param>
    internal void WriteSlopes(Span<HalfVector2> slopes, float blend)
    {
        // Two cells are between the neighbors on both sides.
        float scale = 0.5f / CellSize;
        float now = blend * scale;
        float before = (1f - blend) * scale;

        for (int row = 0; row < Rows; row++)
        {
            Span<HalfVector2> line = slopes.Slice(row * Columns, Columns);
            int first = FindIndex(0, row);

            for (int column = 0; column < line.Length; column++)
            {
                int index = first + column;
                float alongX = (FindRise(heights, index, 1) * now) + (FindRise(heightsBefore, index, 1) * before);
                float alongZ = (FindRise(heights, index, columnsWithBorder) * now) + (FindRise(heightsBefore, index, columnsWithBorder) * before);
                line[column] = new HalfVector2((Half)alongX, (Half)alongZ);
            }
        }
    }

    private static int CountCells(float length, float cellSize)
    {
        float count = MathF.Ceiling(length / cellSize);

        return count <= MostCells
            ? (int)count
            : throw new ArgumentException(
                FormattableString.Invariant($"A grid of {length} units with cells of {cellSize} has {count} cells along one side, but it can have at most {MostCells}. ")
                    + "Choose larger cells.",
                nameof(cellSize));
    }

    private void FindWater(Func<Vector2, bool> isWater)
    {
        for (int row = 0; row < Rows; row++)
        {
            for (int column = 0; column < Columns; column++)
            {
                Vector2 middle = Corner + (new Vector2(column + 0.5f, row + 0.5f) * CellSize);
                hasWater[FindIndex(column, row)] = isWater(middle) ? 1f : 0f;
            }
        }
    }

    private int FindIndex(int column, int row)
    {
        return ((row + 1) * columnsWithBorder) + column + 1;
    }

    /// <summary>Finds how much higher the neighbor on one side is than the one on the other. A neighbor on land is as high as the cell.</summary>
    private float FindRise(float[] values, int index, int toNeighbor)
    {
        float own = values[index];
        float after = hasWater[index + toNeighbor] * (values[index + toNeighbor] - own);
        float before = hasWater[index - toNeighbor] * (values[index - toNeighbor] - own);
        return (after - before) * hasWater[index];
    }

    /// <summary>After the length of a step or the speed of the rings changed, a cell moves farther or less far in one part of a step.</summary>
    private void ChangeWay(float way)
    {
        if (lastWay > 0f && way != lastWay)
        {
            float factor = way / lastWay;

            foreach (ref float speed in speeds.AsSpan())
            {
                speed *= factor;
            }
        }

        lastWay = way;
    }

    /// <summary>
    /// The neighbors pull a cell toward their height. A neighbor on land pulls at nothing, so a wave cannot go there and comes back.
    /// </summary>
    private void ChangeSpeeds(float pull, float keep)
    {
        ReadOnlySpan<float> water = hasWater;
        ReadOnlySpan<float> now = heights;
        Span<float> speed = speeds;
        int rowLength = columnsWithBorder;

        for (int row = 1; row < rowsWithBorder - 1; row++)
        {
            int end = ((row + 1) * rowLength) - 1;

            for (int index = (row * rowLength) + 1; index < end; index++)
            {
                if (water[index] == 0f)
                {
                    continue;
                }

                float own = now[index];
                float difference = (water[index - 1] * (now[index - 1] - own)) + (water[index + 1] * (now[index + 1] - own))
                    + (water[index - rowLength] * (now[index - rowLength] - own)) + (water[index + rowLength] * (now[index + rowLength] - own));
                speed[index] = (speed[index] + (difference * pull)) * keep;
            }
        }
    }

    private void Move()
    {
        ReadOnlySpan<float> water = hasWater;
        ReadOnlySpan<float> speed = speeds;
        Span<float> now = heights;
        int rowLength = columnsWithBorder;

        for (int row = 1; row < rowsWithBorder - 1; row++)
        {
            int end = ((row + 1) * rowLength) - 1;

            for (int index = (row * rowLength) + 1; index < end; index++)
            {
                if (water[index] == 0f)
                {
                    continue;
                }

                float own = speed[index];
                float difference = (water[index - 1] * (speed[index - 1] - own)) + (water[index + 1] * (speed[index + 1] - own))
                    + (water[index - rowLength] * (speed[index - rowLength] - own))
                    + (water[index + rowLength] * (speed[index + rowLength] - own));
                now[index] += own + (difference * Smoothing);
            }
        }
    }

    /// <summary>Finds the largest difference between two neighbors, and the largest speed. Level water that is a little too high is calm.</summary>
    private float FindSteepest()
    {
        float steepest = 0f;

        for (int row = 0; row < Rows; row++)
        {
            int first = FindIndex(0, row);

            for (int index = first; index < first + Columns; index++)
            {
                float own = heights[index];
                float toRight = hasWater[index + 1] * MathF.Abs(heights[index + 1] - own);
                float toNextRow = hasWater[index + columnsWithBorder] * MathF.Abs(heights[index + columnsWithBorder] - own);
                steepest = MathF.Max(steepest, hasWater[index] * MathF.Max(MathF.Max(toRight, toNextRow), MathF.Abs(speeds[index])));
            }
        }

        return steepest;
    }
}

/// <summary>Two numbers of 16 bits each, as the graphics card reads them.</summary>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct HalfVector2(Half X, Half Y);
