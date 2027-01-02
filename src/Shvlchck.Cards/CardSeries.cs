// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Cards;

/// <summary>Cards that go through the same numbers in several groups, such as the four suits of a usual deck.</summary>
public sealed record CardSeries
{
    /// <summary>Gets the names of the groups, such as colors or suits.</summary>
    [DataValue("The names of the groups, such as colors or suits. Each group has all the numbers.")]
    public required IReadOnlyList<string> Groups { get; init; }

    /// <summary>Gets the first number of each group.</summary>
    [DataValue("The first number of each group.", Minimum = -1000, Maximum = 1000)]
    public required int LowestNumber { get; init; }

    /// <summary>Gets the last number of each group.</summary>
    [DataValue("The last number of each group.", Minimum = -1000, Maximum = 1000)]
    public required int HighestNumber { get; init; }

    /// <summary>Gets how often each card is in the deck.</summary>
    [DataValue("How often each of these cards is in the deck.", Minimum = 1, Maximum = 100)]
    public required int Copies { get; init; }
}
