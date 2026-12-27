// 261227_code
// 261227_documentation
namespace Shvlchck.Grids;

/// <summary>
/// Finds everything that can be seen from a tile. A tile is seen when some straight line leads from anywhere in the one to anywhere in
/// the other, and nothing in between hides it. Distances are counted like steps: up, down, left and right.
/// </summary>
/// <remarks>
/// Two things are always true, and games can build on them. If A sees B, then B sees A, as long as both see equally far. And what
/// hides something is itself seen, so a change at a tile that is not seen never changes what is.
/// <para>
/// Both follow from how it looks. A straight line over a grid is a row of steps in two directions that are mixed as evenly as
/// possible. Each beginning of such a row is one too, and so is the same row backward. All these rows together are a tree, which is
/// the same for every tile, and looking around means walking through it and leaving out what is behind something.
/// </para>
/// </remarks>
public static class GridSight
{
    /// <summary>The farthest that anybody can see, in steps. The tree of lines grows quickly with it.</summary>
    public const int MostDistance = 12;

    private static readonly SightStep[] Steps = CreateSteps();

    /// <summary>Marks everything that can be seen from an area. Marks that are there already stay.</summary>
    /// <typeparam name="TCover">The struct of the game that knows what hides something.</typeparam>
    /// <param name="cover">What hides something, and which tiles are in the map.</param>
    /// <param name="from">The tiles of whoever looks, all of them in the map. They see from each of them.</param>
    /// <param name="distance">How many tiles far they see, from 0 to <see cref="MostDistance"/>.</param>
    /// <param name="columns">How many tiles the map is wide.</param>
    /// <param name="seen">
    /// A mark for each tile of the map, row after row from the bottom. The mark of a tile has the number <c>row * columns + column</c>.
    /// </param>
    /// <exception cref="ArgumentException">Thrown when a number makes no sense. The message says what to do.</exception>
    public static void MarkSeen<TCover>(TCover cover, GridArea from, int distance, int columns, Span<bool> seen)
        where TCover : IGridCover
    {
        ArgumentOutOfRangeException.ThrowIfNegative(distance);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(distance, MostDistance);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(columns);

        if (from.Size < 1 || !cover.Contains(from.GetTile(0)) || !cover.Contains(from.GetTile(from.TileCount - 1)))
        {
            throw new ArgumentException($"Whoever looks from {from.Place} with the size {from.Size} is not in the map.", nameof(from));
        }

        for (int index = 0; index < from.TileCount; index++)
        {
            GridPlace tile = from.GetTile(index);
            seen[(tile.Row * columns) + tile.Column] = true;

            if (distance > 0)
            {
                MarkFrom(cover, tile, distance, columns, seen);
            }
        }
    }

    private static void MarkFrom<TCover>(TCover cover, GridPlace from, int distance, int columns, Span<bool> seen)
        where TCover : IGridCover
    {
        int index = 0;

        while (index < Steps.Length)
        {
            SightStep step = Steps[index];
            GridPlace tile = new(from.Column + step.Columns, from.Row + step.Rows);

            if (!cover.Contains(tile))
            {
                index = step.NextWithoutThis;
                continue;
            }

            seen[(tile.Row * columns) + tile.Column] = true;
            index = step.Distance == distance || cover.Hides(tile) ? step.NextWithoutThis : index + 1;
        }
    }

    private static SightStep[] CreateSteps()
    {
        List<SightStep> steps = [];

        foreach ((int right, int up) in (ReadOnlySpan<(int, int)>)[(1, 1), (-1, 1), (1, -1), (-1, -1)])
        {
            AddStepsAfter([], right, up, steps);
        }

        return [.. steps];
    }

    /// <summary>Adds all lines that go on from the beginning of one, each followed at once by everything behind it.</summary>
    /// <param name="line">The beginning. True is a step to the side, and false one up or down.</param>
    /// <param name="right">1 for lines to the right, and -1 to the left.</param>
    /// <param name="up">1 for lines up, and -1 for down.</param>
    /// <param name="steps">The list to add to.</param>
    private static void AddStepsAfter(List<bool> line, int right, int up, List<SightStep> steps)
    {
        foreach (bool goesSideways in (ReadOnlySpan<bool>)[true, false])
        {
            line.Add(goesSideways);

            if (IsStraight(line))
            {
                int sideways = line.Count(step => step);
                int index = steps.Count;
                steps.Add(default);

                if (line.Count < MostDistance)
                {
                    AddStepsAfter(line, right, up, steps);
                }

                steps[index] = new SightStep(sideways * right, (line.Count - sideways) * up, line.Count, steps.Count);
            }

            line.RemoveAt(line.Count - 1);
        }
    }

    /// <summary>
    /// Says whether a straight line can take these steps. That is so when any two equally long parts of it differ by at most one step
    /// to the side. The parts before the last step were looked at already.
    /// </summary>
    private static bool IsStraight(List<bool> line)
    {
        for (int length = 2; length < line.Count; length++)
        {
            int atTheEnd = CountSideways(line, line.Count - length, length);

            for (int start = 0; start < line.Count - length; start++)
            {
                if (Math.Abs(CountSideways(line, start, length) - atTheEnd) > 1)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static int CountSideways(List<bool> line, int start, int length)
    {
        int count = 0;

        for (int index = start; index < start + length; index++)
        {
            count += line[index] ? 1 : 0;
        }

        return count;
    }

    /// <summary>A tile on a line, compared with the tile where it begins.</summary>
    /// <param name="Columns">How many columns it is to the right.</param>
    /// <param name="Rows">How many rows it is up.</param>
    /// <param name="Distance">How many steps the line has up to here.</param>
    /// <param name="NextWithoutThis">Where the list goes on when nothing behind this tile is seen.</param>
    private readonly record struct SightStep(int Columns, int Rows, int Distance, int NextWithoutThis);
}
