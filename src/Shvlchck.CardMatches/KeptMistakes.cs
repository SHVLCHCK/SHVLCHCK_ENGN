// 270101_code
// 270101_documentation
namespace Shvlchck.CardMatches;

/// <summary>
/// Mistakes of an older game that are kept until the matches of both games have been compared. Each one is used in one place only. When it
/// is corrected, its name leaves together with what it kept.
/// </summary>
internal static class KeptMistakes
{
    /// <summary>A card that would take the place of an older one is refused when its row is full, although the older one would make room.</summary>
    public static bool FullRowRefusesReplacement => true;

    /// <summary>A deadly attacker gives each blocker only 1 damage, which armor then stops, so an armored blocker lives.</summary>
    public static bool DeadlyForgetsArmor => true;

    /// <summary>Taking a card from the other side looks only at the room in its row. So somebody can have two cards of a kind that allows one.</summary>
    public static bool TakenCardsIgnoreTheirOwnLimit => true;
}
