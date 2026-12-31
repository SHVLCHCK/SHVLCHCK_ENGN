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

    /// <summary>Numbers this far apart have the same seed. The plans of saved games depend on that, so it stays.</summary>
    [Fact]
    public void NumbersRepeatAfterALongTime()
    {
        LevelPlanMaker maker = new(CreateRules(), CreateRooms());
        Assert.Equal(maker.Make(1).Describe(), maker.Make(1 + 4_194_304).Describe());
    }

    /// <summary>A kind that never comes cannot be the one that repeats.</summary>
    [Fact]
    public void AKindWithZeroNeverComes()
    {
        LevelPlanRow start = new() { Places = 1, Kinds = new Dictionary<string, float> { ["fight"] = 1f } };
        LevelPlanRow pair = new() { Places = 2, Kinds = new Dictionary<string, float> { ["fight"] = 0f, ["gift"] = 1f, ["shop"] = 1f } };
        LevelPlanRules rules = CreateRules() with
        {
            Kinds = new Dictionary<string, LevelPlanKind> { ["fight"] = new() { MayRepeat = true }, ["gift"] = new(), ["shop"] = new() },
            Levels = [new LevelPlanLevel { Rows = [start, pair] }],
        };
        LevelPlanRoom[] rooms = [.. CreateRooms(), new LevelPlanRoom("shop", "shop", null, 3)];
        LevelPlanMaker maker = new(rules, rooms);
        Dictionary<string, LevelPlanRoom> byName = rooms.ToDictionary(room => room.Name);

        Assert.All(Enumerable.Range(1, 50).Select(maker.Make), plan =>
        {
            Assert.Equal(["gift", "shop"], plan.Places.Skip(1).Select(place => place.Kind).Order());
            Assert.Empty(LevelPlanCheck.FindMistakes(plan, rules, byName));
        });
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
    public void ThePlanCheckFindsAPlaceThatIsSomewhereElse()
    {
        AssertFinds("has to be on level 1, row 1", place => place with { Row = place.Row + 1 });
        AssertFinds("has to be on level 1, row 1", place => place with { Row = 99 });
        AssertFinds("has to be on level 1, row 1", place => place with { Level = 99 });
        AssertFinds("has to be on level 1, row 1", place => place with { Column = 7 });
        AssertFinds("Its number is 77", place => place with { Number = 77 }, number: 77);
    }

    /// <summary>It has as many places as the rules say, and every way ends somewhere, but nobody gets to the third row.</summary>
    [Fact]
    public void ThePlanCheckFindsAMissingRow()
    {
        LevelPlanRow row = new() { Places = 1, Kinds = new Dictionary<string, float> { ["fight"] = 1f } };
        LevelPlanRules rules = CreateRules() with { Ways = new LevelPlanWays { Least = 1, Most = 2 }, Levels = [new LevelPlanLevel { Rows = [row, row, row] }] };
        LevelPlan withoutEnd = new(1,
        [
            new(0, 0, 0, 0, "fight", "fight-1", false, [1, 2]),
            new(1, 0, 1, 0, "fight", "fight-2", false, []),
            new(2, 0, 1, 1, "fight", "fight-3", false, []),
        ]);

        LevelPlanMistake mistake = Assert.Single(LevelPlanCheck.FindMistakes(withoutEnd, rules, CreateRooms().ToDictionary(room => room.Name)));

        Assert.Equal(2, mistake.Place?.Number);
        Assert.Contains("has to be on level 1, row 3", mistake.Message, StringComparison.Ordinal);
    }

    /// <summary>The player begins at one place, so nobody could ever get to a second one beside it. Later levels can begin with several.</summary>
    [Fact]
    public void OnlyTheVeryFirstRowNeedsASinglePlace()
    {
        LevelPlanRules rules = CreateRules();
        LevelPlanRow[] rows = [.. rules.Levels[0].Rows];
        LevelPlanLevel wide = new() { Rows = [rows[1], .. rows.Skip(1)] };

        AssertMistake("Level 1, row 1: It has 3 places", rules with { Levels = [wide, rules.Levels[1]] }, CreateRooms());
        Assert.DoesNotContain(
            LevelPlanRulesCheck.FindMistakes(rules with { Levels = [rules.Levels[0], wide] }, CreateRooms()),
            mistake => mistake.Contains("begins", StringComparison.Ordinal));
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

    private static void AssertFinds(string expected, Func<LevelPlanPlace, LevelPlanPlace> change, int? number = null)
    {
        AssertFinds(expected, (place, _) => change(place), number);
    }

    private static void AssertFinds(string expected, Func<LevelPlanPlace, LevelPlan, LevelPlanPlace> change, int? number = null)
    {
        LevelPlanRules rules = CreateRules();
        LevelPlanRoom[] rooms = [.. CreateRooms(), new LevelPlanRoom("narrow", "fight", null, 1)];
        LevelPlan plan = new LevelPlanMaker(rules, CreateRooms()).Make(3);
        LevelPlanPlace[] places = [.. plan.Places];
        int changed = Array.FindIndex(places, place => place.Kind == "fight" && place.LeadsTo.Count > 1);
        places[changed] = change(places[changed], plan);

        LevelPlanMistake[] mistakes = [.. LevelPlanCheck.FindMistakes(plan with { Places = places }, rules, rooms.ToDictionary(room => room.Name))];

        Assert.Contains(mistakes, mistake => mistake.Place?.Number == (number ?? changed) && mistake.Message.Contains(expected, StringComparison.Ordinal));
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
