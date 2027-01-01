// 270101_code
// 261230_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Enemies;

/// <summary>One kind of enemy, for data files.</summary>
public sealed record EnemySettings
{
    /// <summary>Gets how much health it has, or null for a boss, whose stages have their own.</summary>
    [DataValue("How much health it has. A boss has 'stages' with health of their own instead.", Minimum = 1, Maximum = 1000000)]
    public int? Health { get; init; }

    /// <summary>Gets the size of its body.</summary>
    [DataValue(
        "The box around its feet. Walls stop it, attacks hit it, and others make room for it. To find a way around walls, it can be at most "
            + "0.95 tiles wide and high. A larger one goes straight to the hero, so it needs open ground. The picture can be larger.")]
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

    /// <summary>Gets the stages of a boss, or null for an enemy without them.</summary>
    [DataValue(
        "The stages of a boss, instead of 'health' and 'attacks'. In each of them it does its moves one after the other, from any distance, and "
            + "waits for no other enemy. Leave it out for all others.")]
    public IReadOnlyList<BossStage>? Stages { get; init; }

    /// <summary>Gets the moves that the game begins, or null for none.</summary>
    [DataValue(
        "Moves that the code of the game begins by itself, with 'Interrupt', such as 'stuck' when the badger dashes over a hole. A move with an "
            + "open rest in it counts for 'onlyHitWhenOpen'. Leave it out when there are none.")]
    public IReadOnlyList<string>? GameBegins { get; init; }

    /// <summary>Gets what it becomes after it was beaten, or null for nothing.</summary>
    [DataValue("Others that it becomes after it was beaten, such as a big clod that falls apart. Leave it out when it becomes nothing.")]
    public EnemySplit? SplitsInto { get; init; }

    /// <summary>Gets what it leaves after it was beaten, or null for nothing.</summary>
    [DataValue("A thing that it leaves after it was beaten, for the hero to pick up. Leave it out when it leaves nothing.")]
    public EnemyLeaves? Leaves { get; init; }

    /// <summary>Gets how long it waits between two attacks, or null for not at all.</summary>
    [DataValue(
        "How long it waits after an attack until it wants to attack again, in seconds. After noticing somebody, it waits 'least'. Leave it out "
            + "for not at all.")]
    public SecondsRange? SecondsBetweenAttacks { get; init; }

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
            // A file was checked already. Settings made in code without any health are refused by the fight.
            Health = Stages is { Count: > 0 } ? Stages[0].Health : Health ?? 0,
            HealthOfStages = Stages?.Select(stage => stage.Health).ToArray(),
            WhenHit = WhenHit,
            BeatenSeconds = BeatenSeconds,
            OnlyHitWhenOpen = OnlyHitWhenOpen,
            Touch = Touch,
            CanBeJumpedOn = CanBeJumpedOn,
        };
    }

    /// <summary>Lists every move that it can do, with its place in the entry of the enemy.</summary>
    internal IEnumerable<(string Path, string Move)> ListMoves()
    {
        return (Attacks ?? []).Select((attack, index) => ($"attacks[{index}].move", attack.Move))
            .Concat((Stages ?? []).SelectMany((stage, index) => ListMoves(stage, $"stages[{index}]")))
            .Concat((GameBegins ?? []).Select((move, index) => ($"gameBegins[{index}]", move)));
    }

    /// <summary>Says how fast it is in a stage. Without stages it is 1.</summary>
    internal float GetTempo(int stage)
    {
        return Stages?[stage].Tempo ?? 1f;
    }

    private static IEnumerable<(string Path, string Move)> ListMoves(BossStage stage, string path)
    {
        if (stage.BeginsWith is string first)
        {
            yield return ($"{path}.beginsWith", first);
        }

        for (int index = 0; index < stage.Moves.Count; index++)
        {
            yield return ($"{path}.moves[{index}]", stage.Moves[index]);
        }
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
