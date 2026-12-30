// 261230_code
// 261230_documentation
using Shvlchck.Grids;

namespace Shvlchck.Battles;

/// <summary>What an action needs, and what it does.</summary>
internal static class ActionRules
{
    /// <summary>Says whether somebody could do an action from a place, without asking whether they can get there.</summary>
    /// <param name="state">The situation.</param>
    /// <param name="user">Who does it.</param>
    /// <param name="from">Where they do it. It can be a place where they are going first.</param>
    /// <param name="action">The number of the action.</param>
    /// <param name="target">Whom they do it to.</param>
    /// <returns>Whether it is allowed, and how it gets to its target.</returns>
    public static ActionWayFound Find(BattleState state, int user, GridPlace from, int action, int target)
    {
        ActionSetup setup = state.Setup.Fighters[user].Actions[action];
        BattleRefusal refusal = CheckTarget(state, user, action, target);

        if (refusal != BattleRefusal.None)
        {
            return ActionWayFound.Refuse(refusal);
        }

        if (setup.Action.Way == ActionWay.Self)
        {
            return ActionWayFound.Allow(from);
        }

        GridArea userArea = new(from, state.Setup.Fighters[user].Size);
        GridArea targetArea = state.GetArea(target);

        return setup.Action.Way switch
        {
            ActionWay.Beside => userArea.FindSideOf(targetArea) is null
                ? ActionWayFound.Refuse(BattleRefusal.TargetIsNotBeside)
                : ActionWayFound.Allow(from),
            ActionWay.Throw => FindThrow(state.Setup.Map, setup.Action.ReachOrOne, userArea, targetArea),
            _ => FindCharge(state, user, setup, userArea, targetArea),
        };
    }

    /// <summary>Does an action that is allowed, and writes down what happens.</summary>
    public static void Do(BattleState state, int user, int action, int target)
    {
        ActionSetup setup = state.Setup.Fighters[user].Actions[action];
        GridPlace from = state[user].Place;
        ActionWayFound way = Find(state, user, from, action, target);
        state.Events?.Add(new BattleEvent { Kind = BattleEventKind.Acted, Fighter = user, Target = target, Name = setup.Name, From = from, To = from });

        if (setup.Action.Uses is not null)
        {
            state.SetUsesLeft(user, action, state.GetUsesLeft(user, action) - 1);
        }

        if (way.EndsAt != from)
        {
            state.MoveTo(user, way.EndsAt);
            state.Events?.Add(new BattleEvent { Kind = BattleEventKind.Charged, Fighter = user, From = from, To = way.EndsAt });
        }

        if (way.EndsAtWall)
        {
            state.Events?.Add(new BattleEvent { Kind = BattleEventKind.HitWall, Fighter = user, From = way.EndsAt, To = way.EndsAt });
            BeginCondition(state, user, user, setup.ConditionAtWall);
            return;
        }

        if (setup.Action.Damage is int damage)
        {
            TakeHealth(state, target, FindDamage(state, user, setup.Action, damage, target));
        }

        if (setup.Action.Heals is int heals)
        {
            GiveHealth(state, target, heals);
        }

        if (setup.Action.PushTiles is int tiles && !state[target].IsOut)
        {
            Push(state, user, target, tiles, setup.Action.DamageWhenPushedAgainst ?? 0);
        }

        if (setup.Condition != ActionSetup.NoCondition && !state[target].IsOut)
        {
            BeginCondition(state, user, target, setup.Condition);
        }
    }

    /// <summary>
    /// Says for how many turns somebody gets a condition. The turn that goes on counts only for whoever can still do something in it.
    /// Whoever does the action is finished with it.
    /// </summary>
    private static int CountTurns(BattleState state, int user, int target, int condition)
    {
        bool isTheirTurn = state.Setup.Fighters[target].Side == state.Turn;
        bool cannotUseTurn = target == user || state[target].IsFinished || state.AddUpConditions(target).MissesTurn;
        return state.Setup.Conditions[condition].Turns + (isTheirTurn && cannotUseTurn ? 1 : 0);
    }

