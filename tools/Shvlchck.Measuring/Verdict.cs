// 261227_code
// 261227_documentation
namespace Shvlchck.Measuring;

/// <summary>Whether a target is met, and whether more games could still change that.</summary>
public enum Verdict
{
    /// <summary>The result is good, and more games would hardly change that.</summary>
    Met,

    /// <summary>The result is good, but the true one can be on the other side of the target.</summary>
    MetButClose,

    /// <summary>The result is not good, but the true one can be.</summary>
    MissedButClose,

    /// <summary>The result is not good, and more games would hardly change that.</summary>
    Missed,

    /// <summary>No game counted.</summary>
    Unknown,
}
