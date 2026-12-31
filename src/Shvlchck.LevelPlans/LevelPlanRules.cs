// 261231_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.LevelPlans;

/// <summary>What every plan has in common, for data files. A plan is a way through rooms that splits and comes together again.</summary>
public sealed record LevelPlanRules
{
    /// <summary>Gets the kinds of places, by name.</summary>
    [DataValue("What kinds of places there are. The names are your own, such as fight or treasure, and each room says of which kind it is.")]
    public required IReadOnlyDictionary<string, LevelPlanKind> Kinds { get; init; }

    /// <summary>Gets how many ways lead on from a place.</summary>
    [DataValue("How many ways lead on from a place, as long as there are so many places to go to.")]
    public required LevelPlanWays Ways { get; init; }

    /// <summary>Gets the levels, from the first to the last.</summary>
    [DataValue(
        "The levels, from the first to the last. Every way leads to the next row, and from the last row of a level to the next level. "
        + "The first row of the first level has one place, because the plan begins there.")]
    public required IReadOnlyList<LevelPlanLevel> Levels { get; init; }
}

/// <summary>A kind of place.</summary>
public sealed record LevelPlanKind
{
    /// <summary>Gets whether it can be next to itself, or null for no.</summary>
    [DataValue(
        "True when it can be next to itself, and several times in a row of places. Without it, there is at most one in a row, and none in the row after it.")]
    public bool? MayRepeat { get; init; }
}

/// <summary>How many ways lead on from a place.</summary>
public sealed record LevelPlanWays
{
    /// <summary>Gets the least number of ways.</summary>
    [DataValue("At least so many.", Minimum = 1, Maximum = 9)]
    public required int Least { get; init; }

    /// <summary>Gets the greatest number of ways.</summary>
    [DataValue("At most so many. A room needs as many exits.", Minimum = 1, Maximum = 9)]
    public required int Most { get; init; }
}

/// <summary>A part of a plan.</summary>
public sealed record LevelPlanLevel
{
    /// <summary>Gets the rows of places, one after another.</summary>
    [DataValue("The rows of places, one after another. The player goes to one place of each row.")]
    public required IReadOnlyList<LevelPlanRow> Rows { get; init; }
}

/// <summary>Places from which the player chooses one.</summary>
public sealed record LevelPlanRow
{
    /// <summary>Gets how many places there are.</summary>
    [DataValue("How many places there are.", Minimum = 1, Maximum = 9)]
    public required int Places { get; init; }

    /// <summary>Gets which kinds they can have, and how often.</summary>
    [DataValue("Which kinds they can have, and how often. A kind with 2 comes twice as often as one with 1, and one with 0 never comes.")]
    public required IReadOnlyDictionary<string, float> Kinds { get; init; }
}
