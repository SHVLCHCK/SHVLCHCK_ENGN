// 261231_code
// 261231_documentation
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Plans;

namespace Shvlchck.ActionRoguelite.Tests.Nights;

/// <summary>The part that makes plans from a number. Most tests give it rules and rooms of their own, because it knows nothing about this game.</summary>
public sealed class PlanTests
{
    private const string SavedPlansFolder = "SavedPlans";

    /// <summary>
    /// A number has to give the same night on every computer and in every version, so these are compared with files. When a room is added or the rules
    /// change, all nights are others. Then look at the new files in the folder of the test, and copy them over the saved ones.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(4711)]
    [InlineData(10000)]
    public void ANumberGivesTheSavedPlan(int number)
    {
        using GameData data = TestRoom.OpenGame();
        string plan = TestRoom.LoadTunnels(data).MakePlan(number).Describe();
        string fileName = $"{number}.txt";
        Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "NewPlans"));
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "NewPlans", fileName), plan);

        string saved = Path.Combine(AppContext.BaseDirectory, "Nights", SavedPlansFolder, fileName);
        Assert.True(File.Exists(saved), $"There is no saved plan {fileName}. The new one is in {AppContext.BaseDirectory}NewPlans.");
        Assert.Equal(File.ReadAllText(saved).ReplaceLineEndings("\n"), plan);
    }

    [Fact]
    public void AnotherNumberGivesAnotherPlan()
    {
        PlanMaker maker = new(CreateRules(), CreateRooms());
        string[] plans = [.. Enumerable.Range(1, 200).Select(number => maker.Make(number).Describe())];
        Assert.True(plans.Distinct().Count() > 190, $"Only {plans.Distinct().Count()} of 200 plans are different.");
    }

    /// <summary>The order in a folder can be different on another computer.</summary>
    [Fact]
    public void TheOrderOfTheRoomsMakesNoDifference()
    {
        PlanRoom[] rooms = CreateRooms();
        PlanMaker maker = new(CreateRules(), rooms);
        PlanMaker other = new(CreateRules(), [.. rooms.Reverse()]);
        Assert.Equal(maker.Make(8).Describe(), other.Make(8).Describe());
    }

    [Fact]
    public void EveryPlaceHasASeedOfItsOwn()
    {
        PlanMaker maker = new(CreateRules(), CreateRooms());
        int[] seeds = [.. Enumerable.Range(1, 50).SelectMany(number => maker.Make(number).Places.Select(place => maker.Make(number).GetSeed(place.Number)))];
        Assert.Equal(seeds.Length, seeds.Distinct().Count());
        Assert.DoesNotContain(Plan.FindSeed(1), seeds);
    }

    [Fact]
    public void PlansFollowTheirRules()
    {
        PlanRules rules = CreateRules();
        PlanRoom[] rooms = CreateRooms();
        PlanMaker maker = new(rules, rooms);
        Dictionary<string, PlanRoom> byName = rooms.ToDictionary(room => room.Name);

        Assert.Empty(PlanRulesCheck.FindMistakes(rules, rooms));
        Assert.Empty(Enumerable.Range(1, 500).SelectMany(number => PlanCheck.FindMistakes(maker.Make(number), rules, byName)));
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
        PlanRules rules = CreateRules();
        PlanRoom[] rooms = CreateRooms();

        AssertMistake("'least' is 3", rules with { Ways = new PlanWays { Least = 3, Most = 2 } }, rooms);
        AssertMistake("which is not one of 'fight', 'gift'", rules, [.. rooms, new PlanRoom("lake", "swim", null, 3)]);
        AssertMistake("There is no level", rules with { Levels = [] }, rooms);
        AssertMistake("There is no kind 'sing'", ChangeRow(rules, row => row with { Kinds = new Dictionary<string, float> { ["sing"] = 1f } }), rooms);
        AssertMistake("Add one that may repeat", ChangeRow(rules, row => row with { Kinds = new Dictionary<string, float> { ["gift"] = 1f } }), rooms);
        AssertMistake("rooms of the kind 'fight'", rules, [.. rooms.Where(room => room.Kind != "fight")]);
        AssertMistake("ways can lead there", ChangeRow(rules, row => row with { Places = 9 }), rooms);
    }

    private static void AssertMistake(string expected, PlanRules rules, PlanRoom[] rooms)
    {
        Assert.Contains(PlanRulesCheck.FindMistakes(rules, rooms), mistake => mistake.Contains(expected, StringComparison.Ordinal));
    }

    private static void AssertFinds(string expected, Func<PlanPlace, PlanPlace> change)
    {
        AssertFinds(expected, (place, _) => change(place));
    }

    private static void AssertFinds(string expected, Func<PlanPlace, Plan, PlanPlace> change)
    {
        PlanRules rules = CreateRules();
        PlanRoom[] rooms = [.. CreateRooms(), new PlanRoom("narrow", "fight", null, 1)];
        Plan plan = new PlanMaker(rules, CreateRooms()).Make(3);
        PlanPlace[] places = [.. plan.Places];
        int changed = Array.FindIndex(places, place => place.Kind == "fight" && place.LeadsTo.Count > 1);
        places[changed] = change(places[changed], plan);

        PlanMistake[] mistakes = [.. PlanCheck.FindMistakes(plan with { Places = places }, rules, rooms.ToDictionary(room => room.Name))];

        Assert.Contains(mistakes, mistake => mistake.Place?.Number == changed && mistake.Message.Contains(expected, StringComparison.Ordinal));
    }

    private static PlanRules ChangeRow(PlanRules rules, Func<PlanRow, PlanRow> change)
    {
        PlanRow[] rows = [.. rules.Levels[0].Rows];
        rows[1] = change(rows[1]);
        return rules with { Levels = [new PlanLevel { Rows = rows }, .. rules.Levels.Skip(1)] };
    }

    private static PlanRules CreateRules()
    {
        Dictionary<string, float> one = new() { ["fight"] = 1f };
        Dictionary<string, float> both = new() { ["fight"] = 2f, ["gift"] = 1f };
        PlanLevel level = new()
        {
            Rows = [new PlanRow { Places = 1, Kinds = one }, new PlanRow { Places = 3, Kinds = both }, new PlanRow { Places = 2, Kinds = both }],
        };
        return new PlanRules
        {
            Kinds = new Dictionary<string, PlanKind> { ["fight"] = new() { MayRepeat = true }, ["gift"] = new() },
            Ways = new PlanWays { Least = 2, Most = 3 },
            Levels = [level, level],
        };
    }

    private static PlanRoom[] CreateRooms()
    {
        return
        [
            .. Enumerable.Range(1, 7).Select(number => new PlanRoom($"fight-{number}", "fight", null, 3)),
            new PlanRoom("gift-1", "gift", [1], 3),
            new PlanRoom("gift-2", "gift", [2], 3),
        ];
    }
}
