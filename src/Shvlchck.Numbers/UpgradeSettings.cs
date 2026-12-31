// 261231_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.Numbers;

/// <summary>An upgrade that somebody can have several times, for data files.</summary>
/// <remarks>A game makes its own record from it for what only this game says about an upgrade, such as its picture and its sentence.</remarks>
public record UpgradeSettings
{
    /// <summary>Gets how often somebody can have it.</summary>
    [DataValue("How often it can be chosen. Each time counts more.", Minimum = 1, Maximum = 100)]
    public required int Most { get; init; }

    /// <summary>Gets what it does each time.</summary>
    [DataValue("What it does to the numbers.")]
    public required IReadOnlyList<NumberChange> Changes { get; init; }
}
