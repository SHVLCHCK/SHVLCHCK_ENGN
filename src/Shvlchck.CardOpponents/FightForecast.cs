// 270101_code
// 270101_documentation
using Shvlchck.CardMatches;

namespace Shvlchck.CardOpponents;

/// <summary>What comes out when one card blocks another one.</summary>
/// <param name="KillsBlocker">Whether the attacker destroys the blocker.</param>
/// <param name="KillsAttacker">Whether the blocker destroys the attacker.</param>
internal readonly record struct FightForecast(bool KillsBlocker, bool KillsAttacker)
{
    /// <summary>
    /// Says how a fight of two cards goes. It does not know shields, and no card that survives once, so the opponent can be surprised by them.
    /// </summary>
    public static FightForecast Of(in MatchCard attacker, in MatchCard blocker)
    {
        bool killsBlocker = Kills(attacker, blocker);
        bool killsAttacker = Kills(blocker, attacker);

        // Whoever strikes first and kills takes no damage.
        return StrikesFirst(attacker) && !StrikesFirst(blocker) && killsBlocker ? new FightForecast(KillsBlocker: true, KillsAttacker: false)
            : StrikesFirst(blocker) && !StrikesFirst(attacker) && killsAttacker ? new FightForecast(KillsBlocker: false, KillsAttacker: true)
            : new FightForecast(killsBlocker, killsAttacker);
    }

    /// <summary>The damage that an attacker deals to a player when nobody blocks it.</summary>
    public static int GetDamageToPlayer(in MatchCard attacker)
    {
        return attacker.Keywords.Contains(CardKeyword.StrikesTwice) ? attacker.Attack * 2 : attacker.Attack;
    }

    private static bool Kills(in MatchCard striker, in MatchCard other)
    {
        int damage = other.Keywords.Contains(CardKeyword.Armored) ? Math.Max(0, striker.Attack - 1) : striker.Attack;
        return damage >= other.HealthLeft || (damage > 0 && striker.Keywords.Contains(CardKeyword.Deadly));
    }

    private static bool StrikesFirst(in MatchCard card)
    {
        return card.Keywords.Contains(CardKeyword.StrikesFirst) || card.Keywords.Contains(CardKeyword.StrikesTwice);
    }
}
