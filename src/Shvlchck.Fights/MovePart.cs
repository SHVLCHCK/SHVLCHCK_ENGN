// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Fights;

/// <summary>One part of a move. The parts follow each other. Times are in seconds, and lengths in tiles.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(WindUpPart), "windUp")]
[JsonDerivedType(typeof(StrikePart), "strike")]
[JsonDerivedType(typeof(DashPart), "dash")]
[JsonDerivedType(typeof(RestPart), "rest")]
public abstract record MovePart
{
    internal const double MostSeconds = 60;

    private protected MovePart()
    {
    }

    /// <summary>Gets how long the part lasts.</summary>
    [DataValue("How long the part lasts, in seconds. It is at least one step of the game.", Minimum = 0, Maximum = MostSeconds)]
    public required float Seconds { get; init; }

    /// <summary>Gets the moves that can begin before this part is over, or null for none.</summary>
    [DataValue(
        "The names of the moves that can begin before this part is over, such as a roll that gets the hero out of a swing. The rest of this "
            + "move is then left out. Without it, every move waits until this one is over.")]
    public IReadOnlyList<string>? StopsFor { get; init; }

    /// <summary>How much of the walking speed is left. Somebody who dashes does not walk.</summary>
    internal virtual float SpeedShareLeft => 0f;

    /// <summary>What the part does to whoever it reaches, or null when it hits nobody.</summary>
    internal virtual Blow? Blow => null;
}

/// <summary>Getting ready. Nothing hits yet.</summary>
public sealed record WindUpPart : MovePart
{
    /// <summary>Gets how much of the walking speed is left, or null for nothing.</summary>
    [DataValue("How much of the walking speed is left meanwhile. 1 is all of it. Leave it out to stand still.", Minimum = 0, Maximum = 1)]
    public float? SpeedShare { get; init; }

    internal override float SpeedShareLeft => SpeedShare ?? 0f;
}

/// <summary>An area that hits, for as long as the part lasts. It hits each fighter at most once.</summary>
public sealed record StrikePart : MovePart
{
    /// <summary>Gets how much of the walking speed is left, or null for nothing.</summary>
    [DataValue("How much of the walking speed is left meanwhile. 1 is all of it. Leave it out to stand still.", Minimum = 0, Maximum = 1)]
    public float? SpeedShare { get; init; }

    /// <summary>Gets the area.</summary>
    [DataValue("The area that hits.")]
    public required FightArea Area { get; init; }

    /// <summary>Gets how much health a hit takes.</summary>
    [DataValue("How much health a hit takes. 0 only pushes.", Minimum = 0, Maximum = 1000000)]
    public required int Damage { get; init; }

    /// <summary>Gets how far a hit pushes, or null for not at all.</summary>
    [DataValue("How far a hit pushes somebody. Leave it out for not at all.")]
    public FightPush? Push { get; init; }

    /// <summary>Gets how long a hit dazes, or null for as long as the one who is hit says.</summary>
    [DataValue(
        "How long a hit dazes somebody, in seconds. Leave it out for the 'dazedSeconds' of the one who is hit.",
        Minimum = 0,
        Maximum = MostSeconds)]
    public float? DazedSeconds { get; init; }

    /// <summary>Gets how long the whole fight stands still when it hits, or null for not at all.</summary>
    [DataValue(
        "How long the whole fight stands still at the moment of a hit, in seconds, so that the hit is felt. About 0.05 is enough. Leave it "
            + "out for not at all.",
        Minimum = 0,
        Maximum = 1)]
    public float? FreezeSeconds { get; init; }

    /// <summary>Gets whether it also hits those of the own side, or null for no.</summary>
    [DataValue("Whether it also hits those who are on the side of the attacker. Leave it out for no.")]
    public bool? HitsOwnSide { get; init; }

    internal override float SpeedShareLeft => SpeedShare ?? 0f;

    internal override Blow? Blow => new Blow(Area, 0f, Damage, Push, DazedSeconds, FreezeSeconds ?? 0f, HitsOwnSide == true);
}

/// <summary>Going fast in one direction, such as a roll or a leap. It can hurt whoever is in the way.</summary>
public sealed record DashPart : MovePart
{
    /// <summary>Gets how far it goes when nothing is in the way.</summary>
    [DataValue("How far it goes when no wall is in the way, in tiles.", Minimum = 0, Maximum = 1000)]
    public required float Tiles { get; init; }

    /// <summary>Gets how much of the first speed is left at the end, or null for all of it.</summary>
    [DataValue(
        "How much of the speed at the beginning is left at the end. It gets slower evenly, and the length of the way stays the same. Leave "
            + "it out for 1, which is always equally fast.",
        Minimum = 0,
        Maximum = 1)]
    public float? EndSpeedShare { get; init; }

