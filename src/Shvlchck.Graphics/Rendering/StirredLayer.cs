// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>How open the fog is in each cell of a <see cref="GroundMemory"/>, and how far the air there was carried away.</summary>
internal sealed class StirredLayer
{
    public const int CellsPerTile = 8;

    /// <summary>What is left of the way that the air was carried when the time is over. Nobody sees it anymore.</summary>
    private const float LeastCarried = 0.018f;

    /// <summary>How fast an opening closes from its edge, in square units for each second.</summary>
    private const float Mixing = 0.05f;

    /// <summary>After this many seconds, air that was pushed is half as fast.</summary>
    private const float HalfSecondsOfSpeed = 0.7f;

    private readonly MemoryGrid grid;

    /// <summary>1 where the fog is gone, and below 0 where it was pushed together.</summary>
    private float[] opens;
    private float[] nextOpens;
    private readonly Vector2[] speeds;
    private readonly Vector2[] carried;

    public StirredLayer(MemoryArea area)
    {
        grid = new MemoryGrid(area, CellsPerTile);
        int count = grid.CellsPerSide * grid.CellsPerSide;
        opens = new float[count];
        nextOpens = new float[count];
        speeds = new Vector2[count];
        carried = new Vector2[count];
    }

    public MemoryGrid Grid => grid;

    public bool IsEmpty { get; private set; } = true;

    public long LastChange { get; private set; }

    public void Stir(Vector2 place, Vector2 velocity, float radius)
    {
        float reach = radius * 1.8f;
        CellArea cells = grid.FindCells(place - new Vector2(reach), place + new Vector2(reach));
        float speed = velocity.Length();
        Vector2 forward = speed > 0f ? velocity / speed : Vector2.Zero;
        Vector2 aside = new(-forward.Y, forward.X);

        for (int row = cells.FirstRow; row <= cells.LastRow; row++)
        {
            for (int column = cells.FirstColumn; column <= cells.LastColumn; column++)
            {
                Vector2 middle = grid.FindMiddle(column, row);
                float part = Vector2.Distance(middle, place) / radius;

                if (part >= 1.8f || !grid.TryFind(column, row, out int index, out _))
                {
                    continue;
                }

                float open = 1f - SteadyNoise.Soften(Math.Clamp((part - 0.35f) / 0.65f, 0f, 1f));
                float around = MathF.Max(1f - (MathF.Abs(part - 1.3f) / 0.5f), 0f);
                opens[index] = open > 0f ? MathF.Max(opens[index], open) : opens[index] > 0f ? opens[index] : MathF.Min(opens[index], -0.35f * around);

                // It takes the fog in its way along. That beside it flows back, and behind it goes to and fro, so that it curls.
                float turns = MathF.Sin(MathF.PI * Vector2.Dot(middle, forward) / (1.3f * radius));
                Vector2 pushed = ((velocity * 0.55f) + (aside * (speed * 0.6f * turns))) * open;
                pushed -= velocity * (0.3f * around);
                speeds[index] = Vector2.Lerp(speeds[index], pushed, MathF.Max(open, around) * 0.35f);
            }
        }

        IsEmpty = false;
        LastChange++;
    }

    /// <summary>Lets the fog flow on and close a little.</summary>
    public void Close(float seconds, float secondsToClose)
    {
        if (IsEmpty)
        {
            return;
        }

        // Fog hides much even when it is thin, so an opening that closed quickly at first would be gone long before its time.
        float closes = seconds / secondsToClose;
        float keep = MathF.Exp(MathF.Log(LeastCarried) * closes);
        float keepOfSpeed = MathF.Exp(-MathF.Log(2f) * seconds / HalfSecondsOfSpeed);
        float mixing = MathF.Min(Mixing * seconds / (grid.CellSize * grid.CellSize), 0.2f);
        int side = grid.CellsPerSide;
        float most = 0f;

        for (int row = 0; row < side; row++)
        {
            int first = row * side;
            int above = (row == 0 ? side - 1 : row - 1) * side;
            int below = (row == side - 1 ? 0 : row + 1) * side;

            for (int column = 0; column < side; column++)
            {
                int left = column == 0 ? side - 1 : column - 1;
                int right = column == side - 1 ? 0 : column + 1;
                float own = opens[first + column];
                float others = opens[first + left] + opens[first + right] + opens[above + column] + opens[below + column];
                float mixed = own + ((others - (4f * own)) * mixing);
                float open = MathF.CopySign(MathF.Max(MathF.Abs(mixed) - closes, 0f), mixed);
                nextOpens[first + column] = open;
                most = MathF.Max(most, MathF.Abs(open));
                carried[first + column] = (carried[first + column] + (speeds[first + column] * seconds)) * keep;
                speeds[first + column] *= keepOfSpeed;
            }
        }

        (opens, nextOpens) = (nextOpens, opens);
        LastChange++;

        if (most == 0f)
        {
            Clear();
        }
    }

    public void Forget(int tile)
    {
        if (IsEmpty)
        {
            return;
        }

        for (int row = 0; row < CellsPerTile; row++)
        {
            int first = grid.FindRowOfTile(tile, row);
            Array.Clear(opens, first, CellsPerTile);
            Array.Clear(speeds, first, CellsPerTile);
            Array.Clear(carried, first, CellsPerTile);
        }

        LastChange++;
    }

    public float Find(Vector2 place)
    {
        return grid.TryFind(grid.FindCell(place.X), grid.FindCell(place.Y), out int index, out _) ? Math.Clamp(opens[index], 0f, 1f) : 0f;
    }

    /// <summary>Writes all cells row by row.</summary>
    public void Write(Span<StirredCell> cells)
    {
        for (int index = 0; index < cells.Length; index++)
        {
            cells[index] = new StirredCell((Half)opens[index], (Half)carried[index].X, (Half)carried[index].Y, (Half)0f);
        }
    }

    private void Clear()
    {
        Array.Clear(opens);
        Array.Clear(speeds);
        Array.Clear(carried);
        IsEmpty = true;
    }
}

/// <summary>One cell of a <see cref="StirredLayer"/>, as the graphics card reads it.</summary>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct StirredCell(Half Open, Half CarriedX, Half CarriedZ, Half Unused);
