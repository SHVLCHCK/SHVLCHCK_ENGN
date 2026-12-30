// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Enemies;

/// <summary>One stage of a boss, for data files. When its health is used up, the next one begins, and the last one ends the fight.</summary>
public sealed record BossStage
{
    /// <summary>Gets how much health it has in this stage.</summary>
    [DataValue(
        "How much health it has in this stage. When it is used up, the next stage begins with its own. A blow never takes health from two stages.",
        Minimum = 1,
        Maximum = 1000000)]
    public required int Health { get; init; }

    /// <summary>Gets the move with which the stage begins, or null for none.</summary>
    [DataValue(
        "A move with which the stage begins, such as a roar. It cuts short whatever goes on. Leave it out when the stage begins without one.")]
    public string? BeginsWith { get; init; }

    /// <summary>Gets the moves.</summary>
    [DataValue(
        "The moves, one after the other, and then from the beginning again, so that the player can learn them. The same move can be in it "
            + "several times.")]
    public required IReadOnlyList<string> Moves { get; init; }

    /// <summary>Gets whether chance picks the moves, or null for no.</summary>
    [DataValue("Whether chance picks one of the 'moves' each time instead. One that is in the list twice comes twice as often. Leave it out for no.")]
    public bool? PicksByChance { get; init; }

    /// <summary>Gets how long it waits between two moves.</summary>
    [DataValue("How long it waits between two moves, in seconds. 'tempo' does not change it, because each stage has its own.", Minimum = 0, Maximum = 3600)]
    public required float SecondsBetweenMoves { get; init; }

    /// <summary>Gets how fast it is, or null for 1.</summary>
    [DataValue(
        "How fast it is in this stage. With 1.25, warnings, dashes and pauses in its moves take 1.25 times less long. No warning gets shorter than "
            + "0.4 seconds, and an open rest never gets shorter. Leave it out for 1.",
        Minimum = 0.25,
        Maximum = 4)]
    public float? Tempo { get; init; }
}