    /// <summary>Gets how long nothing can hit meanwhile, or null for not at all.</summary>
    [DataValue("How long nothing can hit, in seconds from the beginning of the part. Leave it out for not at all.", Minimum = 0, Maximum = MostSeconds)]
    public float? SafeSeconds { get; init; }

    /// <summary>Gets how much health it takes from whoever is in the way, or null when it hurts nobody.</summary>
    [DataValue("How much health it takes from whoever is in the way. Leave it out when it hurts nobody.", Minimum = 0, Maximum = 1000000)]
    public int? Damage { get; init; }

    /// <summary>Gets how far beyond the body it hits, or null for not at all.</summary>
    [DataValue("How far beyond the body it hits on each side, in tiles. It needs 'damage'. Leave it out for 0.", Minimum = 0, Maximum = 1000)]
    public float? TilesAround { get; init; }

    /// <summary>Gets how far a hit pushes, or null for not at all.</summary>
    [DataValue("How far a hit pushes somebody. It needs 'damage'. Leave it out for not at all.")]
    public FightPush? Push { get; init; }

    /// <summary>Gets how long a hit dazes, or null for as long as the one who is hit says.</summary>
    [DataValue(
        "How long a hit dazes somebody, in seconds. It needs 'damage'. Leave it out for the 'dazedSeconds' of the one who is hit.",
        Minimum = 0,
        Maximum = MostSeconds)]
    public float? DazedSeconds { get; init; }

    /// <summary>Gets how long the whole fight stands still when it hits, or null for not at all.</summary>
    [DataValue(
        "How long the whole fight stands still at the moment of a hit, in seconds. It needs 'damage'. Leave it out for not at all.",
        Minimum = 0,
        Maximum = 1)]
    public float? FreezeSeconds { get; init; }

    /// <summary>Gets whether it also hits those of the own side, or null for no.</summary>
    [DataValue("Whether it also hits those who are on the side of the attacker. It needs 'damage'. Leave it out for no.")]
    public bool? HitsOwnSide { get; init; }

    internal override Blow? Blow => Damage is int damage
        ? new Blow(Area: null, TilesAround ?? 0f, damage, Push, DazedSeconds, FreezeSeconds ?? 0f, HitsOwnSide == true)
        : null;

    /// <summary>Says which part of the whole way is done after a part of the time.</summary>
    /// <param name="progress">How much of the time is over, from 0 to 1.</param>
    internal float GetShareOfWay(float progress)
    {
        float end = EndSpeedShare ?? 1f;
        return (progress - ((1f - end) / 2f * progress * progress)) * 2f / (1f + end);
    }
}

/// <summary>Coming to rest after an attack. Whoever rests can be hit, and does not attack.</summary>
public sealed record RestPart : MovePart
{
    /// <summary>Gets how much of the walking speed is left, or null for nothing.</summary>
    [DataValue("How much of the walking speed is left meanwhile. 1 is all of it. Leave it out to stand still.", Minimum = 0, Maximum = 1)]
    public float? SpeedShare { get; init; }

    /// <summary>Gets the move that follows when the player asks for the same move again meanwhile, or null.</summary>
    [DataValue(
        "The move that begins when the player asks for the same move again during this rest. So several blows can follow each other. Leave it "
            + "out when a second press begins the same move again after the rest.")]
    public string? Next { get; init; }

    internal override float SpeedShareLeft => SpeedShare ?? 0f;
}

/// <summary>How far a hit pushes somebody.</summary>
public sealed record FightPush
{
    /// <summary>Gets how far.</summary>
    [DataValue("How far it pushes, in tiles, when no wall is in the way.", Minimum = 0, Maximum = 1000)]
    public required float Tiles { get; init; }

    /// <summary>Gets how long it takes.</summary>
    [DataValue("How long the push takes, in seconds. It begins fast and gets slower.", Minimum = 0.01, Maximum = MovePart.MostSeconds)]
    public required float Seconds { get; init; }
}

/// <summary>What an attack does to whoever it reaches, whatever kind of part it comes from.</summary>
/// <param name="Area">The area, or null for the body of the attacker.</param>
/// <param name="TilesAroundBody">How far it reaches beyond the body, when there is no area.</param>
/// <param name="Damage">How much health it takes.</param>
/// <param name="Push">How far it pushes, or null.</param>
/// <param name="DazedSeconds">How long it dazes, or null for as long as the one who is hit says.</param>
/// <param name="FreezeSeconds">How long the fight stands still.</param>
/// <param name="HitsOwnSide">Whether it hits those of the own side too.</param>
internal readonly record struct Blow(
    FightArea? Area, float TilesAroundBody, int Damage, FightPush? Push, float? DazedSeconds, float FreezeSeconds, bool HitsOwnSide);
