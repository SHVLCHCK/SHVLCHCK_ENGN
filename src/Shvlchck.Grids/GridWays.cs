// 270101_code
// 270101_documentation
namespace Shvlchck.Grids;

/// <summary>
/// Finds everything that can be reached on a grid with a number of steps, and the shortest way to it, when tiles take a different
/// number of steps. It makes no garbage after its first searches, so keep one and use it again.
/// </summary>
/// <remarks>
/// It is for games in which everybody stands on tiles and goes from one to the next. For characters that walk freely, use the
/// WayFinder of Shvlchck.TopDown.<br/>
/// It works for somebody of any size. Somebody who covers several tiles needs all of them to be open, pays for the slowest one, and
/// goes no farther when one of them ends the way.<br/>
/// Of several ways that are equally short, it always finds the same one.
/// </remarks>
public sealed class GridWays
{
    /// <summary>The number of steps of a tile that cannot be entered. A game can give any number below 0 for such a tile.</summary>
    public const int Closed = -1;

    private const int NoTile = -1;
    private const int DirectionCount = 4;

    private readonly int columns;
    private readonly int rows;
    private readonly int[] steps;
    private readonly int[] previousTiles;

    // The number of the search that last wrote something for a tile. So nothing has to be emptied before a search.
    private readonly int[] foundInSearch;
    private readonly int[] settledInSearch;
    private readonly GridPlace[] reached;
    private readonly PriorityQueue<int, (int Steps, int Order)> waiting = new();
    private int reachedCount;
    private int search;
    private int order;

