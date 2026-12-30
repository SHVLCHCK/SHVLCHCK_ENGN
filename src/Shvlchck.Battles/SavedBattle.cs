// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Battles;

/// <summary>
/// A battle that was written down in the middle, for a saved game. A game can use it as a part of the record that it saves. The map and the
/// settings of the fighters are not in it, because they come from the files.
/// </summary>
public sealed record SavedBattle
{
    /// <summary>Gets how hard the battle is.</summary>
    [DataValue("How hard the battle is.")]
    public required BattleLevel Level { get; init; }

    /// <summary>Gets the number of the round.</summary>
    [DataValue("The number of the round.", Minimum = 1, Maximum = 1000)]
    public required int Round { get; init; }

    /// <summary>Gets whose turn it is.</summary>
    [DataValue("Whose turn it is.")]
    public required BattleSide Turn { get; init; }

    /// <summary>Gets everybody who takes part, in the order of their numbers.</summary>
    [DataValue("Everybody who takes part, in the order of their numbers.")]
    public required IReadOnlyList<SavedFighter> Fighters { get; init; }
}

/// <summary>A fighter in a <see cref="SavedBattle"/>.</summary>
public sealed record SavedFighter
{
    /// <summary>Gets the name of the kind.</summary>
    [DataValue("The name of the kind of fighter.")]
    public required string Name { get; init; }

    /// <summary>Gets how much health is left.</summary>
    [DataValue("How much health is left.", Minimum = 0, Maximum = 9999)]
    public required int Health { get; init; }

    /// <summary>Gets whether the fighter comes later.</summary>
    [DataValue("Whether the fighter comes later.")]
    public required bool IsWaiting { get; init; }

    /// <summary>Gets the column of the lower left tile.</summary>
    [DataValue("The column of the lower left tile, counted from 0 at the left.", Minimum = 0, Maximum = 1000)]
    public required int Column { get; init; }

    /// <summary>Gets the row of the lower left tile.</summary>
    [DataValue("The row of the lower left tile, counted from 0 at the bottom.", Minimum = 0, Maximum = 1000)]
    public required int Row { get; init; }

    /// <summary>Gets the column where the fighter was before going in this turn.</summary>
    [DataValue("The column where the fighter was before going in this turn.", Minimum = 0, Maximum = 1000)]
    public required int ColumnBefore { get; init; }

    /// <summary>Gets the row where the fighter was before going in this turn.</summary>
    [DataValue("The row where the fighter was before going in this turn.", Minimum = 0, Maximum = 1000)]
    public required int RowBefore { get; init; }

    /// <summary>Gets whether the fighter went in this turn.</summary>
    [DataValue("Whether the fighter went in this turn.")]
    public required bool HasGone { get; init; }

    /// <summary>Gets whether the fighter ran in this turn, and can do nothing else.</summary>
    [DataValue("Whether the fighter ran in this turn, and can do nothing else.")]
    public required bool HasRun { get; init; }

    /// <summary>Gets whether the fighter has done everything in this turn.</summary>
    [DataValue("Whether the fighter has done everything in this turn.")]
    public required bool IsFinished { get; init; }

    /// <summary>Gets how many turns each condition lasts, by its name.</summary>
    [DataValue("How many turns each condition still lasts, by its name.")]
    public required IReadOnlyDictionary<string, int> Conditions { get; init; }

    /// <summary>Gets how often each action with a limit is still possible, by its name.</summary>
    [DataValue("How often each action with a limit is still possible, by its name.")]
    public required IReadOnlyDictionary<string, int> UsesLeft { get; init; }
}
