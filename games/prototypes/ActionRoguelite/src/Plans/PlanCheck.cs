// 261231_code
// 261231_documentation
namespace Shvlchck.Games.ActionRoguelite.Plans;

/// <summary>Something that is wrong with a plan.</summary>
/// <param name="Place">The place, or null when it is about the whole plan.</param>
/// <param name="Message">What is wrong.</param>
internal readonly record struct PlanMistake(PlanPlace? Place, string Message);

/// <summary>
/// Looks at a finished plan and finds whatever is not as the rules say. It counts again by itself and never asks <see cref="PlanMaker"/>, so it also
/// finds mistakes in that class.
/// </summary>
internal static class PlanCheck
{
    /// <summary>Finds all mistakes of a plan.</summary>
    /// <param name="plan">The plan.</param>
    /// <param name="rules">What all plans have in common.</param>
    /// <param name="rooms">The rooms by their names.</param>
    public static IEnumerable<PlanMistake> FindMistakes(Plan plan, PlanRules rules, IReadOnlyDictionary<string, PlanRoom> rooms)
    {
        if (plan.Places.Count != rules.Levels.Sum(level => level.Rows.Sum(row => row.Places)))
        {
            yield return new PlanMistake(null, $"It has {plan.Places.Count} places, which are not as many as in the rules.");
            yield break;
        }

        HashSet<int> reached = [0];

        for (int index = 0; index < plan.Places.Count; index++)
        {
            PlanPlace place = plan.Places[index];

            if (place.Number != index || !reached.Contains(index))
            {
                yield return new PlanMistake(place, "No way leads there from the beginning.");
            }

            foreach (string mistake in FindMistakesOfPlace(place, plan, rules, rooms))
            {
                yield return new PlanMistake(place, mistake);
            }

            reached.UnionWith(place.LeadsTo);
        }
    }

    private static IEnumerable<string> FindMistakesOfPlace(PlanPlace place, Plan plan, PlanRules rules, IReadOnlyDictionary<string, PlanRoom> rooms)
    {
        PlanPlace[] next = FindNextRow(place, plan);

        // Every way leads one row on, and only the last row has none. So whoever goes on always gets to the end.
        if (place.LeadsTo.Any(way => !next.Any(other => other.Number == way)) || place.LeadsTo.Distinct().Count() != place.LeadsTo.Count)
        {
            yield return "One of its ways does not lead to a place of the next row.";
            yield break;
        }

        int least = Math.Min(rules.Ways.Least, next.Length);
        int most = Math.Min(rules.Ways.Most, next.Length);

        if (place.LeadsTo.Count < least || place.LeadsTo.Count > most)
        {
            yield return $"It has {place.LeadsTo.Count} ways, but there have to be {least} to {most}.";
        }

        if (!rooms.TryGetValue(place.Room, out PlanRoom? room))
        {
            yield return $"There is no room '{place.Room}'.";
            yield break;
        }

        if (room.Kind != place.Kind)
        {
            yield return $"Its sign says '{place.Kind}', but the room is of the kind '{room.Kind}'.";
        }

        if (!rules.Levels[place.Level].Rows[place.Row].Kinds.ContainsKey(place.Kind) || !room.FitsLevel(place.Level))
        {
            yield return $"This room or its kind '{place.Kind}' must not be on level {place.Level + 1}.";
        }

        if (room.ExitCount < place.LeadsTo.Count)
        {
            yield return $"{place.LeadsTo.Count} ways lead on, but the room has only {room.ExitCount} exits.";
        }

        foreach (PlanPlace other in place.LeadsTo.Select(way => plan.Places[way]))
        {
            if (other.Room == place.Room)
            {
                yield return "The same room comes twice in a row.";
            }

            if (other.Kind == place.Kind && !PlanRulesCheck.MayRepeat(rules, place.Kind))
            {
                yield return $"The kind '{place.Kind}' comes twice in a row.";
            }
        }
    }

    private static PlanPlace[] FindNextRow(PlanPlace place, Plan plan)
    {
        PlanPlace? first = plan.Places.FirstOrDefault(other => (other.Level, other.Row).CompareTo((place.Level, place.Row)) > 0);
        return first is null ? [] : [.. plan.Places.Where(other => (other.Level, other.Row) == (first.Level, first.Row))];
    }
}
