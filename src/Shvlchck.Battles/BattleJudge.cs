// 261230_code
// 261230_documentation
using Shvlchck.Grids;

namespace Shvlchck.Battles;

/// <summary>
/// Says how good a situation is for a side, with a few simple questions that a person would ask too: who is still there, how much health is left,
/// who misses a turn, who is in danger, and how far it is to the next target.
/// </summary>
internal sealed class BattleJudge
{
    /// <summary>What a battle that was won is worth. Nothing else adds up to so much.</summary>
    private const int Won = 1_000_000;

    /// <summary>What it is worth to win one round earlier, so that nobody plays around with somebody who has lost.</summary>
    private const int SoonerIsBetter = 1000;

    /// <summary>How much an action counts whose side has its turn only after the next one, in percent.</summary>
    private const int LaterPercent = 40;

    /// <summary>Beyond this many steps, farther away makes no difference any more.</summary>
    private const int FarthestSteps = 40;

    /// <summary>A friend counts as near up to this many steps away.</summary>
    private const int NearSteps = 2;

    /// <summary>How much of the worth of a step the heroes count when they do not have to beat everybody, in percent.</summary>
    private const int StepPercentWithoutAttack = 20;

    private readonly BattleSetup setup;
    private readonly BattleWorth worth;
    private readonly int cautionPercent;
    private readonly WayTable ways;
    private readonly ReachTable reach;

    /// <summary>How much each fighter counts, in percent.</summary>
    private readonly int[] importance;

    /// <summary>For each fighter the conditions that they have in the situation that is judged.</summary>
    private readonly ConditionSum[] conditions;

    /// <summary>For each fighter whether they can still do something against others in their next turn.</summary>
    private readonly bool[] canAttack;

    public BattleJudge(BattleSetup setup, BattleWorth worth, int cautionPercent)
    {
        this.setup = setup;
        this.worth = worth;
        this.cautionPercent = cautionPercent;
        ways = new WayTable(setup.Map);
        reach = new ReachTable(setup.Map);
        importance = [.. setup.Fighters.Select(FindImportance)];
        conditions = new ConditionSum[setup.Fighters.Length];
        canAttack = new bool[setup.Fighters.Length];
    }

    public int Judge(BattleState state, BattleSide side)
    {
        FindConditions(state);
        int score = 0;

        for (int fighter = 0; fighter < state.FighterCount; fighter++)
        {
            if (!state[fighter].IsOut)
            {
                score += setup.Fighters[fighter].Side == side ? JudgeOwn(state, fighter) : -JudgeOther(state, fighter);
            }
        }

        // Also in a battle that is lost, the rest counts, so that nobody gives up as long as they can still do something.
        return BattleRules.FindWinner(BattleRules.FindEnd(state)) switch
        {
            null => score,
            BattleSide winner when winner == side => score + Won - (state.Round * SoonerIsBetter),
            _ => score - Won + (state.Round * SoonerIsBetter),
        };
    }

    private int FindImportance(FighterSetup fighter)
    {
        bool isProtected = setup.Aim.Kind == AimKind.KeepSafe && fighter.Side == BattleSide.Heroes && fighter.Name == setup.Aim.Fighter;
        return (fighter.Kind.ImportancePercent ?? 100) * (isProtected ? worth.ProtectedPercent : 100) / 100;
    }

    private int JudgeOwn(BattleState state, int fighter)
    {
        int score = JudgeFighter(state, fighter);

        if (state[fighter].IsWaiting)
        {
            return score;
        }

        int stepWorth = setup.Fighters[fighter].Side == BattleSide.Heroes && setup.Aim.Kind != AimKind.DriveOff
            ? worth.Step * StepPercentWithoutAttack / 100
            : worth.Step;
        return score
            - (FindDanger(state, fighter) * cautionPercent / 100)
            - (CountStepsToTarget(state, fighter) * stepWorth)
            + (HasFriendNear(state, fighter) ? worth.FriendNear : 0);
    }

