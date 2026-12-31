// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Games.ActionRoguelite.Plans;
using Shvlchck.Menus;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Finds where the places of a plan are on a map of it. The night goes from left to right, and the left way of a room is the upper one.</summary>
/// <param name="plan">The plan.</param>
/// <param name="area">The area for the map.</param>
internal sealed class NightMap(Plan plan, MenuBox area)
{
    /// <summary>All rows of all levels, one after the other.</summary>
    private readonly (int Level, int Row)[] steps = [.. plan.Places.Select(place => (place.Level, place.Row)).Distinct()];

    private readonly int mostInRow = plan.Places.Max(place => place.Column) + 1;

    /// <summary>Gives the middle of a place.</summary>
    public Vector2 Find(PlanPlace place)
    {
        int step = Array.IndexOf(steps, (place.Level, place.Row));
        int inRow = plan.Places.Count(other => (other.Level, other.Row) == (place.Level, place.Row));
        float fromMiddle = place.Column - ((inRow - 1) / 2f);
        return new Vector2(area.Left + ((step + 0.5f) * area.Width / steps.Length), area.Center.Y + (fromMiddle * area.Height / mostInRow));
    }

    /// <summary>Gives the middle of a level from left to right.</summary>
    public float FindMiddle(int level)
    {
        return plan.Places.Where(place => place.Level == level).Select(place => Find(place).X).Distinct().Average();
    }
}
