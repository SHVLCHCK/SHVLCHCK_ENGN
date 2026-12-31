// 261231_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.ActionRoguelite.Plans;

/// <summary>What every plan has in common, for data files. A plan is a way through rooms that splits and comes together again.</summary>
internal sealed record PlanRules
{
    [DataValue("What kinds of places there are. The names are your own, such as fight or treasure, and each room says of which kind it is.")]
    public required IReadOnlyDictionary<string, PlanKind> Kinds { get; init; }

    [DataValue("How many ways lead on from a place, as long as there are so many places to go to.")]
    public required PlanWays Ways { get; init; }

    [DataValue("The levels, from the first to the last. Every way leads to the next row, and from the last row of a level to the next level.")]
    public required IReadOnlyList<PlanLevel> Levels { get; init; }
}

/// <summary>A kind of place.</summary>
internal sealed record PlanKind
{
    [DataValue(
        "True when it can be next to itself, and several times in a row of places. Without it, there is at most one in a row, and none in the row after it.")]
    public bool? MayRepeat { get; init; }
}

/// <summary>How many ways lead on from a place.</summary>
internal sealed record PlanWays
{
    [DataValue("At least so many.", Minimum = 1, Maximum = 9)]
    public required int Least { get; init; }

    [DataValue("At most so many. A room needs as many exits.", Minimum = 1, Maximum = 9)]
    public required int Most { get; init; }
}

/// <summary>A part of a plan.</summary>
internal sealed record PlanLevel
{
    [DataValue("The rows of places, one after another. She goes to one place of each row.")]
    public required IReadOnlyList<PlanRow> Rows { get; init; }
}

/// <summary>Places from which the player chooses one.</summary>
internal sealed record PlanRow
{
    [DataValue("How many places there are.", Minimum = 1, Maximum = 9)]
    public required int Places { get; init; }

    [DataValue("Which kinds they can have, and how often. A kind with 2 comes twice as often as one with 1.")]
    public required IReadOnlyDictionary<string, float> Kinds { get; init; }
}
