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
    [DataValue(
        "How it gets around. 'walk' is for a game that is seen from above, 'patrol', 'hop' and 'fly' are for one that is seen from the side, "
            + "and 'stand' works in both. All enemies of a file are for the same view.")]
    public required EnemyMovement Goes { get; init; }

    /// <summary>Gets what it does before it notices anybody, or null for standing.</summary>
    [DataValue("What it does at its home before it notices anybody. It needs 'notices'. Leave it out to stand there.")]
    public EnemyBefore? Before { get; init; }

    /// <summary>Gets when it notices somebody, or null when it follows from the beginning.</summary>
    [DataValue("When it notices somebody and when it gives up. Leave it out for one that follows from the beginning and never gives up.")]
    public EnemyNotices? Notices { get; init; }

    /// <summary>Gets at which distance it waits, or null for right beside the hero.</summary>
    [DataValue(
        "At which distance it waits until it can attack, in tiles. It steps back when somebody comes much closer. Leave it out for one that "
            + "goes on until it stands beside the hero.",
        Minimum = 0,
        Maximum = 1000)]
    public float? WaitsAtTiles { get; init; }

    /// <summary>Gets its attacks, or null for none.</summary>
    [DataValue("Its attacks. When several fit the distance, one of them is picked by chance. Leave it out for one that does not attack.")]
    public IReadOnlyList<EnemyAttack>? Attacks { get; init; }

    /// <summary>Gets how long it waits between two attacks, or null for not at all.</summary>
    [DataValue(
        "How long it waits after an attack until it wants to attack again, in seconds. After noticing somebody, it waits 'least'. Leave it out "
            + "for not at all.")]
    public SecondsBetween? SecondsBetweenAttacks { get; init; }

    /// <summary>Gets how many of its kind can attack at the same time, or null for all.</summary>
    [DataValue(
        "How many of its kind can attack at the same time. The same entry of the whole file counts too. Leave it out for all.",
        Minimum = 1,
        Maximum = 10000)]
    public int? MostAttackersAtOnce { get; init; }

    /// <summary>Gets whether blows count only during a rest that is open, or null for always.</summary>
    [DataValue(
        "Whether blows count only during a 'rest' with 'isOpen' in one of its moves. At all other times they bounce off. Leave it out when blows "
            + "always count.")]
    public bool? OnlyHitWhenOpen { get; init; }

    /// <summary>Gets what touching its body does, or null for nothing.</summary>
    [DataValue("What it does to whoever touches its body, without a warning. Leave it out when touching it hurts nobody.")]
    public FightTouch? Touch { get; init; }

    /// <summary>Gets whether somebody can jump on top of it, or null for no.</summary>
    [DataValue("Whether the hero can jump on top of it, in a game that is seen from the side. Leave it out for no.")]
    public bool? CanBeJumpedOn { get; init; }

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
        return new FighterSettings
        {
            Health = Health,
            WhenHit = WhenHit,
            BeatenSeconds = BeatenSeconds,
            OnlyHitWhenOpen = OnlyHitWhenOpen,
            Touch = Touch,
            CanBeJumpedOn = CanBeJumpedOn,
        };
    }
}

/// <summary>How an enemy gets around, for data files.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(EnemyWalk), "walk")]
[JsonDerivedType(typeof(EnemyStand), "stand")]
[JsonDerivedType(typeof(EnemyPatrol), "patrol")]
[JsonDerivedType(typeof(EnemyHop), "hop")]
[JsonDerivedType(typeof(EnemyFly), "fly")]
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
