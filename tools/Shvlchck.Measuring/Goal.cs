// 261227_code
// 261227_documentation
namespace Shvlchck.Measuring;

/// <summary>From where to where a result is good.</summary>
/// <param name="Least">The smallest good number, or null when there is none.</param>
/// <param name="Most">The largest good number, or null when there is none.</param>
public sealed record Goal(double? Least, double? Most)
{
    /// <summary>
    /// Gets whether the smallest good number itself is not good, such as when something has to be more than nothing.
    /// </summary>
    public bool IsMoreThanLeast { get; init; }

    /// <summary>Says whether a result is good, and how sure that is.</summary>
    /// <param name="share">The result.</param>
    /// <returns>The verdict.</returns>
    public Verdict Judge(MeasuredShare share)
    {
        if (share.Count == 0)
        {
            return Verdict.Unknown;
        }

        bool isClose = IsInside(Least, share) || IsInside(Most, share);
        return IsGood(share.Value)
            ? isClose ? Verdict.MetButClose : Verdict.Met
            : isClose ? Verdict.MissedButClose : Verdict.Missed;
    }

    private static bool IsInside(double? limit, MeasuredShare share)
    {
        return limit > share.Lowest && limit < share.Highest;
    }

    private bool IsGood(double value)
    {
        return (Least is null || (IsMoreThanLeast ? value > Least : value >= Least)) && (Most is null || value <= Most);
    }
}
