// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Fights;

/// <summary>Whom somebody fights for. An attack hits everybody who is not on the side of the attacker.</summary>
public enum FightSide
{
    /// <summary>The players, and whoever helps them.</summary>
    Players,

    /// <summary>Whoever is against the players.</summary>
    Enemies,

    /// <summary>Things that anybody can hit, such as a jar.</summary>
    Things,
}

/// <summary>What happened in a fight.</summary>
public enum FightEventKind
{
    /// <summary>Somebody began a move.</summary>
    MoveBegan,

    /// <summary>The next part of a move began. The first part has one too, right after <see cref="MoveBegan"/>.</summary>
    PartBegan,

    /// <summary>An attack hit somebody.</summary>
    Hit,

    /// <summary>An attack reached somebody who was safe, such as in the middle of a roll. Each attack says it once.</summary>
    Avoided,

    /// <summary>Somebody lost the last health. It comes right after the <see cref="Hit"/>.</summary>
    Beaten,

    /// <summary>
    /// Somebody who was beaten is taken out of the fight. This is the last moment to look at the fighter, because the fight uses the
    /// object again for the next one who comes.
    /// </summary>
    Gone,

    /// <summary>
    /// A blow bounced off somebody who can only be hit when open, see <see cref="FighterSettings.OnlyHitWhenOpen"/>. Each attack says it once.
    /// </summary>
    Blocked,

    /// <summary>Somebody sent off a shot. There is one event for each shot.</summary>
    ShotFired,

    /// <summary>A shot is over, because it hit somebody or a wall, or came as far as it can.</summary>
    ShotEnded,

    /// <summary>A strike swept a shot away. <see cref="FightEvent.Attacker"/> is the one who did it.</summary>
    ShotSweptAway,

    /// <summary>Somebody or a shot left a cloud. It hurts nobody until it has grown.</summary>
    CloudLeft,

    /// <summary>
    /// Somebody fell on top of somebody who can be jumped on, and bounces. <see cref="FightEvent.Attacker"/> is the one who jumped. The
    /// <see cref="Hit"/> comes right after it, if it counts.
    /// </summary>
    JumpedOn,

    /// <summary>
    /// Somebody with stages lost all health of one of them, and the next one began. It comes right after the <see cref="Hit"/>.
    /// </summary>
    StageBegan,

    /// <summary>
    /// A weapon that fires by itself began its move. <see cref="FightEvent.Fighter"/> has it, and <see cref="FightEvent.Thing"/> is its name.
    /// </summary>
    WeaponFired,
}

/// <summary>One thing that happened in the last step of a fight, for sounds, effects and points.</summary>
/// <param name="Kind">What happened.</param>
/// <param name="Fighter">Whom it is about: who began, who was hit, who was beaten, or whose shot or cloud it is.</param>
/// <param name="Attacker">Who hit, or null when nobody did. For a shot or a cloud, this is the one who sent it off or left it.</param>
/// <param name="Move">The name of the move that began or that hit, or null. A hit without one was a touch, or a jump on top of somebody.</param>
/// <param name="Damage">How much health it took.</param>
/// <param name="Place">
/// Where it happened, in tiles. For a hit, this is the place of the body that is nearest to the attacker, the shot or the middle of the cloud.
/// </param>
/// <param name="Thing">The name of the shot, the cloud or the weapon that did it, or null when a fighter did it. A blow of a weapon has none.</param>
public readonly record struct FightEvent(
    FightEventKind Kind, Fighter Fighter, Fighter? Attacker, string? Move, int Damage, Vector2 Place, string? Thing = null);
