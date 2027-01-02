// 270101_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Enemies;

/// <summary>What a beaten enemy becomes, for data files.</summary>
public sealed record EnemySplit
{
    /// <summary>Gets the kind of enemy that it becomes.</summary>
    [DataValue("The kind of enemy that it becomes, which is another one of this file. Its box must not be larger.")]
    public required string Enemy { get; init; }

    /// <summary>Gets how many of them.</summary>
    [DataValue("How many of them.", Minimum = 1, Maximum = 100)]
    public required int Count { get; init; }
}

/// <summary>What a beaten enemy leaves, for data files.</summary>
public sealed record EnemyLeaves
{
    /// <summary>Gets the name of the thing.</summary>
    [DataValue("The thing, which is one of the 'things' of this file, such as a heart.")]
    public required string Thing { get; init; }

    /// <summary>Gets how likely it is.</summary>
    [DataValue("How likely it is. 1 is always, and 0.1 is once in ten times.", Minimum = 0, Maximum = 1)]
    public required float Chance { get; init; }
}

/// <summary>A thing that lies on the ground until the hero comes, for data files. What it does then is a rule of the game.</summary>
public sealed record DroppedThingSettings
{
    /// <summary>Gets from how far away it flies to the hero.</summary>
    [DataValue(
        "From how far away it flies to the hero, in tiles. With 0, the hero has to walk over it.",
        Minimum = 0,
        Maximum = 1000)]
    public required float FliesWithinTiles { get; init; }

    /// <summary>Gets how fast it flies.</summary>
    [DataValue("How fast it flies to the hero, in tiles per second. Make it faster than the hero.", Minimum = 0.1, Maximum = 1000)]
    public required float TilesPerSecond { get; init; }

    /// <summary>Gets how long it stays, or null for as long as the fight goes on.</summary>
    [DataValue(
        "How long it lies there until it is gone, in seconds. One that flies already stays. Leave it out when it never goes away.",
        Minimum = 0.1,
        Maximum = 3600)]
    public float? Seconds { get; init; }
}
