// 270101_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Fights;

/// <summary>Finds everybody in a rectangle quickly, also in a large crowd. It remembers where they were when it was filled.</summary>
/// <remarks>
/// The world is divided into squares, and each square belongs to one of many drawers. Several squares can share a drawer, so the world has
/// no edge. Who is found and in which order depends only on the places and the order of the fighters.
/// </remarks>
internal sealed class FightGrid
{
    /// <summary>How long a side of a square is, in tiles.</summary>
    private const float SquareSize = 1f;

    /// <summary>It is a power of two, so that a drawer is found without a division.</summary>
    private const int DrawerCount = 4096;

    /// <summary>Where the things of each drawer begin. The last number is where all of them end.</summary>
    private readonly int[] begins = new int[DrawerCount + 1];

    /// <summary>Where the next thing of each drawer comes while they are put in.</summary>
    private readonly int[] nextPlaces = new int[DrawerCount];

    private Entry[] entries = [];
    private int[] drawers = [];
    private int count;
    private Vector2 mostHalfSize;

    public void Fill(ReadOnlySpan<Fighter> fighters)
    {
        if (entries.Length < fighters.Length)
        {
            entries = new Entry[Math.Max(fighters.Length, entries.Length * 2)];
            drawers = new int[entries.Length];
        }

        Array.Clear(begins);
        count = 0;
        mostHalfSize = Vector2.Zero;

        foreach (Fighter fighter in fighters)
        {
            if (IsThere(fighter))
            {
                int drawer = FindDrawer(FindSquare(fighter.Center.X), FindSquare(fighter.Center.Y));
                drawers[count++] = drawer;
                begins[drawer + 1]++;
                mostHalfSize = Vector2.Max(mostHalfSize, fighter.Body / 2f);
            }
        }

        for (int drawer = 0; drawer < DrawerCount; drawer++)
        {
            begins[drawer + 1] += begins[drawer];
        }

        PutIn(fighters);
    }

    /// <summary>Adds everybody whose body touches a rectangle to a list.</summary>
    public void Collect(Rectangle area, List<Fighter> found)
    {
        int left = FindSquare(area.Lowest.X - mostHalfSize.X);
        int right = FindSquare(area.Highest.X + mostHalfSize.X);
        int bottom = FindSquare(area.Lowest.Y - mostHalfSize.Y);
        int top = FindSquare(area.Highest.Y + mostHalfSize.Y);

        // For a very large area it is quicker to look at everybody.
        if (((long)right - left + 1) * ((long)top - bottom + 1) > count)
        {
            CollectFromAll(area, found);
            return;
        }

        for (int row = bottom; row <= top; row++)
        {
            for (int column = left; column <= right; column++)
            {
                int drawer = FindDrawer(column, row);

                for (int index = begins[drawer]; index < begins[drawer + 1]; index++)
                {
                    ref readonly Entry entry = ref entries[index];

                    // Another square can share the drawer, and nobody may be found twice.
                    if (entry.Column == column && entry.Row == row && entry.Body.Overlaps(area))
                    {
                        found.Add(entry.Fighter);
                    }
                }
            }
        }
    }

    private void CollectFromAll(Rectangle area, List<Fighter> found)
    {
        for (int index = 0; index < count; index++)
        {
            if (entries[index].Body.Overlaps(area))
            {
                found.Add(entries[index].Fighter);
            }
        }
    }

    /// <summary>Each drawer keeps the order of the fighters.</summary>
    private void PutIn(ReadOnlySpan<Fighter> fighters)
    {
        begins.AsSpan(0, DrawerCount).CopyTo(nextPlaces);
        int number = 0;

        foreach (Fighter fighter in fighters)
        {
            if (IsThere(fighter))
            {
                int drawer = drawers[number++];
                entries[nextPlaces[drawer]++] = new Entry(
                    fighter, fighter.Rectangle, FindSquare(fighter.Center.X), FindSquare(fighter.Center.Y));
            }
        }
    }

    /// <summary>Nobody meets somebody who is beaten, gone, or hidden below the ground.</summary>
    private static bool IsThere(Fighter fighter)
    {
        return !fighter.IsBeaten && !fighter.IsGone && !fighter.IsHidden;
    }

    private static int FindSquare(float place)
    {
        return (int)MathF.Floor(place / SquareSize);
    }

    private static int FindDrawer(int column, int row)
    {
        // Two large odd numbers spread squares that are close to each other over all drawers.
        uint mixed = ((uint)column * 73856093u) ^ ((uint)row * 19349663u);
        return (int)((mixed ^ (mixed >> 15)) & (DrawerCount - 1));
    }

    private readonly record struct Entry(Fighter Fighter, Rectangle Body, int Column, int Row);
}