    private int JudgeOther(BattleState state, int fighter)
    {
        int score = JudgeFighter(state, fighter);
        return (state[fighter].IsWaiting ? score : score - FindDanger(state, fighter)) * worth.TheirsPercent / 100;
    }

    /// <summary>Says what somebody is worth to their own side, wherever they stand.</summary>
    private int JudgeFighter(BattleState state, int fighter)
    {
        BattleFighterKind kind = setup.Fighters[fighter].Kind;
        int score = worth.Fighter + (worth.Health * state[fighter].Health / kind.Health) + JudgeConditions(state, fighter);
        return score * importance[fighter] / 100;
    }

    /// <summary>Says what the conditions of somebody are worth, which is less than 0 for bad ones.</summary>
    private int JudgeConditions(BattleState state, int fighter)
    {
        int score = 0;

        for (int condition = 0; condition < setup.Conditions.Length; condition++)
        {
            int turns = CountTurnsLeft(state, fighter, condition);

            if (turns > 0)
            {
                score += turns * JudgeCondition(setup.Fighters[fighter].Kind, setup.Conditions[condition]);
            }
        }

        return score;
    }

    private int JudgeCondition(BattleFighterKind kind, BattleCondition condition)
    {
        int steps = Math.Max(kind.Steps, 1);
        int score = condition.MissesTurn == true ? -worth.Turn : 0;
        score -= condition.CannotGo == true ? worth.Turn / 2 : 0;
        score += Math.Clamp(condition.MoreSteps ?? 0, -steps, steps) * worth.Turn / 2 / steps;
        score += Math.Clamp((condition.MoreDamage ?? 0) - (condition.MoreDamageTaken ?? 0), -kind.Health, kind.Health) * worth.Health / 4 / kind.Health;
        return score;
    }

    /// <summary>Counts in how many turns from the next one on somebody still has a condition. For whoever is finished, this turn is over.</summary>
    private static int CountTurnsLeft(BattleState state, int fighter, int condition)
    {
        int turns = state.GetTurnsLeft(fighter, condition);
        return turns > 0 && state[fighter].IsFinished && state.Setup.Fighters[fighter].Side == state.Turn ? turns - 1 : turns;
    }

    private void FindConditions(BattleState state)
    {
        for (int fighter = 0; fighter < state.FighterCount; fighter++)
        {
            ConditionSum sum = default;

            for (int condition = 0; condition < setup.Conditions.Length; condition++)
            {
                if (CountTurnsLeft(state, fighter, condition) > 0)
                {
                    sum = sum.Add(setup.Conditions[condition]);
                }
            }

            conditions[fighter] = sum;
            canAttack[fighter] = state[fighter].IsHere && !sum.MissesTurn;
        }
    }

    /// <summary>Says how much of somebody the others could take in their next turn.</summary>
    private int FindDanger(BattleState state, int fighter)
    {
        GridArea area = state.GetArea(fighter);
        BattleSide side = setup.Fighters[fighter].Side;
        int mostHealth = setup.Fighters[fighter].Kind.Health;
        int healthLeft = state[fighter].Health;
        int danger = 0;

        for (int other = 0; other < state.FighterCount && healthLeft > 0; other++)
        {
            if (!canAttack[other] || setup.Fighters[other].Side == side)
            {
                continue;
            }

            int lost = Math.Min(FindMostDamage(state, other, area, conditions[fighter].MoreDamageTaken), healthLeft);

            if (lost > 0)
            {
                healthLeft -= lost;
                int price = (lost * worth.Health / mostHealth) + (healthLeft == 0 ? worth.Fighter : 0);
                danger += price * (IsNext(state, other) ? 100 : LaterPercent) / 100;
            }
        }

        return danger * importance[fighter] / 100;
    }

