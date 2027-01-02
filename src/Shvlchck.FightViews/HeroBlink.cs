// 270101_code
// 270101_documentation
using Shvlchck.Fights;

namespace Shvlchck.FightViews;

/// <summary>How a hero blinks for as long as nothing can hit the hero after a hit, seen from above or from the side.</summary>
internal static class HeroBlink
{
    /// <summary>Says whether the hero is pale at this moment.</summary>
    /// <param name="hero">What the rules know about the hero.</param>
    /// <param name="secondsOfBlink">How long the hero is pale, and then not, each time.</param>
    public static bool IsPale(Fighter hero, float secondsOfBlink)
    {
        return hero.IsSafeAfterHit && !hero.IsBeaten && hero.SecondsSinceHit % (2f * secondsOfBlink) >= secondsOfBlink;
    }
}
