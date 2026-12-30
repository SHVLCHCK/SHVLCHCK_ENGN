// 261230_code
// 261230_documentation
using Shvlchck.TileMaps;

namespace Shvlchck.Finds;

/// <summary>Finds which tiles of all maps a player can stand on, with the doors that are open.</summary>
internal sealed class WalkGround
{
    private static readonly (int Column, int Row)[] Neighbors = [(1, 0), (-1, 0), (0, 1), (0, -1)];

    private readonly TileMap[] maps;
    private readonly string?[][,] blockers;
    private readonly (int Area, int Column, int Row)[][,] exits;
    private readonly (int Area, int Column, int Row) start;

    /// <summary>Creates the ground.</summary>
    /// <param name="maps">The maps.</param>
    /// <param name="blockers">The name of the chest or door on each tile of each map, or null.</param>
    /// <param name="exits">Where the exit on each tile leads, or an area below 0 for none.</param>
    /// <param name="start">Where one begins.</param>
    public WalkGround(
        TileMap[] maps, string?[][,] blockers, (int Area, int Column, int Row)[][,] exits, (int Area, int Column, int Row) start)
    {
        this.maps = maps;
        this.blockers = blockers;
        this.exits = exits;
        this.start = start;
    }

    /// <summary>Says which tiles can be reached.</summary>
    /// <param name="isOpenDoor">Whether the door of a name is open. A chest is never passed.</param>
    public bool[][,] Reach(Func<string, bool> isOpenDoor)
    {
        bool[][,] reached = [.. maps.Select(map => new bool[map.Columns, map.Rows])];
        Queue<(int Area, int Column, int Row)> next = new();
        Visit(start.Area, start.Column, start.Row, reached, next);

        while (next.TryDequeue(out (int Area, int Column, int Row) tile))
        {
            (int area, int column, int row) = tile;
            (int toArea, int toColumn, int toRow) = exits[area][column, row];

            if (toArea >= 0)
            {
                Visit(toArea, toColumn, toRow, reached, next);
            }

            foreach ((int columnStep, int rowStep) in Neighbors)
            {
                int nextColumn = column + columnStep;
                int nextRow = row + rowStep;

                if (maps[area].Contains(nextColumn, nextRow) && IsFree(area, nextColumn, nextRow, isOpenDoor))
                {
                    Visit(area, nextColumn, nextRow, reached, next);
                }
            }
        }

        return reached;
    }

    /// <summary>Says whether a tile, or one beside it, was reached, so that one can talk to who is there or open what is there.</summary>
    public static bool IsNear(bool[,] reached, IReadOnlyList<(int Column, int Row)> tiles)
    {
        foreach ((int column, int row) in tiles)
        {
            if (IsReached(reached, column, row) || Neighbors.Any(step => IsReached(reached, column + step.Column, row + step.Row)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsReached(bool[,] reached, int column, int row)
    {
        return column >= 0 && column < reached.GetLength(0) && row >= 0 && row < reached.GetLength(1) && reached[column, row];
    }

    private static void Visit(int area, int column, int row, bool[][,] reached, Queue<(int Area, int Column, int Row)> next)
    {
        if (!reached[area][column, row])
        {
            reached[area][column, row] = true;
            next.Enqueue((area, column, row));
        }
    }

    private bool IsFree(int area, int column, int row, Func<string, bool> isOpenDoor)
    {
        // An open door is empty ground, whatever the map says about it.
        return blockers[area][column, row] is string blocker ? isOpenDoor(blocker) : maps[area].GetShape(column, row) != TileShape.Solid;
    }
}
