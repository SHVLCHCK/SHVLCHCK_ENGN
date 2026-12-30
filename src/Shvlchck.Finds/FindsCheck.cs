// 261230_code
// 261230_documentation
namespace Shvlchck.Finds;

/// <summary>
/// Walks through a game in thought: it begins with the start of a new game, and opens, talks and goes on until nothing new can be reached.
/// What is left over is a mistake: a key behind its own door, a thing that nothing gives, a fact that never comes. When keys are used up, it
/// also tries the doors in every order, so that no player gets stuck.
/// </summary>
/// <remarks>
/// It takes the maps, the chests and doors, and what the game says about how facts are set. It does not look at walls that move, or at
/// whether a fight can be won. Run it when the game loads and in a test.
/// </remarks>
public static class FindsCheck
{
    /// <summary>Walks through the game.</summary>
    /// <param name="rules">The things, chests and doors.</param>
    /// <param name="world">The maps, the start, and the ways in which facts are set.</param>
    /// <returns>What was reached, and what is wrong.</returns>
    /// <exception cref="ArgumentException">Thrown when the world names an area that it does not have, or has two areas of one name.</exception>
    public static FindsCheckResult Walk(FindsRules rules, FindsWorld world)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(world);
        WalkPlan plan = WalkPlan.Create(rules, world);
        WalkState most = new(rules, plan.Deeds.Count, keepsAll: true);

        foreach (string fact in world.StartFacts)
        {
            most.AddFact(fact);
        }

        bool[][,]? reached = plan.Ground is null ? null : DoAll(plan, most, _ => true);
        List<string> mistakes = [.. plan.Mistakes];
        mistakes.AddRange(FindUnsourcedThings(rules, plan));

        if (reached is not null)
        {
            mistakes.AddRange(FindUnopened(rules, plan, most, reached));
        }

        List<string> hints = [.. FindUnneededThings(rules, plan, world)];

        if (mistakes.Count == 0 && plan.Ground is not null)
        {
            Stuck.Find(rules, plan, world, most, mistakes, hints);
        }

        return new FindsCheckResult(most.Facts, mistakes, hints);
    }

    /// <summary>Does every deed that the filter lets through, again and again, until none is left that can be done.</summary>
    internal static bool[][,] DoAll(WalkPlan plan, WalkState state, Func<int, bool> isFree)
    {
        while (true)
        {
            bool[][,] reached = plan.Ground!.Reach(name => plan.IsOpenDoor(state, name));
            bool hasProgressed = false;

            for (int index = 0; index < plan.Deeds.Count; index++)
            {
                if (!state.Done[index] && isFree(index) && state.CanDo(plan.Deeds[index], reached))
                {
                    state.Do(index, plan.Deeds[index]);
                    hasProgressed = true;
                }
            }

            if (!hasProgressed)
            {
                return reached;
            }
        }
    }

    private static IEnumerable<string> FindUnsourcedThings(FindsRules rules, WalkPlan plan)
    {
        return rules.Things.Keys
            .Where(thing => !IsGiven(rules, thing))
            .Select(thing => rules.Describe("things", thing, $"No chest holds '{thing}', and nobody gives it. Add it to a chest or to 'gifts'."));
    }

    private static bool IsGiven(FindsRules rules, string thing)
    {
        return rules.Gifts.Values.Contains(thing) || rules.Chests.Values.Any(chest => chest.Holds?.ContainsKey(thing) == true);
    }

    private static IEnumerable<string> FindUnneededThings(FindsRules rules, WalkPlan plan, FindsWorld world)
    {
        HashSet<string> asked = [.. plan.Deeds.SelectMany(deed => deed.NeedsFacts), .. world.Goals];

        return rules.Things.Keys
            .Where(thing => !asked.Contains(FindsRules.GetFoundFact(thing)) && !rules.Takes.Values.Contains(thing)
                && !rules.Chests.Values.Any(chest => chest.NeedsThing == thing) && !rules.Doors.Values.Any(door => door.NeedsThing == thing))
            .Select(thing => rules.Describe("things", thing, $"Nothing needs '{thing}'. That is fine when the game uses it in code."));
    }

    private static IEnumerable<string> FindUnopened(FindsRules rules, WalkPlan plan, WalkState state, bool[][,] reached)
    {
        for (int index = 0; index < plan.Deeds.Count; index++)
        {
            Deed deed = plan.Deeds[index];

            if (deed.Name is not null && !state.Done[index])
            {
                string group = deed.IsDoor ? "doors" : "chests";
                yield return rules.Describe(group, deed.Name, DescribeUnopened(rules, deed, state, reached));
            }
        }
    }

    private static string DescribeUnopened(FindsRules rules, Deed deed, WalkState state, bool[][,] reached)
    {
        string what = $"The {(deed.IsDoor ? "door" : "chest")} '{deed.Name}' never opens";

        if (deed.Tiles is not null && !WalkGround.IsNear(reached[deed.Area], deed.Tiles))
        {
            return $"{what}: no way leads to it from the start, or only through a door that never opens.";
        }

        if (deed.NeedsFacts.FirstOrDefault(fact => !state.Facts.Contains(fact)) is string fact)
        {
            return $"{what}: it needs the fact '{fact}', which never comes.";
        }

        string thing = deed.NeedsThing!;
        string[] holders = [.. rules.Chests.Where(chest => chest.Value.Holds?.ContainsKey(thing) == true).Select(chest => $"'{chest.Key}'")];

        return holders.Length > 0
            ? $"{what}: it needs '{thing}', which is in {string.Join(" and ", holders)}, and that cannot be reached before."
            : $"{what}: it needs '{thing}', and nothing that can be reached gives it.";
    }
}