    private static BattleRefusal CheckTarget(BattleState state, int user, int action, int target)
    {
        ActionSetup setup = state.Setup.Fighters[user].Actions[action];

        if (setup.Action.Uses is not null && state.GetUsesLeft(user, action) == 0)
        {
            return BattleRefusal.NoUsesLeft;
        }

        if (target < 0 || target >= state.FighterCount)
        {
            return BattleRefusal.NobodyThere;
        }

        if (!state[target].IsHere)
        {
            return state[target].IsOut ? BattleRefusal.IsOut : BattleRefusal.IsNotHereYet;
        }

        bool isFriend = state.Setup.Fighters[target].Side == state.Setup.Fighters[user].Side;
        BattleRefusal refusal = setup.Action.Way == ActionWay.Self
            ? target == user ? BattleRefusal.None : BattleRefusal.TargetIsNotSelf
            : target == user ? BattleRefusal.TargetIsSelf
            : isFriend && !setup.Action.IsForFriends ? BattleRefusal.TargetIsFriend
            : !isFriend && setup.Action.IsForFriends ? BattleRefusal.TargetIsNoFriend
            : BattleRefusal.None;

        return refusal == BattleRefusal.None && !ChangesSomething(state, user, setup, target) ? BattleRefusal.TargetNeedsNothing : refusal;
    }

    private static bool ChangesSomething(BattleState state, int user, ActionSetup setup, int target)
    {
        return setup.Action.Damage is not null
            || setup.Action.PushTiles is not null
            || (setup.Action.Heals is not null && state[target].Health < state.Setup.Fighters[target].Kind.Health)
            || (setup.Condition != ActionSetup.NoCondition
                && state.GetTurnsLeft(target, setup.Condition) < CountTurns(state, user, target, setup.Condition));
    }

    private static ActionWayFound FindThrow(BattleMap map, int reach, GridArea userArea, GridArea targetArea)
    {
        BattleRefusal refusal = BattleRefusal.TargetIsTooFar;
        ThrowCover cover = new(map);

        for (int fromIndex = 0; fromIndex < userArea.TileCount; fromIndex++)
        {
            for (int toIndex = 0; toIndex < targetArea.TileCount; toIndex++)
            {
                GridPlace from = userArea.GetTile(fromIndex);
                GridPlace to = targetArea.GetTile(toIndex);

                if (from.GetStepsTo(to) > reach)
                {
                    continue;
                }

                if (GridLine.IsClear(cover, from, to))
                {
                    return ActionWayFound.Allow(userArea.Place);
                }

                refusal = BattleRefusal.SomethingIsInTheWay;
            }
        }

        return ActionWayFound.Refuse(refusal);
    }

    /// <summary>Runs straight at somebody, until right beside them or until something is in the way.</summary>
    private static ActionWayFound FindCharge(BattleState state, int user, ActionSetup setup, GridArea area, GridArea targetArea)
    {
        if (area.FindStraightWayTo(targetArea) is not (GridDirection, int) way)
        {
            return ActionWayFound.Refuse(BattleRefusal.TargetIsNotStraightAhead);
        }

        if (way.Gap >= setup.Action.ReachOrOne)
        {
            return ActionWayFound.Refuse(BattleRefusal.TargetIsTooFar);
        }

        if (way.Gap > 0 && state.AddUpConditions(user).CannotGo)
        {
            return ActionWayFound.Refuse(BattleRefusal.CannotGo);
        }

        for (int step = 0; step < way.Gap; step++)
        {
            GridArea next = area.Next(way.Direction);

            if (state.IsFree(next, except: user))
            {
                area = next;
                continue;
            }

            // Somebody in the way always refuses the charge. A wall stops it, when the action says what happens then.
            return state.Setup.Map.HasRoom(next) || setup.ConditionAtWall == ActionSetup.NoCondition || IsSomebodyIn(state, next, user)
                ? ActionWayFound.Refuse(BattleRefusal.SomethingIsInTheWay)
                : new ActionWayFound(BattleRefusal.None, area.Place, EndsAtWall: true);
        }

        return ActionWayFound.Allow(area.Place);
    }

    private static bool IsSomebodyIn(BattleState state, GridArea area, int except)
    {
        for (int index = 0; index < area.TileCount; index++)
        {
            int other = state.FindFighterAt(area.GetTile(index));

            if (other != BattleState.Nobody && other != except)
            {
                return true;
            }
        }

        return false;
    }

