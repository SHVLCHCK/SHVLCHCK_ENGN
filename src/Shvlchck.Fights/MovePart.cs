// 261231_code
// 261231_documentation
using System.Numerics;
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Fights;

/// <summary>One part of a move. The parts follow each other. Times are in seconds, and lengths in tiles.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(WindUpPart), "windUp")]
[JsonDerivedType(typeof(WarnPart), "warn")]
[JsonDerivedType(typeof(StrikePart), "strike")]
[JsonDerivedType(typeof(DashPart), "dash")]
[JsonDerivedType(typeof(JumpPart), "jump")]
[JsonDerivedType(typeof(ShootPart), "shoot")]
[JsonDerivedType(typeof(LeavePart), "leave")]
[JsonDerivedType(typeof(CallPart), "call")]
[JsonDerivedType(typeof(OwnPart), "own")]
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

    /// <summary>
    /// Gets the name of its kind as in the file, such as <c>strike</c>, or the name of an own part. A figure can use it to find the moment of its
    /// movement in which the part begins.
    /// </summary>
    [JsonIgnore]
    public abstract string KindName { get; }

    /// <summary>How much of the walking speed is left. Somebody who dashes or jumps does not walk.</summary>
    internal virtual float SpeedShareLeft => 0f;

    /// <summary>What the part does to whoever it reaches, or null when it hits nobody.</summary>
    internal virtual Blow? Blow => null;

    /// <summary>Whether the part gets shorter with the tempo of a fighter.</summary>
    /// <remarks>
    /// These are warnings, dashes and pauses. A strike and a shot stay as they are, because the player has to see them, and so does a jump,
    /// because it would look as if things fell faster. An open rest is the chance of the player, so nothing makes it shorter either.
    /// </remarks>
    internal virtual bool FollowsTempo => false;

    /// <summary>Says how long the part lasts for somebody with a tempo.</summary>
    /// <param name="tempo">1 is the time in the file, and 2 is half of it.</param>
    internal virtual float GetSeconds(float tempo)
    {
        return FollowsTempo ? Seconds / tempo : Seconds;
    }
}

/// <summary>Getting ready. Nothing hits yet.</summary>
public sealed record WindUpPart : MovePart
{
    /// <inheritdoc/>
    [JsonIgnore]
    public override string KindName => "windUp";

    /// <summary>Gets how much of the walking speed is left, or null for nothing.</summary>
    [DataValue("How much of the walking speed is left meanwhile. 1 is all of it. Leave it out to stand still.", Minimum = 0, Maximum = 1)]
    public float? SpeedShare { get; init; }

    internal override float SpeedShareLeft => SpeedShare ?? 0f;

    internal override bool FollowsTempo => true;
}

/// <summary>
/// Getting ready so that everybody sees it. The attack goes on turning toward its target for a while, and <see cref="Fight.FindWarnedAreas"/>
/// says what it will hit.
/// </summary>
public sealed record WarnPart : MovePart
{
    /// <inheritdoc/>
    [JsonIgnore]
    public override string KindName => "warn";

    /// <summary>No tempo makes a warning shorter than this. A person needs a quarter of a second to answer, and then has to get away.</summary>
    internal const float LeastSeconds = 0.4f;

    /// <summary>It always aims for this long, or a fast warning would begin with an aim that is too old.</summary>
    private const float LeastSecondsOfAiming = 0.1f;

    /// <summary>Gets how much of the walking speed is left, or null for nothing.</summary>
    [DataValue("How much of the walking speed is left meanwhile. 1 is all of it. Leave it out to stand still.", Minimum = 0, Maximum = 1)]
    public float? SpeedShare { get; init; }

    /// <summary>Gets how long before the end the aim stays as it is, or null for not at all.</summary>
    [DataValue(
        "How long before its end it stops aiming, in seconds. From then on the attack no longer turns, so that a step aside helps. About 0.2 is "
            + "fair. Leave it out to aim until the end.",
        Minimum = 0,
        Maximum = MostSeconds)]
    public float? StopsAimingBefore { get; init; }

    internal override float SpeedShareLeft => SpeedShare ?? 0f;

    internal override bool FollowsTempo => true;

    /// <summary>The time after it stops aiming is what the player needs to get away, so it stays as long as it is.</summary>
    internal override float GetSeconds(float tempo)
    {
        float least = MathF.Max(LeastSeconds, (StopsAimingBefore ?? 0f) + LeastSecondsOfAiming);
        return MathF.Max(Seconds / tempo, MathF.Min(Seconds, least));
    }
}

/// <summary>An area that hits, for as long as the part lasts. It hits each fighter at most once.</summary>
public sealed record StrikePart : MovePart
{
    /// <inheritdoc/>
    [JsonIgnore]
    public override string KindName => "strike";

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

/// <summary>Going somewhere fast with the whole body, which can hurt whoever is in the way. It is a dash or a jump.</summary>
public abstract record BodyPart : MovePart
{
    private protected BodyPart()
    {
    }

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
}

/// <summary>Going fast in one direction, such as a roll. It can hurt whoever is in the way.</summary>
public sealed record DashPart : BodyPart
{
    /// <inheritdoc/>
    [JsonIgnore]
    public override string KindName => "dash";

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

