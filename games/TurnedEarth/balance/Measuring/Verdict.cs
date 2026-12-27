// 261227_code
// 261227_documentation
namespace Shvlchck.Games.TurnedEarth.Balance.Measuring;

/// <summary>Whether a target is met, and whether more battles could still change that.</summary>
internal enum Verdict
{
    Met,

    /// <summary>The result is good, but the true one can be on the other side of the target.</summary>
    MetButClose,

    /// <summary>The result is not good, but the true one can be.</summary>
    MissedButClose,

    Missed,

    /// <summary>No battle counted.</summary>
    Unknown,
}

/// <summary>From where to where a result is good.</summary>
/// <param name="Least">The smallest good number, or null.</param>
/// <param name="Most">The largest good number, or null.</param>
internal sealed record Goal(double? Least, double? Most)
{
    /// <summary>True when the smallest good number itself is not good, such as when something has to be more than nothing.</summary>
    public bool IsMoreThanLeast { get; init; }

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
