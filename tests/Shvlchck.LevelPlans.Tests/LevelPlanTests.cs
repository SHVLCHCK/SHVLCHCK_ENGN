// 261231_code
// 261231_documentation
namespace Shvlchck.LevelPlans.Tests;

/// <summary>The part that makes plans from a number..</summary>
public sealed class LevelPlanTests
{
    [Fact]
    public void AnotherNumberGivesAnotherPlan()
    {
        LevelPlanMaker maker = new(CreateRules(), CreateRooms());
        string[] plans = [.. Enumerable.Range(1, 200).Select(number => maker.Make(number).Describe())];
        Assert.True(plans.Distinct().Count() > 190, $"Only {plans.Distinct().Count()} of 200 plans are different.");
    }

    /// <summary>The order in a folder can be different on another computer.</summary>
    [Fact]
    public void TheOrderOfTheRoomsMakesNoDifference()
    {
        LevelPlanRoom[] rooms = CreateRooms();
        LevelPlanMaker maker = new(CreateRules(), rooms);
        LevelPlanMaker other = new(CreateRules(), [.. rooms.Reverse()]);
        Assert.Equal(maker.Make(8).Describe(), other.Make(8).Describe());
    }

    [Fact]
    public void EveryPlaceHasASeedOfItsOwn()
    {
        LevelPlanMaker maker = new(CreateRules(), CreateRooms());
        int[] seeds = [.. Enumerable.Range(1, 50).SelectMany(number => maker.Make(number).Places.Select(place => maker.Make(number).GetSeed(place.Number)))];
        Assert.Equal(seeds.Length, seeds.Distinct().Count());
        Assert.DoesNotContain(LevelPlan.FindSeed(1), seeds);
    }

    [Fact]
    public void PlansFollowTheirRules()
    {
        LevelPlanRules rules = CreateRules();
        LevelPlanRoom[] rooms = CreateRooms();
        LevelPlanMaker maker = new(rules, rooms);
        Dictionary<string, LevelPlanRoom> byName = rooms.ToDictionary(room => room.Name);

        Assert.Empty(LevelPlanRulesCheck.FindMistakes(rules, rooms));
        Assert.Empty(Enumerable.Range(1, 500).SelectMany(number => LevelPlanCheck.FindMistakes(maker.Make(number), rules, byName)));
    }

    /// <summary>The check counts by itself, so it has to find every mistake that somebody puts into a good plan.</summary>
    [Fact]
    public void ThePlanCheckFindsWhatIsWrong()
    {
        AssertFinds("does not lead to a place of the next row", place => place with { LeadsTo = [0, 1] });
        AssertFinds("there have to be", place => place with { LeadsTo = [place.LeadsTo[0]] });
        AssertFinds("There is no room 'cave'", place => place with { Room = "cave" });
        AssertFinds("Its sign says 'gift'", place => place with { Kind = "gift" });
        AssertFinds("exits", place => place with { Room = "narrow" });
        AssertFinds("The same room comes twice", (place, plan) => place with { Room = plan.Places[place.LeadsTo[0]].Room });
    }

    [Fact]
    public void RulesThatCannotWorkAreNamed()
    {
        LevelPlanRules rules = CreateRules();
        LevelPlanRoom[] rooms = CreateRooms();

        AssertMistake("'least' is 3", rules with { Ways = new LevelPlanWays { Least = 3, Most = 2 } }, rooms);
        AssertMistake("which is not one of 'fight', 'gift'", rules, [.. rooms, new LevelPlanRoom("lake", "swim", null, 3)]);
        AssertMistake("There is no level", rules with { Levels = [] }, rooms);
        AssertMistake("There is no kind 'sing'", ChangeRow(rules, row => row with { Kinds = new Dictionary<string, float> { ["sing"] = 1f } }), rooms);
        AssertMistake("Add one that may repeat", ChangeRow(rules, row => row with { Kinds = new Dictionary<string, float> { ["gift"] = 1f } }), rooms);
        AssertMistake("rooms of the kind 'fight'", rules, [.. rooms.Where(room => room.Kind != "fight")]);
        AssertMistake("ways can lead there", ChangeRow(rules, row => row with { Places = 9 }), rooms);
    }

    private static void AssertMistake(string expected, LevelPlanRules rules, LevelPlanRoom[] rooms)
    {
        Assert.Contains(LevelPlanRulesCheck.FindMistakes(rules, rooms), mistake => mistake.Contains(expected, StringComparison.Ordinal));
    }

    private static void AssertFinds(string expected, Func<LevelPlanPlace, LevelPlanPlace> change)
    {
        AssertFinds(expected, (place, _) => change(place));
    }

    private static void AssertFinds(string expected, Func<LevelPlanPlace, LevelPlan, LevelPlanPlace> change)
    {
        LevelPlanRules rules = CreateRules();
        LevelPlanRoom[] rooms = [.. CreateRooms(), new LevelPlanRoom("narrow", "fight", null, 1)];
        LevelPlan plan = new LevelPlanMaker(rules, CreateRooms()).Make(3);
        LevelPlanPlace[] places = [.. plan.Places];
        int changed = Array.FindIndex(places, place => place.Kind == "fight" && place.LeadsTo.Count > 1);
        places[changed] = change(places[changed], plan);

        LevelPlanMistake[] mistakes = [.. LevelPlanCheck.FindMistakes(plan with { Places = places }, rules, rooms.ToDictionary(room => room.Name))];

        Assert.Contains(mistakes, mistake => mistake.Place?.Number == changed && mistake.Message.Contains(expected, StringComparison.Ordinal));
    }

    private static LevelPlanRules ChangeRow(LevelPlanRules rules, Func<LevelPlanRow, LevelPlanRow> change)
    {
        LevelPlanRow[] rows = [.. rules.Levels[0].Rows];
        rows[1] = change(rows[1]);
        return rules with { Levels = [new LevelPlanLevel { Rows = rows }, .. rules.Levels.Skip(1)] };
    }

    private static LevelPlanRules CreateRules()
    {
        Dictionary<string, float> one = new() { ["fight"] = 1f };
        Dictionary<string, float> both = new() { ["fight"] = 2f, ["gift"] = 1f };
        LevelPlanLevel level = new()
        {
            Rows = [new LevelPlanRow { Places = 1, Kinds = one }, new LevelPlanRow { Places = 3, Kinds = both }, new LevelPlanRow { Places = 2, Kinds = both }],
        };
        return new LevelPlanRules
        {
            Kinds = new Dictionary<string, LevelPlanKind> { ["fight"] = new() { MayRepeat = true }, ["gift"] = new() },
            Ways = new LevelPlanWays { Least = 2, Most = 3 },
            Levels = [level, level],
        };
    }

    private static LevelPlanRoom[] CreateRooms()
    {
        return
        [
            .. Enumerable.Range(1, 7).Select(number => new LevelPlanRoom($"fight-{number}", "fight", null, 3)),
            new LevelPlanRoom("gift-1", "gift", [1], 3),
            new LevelPlanRoom("gift-2", "gift", [2], 3),
        ];
    }
}