    /// <summary>Gets the move that follows when it runs into a wall, or null when it goes on against the wall.</summary>
    [DataValue(
        "The move that follows when it runs into a wall, such as a rest in which it can be hit. The rest of this move is then left out. "
            + "Leave it out when a wall only holds it up.")]
    public string? AtWall { get; init; }

    internal override bool FollowsTempo => true;

    /// <summary>Says which part of the whole way is done after a part of the time.</summary>
    /// <param name="progress">How much of the time is over, from 0 to 1.</param>
    internal float GetShareOfWay(float progress)
    {
        float end = EndSpeedShare ?? 1f;
        return (progress - ((1f - end) / 2f * progress * progress)) * 2f / (1f + end);
    }
}

/// <summary>
/// Leaving the ground, in a game that is seen from the side. The next part begins when the fighter lands, or after the seconds of this one.
/// </summary>
/// <remarks>
/// The fight says in <see cref="Fighter.Velocity"/> how to go through the air, up and down again within the seconds. Whoever is still in the
/// air afterward falls as the game lets everybody fall.
/// </remarks>
public sealed record JumpPart : BodyPart
{
    /// <inheritdoc/>
    [JsonIgnore]
    public override string KindName => "jump";

    /// <summary>Gets how high the feet get.</summary>
    [DataValue("How high the feet get, in tiles, when no ceiling is in the way. The top is in the middle of the seconds.", Minimum = 0.1, Maximum = 1000)]
    public required float TilesHigh { get; init; }

    /// <summary>Gets how far it goes to the side to which the fighter aims, or null for straight up.</summary>
    [DataValue(
        "How far it goes to the side to which the fighter aims, in tiles, until the end of the seconds. With 'landsAtTarget', this is how far "
            + "it goes at most. Leave it out for straight up, or for any distance with 'landsAtTarget'.",
        Minimum = 0,
        Maximum = 1000)]
    public float? Tiles { get; init; }

    /// <summary>Gets whether it comes down where the target was, or null for no.</summary>
    [DataValue(
        "Whether it comes down where the target stood when the fighter stopped aiming, instead of always going equally far. Leave it out for no.")]
    public bool? LandsAtTarget { get; init; }

    /// <summary>Says how far and how high the feet are after a part of the time.</summary>
    /// <param name="progress">How much of the time is over, from 0 to 1.</param>
    /// <param name="aim">Where the fighter aims. Only the side counts.</param>
    /// <param name="tiles">How far this jump goes, see <see cref="Fighter.CountTilesOfJump"/>.</param>
    internal Vector2 GetPlace(float progress, Vector2 aim, float tiles)
    {
        return new Vector2(tiles * progress * Sides.Of(aim), Arc.GetHeight(TilesHigh, progress));
    }
}

/// <summary>Sending off one shot or several at the beginning of the part. They fly on by themselves.</summary>
public sealed record ShootPart : MovePart
{
    /// <inheritdoc/>
    [JsonIgnore]
    public override string KindName => "shoot";

    internal const int MostShots = 100;

    /// <summary>Gets the name of the shot.</summary>
    [DataValue("The shot, which is one of the 'shots' of this file.")]
    public required string Shot { get; init; }

    /// <summary>Gets how many shots there are, or null for one.</summary>
    [DataValue("How many shots there are at once. Leave it out for 1.", Minimum = 1, Maximum = MostShots)]
    public int? Count { get; init; }

    /// <summary>Gets how far the shots are spread, or null when there is only one.</summary>
    [DataValue(
        "The angle between the first and the last shot, with the aim in its middle. 360 is a ring, in which all are equally far apart. It "
            + "needs a 'count' above 1.",
        Minimum = 1,
        Maximum = 360)]
    public float? Degrees { get; init; }

    /// <summary>Gets how high above the feet the shots begin, or null for the middle of the body.</summary>
    [DataValue(
        "How high above the feet the shots begin, in tiles, in a game that is seen from the side. A tall hero needs it to hit something low. "
            + "Leave it out for the middle of the body.",
        Minimum = 0,
        Maximum = 100)]
    public float? TilesUp { get; init; }

    /// <summary>Gets how much of the walking speed is left, or null for nothing.</summary>
    [DataValue("How much of the walking speed is left meanwhile. 1 is all of it. Leave it out to stand still.", Minimum = 0, Maximum = 1)]
    public float? SpeedShare { get; init; }

    internal override float SpeedShareLeft => SpeedShare ?? 0f;

    /// <summary>Gives the place where the shots begin.</summary>
    internal Vector2 FindBeginning(Vector2 feet, Vector2 body)
    {
        return feet + new Vector2(0f, TilesUp ?? (body.Y / 2f));
    }
}

/// <summary>Leaving a cloud where the fighter is at the beginning of the part.</summary>
public sealed record LeavePart : MovePart
{
    /// <inheritdoc/>
    [JsonIgnore]
    public override string KindName => "leave";

