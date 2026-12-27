// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;

namespace Shvlchck.TurnedEarth.Tests.Grid;

/// <summary>
/// Finds the number of steps to every place in the simplest way: it asks all places again and again whether a neighbor is nearer,
/// until nothing changes. It is slow and shares nothing with <see cref="GridWays"/>, so both can check each other.
/// </summary>
internal static class SimpleWays
{
    public const int NoWay = int.MaxValue;

    /// <param name="columns">How many tiles the map is wide.</param>
    /// <param name="rows">How many tiles it is high.</param>
    /// <param name="getSteps">What it takes to enter a tile. Less than 0 is closed.</param>
    /// <param name="start">Where all ways begin.</param>
    /// <param name="size">How many tiles somebody is wide and high.</param>
    /// <returns>The steps for each column and row, or <see cref="NoWay"/>.</returns>
    public static int[,] Find(int columns, int rows, Func<int, int, int> getSteps, GridPlace start, int size)
    {
        int[,] steps = new int[columns, rows];
        int[,] costs = new int[columns, rows];

        for (int column = 0; column < columns; column++)
        {
            for (int row = 0; row < rows; row++)
            {
                steps[column, row] = NoWay;
                costs[column, row] = FindCost(columns, rows, getSteps, column, row, size);
            }
        }

        steps[start.Column, start.Row] = 0;

        while (Improve(steps, costs))
        {
        }

        return steps;
    }

    private static bool Improve(int[,] steps, int[,] costs)
    {
        bool hasImproved = false;

        for (int column = 0; column < steps.GetLength(0); column++)
        {
            for (int row = 0; row < steps.GetLength(1); row++)
            {
                int nearest = Math.Min(
                    Math.Min(GetSteps(steps, column - 1, row), GetSteps(steps, column + 1, row)),
                    Math.Min(GetSteps(steps, column, row - 1), GetSteps(steps, column, row + 1)));

                if (costs[column, row] >= 0 && nearest != NoWay && nearest + costs[column, row] < steps[column, row])
                {
                    steps[column, row] = nearest + costs[column, row];
                    hasImproved = true;
                }
            }
        }

        return hasImproved;
    }

    private static int GetSteps(int[,] steps, int column, int row)
    {
        return column < 0 || row < 0 || column >= steps.GetLength(0) || row >= steps.GetLength(1) ? NoWay : steps[column, row];
    }

    private static int FindCost(int columns, int rows, Func<int, int, int> getSteps, int column, int row, int size)
    {
        if (column + size > columns || row + size > rows)
        {
            return GridWays.Closed;
        }

        List<int> costs = [];

        for (int right = 0; right < size; right++)
        {
            for (int up = 0; up < size; up++)
            {
                costs.Add(getSteps(column + right, row + up));
            }
        }

        return costs.Min() < 0 ? GridWays.Closed : costs.Max();
    }
}
