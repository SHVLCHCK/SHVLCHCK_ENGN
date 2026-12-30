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
}

/// <summary>One thing that happened in the last step of a fight, for sounds, effects and points.</summary>
/// <param name="Kind">What happened.</param>
/// <param name="Fighter">Whom it is about: who began, who was hit, or who was beaten.</param>
/// <param name="Attacker">Who hit, or null when nobody did.</param>
/// <param name="Move">The name of the move that began or that hit, or null.</param>
/// <param name="Damage">How much health it took.</param>
/// <param name="Place">Where it happened, in tiles. For a hit, this is the place of the body that is nearest to the attacker.</param>
public readonly record struct FightEvent(
    FightEventKind Kind, Fighter Fighter, Fighter? Attacker, string? Move, int Damage, Vector2 Place);
