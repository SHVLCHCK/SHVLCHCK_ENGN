// 261230_code
// 261230_documentation
namespace Shvlchck.Finds;

/// <summary>
/// Tries what uses something up in every order, and finds an order after which a player cannot get on. It is needed only when keys are
/// used up or things are taken: without that, a player can never lose what they need.
/// </summary>
internal static class Stuck
{
    /// <summary>More ways than this are not tried, and the check says so in a hint.</summary>
    private const int MostWays = 5000;

    public static void Find(
        FindsRules rules, WalkPlan plan, FindsWorld world, WalkState most, List<string> mistakes, List<string> hints)
    {
        HashSet<string> usedUp =
        [
            .. rules.Takes.Values,
            .. plan.Deeds.Where(deed => deed.UsesItUp).Select(deed => deed.NeedsThing!),
        ];

        if (usedUp.Count == 0)
        {
            return;
        }

        bool[] isChoice =
        [
            .. plan.Deeds.Select(deed => (deed.NeedsThing is not null && usedUp.Contains(deed.NeedsThing))
                || deed.SetsFacts.Any(rules.Takes.ContainsKey)),
        ];
        IReadOnlyList<string> goals = world.Goals.Count > 0 ? [.. world.Goals.Where(most.Facts.Contains)] : [.. most.Facts];

        WalkState state = new(rules, plan.Deeds.Count, keepsAll: false);

        foreach (string fact in world.StartFacts)
        {
            state.AddFact(fact);
        }

        FindsCheck.DoAll(plan, state, index => !isChoice[index]);
        bool[] everDone = new bool[plan.Deeds.Count];
        HashSet<string> tried = [];
        Stack<(WalkState State, int[] Path)> open = new();
        open.Push((state, []));

        while (open.TryPop(out (WalkState State, int[] Path) way))
        {
            for (int index = 0; index < everDone.Length; index++)
            {
                everDone[index] |= way.State.Done[index];
            }

            bool[][,] reached = plan.Ground!.Reach(name => plan.IsOpenDoor(way.State, name));
            int[] choices =
            [
                .. Enumerable.Range(0, plan.Deeds.Count)
                    .Where(index => isChoice[index] && !way.State.Done[index] && way.State.CanDo(plan.Deeds[index], reached)),
            ];

            if (choices.Length == 0 && goals.FirstOrDefault(goal => !way.State.Facts.Contains(goal)) is string missing)
            {
                mistakes.Add(Describe(rules, plan, way.State, way.Path, missing));
                return;
            }

            foreach (int choice in choices)
            {
                WalkState next = way.State.Copy();
                next.Do(choice, plan.Deeds[choice]);
                FindsCheck.DoAll(plan, next, index => !isChoice[index]);

                if (tried.Add(string.Concat(next.Done.Select(isDone => isDone ? '1' : '0'))))
                {
                    open.Push((next, [.. way.Path, choice]));
                }
            }

            if (tried.Count > MostWays)
            {
                hints.Add($"{rules.FileName}: there are more than {MostWays} orders in which keys can be used, and not all were tried.");
                return;
            }
        }

        // A door for which there are never enough keys, however one goes about it.
        for (int index = 0; index < plan.Deeds.Count; index++)
        {
            if (plan.Deeds[index] is { Name: string name } deed && most.Done[index] && !everDone[index])
            {
                mistakes.Add(rules.Describe(
                    deed.IsDoor ? "doors" : "chests", name,
                    $"The {(deed.IsDoor ? "door" : "chest")} '{name}' never opens: the '{deed.NeedsThing}' are used up before it."));
            }
        }
    }

    private static string Describe(FindsRules rules, WalkPlan plan, WalkState state, int[] path, string missing)
    {
        Deed[] done = [.. path.Select(index => plan.Deeds[index]).Where(deed => deed.Name is not null)];
        Deed? blocked = plan.Deeds.Where((deed, index) => deed.Name is not null && !state.Done[index])
            .FirstOrDefault(deed => deed.NeedsThing is not null && state.Count(deed.NeedsThing) == 0);

        string message = "A player can get stuck"
            + (done.Length > 0 ? $" who opens {string.Join(", then ", done.Select(deed => $"'{deed.Name}'"))}" : "")
            + (blocked is null ? "" : $": no '{blocked.NeedsThing}' is left for '{blocked.Name}'")
            + $", so '{missing}' never comes.";

        Deed? place = done.LastOrDefault() ?? blocked;

        return place is null
            ? $"{rules.FileName}: {message}"
            : rules.Describe(place.IsDoor ? "doors" : "chests", place.Name!, message);
    }
}