    /// <summary>Says whether somebody can do something before the others can.</summary>
    private bool IsNext(BattleState state, int fighter)
    {
        // While somebody of a side is finished already, its turn is under way, and the others are next.
        return (setup.Fighters[fighter].Side == state.Turn) != IsTurnUnderWay(state);
    }

    private bool IsTurnUnderWay(BattleState state)
    {
        for (int fighter = 0; fighter < state.FighterCount; fighter++)
        {
            if (state[fighter].IsFinished && setup.Fighters[fighter].Side == state.Turn)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the most health that somebody could take from whoever stands on an area, or 0 when they do not get there.</summary>
    private int FindMostDamage(BattleState state, int fighter, GridArea targetArea, int moreDamageTaken)
    {
        ActionSetup[] actions = setup.Fighters[fighter].Actions;
        int most = 0;

        for (int action = 0; action < actions.Length; action++)
        {
            if (actions[action].Action.Damage is int damage
                && !actions[action].Action.IsForFriends
                && damage + moreDamageTaken + conditions[fighter].MoreDamage > most
                && CanReach(state, fighter, action, targetArea))
            {
                most = damage + moreDamageTaken + conditions[fighter].MoreDamage;
            }
        }

        return most;
    }

    private bool CanReach(BattleState state, int fighter, int action, GridArea targetArea)
    {
        BattleAction settings = setup.Fighters[fighter].Actions[action].Action;

        if (settings.Way == ActionWay.Self || (settings.Uses is not null && state.GetUsesLeft(fighter, action) == 0))
        {
            return false;
        }

        int steps = conditions[fighter].CannotGo ? 0 : Math.Max(setup.Fighters[fighter].Kind.Steps + conditions[fighter].MoreSteps, 0);
        return reach.Contains(reach.Find(settings, state.GetArea(fighter), steps), targetArea);
    }

    /// <summary>Counts the steps that are missing until somebody can do something to a target in one turn.</summary>
    private int CountStepsToTarget(BattleState state, int fighter)
    {
        FighterSetup who = setup.Fighters[fighter];
        int longestReach = FindLongestReach(who);

        if (longestReach == 0)
        {
            return 0;
        }

        int fewest = WayTable.NoWay;

        for (int other = 0; other < state.FighterCount; other++)
        {
            if (setup.Fighters[other].Side == who.Side || !state[other].IsHere || !IsTarget(other))
            {
                continue;
            }

            GridArea area = state.GetArea(other);

            if (canAttack[fighter] && FindMostDamage(state, fighter, area, moreDamageTaken: 0) > 0)
            {
                return 0;
            }

            fewest = Math.Min(fewest, ways.GetSteps(state[fighter].Place, area.Place, who.Size) - longestReach);
        }

        return fewest == WayTable.NoWay ? 0 : Math.Clamp(fewest, 1, FarthestSteps);
    }

    /// <summary>Says whether somebody goes toward a fighter of the others. When one has to be kept safe, the enemies go for that one.</summary>
    private bool IsTarget(int fighter)
    {
        return setup.Aim.Kind != AimKind.KeepSafe
            || setup.Fighters[fighter].Side == BattleSide.Enemies
            || setup.Fighters[fighter].Name == setup.Aim.Fighter;
    }

    private static int FindLongestReach(FighterSetup fighter)
    {
        int longest = 0;

        foreach (ActionSetup action in fighter.Actions)
        {
            if (action.Action.Damage is not null)
            {
                longest = Math.Max(longest, action.Action.ReachOrOne);
            }
        }

        return longest;
    }

    private bool HasFriendNear(BattleState state, int fighter)
    {
        for (int friend = 0; friend < state.FighterCount; friend++)
        {
            if (friend != fighter
                && setup.Fighters[friend].Side == setup.Fighters[fighter].Side
                && state[friend].IsHere
                && state[friend].Place.GetStepsTo(state[fighter].Place) <= NearSteps)
            {
                return true;
            }
        }

        return false;
    }
}
