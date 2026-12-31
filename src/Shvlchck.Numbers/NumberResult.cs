// 261231_code
// 261231_documentation
namespace Shvlchck.Numbers;

/// <summary>What a number has become, and why.</summary>
/// <param name="Start">What it was before anything changed it.</param>
/// <param name="Value">What it is now, within its limits.</param>
/// <param name="Reasons">Every step from the start to the value, in the order in which they count.</param>
public sealed record NumberResult(float Start, float Value, IReadOnlyList<NumberReason> Reasons);

/// <summary>One step on the way to a number.</summary>
/// <param name="Source">The name of what changed it, or <see cref="Limit"/>.</param>
/// <param name="Before">The number before this step.</param>
/// <param name="After">The number after this step.</param>
public sealed record NumberReason(string Source, float Before, float After)
{
    /// <summary>The source of the last step when the number would have become too small or too large.</summary>
    public const string Limit = "limit";
}

/// <summary>What one more upgrade does to a number.</summary>
/// <param name="Number">The name of the number.</param>
/// <param name="Before">What it is now.</param>
/// <param name="After">What it would be.</param>
public readonly record struct NumberStep(string Number, float Before, float After);