    private static int FindDamage(BattleState state, int user, BattleAction action, int damage, int target)
    {
        int together = action.MoreDamageTogether is int more && IsAnotherBeside(state, user, target) ? more : 0;
        return Math.Max(damage + together + state.AddUpConditions(user).MoreDamage + state.AddUpConditions(target).MoreDamageTaken, 0);
    }

    /// <summary>Says whether another one of the same kind and side as whoever acts is beside the target.</summary>
    private static bool IsAnotherBeside(BattleState state, int user, int target)
    {
        GridArea targetArea = state.GetArea(target);
        FighterSetup setup = state.Setup.Fighters[user];

        for (int index = 0; index < targetArea.BesideCount; index++)
        {
            int other = state.FindFighterAt(targetArea.GetBeside(index));

            if (other != BattleState.Nobody
                && other != user
                && state.Setup.Fighters[other].Side == setup.Side
                && state.Setup.Fighters[other].Name == setup.Name)
            {
                return true;
            }
        }

        return false;
    }

    private static void TakeHealth(BattleState state, int target, int damage)
    {
        int taken = Math.Min(damage, state[target].Health);
        GridPlace place = state[target].Place;
        state.TakeHealth(target, taken);
        state.Events?.Add(new BattleEvent { Kind = BattleEventKind.LostHealth, Fighter = target, Health = taken, From = place, To = place });

        if (state[target].IsOut)
        {
            state.Events?.Add(new BattleEvent { Kind = BattleEventKind.WentOut, Fighter = target, From = place, To = place });
        }
    }

    private static void GiveHealth(BattleState state, int target, int health)
    {
        int given = Math.Min(health, state.Setup.Fighters[target].Kind.Health - state[target].Health);
        GridPlace place = state[target].Place;

        if (given > 0)
        {
            state.TakeHealth(target, -given);
            state.Events?.Add(new BattleEvent { Kind = BattleEventKind.GotHealth, Fighter = target, Health = given, From = place, To = place });
        }
    }

    /// <summary>Pushes somebody straight away from whoever does it. A throw that comes slanting does not push.</summary>
    private static void Push(BattleState state, int user, int target, int tiles, int damageAgainst)
    {
        if (state.GetArea(user).FindStraightWayTo(state.GetArea(target)) is not (GridDirection, int) way)
        {
            return;
        }

        GridArea area = state.GetArea(target);
        GridPlace from = area.Place;
        int pushed = 0;

        while (pushed < tiles && state.IsFree(area.Next(way.Direction), except: target))
        {
            area = area.Next(way.Direction);
            pushed++;
        }

        if (pushed > 0)
        {
            state.MoveTo(target, area.Place);
            state.Events?.Add(new BattleEvent { Kind = BattleEventKind.WasPushed, Fighter = target, From = from, To = area.Place });
        }

        if (pushed == tiles)
        {
            return;
        }

        state.Events?.Add(new BattleEvent { Kind = BattleEventKind.WasPushedAgainst, Fighter = target, From = area.Place, To = area.Next(way.Direction).Place });

        if (damageAgainst > 0)
        {
            TakeHealth(state, target, damageAgainst);
        }
    }

    private static void BeginCondition(BattleState state, int user, int target, int condition)
    {
        int turns = CountTurns(state, user, target, condition);

        if (state.GetTurnsLeft(target, condition) < turns)
        {
            state.SetTurnsLeft(target, condition, turns);
            GridPlace place = state[target].Place;
            state.Events?.Add(new BattleEvent
            {
                Kind = BattleEventKind.ConditionBegan, Fighter = target, Name = state.Setup.ConditionNames[condition], From = place, To = place,
            });
        }
    }
}

/// <summary>How an action gets to its target.</summary>
/// <param name="Refusal">Why it is not allowed, or <see cref="BattleRefusal.None"/>.</param>
/// <param name="EndsAt">Where whoever does it stands afterwards.</param>
/// <param name="EndsAtWall">Whether a charge ends at a wall, before it gets to the target.</param>
internal readonly record struct ActionWayFound(BattleRefusal Refusal, GridPlace EndsAt, bool EndsAtWall)
{
    public static ActionWayFound Allow(GridPlace endsAt)
    {
        return new ActionWayFound(BattleRefusal.None, endsAt, EndsAtWall: false);
    }

    public static ActionWayFound Refuse(BattleRefusal refusal)
    {
        return new ActionWayFound(refusal, default, EndsAtWall: false);
    }
}
