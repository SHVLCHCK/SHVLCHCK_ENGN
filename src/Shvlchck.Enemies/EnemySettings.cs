// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.TopDown;

namespace Shvlchck.Enemies;

/// <summary>One kind of enemy, for data files.</summary>
public sealed record EnemySettings
{
    /// <summary>Gets how much health it has.</summary>
    [DataValue("How much health it has.", Minimum = 1, Maximum = 1000000)]
    public required int Health { get; init; }

    /// <summary>Gets the size of its body.</summary>
    [DataValue(
        "The box around its feet. Walls stop it, attacks hit it, and others make room for it. To find a way around walls, it can be at most "
            + "0.95 tiles wide and high. The picture can be larger.")]
    public required BoxSize Box { get; init; }

    /// <summary>Gets how it gets around.</summary>
    [DataValue("How it gets around.")]
    public required EnemyMovement Goes { get; init; }

    /// <summary>Gets what a hit does to it.</summary>
    [DataValue("What a hit does to it, apart from taking health.")]
    public required WhenHit WhenHit { get; init; }

    /// <summary>Gets how long it can still be seen after it was beaten.</summary>
    [DataValue(
        "How long it can still be seen after it was beaten, in seconds, such as for falling over. Nothing can hit it anymore.",
        Minimum = 0,
        Maximum = 60)]
    public required float BeatenSeconds { get; init; }

    internal FighterSettings CreateFighterSettings()
    {
        return new FighterSettings { Health = Health, WhenHit = WhenHit, BeatenSeconds = BeatenSeconds };
    }
}

/// <summary>How an enemy gets around, for data files.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(EnemyWalk), "walk")]
public abstract record EnemyMovement
{
    private protected EnemyMovement()
    {
    }
}

/// <summary>Walking in every direction, for a game that is seen from above. It knows the way around walls.</summary>
public sealed record EnemyWalk : EnemyMovement
{
    /// <summary>Gets the full speed.</summary>
    [DataValue("The speed, in tiles per second.", Minimum = 0.1, Maximum = 100)]
    public required float TilesPerSecond { get; init; }

    /// <summary>Gets by how much the speed is different for each of them, or null for not at all.</summary>
    [DataValue(
        "By how much the speed differs from one to the next. With 0.1, each has between 90% and 110% of it, so a crowd does not march in "
            + "step. Leave it out for 0.",
        Minimum = 0,
        Maximum = 0.9)]
    public float? Varies { get; init; }

    /// <summary>Gets how long it takes to get from standing to the full speed.</summary>
    [DataValue("How long it takes to get from standing to the full speed, in seconds. Stopping takes as long.", Minimum = 0, Maximum = 5)]
    public required float SecondsToFullSpeed { get; init; }
}
