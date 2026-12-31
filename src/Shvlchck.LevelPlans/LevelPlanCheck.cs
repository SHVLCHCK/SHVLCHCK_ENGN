// 261231_code
// 261231_documentation
namespace Shvlchck.LevelPlans;

/// <summary>Something that is wrong with a plan.</summary>
/// <param name="Place">The place, or null when it is about the whole plan.</param>
/// <param name="Message">What is wrong.</param>
public readonly record struct LevelPlanMistake(LevelPlanPlace? Place, string Message);

/// <summary>
/// Looks at a finished plan and finds whatever is not as the rules say. It counts again by itself and never asks <see cref="LevelPlanMaker"/>, so it also
/// finds mistakes in that class.
/// </summary>
public static class LevelPlanCheck
{
    /// <summary>Finds all mistakes of a plan.</summary>
    /// <param name="plan">The plan.</param>
    /// <param name="rules">What all plans have in common.</param>
    /// <param name="rooms">The rooms by their names.</param>
    /// <returns>What is wrong, or nothing.</returns>
    public static IEnumerable<LevelPlanMistake> FindMistakes(LevelPlan plan, LevelPlanRules rules, IReadOnlyDictionary<string, LevelPlanRoom> rooms)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(rooms);
        return FindAllMistakes(plan, rules, rooms);
    }

    private static IEnumerable<LevelPlanMistake> FindAllMistakes(LevelPlan plan, LevelPlanRules rules, IReadOnlyDictionary<string, LevelPlanRoom> rooms)
    {
        if (plan.Places.Count != rules.Levels.Sum(level => level.Rows.Sum(row => row.Places)))
        {
            yield return new LevelPlanMistake(null, $"It has {plan.Places.Count} places, which are not as many as in the rules.");
            yield break;
        }

        LevelPlanMistake[] misplaced = [.. FindMisplaced(plan, rules)];

        // Everything else relies on the rows, so with a wrong one it would only find more of the same.
        if (misplaced.Length > 0)
        {
            foreach (LevelPlanMistake mistake in misplaced)
            {
                yield return mistake;
            }

            yield break;
        }

        HashSet<int> reached = [0];

        for (int index = 0; index < plan.Places.Count; index++)
        {
            LevelPlanPlace place = plan.Places[index];

            if (!reached.Contains(index))
            {
                yield return new LevelPlanMistake(place, "No way leads there from the beginning.");
            }

            foreach (string mistake in FindMistakesOfPlace(place, plan, rules, rooms))
            {
                yield return new LevelPlanMistake(place, mistake);
            }

            reached.UnionWith(place.LeadsTo);
        }
    }

    /// <summary>Goes through the rows of the rules, and finds each place of the plan that is not where they say. So no row can be missing.</summary>
    private static IEnumerable<LevelPlanMistake> FindMisplaced(LevelPlan plan, LevelPlanRules rules)
    {
        int index = 0;

        for (int level = 0; level < rules.Levels.Count; level++)
        {
            for (int row = 0; row < rules.Levels[level].Rows.Count; row++)
            {
                for (int column = 0; column < rules.Levels[level].Rows[row].Places; column++)
                {
                    LevelPlanPlace place = plan.Places[index];

                    if (place.Number != index)
                    {
                        yield return new LevelPlanMistake(place, $"Its number is {place.Number}, but in the list of places it has the number {index}.");
                    }

                    if ((place.Level, place.Row, place.Column) != (level, row, column))
                    {
                        yield return new LevelPlanMistake(
                            place,
                            $"By the rules it has to be on level {level + 1}, row {row + 1}, column {column + 1}, "
                            + $"but it is on level {place.Level + 1}, row {place.Row + 1}, column {place.Column + 1}.");
                    }

                    index++;
                }
            }
        }
    }

    private static IEnumerable<string> FindMistakesOfPlace(LevelPlanPlace place, LevelPlan plan, LevelPlanRules rules, IReadOnlyDictionary<string, LevelPlanRoom> rooms)
    {
        LevelPlanPlace[] next = FindNextRow(place, plan);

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

        if (!rooms.TryGetValue(place.Room, out LevelPlanRoom? room))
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

        foreach (LevelPlanPlace other in place.LeadsTo.Select(way => plan.Places[way]))
        {
            if (other.Room == place.Room)
            {
                yield return "The same room comes twice in a row.";
            }

            if (other.Kind == place.Kind && !LevelPlanRulesCheck.MayRepeat(rules, place.Kind))
            {
                yield return $"The kind '{place.Kind}' comes twice in a row.";
            }
        }
    }

    private static LevelPlanPlace[] FindNextRow(LevelPlanPlace place, LevelPlan plan)
    {
        LevelPlanPlace? first = plan.Places.FirstOrDefault(other => (other.Level, other.Row).CompareTo((place.Level, place.Row)) > 0);
        return first is null ? [] : [.. plan.Places.Where(other => (other.Level, other.Row) == (first.Level, first.Row))];
    }
}