    /// <summary>Gets the name of the cloud.</summary>
    [DataValue("The cloud, which is one of the 'clouds' of this file.")]
    public required string Cloud { get; init; }

    /// <summary>Gets how much of the walking speed is left, or null for nothing.</summary>
    [DataValue("How much of the walking speed is left meanwhile. 1 is all of it. Leave it out to stand still.", Minimum = 0, Maximum = 1)]
    public float? SpeedShare { get; init; }

    internal override float SpeedShareLeft => SpeedShare ?? 0f;
}

/// <summary>Bringing other enemies. The fight only says that the part began, and <c>EnemyGroup</c> brings them.</summary>
public sealed record CallPart : MovePart
{
    /// <inheritdoc/>
    [JsonIgnore]
    public override string KindName => "call";

    /// <summary>Gets the name of the enemy.</summary>
    [DataValue("The kind of enemy that comes, which is one of those in the file with the enemies, such as enemies.json.")]
    public required string Enemy { get; init; }

    /// <summary>Gets how many come.</summary>
    [DataValue("How many come at once. They appear around the one who calls, where there is room.", Minimum = 1, Maximum = 1000)]
    public required int Count { get; init; }

    /// <summary>Gets how many of this kind there can be at the same time.</summary>
    [DataValue(
        "How many of this kind there can be at the same time. When there are that many, nobody comes, so a fight never fills up.",
        Minimum = 1,
        Maximum = 10000)]
    public required int MostAlive { get; init; }

    /// <summary>Gets how much of the walking speed is left, or null for nothing.</summary>
    [DataValue("How much of the walking speed is left meanwhile. 1 is all of it. Leave it out to stand still.", Minimum = 0, Maximum = 1)]
    public float? SpeedShare { get; init; }

    internal override float SpeedShareLeft => SpeedShare ?? 0f;
}

/// <summary>Something that only the game knows, such as pushing the walls together.</summary>
/// <remarks>
/// The fight says with <see cref="FightEventKind.PartBegan"/> that it began, and with <see cref="Fighter.PartProgress"/> how much of it is over.
/// </remarks>
public sealed record OwnPart : MovePart
{
    /// <inheritdoc/>
    [JsonIgnore]
    public override string KindName => Name;

    /// <summary>Gets what the game calls it.</summary>
    [DataValue("A name of your own, such as 'push-walls'. The code of the game asks for it and does the rest.")]
    public required string Name { get; init; }

    /// <summary>Gets whether nobody can meet the fighter meanwhile, or null for no.</summary>
    [DataValue(
        "Whether the fighter is hidden meanwhile, such as below the ground. Nothing can hit somebody who is hidden, and nobody makes room for "
            + "them. Leave it out for no.")]
    public bool? IsHidden { get; init; }

    /// <summary>Gets how much of the walking speed is left, or null for nothing.</summary>
    [DataValue(
        "How much of the walking speed is left meanwhile. It can be above 1, such as for a badger that follows the hero below the ground. Leave "
            + "it out to stand still.",
        Minimum = 0,
        Maximum = 10)]
    public float? SpeedShare { get; init; }

    internal override float SpeedShareLeft => SpeedShare ?? 0f;
}

/// <summary>Coming to rest after an attack. Whoever rests can be hit, and does not attack.</summary>
public sealed record RestPart : MovePart
{
    /// <inheritdoc/>
    [JsonIgnore]
    public override string KindName => "rest";

    /// <summary>Gets how much of the walking speed is left, or null for nothing.</summary>
    [DataValue("How much of the walking speed is left meanwhile. 1 is all of it. Leave it out to stand still.", Minimum = 0, Maximum = 1)]
    public float? SpeedShare { get; init; }

    /// <summary>Gets the move that follows when the player asks for the same move again meanwhile, or null.</summary>
    [DataValue(
        "The move that begins when the player asks for the same move again during this rest. So several blows can follow each other. Leave it "
            + "out when a second press begins the same move again after the rest.")]
    public string? Next { get; init; }

    /// <summary>Gets whether blows count now against somebody who can only be hit when open, or null for no.</summary>
    [DataValue(
        "Whether blows count meanwhile against somebody with 'onlyHitWhenOpen', such as after running into a wall. Leave it out for no.")]
    public bool? IsOpen { get; init; }

    internal override float SpeedShareLeft => SpeedShare ?? 0f;

    internal override bool FollowsTempo => IsOpen != true;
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

    /// <summary>Gets how high it throws somebody in a fight that is seen from the side, or null for a third of the way.</summary>
    [DataValue(
        "How high the push throws somebody as well, in tiles, in a game that is seen from the side. Leave it out for a third of 'tiles'. Seen "
            + "from above, it does nothing.",
        Minimum = 0,
        Maximum = 1000)]
    public float? TilesHigh { get; init; }

    internal float TilesUp => TilesHigh ?? (Tiles / 3f);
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
