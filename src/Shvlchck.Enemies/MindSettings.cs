// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Enemies;

/// <summary>What an enemy does before it notices anybody, for data files.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(StrollBefore), "stroll")]
[JsonDerivedType(typeof(StandBefore), "stand")]
public abstract record EnemyBefore
{
    private protected EnemyBefore()
    {
    }
}

/// <summary>It strolls around the place where it was brought into the fight.</summary>
public sealed record StrollBefore : EnemyBefore
{
    /// <summary>Gets how far from its home it strolls.</summary>
    [DataValue("How far from its home it strolls to each side, in tiles.", Minimum = 0.1, Maximum = 1000)]
    public required float Tiles { get; init; }

    /// <summary>Gets how long it rests between two ways.</summary>
    [DataValue("How long it stands still between two ways, in seconds. Each time it is different.")]
    public required SecondsBetween SecondsOfRest { get; init; }

    /// <summary>Gets how much of its speed it uses, or null for 0.4.</summary>
    [DataValue("How much of its speed it uses meanwhile. Leave it out for 0.4, which looks calm.", Minimum = 0.05, Maximum = 1)]
    public float? SpeedShare { get; init; }
}

/// <summary>It stands where it was brought into the fight, such as a guard.</summary>
public sealed record StandBefore : EnemyBefore;

/// <summary>When an enemy notices somebody, and when it gives up, for data files.</summary>
public sealed record EnemyNotices
{
    /// <summary>Gets how far it can see.</summary>
    [DataValue("How far it can see, in tiles. No wall can be in the way. A hit wakes it from any distance.", Minimum = 0.1, Maximum = 1000)]
    public required float WithinTiles { get; init; }

    /// <summary>Gets beyond which distance it gives up, or null for never.</summary>
    [DataValue(
        "From which distance on it gives up and goes home, in tiles. It must not be less than 'withinTiles'. About twice as much feels fair. "
            + "Leave it out when it never gives up.",
        Minimum = 0.1,
        Maximum = 10000)]
    public float? GivesUpBeyondTiles { get; init; }
}

/// <summary>One attack of an enemy, for data files.</summary>
public sealed record EnemyAttack
{
    /// <summary>Gets the name of the move.</summary>
    [DataValue("The move, which is one of those in the file with the moves, such as moves.json.")]
    public required string Move { get; init; }

    /// <summary>Gets from which distance on it can begin.</summary>
    [DataValue(
        "From which distance on it can begin, in tiles from middle to middle. Make it a little less than the attack reaches, because nobody "
            + "stands still.",
        Minimum = 0.1,
        Maximum = 1000)]
    public required float WithinTiles { get; init; }

    /// <summary>Gets whether it is meant that the attack comes without a warning, or null for no.</summary>
    [DataValue(
        "Whether it is meant that the attack comes without a 'warn' before it. Nobody can avoid such an attack, so without this entry it counts "
            + "as a mistake.")]
    public bool? ComesWithoutWarning { get; init; }
}

/// <summary>A time that is chosen anew each time, for data files.</summary>
public sealed record SecondsBetween
{
    /// <summary>Gets the shortest time.</summary>
    [DataValue("The shortest time, in seconds.", Minimum = 0, Maximum = 3600)]
    public required float Least { get; init; }

    /// <summary>Gets the longest time.</summary>
    [DataValue("The longest time, in seconds. It must not be less than 'least'.", Minimum = 0, Maximum = 3600)]
    public required float Most { get; init; }
}
