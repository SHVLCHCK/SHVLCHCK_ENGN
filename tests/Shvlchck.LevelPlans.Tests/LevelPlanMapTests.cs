// 270101_code
// 261231_documentation
using System.Numerics;

namespace Shvlchck.LevelPlans.Tests;

/// <summary>Where the places of a plan are on a picture of it.</summary>
public sealed class LevelPlanMapTests
{
    /// <summary>One place, then two above each other, then the end on a second level.</summary>
    private static readonly LevelPlan Plan = new(1, [Place(0, 0, 0, 0, 1, 2), Place(1, 0, 1, 0, 3), Place(2, 0, 1, 1, 3), Place(3, 1, 0, 0)]);

    [Fact]
    public void ThePlanGoesFromLeftToRight()
    {
        LevelPlanMap map = new(Plan);
        AssertNear(new Vector2(1f / 6f, 0.5f), map.Find(Plan.Places[0]));
        AssertNear(new Vector2(0.5f, 0.25f), map.Find(Plan.Places[1]));
        AssertNear(new Vector2(0.5f, 0.75f), map.Find(Plan.Places[2]));
        AssertNear(new Vector2(5f / 6f, 0.5f), map.Find(Plan.Places[3]));
    }

    [Fact]
    public void TheNameOfALevelIsInItsMiddle()
    {
        LevelPlanMap map = new(Plan);
        Assert.Equal(1f / 3f, map.FindCenter(0), 0.0001f);
        Assert.Equal(5f / 6f, map.FindCenter(1), 0.0001f);
    }

    private static LevelPlanPlace Place(int number, int level, int row, int column, params int[] leadsTo)
    {
        return new LevelPlanPlace(number, level, row, column, "room", $"room-{number}", IsMirrored: false, leadsTo);
    }

    private static void AssertNear(Vector2 expected, Vector2 actual)
    {
        Assert.True(Vector2.Distance(expected, actual) < 0.0001f, $"{actual} is not {expected}.");
    }
}
