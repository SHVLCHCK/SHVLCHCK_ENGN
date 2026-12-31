// 261231_code
// 261231_documentation
using Shvlchck.LevelPlans;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A cave with three rows of rooms. The player chooses the way in the first two.</summary>
internal static class CavePlan
{
    private static readonly LevelPlanRules Rules = new()
    {
        Kinds = new Dictionary<string, LevelPlanKind> { ["bats"] = new() { MayRepeat = true }, ["pond"] = new(), ["treasure"] = new() },
        Ways = new LevelPlanWays { Least = 1, Most = 2 },
        Levels =
        [
            new LevelPlanLevel
            {
                Rows =
                [
                    new LevelPlanRow { Places = 1, Kinds = new Dictionary<string, float> { ["bats"] = 1f } },
                    new LevelPlanRow { Places = 2, Kinds = new Dictionary<string, float> { ["bats"] = 1f, ["pond"] = 2f } },
                    new LevelPlanRow { Places = 1, Kinds = new Dictionary<string, float> { ["treasure"] = 1f } },
                ],
            },
        ],
    };

    // The last number says how many ways can lead out of the room.
    private static readonly LevelPlanRoom[] Rooms =
    [
        new("low-cave", "bats", Levels: null, ExitCount: 2),
        new("high-cave", "bats", Levels: null, ExitCount: 2),
        new("long-cave", "bats", Levels: null, ExitCount: 2),
        new("dark-pond", "pond", Levels: null, ExitCount: 1),
        new("gold-room", "treasure", Levels: null, ExitCount: 1),
    ];

    /// <summary>The same number always gives the same cave.</summary>
    public static LevelPlan Make(int number)
    {
        return new LevelPlanMaker(Rules, Rooms).Make(number);
    }

    /// <summary>Walks through the cave, and takes the first way out of each room.</summary>
    public static IEnumerable<string> Walk(LevelPlan plan)
    {
        LevelPlanPlace place = plan.Places[0];
        yield return place.Room;

        while (place.LeadsTo.Count > 0)
        {
            place = plan.Places[place.LeadsTo[0]];
            yield return place.Room;
        }
    }

    public static IReadOnlyList<string> FindMistakes()
    {
        return [.. LevelPlanRulesCheck.FindMistakes(Rules, Rooms)];
    }
}
