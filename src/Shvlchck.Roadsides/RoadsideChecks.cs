// 270101_code
// 270101_documentation
using System.Globalization;
using Shvlchck.Roads;

namespace Shvlchck.Roadsides;

/// <summary>Finds the mistakes in a plan that a schema cannot find, mostly names that do not exist.</summary>
internal static class RoadsideChecks
{
    public static IEnumerable<string> FindMistakes(RoadsidePlan plan, RoadPlan road, IReadOnlyCollection<string>? surfaceNames)
    {
        foreach ((string owner, string kind) in GetUsedKinds(plan))
        {
            if (!plan.Kinds.ContainsKey(kind))
            {
                yield return $"{owner} needs a kind with the name '{kind}', and there is none. There are: {string.Join(", ", plan.Kinds.Keys)}.";
            }
        }

        foreach ((string name, ThingKind kind) in plan.Kinds)
        {
            if (kind.Depth > kind.Width)
            {
                yield return Format($"The kind '{name}' is {kind.Depth} m deep and only {kind.Width} m wide. Its width decides how much room it gets, so make it the larger one.");
            }

            if (surfaceNames is not null && kind.Solid is SolidPart solid && !surfaceNames.Contains(solid.Surface))
            {
                yield return $"The kind '{name}' needs a surface with the name '{solid.Surface}', and there is none. There are: {string.Join(", ", surfaceNames)}.";
            }
        }

        foreach (string mistake in FindMistakesOfRows(plan.Rows ?? [], road).Concat(FindMistakesOfGroups(plan.Groups ?? [])))
        {
            yield return mistake;
        }
    }

    private static IEnumerable<string> FindMistakesOfRows(IReadOnlyList<ThingRow> rows, RoadPlan road)
    {
        for (int index = 0; index < rows.Count; index++)
        {
            ThingRow row = rows[index];

            if (row.Kinds.Count == 0)
            {
                yield return Format($"Row {index + 1} has no kinds. Name at least one.");
            }

            if (row.From is null != row.To is null)
            {
                yield return Format($"Row {index + 1} has only one of 'from' and 'to'. Give it both, or none for the whole road.");
            }
            else if (row.From is not null && row.From == row.To)
            {
                yield return Format($"Row {index + 1} ends at the point '{row.From}', where it begins. Leave out both for the whole road.");
            }

            foreach (string? name in (string?[])[row.From, row.To])
            {
                if (name is not null && road.Points.All(point => point.Name != name))
                {
                    yield return Format($"Row {index + 1} needs a point of the road with the name '{name}', and there is none.");
                }
            }
        }
    }

    private static IEnumerable<string> FindMistakesOfGroups(IReadOnlyList<ThingGroup> groups)
    {
        for (int index = 0; index < groups.Count; index++)
        {
            if (groups[index].Kinds.Count == 0)
            {
                yield return Format($"Group {index + 1} has no kinds. Name at least one.");
            }

            if (groups[index].Nearest > groups[index].Farthest)
            {
                yield return Format($"Group {index + 1} begins {groups[index].Nearest} m from the road and ends {groups[index].Farthest} m from it. Make 'farthest' larger.");
            }
        }
    }

    private static IEnumerable<(string Owner, string Kind)> GetUsedKinds(RoadsidePlan plan)
    {
        IEnumerable<(string, string)> ofRows = (plan.Rows ?? []).SelectMany((row, index) => row.Kinds.Select(kind => (Format($"Row {index + 1}"), kind)));
        IEnumerable<(string, string)> ofGroups = (plan.Groups ?? []).SelectMany((group, index) => group.Kinds.Select(kind => (Format($"Group {index + 1}"), kind)));
        IEnumerable<(string, string)> ofThings = (plan.Things ?? []).Select((thing, index) => (Format($"Thing {index + 1}"), thing.Kind));
        IEnumerable<(string, string)> ofCorners = plan.CornerSigns is CornerSigns signs ? [("The list of corner signs", signs.Kind)] : [];
        return ofCorners.Concat(ofRows).Concat(ofGroups).Concat(ofThings).Distinct();
    }

    private static string Format(FormattableString text)
    {
        return text.ToString(CultureInfo.InvariantCulture);
    }
}
