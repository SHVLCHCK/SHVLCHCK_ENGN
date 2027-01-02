// 270101_code
// 270101_documentation
using Shvlchck.CardMatches;

namespace Shvlchck.CardOpponents;

/// <summary>Decides who attacks.</summary>
internal sealed class AttackPlanner(FightNumbers? numbers)
{
    /// <summary>What a blocker takes at least from an attacker that hits the player behind it.</summary>
    private const int StoppedByBlocker = 2;

    /// <summary>The cards of the other side can grow until they attack, so a little more life has to be left.</summary>
    private const int LifeToSpare = 2;
    private const int HalfOfLifePercent = 50;

    private readonly double worstAttack = numbers?.WorstAttack ?? 1.15;
    private readonly double caution = numbers?.Caution ?? 0.8;

    /// <summary>
    /// Gives the attack, or null when the side has attacked already or never can. An attack with nobody says that the fights of this turn are
    /// over, and after it the opponent looks at its cards once more.
    /// </summary>
    public MatchChoice? Choose(OwnSight sight)
    {
        if (!sight.CanStillAttack)
        {
            return null;
        }

        List<int> found = [];
        sight.View.ListAttackers(found);
        MatchCard[] attackers = [.. found.Select(card => sight.View.GetCard(card)!.Value)];
        MatchCard[] blockers = [.. sight.Enemies.Where(card => !card.IsExhausted)];
        MatchCard[] strongestFirst = [.. attackers.OrderByDescending(card => card.Attack)];

        if (attackers.Length == 0 || CountSureDamage(strongestFirst, blockers) >= sight.OtherLife)
        {
            return MatchChoice.Attack(found);
        }

        bool isInDanger = sight.Life <= (sight.Enemies.Sum(card => (double)card.Attack) * caution) + LifeToSpare;
        return MatchChoice.Attack([.. strongestFirst.Where(card => IsWorthIt(sight, card, blockers, isInDanger)).Select(card => card.Number)]);
    }

    /// <summary>Counts the damage when everybody attacks and each blocker stops one of the strongest.</summary>
    private static int CountSureDamage(IEnumerable<MatchCard> strongestFirst, MatchCard[] blockers)
    {
        int blocksLeft = blockers.Length;
        int damage = 0;

        foreach (MatchCard attacker in strongestFirst)
        {
            if (blocksLeft == 0 || !blockers.Any(blocker => blocker.CanBlock(attacker)))
            {
                damage += FightForecast.GetDamageToPlayer(attacker);
                continue;
            }

            blocksLeft--;
            damage += attacker.Keywords.Contains(CardKeyword.Pierces) ? Math.Max(0, attacker.Attack - StoppedByBlocker) : 0;
        }

        return damage;
    }

    private bool IsWorthIt(OwnSight sight, MatchCard attacker, IEnumerable<MatchCard> blockers, bool isInDanger)
    {
        bool isCareful = isInDanger || sight.OtherLife > sight.GetPartOfLife(HalfOfLifePercent);

        foreach (MatchCard blocker in blockers.Where(blocker => blocker.CanBlock(attacker)))
        {
            FightForecast forecast = FightForecast.Of(attacker, blocker);
            bool isLostForNothing = forecast.KillsAttacker && !forecast.KillsBlocker;
            bool isBadTrade = forecast.KillsAttacker && sight.Judge.GetWorth(attacker.Number) > sight.Judge.GetWorth(blocker.Number) * worstAttack;

            // Somebody in danger needs the card for blocking.
            if (isLostForNothing || (isBadTrade && isCareful) || (forecast.KillsAttacker && isInDanger))
            {
                return false;
            }
        }

        return true;
    }
}
