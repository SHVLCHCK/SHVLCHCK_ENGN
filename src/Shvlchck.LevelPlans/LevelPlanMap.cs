// 261231_code
// 261231_documentation
using System.Numerics;

namespace Shvlchck.LevelPlans;

/// <summary>Finds where the places of a plan are on a picture of it. The plan goes from left to right, and the left way of a room is the upper one.</summary>
/// <remarks>
/// It knows no screen. 0, 0 is the upper left corner of the picture and 1, 1 the lower right one, so a game multiplies with the size of its own
/// area.
/// </remarks>
public sealed class LevelPlanMap
{
    private readonly LevelPlan plan;

    /// <summary>All rows of all levels, one after the other.</summary>
    private readonly (int Level, int Row)[] steps;

    private readonly int mostInRow;

    /// <summary>Counts the rows of a plan.</summary>
    /// <param name="plan">The plan.</param>
    public LevelPlanMap(LevelPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        this.plan = plan;
        steps = [.. plan.Places.Select(place => (place.Level, place.Row)).Distinct()];
        mostInRow = plan.Places.Max(place => place.Column) + 1;
    }

    /// <summary>Gives the middle of a place.</summary>
    /// <param name="place">A place of the plan.</param>
    /// <returns>Where it is, with both numbers from 0 to 1.</returns>
    public Vector2 Find(LevelPlanPlace place)
    {
        ArgumentNullException.ThrowIfNull(place);
        int step = Array.IndexOf(steps, (place.Level, place.Row));
        int inRow = plan.Places.Count(other => (other.Level, other.Row) == (place.Level, place.Row));
        float fromMiddle = place.Column - ((inRow - 1) / 2f);
        return new Vector2((step + 0.5f) / steps.Length, 0.5f + (fromMiddle / mostInRow));
    }

    /// <summary>Gives the middle of a level from left to right, such as for its name.</summary>
    /// <param name="level">The level, counted from 0.</param>
    /// <returns>A number from 0 to 1.</returns>
    public float FindMiddle(int level)
    {
        return plan.Places.Where(place => place.Level == level).Select(place => Find(place).X).Distinct().Average();
    }
}