    /// <summary>Makes room for searches on maps of one size.</summary>
    /// <param name="columns">How many tiles the maps are wide.</param>
    /// <param name="rows">How many tiles they are high.</param>
    public GridWays(int columns, int rows)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(columns);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rows);
        this.columns = columns;
        this.rows = rows;
        int tileCount = columns * rows;
        steps = new int[tileCount];
        previousTiles = new int[tileCount];
        foundInSearch = new int[tileCount];
        settledInSearch = new int[tileCount];
        reached = new GridPlace[tileCount];
    }

    /// <summary>
    /// Gets all places that the last search reached, the nearest first. The first one is the start. The next search changes them.
    /// </summary>
    public ReadOnlySpan<GridPlace> Reached => reached.AsSpan(0, reachedCount);

    /// <summary>Finds everything within reach for somebody on one tile. The answers stay until the next search.</summary>
    /// <typeparam name="TGround">The struct of the game that knows the map.</typeparam>
    /// <param name="ground">The map.</param>
    /// <param name="start">Where the ways begin. This tile may be closed.</param>
    /// <param name="mostSteps">How many steps there are. Take <see cref="int.MaxValue"/> to search the whole map.</param>
    /// <exception cref="ArgumentException">Thrown when the start is outside the map.</exception>
    public void Find<TGround>(TGround ground, GridPlace start, int mostSteps)
        where TGround : IGridGround
    {
        Find(ground, new GridArea(start, 1), mostSteps);
    }

    /// <summary>Finds everything within reach for somebody of any size. The answers stay until the next search.</summary>
    /// <typeparam name="TGround">The struct of the game that knows the map.</typeparam>
    /// <param name="ground">The map.</param>
    /// <param name="from">
    /// The tiles where they stand. These may be closed. All answers are about the lower left tile, which is
    /// <see cref="GridArea.Place"/>.
    /// </param>
    /// <param name="mostSteps">How many steps there are. Take <see cref="int.MaxValue"/> to search the whole map.</param>
    /// <exception cref="ArgumentException">Thrown when a part of the start is outside the map.</exception>
    public void Find<TGround>(TGround ground, GridArea from, int mostSteps)
        where TGround : IGridGround
    {
        (GridPlace start, int size) = from;
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 1, nameof(from));
        ArgumentOutOfRangeException.ThrowIfNegative(mostSteps);

        if (!Fits(start, size))
        {
            throw new ArgumentException($"{start} with the size {size} is not in the map of {columns} by {rows} tiles.", nameof(from));
        }

        search++;
        order = 0;
        reachedCount = 0;
        waiting.Clear();
        Offer(GetIndex(start), NoTile, 0);

        while (waiting.TryDequeue(out int tile, out _))
        {
            // A tile waits twice when a shorter way to it was found later. The shorter one comes first.
            if (settledInSearch[tile] == search)
            {
                continue;
            }

            settledInSearch[tile] = search;
            reached[reachedCount] = GetPlace(tile);
            reachedCount++;

            if (GetPlace(tile) == start || !EndsWay(ground, new GridArea(GetPlace(tile), size)))
            {
                OfferNeighbors(ground, tile, size, mostSteps);
            }
        }
    }

    /// <summary>Says whether the last search reached a place.</summary>
    /// <param name="place">Any place, also one outside the map.</param>
    /// <returns>True when it did.</returns>
    public bool IsReached(GridPlace place)
    {
        return Fits(place, size: 1) && settledInSearch[GetIndex(place)] == search && search > 0;
    }

    /// <summary>Says how many steps the shortest way to a place takes.</summary>
    /// <param name="place">A place that the last search reached.</param>
    /// <returns>The number of steps, which is 0 for the start.</returns>
    /// <exception cref="ArgumentException">Thrown when the last search did not reach it.</exception>
    public int GetSteps(GridPlace place)
    {
        ThrowIfNotReached(place);
        return steps[GetIndex(place)];
    }

    /// <summary>Writes the shortest way to a place into a list, from the start to the place, with both of them.</summary>
    /// <param name="place">A place that the last search reached.</param>
    /// <param name="way">The list. What was in it is gone.</param>
    /// <exception cref="ArgumentException">Thrown when the last search did not reach the place.</exception>
    public void CopyWay(GridPlace place, List<GridPlace> way)
    {
        ArgumentNullException.ThrowIfNull(way);
        ThrowIfNotReached(place);
        way.Clear();

        for (int tile = GetIndex(place); tile != NoTile; tile = previousTiles[tile])
        {
            way.Add(GetPlace(tile));
        }

        way.Reverse();
    }

    /// <summary>
    /// Says where to go first on the way to the nearest place that somebody wants, such as the next treasure or a tile that nobody has seen
    /// yet. It asks about the places that the last search reached, the nearest first, and not about the start.
    /// </summary>
    /// <param name="isWanted">Says whether a place is wanted.</param>
    /// <returns>The first step, or null when the last search reached no such place.</returns>
    public GridDirection? FindFirstStep(Predicate<GridPlace> isWanted)
    {
        ArgumentNullException.ThrowIfNull(isWanted);

        for (int number = 1; number < reachedCount; number++)
        {
            if (isWanted(reached[number]))
            {
                return FindFirstStep(GetIndex(reached[number]));
            }
        }

        return null;
    }

    private GridDirection FindFirstStep(int tile)
    {
        int start = GetIndex(reached[0]);

        while (previousTiles[tile] != start)
        {
            tile = previousTiles[tile];
        }

        for (int direction = 0; direction < DirectionCount - 1; direction++)
        {
            if (reached[0].Next((GridDirection)direction) == GetPlace(tile))
            {
                return (GridDirection)direction;
            }
        }

        return (GridDirection)(DirectionCount - 1);
    }

    private void OfferNeighbors<TGround>(TGround ground, int tile, int size, int mostSteps)
        where TGround : IGridGround
    {
        GridPlace place = GetPlace(tile);

        for (int direction = 0; direction < DirectionCount; direction++)
        {
            GridPlace next = place.Next((GridDirection)direction);

            if (!Fits(next, size))
            {
                continue;
            }

            int cost = FindCost(ground, new GridArea(next, size));

            if (cost < 0 || cost > mostSteps - steps[tile])
            {
                continue;
            }

            int nextTile = GetIndex(next);
            int total = steps[tile] + cost;

            if (foundInSearch[nextTile] != search || total < steps[nextTile])
            {
                Offer(nextTile, tile, total);
            }
        }
    }

    private void Offer(int tile, int previousTile, int stepCount)
    {
        foundInSearch[tile] = search;
        steps[tile] = stepCount;
        previousTiles[tile] = previousTile;

        // Whoever came first goes first. So ways are straight where they can be, and the same in every run.
        waiting.Enqueue(tile, (stepCount, order));
        order++;
    }

    private static int FindCost<TGround>(TGround ground, GridArea area)
        where TGround : IGridGround
    {
        int most = 0;

        for (int index = 0; index < area.TileCount; index++)
        {
            int cost = ground.GetSteps(area.GetTile(index));

            if (cost < 0)
            {
                return Closed;
            }

            most = Math.Max(most, cost);
        }

        return most;
    }

    private static bool EndsWay<TGround>(TGround ground, GridArea area)
        where TGround : IGridGround
    {
        for (int index = 0; index < area.TileCount; index++)
        {
            if (ground.EndsWay(area.GetTile(index)))
            {
                return true;
            }
        }

        return false;
    }

    private bool Fits(GridPlace place, int size)
    {
        return place.Column >= 0 && place.Row >= 0 && place.Column + size <= columns && place.Row + size <= rows;
    }

    private int GetIndex(GridPlace place)
    {
        return (place.Row * columns) + place.Column;
    }

    private GridPlace GetPlace(int tile)
    {
        return new GridPlace(tile % columns, tile / columns);
    }

    private void ThrowIfNotReached(GridPlace place)
    {
        if (!IsReached(place))
        {
            throw new ArgumentException($"The last search did not reach {place}. Ask IsReached first.", nameof(place));
        }
    }
}
