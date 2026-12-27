// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.TurnPlanning;

/// <summary>
/// How much a <see cref="TurnPlanner{TSituation, TMove}"/> compares. More makes it stronger and slower. It can be a part of a data
/// file, such as one for each level of the computer.
/// </summary>
public sealed record TurnPlannerSettings
{
    /// <summary>Gets how many beginnings of its own turn are kept after each move.</summary>
    [DataValue("How many beginnings of a turn are kept after each move.", Minimum = 1, Maximum = 1000)]
    public required int PlansKept { get; init; }

    /// <summary>Gets for how many whole turns the best answer of the other side is imagined. 0 does not think about an answer.</summary>
    [DataValue(
        "For how many whole turns the best answer of the other side is imagined. 0 does not think about an answer.", Minimum = 0, Maximum = 1000)]
    public required int PlansAnswered { get; init; }

    /// <summary>Gets how many beginnings of an answer are kept after each move. Without answers it does not matter.</summary>
    [DataValue("How many beginnings of an answer are kept after each move. Without answers it does not matter.", Minimum = 1, Maximum = 1000)]
    public required int AnswersKept { get; init; }

    /// <summary>Gets how many situations are looked at in one turn. It never looks at more, so this is how long it thinks.</summary>
    [DataValue(
        "How many situations are looked at in one turn at the most, which is how long it thinks.", Minimum = 1, Maximum = 10_000_000)]
    public required int MostSituations { get; init; }

    /// <summary>
    /// Gets how far the score of a plan may be below the best one, so that chance can still choose it. 0 always takes the best one.
    /// </summary>
    [DataValue(
        "How far the score of a plan may be below the best one, so that chance can still choose it. 0 always takes the best one.",
        Minimum = 0,
        Maximum = 1_000_000)]
    public required int AlmostEqual { get; init; }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        ThrowIfOutside(PlansKept, 1, 1000, nameof(PlansKept));
        ThrowIfOutside(PlansAnswered, 0, 1000, nameof(PlansAnswered));
        ThrowIfOutside(AnswersKept, 1, 1000, nameof(AnswersKept));
        ThrowIfOutside(MostSituations, 1, 10_000_000, nameof(MostSituations));
        ThrowIfOutside(AlmostEqual, 0, 1_000_000, nameof(AlmostEqual));
    }

    private static void ThrowIfOutside(int value, int least, int most, string name)
    {
        if (value < least || value > most)
        {
            throw new ArgumentException(FormattableString.Invariant($"{name} is {value}, but it must be from {least} to {most}."), name);
        }
    }
}
