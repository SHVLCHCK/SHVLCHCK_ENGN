// 261230_code
// 261230_documentation
using Shvlchck.Grids;

namespace Shvlchck.Battles;

/// <summary>
/// How many steps it is from every tile to a tile, as if nobody stood in the way. It works out each answer once and remembers it, because the
/// opponent asks for the same ones thousands of times.
/// </summary>
internal sealed class WayTable(BattleMap map)
{
    /// <summary>The number of steps to a tile that no way leads to.</summary>
    public const int NoWay = 9999;

    private readonly GridWays ways = new(map.Columns, map.Rows);
    private readonly Dictionary<(GridPlace Goal, int Size), int[]> stepsByGoal = [];

    /// <summary>Counts the steps for somebody of a size.</summary>
    public int GetSteps(GridPlace from, GridPlace goal, int size)
    {
        // Somebody large does not fit everywhere at the edge of the map.
        GridPlace place = new(Math.Min(goal.Column, map.Columns - size), Math.Min(goal.Row, map.Rows - size));

        if (!stepsByGoal.TryGetValue((place, size), out int[]? steps))
        {
            steps = FindSteps(place, size);
            stepsByGoal.Add((place, size), steps);
        }

        return steps[map.GetIndex(from)];
    }

    private int[] FindSteps(GridPlace goal, int size)
    {
        int[] steps = new int[map.TileCount];
        Array.Fill(steps, NoWay);
        ways.Find(new EmptyGround(map), new GridArea(goal, size), NoWay);

        foreach (GridPlace place in ways.Reached)
        {
            steps[map.GetIndex(place)] = ways.GetSteps(place);
        }

        return steps;
    }
}

/// <summary>The ground of a battle with nobody on it.</summary>
internal readonly struct EmptyGround(BattleMap map) : IGridGround
{
    public int GetSteps(GridPlace tile)
    {
        return map.GetSteps(tile);
    }

    public bool EndsWay(GridPlace tile)
    {
        return false;
    }
}
