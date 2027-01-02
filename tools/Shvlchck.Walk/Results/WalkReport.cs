// 270101_code
// 270101_documentation
using System.Text;
using Shvlchck.Walk.Walks;

namespace Shvlchck.Walk.Results;

/// <summary>Writes the message at the end of the walk.</summary>
internal static class WalkReport
{
    /// <summary>Names every stop that is not good, what was pressed there, and where both pictures are.</summary>
    /// <param name="visits">All visits.</param>
    /// <param name="getNewPicture">Gives the path of the new picture.</param>
    /// <param name="getGoodPicture">Gives the path of the good picture.</param>
    public static string Write(IReadOnlyList<CheckedVisit> visits, Func<Stop, string> getNewPicture, Func<Stop, string> getGoodPicture)
    {
        CheckedVisit[] bad = [.. visits.Where(visit => !visit.IsGood)];

        if (bad.Length == 0)
        {
            return $"All {visits.Count} stops are as good as before.";
        }

        StringBuilder text = new();
        text.AppendLine($"{bad.Length} of {visits.Count} stops are not as before:");

        foreach (CheckedVisit one in bad)
        {
            Stop stop = one.Visit.Stop;
            text.AppendLine().AppendLine($"{stop.Name} ({stop.Title}), played with the {stop.Manner.ToString().ToLowerInvariant()}");

            foreach (string problem in one.Problems)
            {
                text.AppendLine($"  {problem}");
            }

            string pressed = string.Join(", ", one.Visit.Deeds.Where(deed => deed.Control.Length > 0));
            text.AppendLine($"  Pressed: {(pressed.Length > 0 ? pressed : "nothing")}");
            text.AppendLine($"  New picture: {(one.Visit.Picture is null ? "none" : getNewPicture(stop))}");
            text.AppendLine($"  Good picture: {(one.Good is null ? "none" : getGoodPicture(stop))}");
        }

        return text.ToString().TrimEnd();
    }
}
