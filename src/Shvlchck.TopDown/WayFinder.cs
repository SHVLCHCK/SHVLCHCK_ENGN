// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.TileMaps;

namespace Shvlchck.TopDown;

/// <summary>Finds the way around walls to one goal, for everybody whose box has the same size.</summary>
/// <remarks>
/// Call <see cref="SetGoal"/>, also in each step when the goal moves. Then give <see cref="Walker.StepTo"/> what
/// <see cref="FindNextFeet"/> returns, in each step and for each walker.<br/>
/// It counts, from the goal outward, how many tiles each tile is away. Whoever goes to a tile with a lower number gets closer, so one
/// count leads any number of walkers. This is a breadth-first search, a method from textbooks.<br/>
/// It makes no garbage after it was created, and the same map and goal always give the same way. It knows only walls, so it does not
/// lead around other walkers, and every tile takes equally long.
/// </remarks>
public sealed class WayFinder
{
    /// <summary>The number of a tile from which no way leads to the goal.</summary>
    public const int NoWay = int.MaxValue;

    /// <summary>The largest box that finds its way, in tiles. One that fills a whole tile would get stuck at the corners of narrow gaps.</summary>
    public const float LargestBox = 0.95f;

    /// <summary>How far ahead to look for a place that can be reached in a straight line, in tiles. It cuts the corners of the way.</summary>
    private const int TilesToLookAhead = 8;

    /// <summary>How far apart the places are that are checked on a straight way, in tiles. No wall is this thin.</summary>
    private const float CheckDistance = 1f / 16f;

    /// <summary>The four tiles beside a tile come first, so a straight way wins over a diagonal one that is as short.</summary>
    private static readonly (int Columns, int Rows)[] Neighbors = [(0, -1), (0, 1), (-1, 0), (1, 0), (-1, -1), (1, -1), (-1, 1), (1, 1)];

    private const int StraightNeighborCount = 4;

    private readonly TileMap map;
    private readonly TileBox probe;
    private readonly float halfBoxHeight;

    /// <summary>How many tiles each tile is away from the goal. The first number is the column and the second one the row.</summary>
    private readonly int[,] tilesLeft;

    /// <summary>The tiles whose neighbors have to be counted next. Each tile comes in at most once.</summary>
    private readonly (int Column, int Row)[] waiting;

    private (int Column, int Row)? goalTile;

    /// <summary>Creates a way finder without a goal.</summary>
    /// <param name="map">The map. It must be closed on all sides, so set <see cref="TileMap.IsSolidAboveAndBelow"/> first.</param>
    /// <param name="box">The box of whoever goes there. It must not be wider or higher than <see cref="LargestBox"/>.</param>
    /// <exception cref="ArgumentException">Thrown when the map is open or the box too large. The message says what to do.</exception>
    public WayFinder(TileMap map, BoxSize box)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(box);
        OpenMap.ThrowIfOpen(map, nameof(map));

        if (box.TilesWide > LargestBox || box.TilesHigh > LargestBox)
        {
            throw new ArgumentException(
                $"The box is {box.TilesWide} x {box.TilesHigh} tiles, but one that finds its way can be at most {LargestBox} tiles wide and "
                    + "high, or it would get stuck in gaps of one tile. Make it smaller. The picture can still be larger.",
                nameof(box));
        }

