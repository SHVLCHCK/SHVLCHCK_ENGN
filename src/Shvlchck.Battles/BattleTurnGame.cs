// 261230_code
// 261230_documentation
using Shvlchck.Grids;
using Shvlchck.TurnPlanning;

namespace Shvlchck.Battles;

/// <summary>Everything that one fighter does in a turn.</summary>
/// <param name="Fighter">The number of the fighter.</param>
/// <param name="Place">Where they do it. When they stand there already, they do not go.</param>
/// <param name="IsRun">Whether they have to run there.</param>
/// <param name="Action">The number of the action, or <see cref="NoAction"/>.</param>
/// <param name="Target">To whom.</param>
internal readonly record struct PlannedMove(int Fighter, GridPlace Place, bool IsRun, int Action, int Target)
{
    public const int NoAction = -1;
}

/// <summary>Explains a battle to the <see cref="TurnPlanner{TSituation, TMove}"/>.</summary>
internal sealed class BattleTurnGame(BattleSetup setup, BattleJudge judge) : ITurnGame<BattleState, PlannedMove>
{
    private readonly BattleRules rules = new(setup.Map);
    private readonly List<(GridPlace Place, bool IsRun)> places = [];

    public BattleState CreateSituation()
    {
        return new BattleState(setup);
    }

    public void Copy(BattleState from, BattleState to)
    {
        to.CopyFrom(from);
    }

    public int GetTurn(BattleState situation)
    {
        return (situation.Round * 2) + (int)situation.Turn;
    }

    public int GetSide(BattleState situation)
    {
        return (int)situation.Turn;
    }

    public int Judge(BattleState situation, int side)
    {
        return judge.Judge(situation, (BattleSide)side);
    }

    public ulong GetKey(BattleState situation)
    {
        return situation.FindKey();
    }

    public void ListMoves(BattleState situation, bool isAnswer, List<PlannedMove> moves)
    {
        if (BattleRules.FindEnd(situation) != BattleEnd.None)
        {
            return;
        }

        for (int fighter = 0; fighter < situation.FighterCount; fighter++)
        {
            if (BattleRules.CheckFighter(situation, fighter) != BattleRefusal.None)
            {
                continue;
            }

            rules.ListPlaces(situation, fighter, places);
            AddMovesFrom(situation, fighter, situation[fighter].Place, situation[fighter].HasRun, moves);

            foreach ((GridPlace place, bool isRun) in places)
            {
                AddMovesFrom(situation, fighter, place, isRun, moves);
            }
        }
    }

    public bool TryMove(BattleState situation, PlannedMove move)
    {
        if (situation[move.Fighter].Place != move.Place)
        {
            BattleRules.Go(situation, move.Fighter, move.Place, move.IsRun);
        }

        if (move.Action != PlannedMove.NoAction)
        {
            if (BattleRules.CheckAct(situation, move.Fighter, move.Action, move.Target) != BattleRefusal.None)
            {
                return false;
            }

            ActionRules.Do(situation, move.Fighter, move.Action, move.Target);
        }

        BattleRules.Finish(situation, move.Fighter);
        BattleRules.PassTurnWhenFinished(situation);
        return true;
    }

    private static void AddMovesFrom(BattleState situation, int fighter, GridPlace place, bool isRun, List<PlannedMove> moves)
    {
        moves.Add(new PlannedMove(fighter, place, isRun, PlannedMove.NoAction, BattleState.Nobody));

        if (isRun)
        {
            return;
        }

        FighterSetup setup = situation.Setup.Fighters[fighter];
        GridArea area = new(place, setup.Size);

        for (int action = 0; action < setup.Actions.Length; action++)
        {
            BattleAction settings = setup.Actions[action].Action;

            for (int target = 0; target < situation.FighterCount; target++)
            {
                if (IsWorthATry(situation, fighter, area, settings, target))
                {
                    moves.Add(new PlannedMove(fighter, place, isRun, action, target));
                }
            }
        }
    }

    /// <summary>Says quickly whether an action could be possible. Everything else turns out when it is tried.</summary>
    private static bool IsWorthATry(BattleState situation, int fighter, GridArea area, BattleAction action, int target)
    {
        if (action.Way == ActionWay.Self || target == fighter)
        {
            return action.Way == ActionWay.Self && target == fighter;
        }

        bool isFriend = situation.Setup.Fighters[target].Side == situation.Setup.Fighters[fighter].Side;

        if (!situation[target].IsHere || isFriend != action.IsForFriends)
        {
            return false;
        }

        GridArea targetArea = situation.GetArea(target);
        return action.Way switch
        {
            ActionWay.Beside => area.FindSideOf(targetArea) is not null,
            ActionWay.Throw => area.Place.GetStepsTo(targetArea.Place) <= action.ReachOrOne + (2 * (area.Size + targetArea.Size - 2)),
            _ => area.FindStraightWayTo(targetArea) is { } way && way.Gap < action.ReachOrOne,
        };
    }
}
