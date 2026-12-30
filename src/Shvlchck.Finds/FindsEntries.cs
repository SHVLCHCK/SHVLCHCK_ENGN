// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Finds;

/// <summary>A thing that somebody can carry, such as a key or a honey cake.</summary>
public sealed record ThingEntry
{
    /// <summary>Gets the name that the player sees.</summary>
    [DataValue("The name that the player sees.", Pattern = FindsRules.TextPattern, PatternMeaning = FindsRules.TextPatternMeaning)]
    public required string Name { get; init; }

    /// <summary>Gets a sentence about it.</summary>
    [DataValue("A sentence about it.", Pattern = FindsRules.TextPattern, PatternMeaning = FindsRules.TextPatternMeaning)]
    public required string About { get; init; }

    /// <summary>Gets whether more than one can be carried. Without it, a second one is lost.</summary>
    [DataValue("Whether more than one can be carried. Without it, one at most. A thing that is used up or taken needs it.")]
    public bool? CanBeSeveral { get; init; }
}

/// <summary>What a chest or a door asks for before it opens.</summary>
public abstract record LockEntry
{
    /// <summary>Gets the thing that has to be carried, or null.</summary>
    [DataValue("The thing from 'things' that has to be carried to open it.")]
    public string? NeedsThing { get; init; }

    /// <summary>Gets whether the thing is gone after opening. Without it, the thing is kept.</summary>
    [DataValue("Whether one of the thing is gone after opening. Without it, it is kept.")]
    public bool? UsesItUp { get; init; }

    /// <summary>Gets the facts that all have to be set, or null.</summary>
    [DataValue(
        "The facts that all have to be set before it opens.", Pattern = FindsRules.NamePattern, PatternMeaning = FindsRules.NamePatternMeaning)]
    public IReadOnlyList<string>? NeedsFacts { get; init; }

    /// <summary>Gets what the game can say when it stays shut, or null.</summary>
    [DataValue("What the game can say when it stays shut.", Pattern = FindsRules.TextPattern, PatternMeaning = FindsRules.TextPatternMeaning)]
    public string? LockedSays { get; init; }
}

/// <summary>A chest, which holds things, sets facts, or both, and stays open. It is at one tile of one map, with its name as the mark.</summary>
public sealed record ChestEntry : LockEntry
{
    /// <summary>Gets the things inside, with how many of each, or null.</summary>
    [DataValue("The things inside, by their names in 'things', with how many of each.", Minimum = 1, Maximum = 999)]
    public IReadOnlyDictionary<string, int>? Holds { get; init; }

    /// <summary>Gets the facts that opening it sets, or null.</summary>
    [DataValue("The facts that opening it sets.", Pattern = FindsRules.NamePattern, PatternMeaning = FindsRules.NamePatternMeaning)]
    public IReadOnlyList<string>? Sets { get; init; }
}

/// <summary>A door, which is a wall until it is opened. It is at one or more tiles of one map, with its name as their mark.</summary>
public sealed record DoorEntry : LockEntry;