        this.map = map;
        halfBoxHeight = box.TilesHigh / 2f;
        probe = new TileBox(map, box.TilesWide, box.TilesHigh, Vector2.Zero);
        tilesLeft = new int[map.Columns, map.Rows];
        waiting = new (int Column, int Row)[map.Columns * map.Rows];
    }

    /// <summary>Gets where the feet have to be at the goal. Beside a wall this is as near to it as the box can get.</summary>
    public Vector2 GoalFeet { get; private set; }

    /// <summary>Chooses the goal. It costs little while the goal stays in the same tile, so call it in each step when the goal moves.</summary>
    /// <param name="middle">
    /// The middle of the box of whoever is the goal, or another place in an empty tile. It is not the feet, which can be on the edge
    /// between two tiles.
    /// </param>
    public void SetGoal(Vector2 middle)
    {
        NumberCheck.ThrowIfNotFinite(middle, nameof(middle));
        (int Column, int Row) tile = FindTile(middle);

        if (tile != goalTile)
        {
            goalTile = tile;
            CountFrom(tile);
        }

        GoalFeet = FindNearestFeet(tile, middle);
    }

    /// <summary>Finds all ways again. Call it after <see cref="TileMap.SetShape"/> opened or closed one, such as with a door.</summary>
    public void UpdateAfterMapChange()
    {
        if (goalTile is { } tile)
        {
            CountFrom(tile);
        }
    }

    /// <summary>Says how many tiles a place is away from the goal on the way around the walls, or gives <see cref="NoWay"/>.</summary>
    /// <param name="feet">Where the feet are: the middle of the lower side of the box.</param>
    /// <returns>The number of tiles. In the tile of the goal it is 0.</returns>
    /// <exception cref="InvalidOperationException">Thrown when there is no goal yet.</exception>
    public int CountTilesLeft(Vector2 feet)
    {
        ThrowIfWithoutGoal();
        return GetTilesLeft(FindTileOfFeet(feet));
    }

    /// <summary>Finds a place that can be reached in a straight line and is nearer to the goal.</summary>
    /// <param name="feet">Where the feet are now.</param>
    /// <returns>Where they have to go next, or null when no way leads to the goal.</returns>
    /// <exception cref="InvalidOperationException">Thrown when there is no goal yet.</exception>
    public Vector2? FindNextFeet(Vector2 feet)
    {
        ThrowIfWithoutGoal();
        if (IsStraightWayFree(feet, GoalFeet))
        {
            return GoalFeet;
        }

        (int Column, int Row) tile = FindTileOfFeet(feet);

        if (GetTilesLeft(tile) == NoWay)
        {
            return null;
        }

        // From the middle of a tile the way to the next one is always free, and the middle of the own tile can always be reached.
        Vector2 next = GetFeetInTile(tile);

        for (int count = 0; count < TilesToLookAhead && tile != goalTile; count++)
        {
            tile = FindNearerNeighbor(tile);
            Vector2 place = GetFeetInTile(tile);

            if (!IsStraightWayFree(feet, place))
            {
                break;
            }

            next = place;
        }

        return next;
    }

    /// <summary>Says whether the box fits everywhere on a straight line.</summary>
    /// <param name="from">Where the feet are at first.</param>
    /// <param name="to">Where they are at the end.</param>
    /// <returns>Whether no wall is in the way.</returns>
    public bool IsStraightWayFree(Vector2 from, Vector2 to)
    {
        Vector2 way = to - from;
        float longerPart = MathF.Max(MathF.Abs(way.X), MathF.Abs(way.Y));
        int checks = (int)MathF.Ceiling(longerPart / CheckDistance);

        // The start is checked on its own, because a line without a length has no other place.
        if (!HasRoomAt(from))
        {
            return false;
        }

        for (int check = 1; check <= checks; check++)
        {
            if (!HasRoomAt(from + (way * ((float)check / checks))))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gives the place of the feet at which the middle of the box is in the middle of a tile.</summary>
    /// <param name="column">The column, counted from 0 at the left.</param>
    /// <param name="row">The row, counted from 0 at the bottom.</param>
    /// <returns>The place of the feet.</returns>
    public Vector2 GetFeetInTile(int column, int row)
    {
        return new Vector2(column + 0.5f, row + 0.5f - halfBoxHeight);
    }

    private Vector2 GetFeetInTile((int Column, int Row) tile)
    {
        return GetFeetInTile(tile.Column, tile.Row);
    }

    private void ThrowIfWithoutGoal()
    {
        if (goalTile is null)
        {
            throw new InvalidOperationException("The way finder has no goal yet. Call SetGoal first.");
        }
    }

    private static (int Column, int Row) FindTile(Vector2 place)
    {
        return ((int)MathF.Floor(place.X), (int)MathF.Floor(place.Y));
    }

    private (int Column, int Row) FindTileOfFeet(Vector2 feet)
    {
        return FindTile(feet + new Vector2(0f, halfBoxHeight));
    }

    private int GetTilesLeft((int Column, int Row) tile)
    {
        return map.Contains(tile.Column, tile.Row) ? tilesLeft[tile.Column, tile.Row] : NoWay;
    }

    private bool HasRoomAt(Vector2 feet)
    {
        probe.PlaceAt(feet);
        return probe.IsFree;
    }

    private void CountFrom((int Column, int Row) goal)
    {
        for (int column = 0; column < map.Columns; column++)
        {
            for (int row = 0; row < map.Rows; row++)
            {
                tilesLeft[column, row] = NoWay;
            }
        }

        if (!map.Contains(goal.Column, goal.Row))
        {
            return;
        }

        tilesLeft[goal.Column, goal.Row] = 0;
        waiting[0] = goal;
        int waitingCount = 1;

        for (int index = 0; index < waitingCount; index++)
        {
            (int column, int row) = waiting[index];

            for (int neighbor = 0; neighbor < StraightNeighborCount; neighbor++)
            {
                (int Column, int Row) next = (column + Neighbors[neighbor].Columns, row + Neighbors[neighbor].Rows);

                if (map.Contains(next.Column, next.Row) && GetTilesLeft(next) == NoWay && HasRoomAt(GetFeetInTile(next)))
                {
                    tilesLeft[next.Column, next.Row] = tilesLeft[column, row] + 1;
                    waiting[waitingCount++] = next;
                }
            }
        }
    }

    /// <summary>Goes from the middle of the goal's tile as near to the goal as the box can get.</summary>
    private Vector2 FindNearestFeet((int Column, int Row) tile, Vector2 middle)
    {
        Vector2 start = GetFeetInTile(tile);
        Vector2 way = middle - new Vector2(0f, halfBoxHeight) - start;
        probe.PlaceAt(start);

        if (!probe.IsFree)
        {
            // The box is larger than the room there, so it can only come close.
            return start;
        }

        probe.MoveSideways(way.X, staysOnGround: false);

        if (way.Y > 0f)
        {
            probe.MoveUp(way.Y);
        }
        else
        {
            probe.MoveDown(-way.Y);
        }

        return probe.BottomCenter;
    }

    /// <summary>Finds the tile that is nearest to the goal of those around a tile. A diagonal step must not cut a corner.</summary>
    private (int Column, int Row) FindNearerNeighbor((int Column, int Row) tile)
    {
        (int Column, int Row) nearest = tile;

        foreach ((int columns, int rows) in Neighbors)
        {
            (int Column, int Row) next = (tile.Column + columns, tile.Row + rows);
            bool cutsCorner = GetTilesLeft((next.Column, tile.Row)) == NoWay || GetTilesLeft((tile.Column, next.Row)) == NoWay;

            if (!cutsCorner && GetTilesLeft(next) < GetTilesLeft(nearest))
            {
                nearest = next;
            }
        }

        return nearest;
    }
}
