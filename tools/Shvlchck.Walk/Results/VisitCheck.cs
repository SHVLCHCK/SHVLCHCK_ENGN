// 270101_code
// 270101_documentation
using Shvlchck.Graphics;
using Shvlchck.Walk.Walks;

namespace Shvlchck.Walk.Results;

/// <summary>A visit with what was good before and what is different now.</summary>
/// <param name="Visit">The visit.</param>
/// <param name="Good">What was good, or null for a new stop.</param>
/// <param name="Problems">Everything that is wrong, each as a sentence. Without any, the stop is good.</param>
internal sealed record CheckedVisit(Visit Visit, GoodResult? Good, IReadOnlyList<string> Problems)
{
    public bool IsGood => Problems.Count == 0;
}

/// <summary>Compares a visit with the last good one.</summary>
internal static class VisitCheck
{
    /// <summary>How many values a message names, so that it stays readable.</summary>
    private const int MostNamedValues = 3;

    /// <summary>Finds everything that is different.</summary>
    public static CheckedVisit Check(Visit visit, GoodResult? good)
    {
        List<string> problems = [.. visit.Problems];

        if (good is null)
        {
            problems.Add("There is no good picture yet. Look at the new one, and save it with --accept.");
            return new CheckedVisit(visit, good, problems);
        }

        // Somebody who got lost did less than before, which says nothing new.
        if (visit.Problems.Count == 0 && FindOtherDeed(visit.Deeds, good.Deeds) is string other)
        {
            problems.Add(other);
        }

        if (visit.Picture is Image picture
            && SmallPicture.DescribeDifference(good.Picture, SmallPicture.MakeComparable(picture, visit.Stop.Name)) is string difference)
        {
            problems.Add(difference);
        }

        return new CheckedVisit(visit, good, problems);
    }

    /// <summary>Finds the first thing after which the game was different. What comes later often follows from it.</summary>
    private static string? FindOtherDeed(List<Deed> deeds, IReadOnlyList<Deed> good)
    {
        for (int index = 0; index < Math.Max(deeds.Count, good.Count); index++)
        {
            Deed? now = deeds.ElementAtOrDefault(index);
            Deed? before = good.ElementAtOrDefault(index);

            if (now is null || before is null || now.Action != before.Action || now.Control != before.Control)
            {
                return $"The person did '{now?.ToString() ?? "nothing"}' where they did '{before?.ToString() ?? "nothing"}' before.";
            }

            IReadOnlyList<string> differences = now.State.FindDifferences(before.State);

            if (differences.Count > 0)
            {
                string more = differences.Count > MostNamedValues ? $", and {differences.Count - MostNamedValues} more" : "";
                return $"After '{now}', {string.Join(", ", differences.Take(MostNamedValues))}{more}.";
            }

            if (SmallPicture.DescribeDifference(before.Sketch, now.Sketch) is string difference)
            {
                return $"After '{now}': {difference}";
            }
        }

        return null;
    }
}
