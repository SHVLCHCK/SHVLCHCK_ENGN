// 270101_code
// 270101_documentation
using Shvlchck.CardMatches;

namespace Shvlchck.CardOpponents;

/// <summary>Decides who blocks whom. Each attacker gets one blocker at most.</summary>
internal sealed class BlockPlanner(FightNumbers? numbers)
{
    private const double ForFreeKill = 10;
    private const double ForTrade = 4;
    private const double ForStopping = 1.5;
    private const double ForStoppedDamage = 0.3;
    private const int DangerPercent = 20;

    private readonly double worstBlock = numbers?.WorstBlock ?? 0.9;

    public MatchChoice Choose(OwnSight sight)
    {
        MatchCard[] attackers = [.. sight.ReadAttackers().OrderByDescending(card => card.Attack)];
        List<MatchBlock> blocks = [];
        int lifeAfter = sight.Life - attackers.Sum(attacker => FightForecast.GetDamageToPlayer(attacker));

        foreach (MatchCard attacker in attackers)
        {
            if (FindGoodBlocker(sight, attacker, blocks) is int blocker)
            {
                blocks.Add(new MatchBlock(blocker, attacker.Number));
                lifeAfter += FightForecast.GetDamageToPlayer(attacker);
            }
        }

        // Only now it is known whether somebody has to be given up, to stay alive.
        foreach (MatchCard attacker in attackers.Where(attacker => blocks.All(block => block.Attacker != attacker.Number)).ToArray())
        {
            if (lifeAfter <= sight.GetPartOfLife(DangerPercent) && FindLeastBlocker(sight, attacker, blocks) is int blocker)
            {
                blocks.Add(new MatchBlock(blocker, attacker.Number));
                lifeAfter += FightForecast.GetDamageToPlayer(attacker);
            }
        }

        return MatchChoice.Block(blocks);
    }

    private int? FindGoodBlocker(OwnSight sight, in MatchCard attacker, List<MatchBlock> blocks)
    {
        int? best = null;
        double mostPoints = 0;

        foreach (MatchCard blocker in ListFreeBlockers(sight, attacker, blocks))
        {
            double points = GetPoints(sight, attacker, blocker);

            if (points > mostPoints)
            {
                best = blocker.Number;
                mostPoints = points;
            }
        }

        return best;
    }

    private double GetPoints(OwnSight sight, in MatchCard attacker, in MatchCard blocker)
    {
        FightForecast forecast = FightForecast.Of(attacker, blocker);
        double won = sight.Judge.GetWorth(attacker.Number);
        double lost = sight.Judge.GetWorth(blocker.Number);
        return forecast switch
        {
            { KillsAttacker: true, KillsBlocker: false } => ForFreeKill + won,
            { KillsAttacker: true, KillsBlocker: true } => won >= lost * worstBlock ? ForTrade + won - lost : 0,
            { KillsAttacker: false, KillsBlocker: false } => ForStopping + (attacker.Attack * ForStoppedDamage),
            _ => 0,
        };
    }

    private static int? FindLeastBlocker(OwnSight sight, in MatchCard attacker, List<MatchBlock> blocks)
    {
        MatchCard[] free = ListFreeBlockers(sight, attacker, blocks);
        return free.Length == 0 ? null : free.MinBy(blocker => sight.Judge.GetWorth(blocker.Number)).Number;
    }

    private static MatchCard[] ListFreeBlockers(OwnSight sight, in MatchCard attacker, List<MatchBlock> blocks)
    {
        List<int> found = [];
        sight.View.ListBlockers(attacker.Number, found);
        return [.. found.Where(blocker => blocks.All(block => block.Blocker != blocker)).Select(blocker => sight.View.GetCard(blocker)!.Value)];
    }
}
