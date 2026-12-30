// 261230_code
// 261230_documentation
using Shvlchck.Grids;

namespace Shvlchck.Battles;

/// <summary>
/// The rules of a battle: what is allowed, and doing it. Everything uses whole numbers, and there is no chance. Foreseeing something is doing it
/// on a copy, so the two can never disagree.
/// </summary>
/// <remarks>It keeps room to work in, so that it makes no garbage. One of them serves any number of situations, but only one thread.</remarks>
internal sealed class BattleRules(BattleMap map)
{
    private readonly GridWays ways = new(map.Columns, map.Rows);

    /// <summary>Says why the battle is over, or <see cref="BattleEnd.None"/>.</summary>
    public static BattleEnd FindEnd(BattleState state)
    {
        BattleAim aim = state.Setup.Aim;
        bool hasHero = false;
        bool hasEnemy = false;

        for (int fighter = 0; fighter < state.FighterCount; fighter++)
        {
            FighterSetup setup = state.Setup.Fighters[fighter];

            if (state[fighter].IsOut)
            {
                if (aim.Kind == AimKind.KeepSafe && setup.Side == BattleSide.Heroes && setup.Name == aim.Fighter)
                {
                    return BattleEnd.ProtectedIsOut;
                }

                continue;
            }

            hasHero |= setup.Side == BattleSide.Heroes;
            hasEnemy |= setup.Side == BattleSide.Enemies;
        }

        return !hasHero ? BattleEnd.HeroesAreOut
            : !hasEnemy ? BattleEnd.EnemiesAreOut
            : state.Round <= aim.LastRound ? BattleEnd.None
            : aim.Kind == AimKind.DriveOff ? BattleEnd.RoundsRanOut
            : BattleEnd.HeldOut;
    }

    public static BattleSide? FindWinner(BattleEnd end)
    {
        return end switch
        {
            BattleEnd.None => null,
            BattleEnd.EnemiesAreOut or BattleEnd.HeldOut => BattleSide.Heroes,
            _ => BattleSide.Enemies,
        };
    }

    /// <summary>Says whether a fighter can do anything now, whatever it is. It does not ask whether the battle is over.</summary>
    public static BattleRefusal CheckFighter(BattleState state, int fighter)
    {
        if (fighter < 0 || fighter >= state.FighterCount)
        {
            return BattleRefusal.NobodyThere;
        }

        FighterState who = state[fighter];
        return who.IsOut ? BattleRefusal.IsOut
            : who.IsWaiting ? BattleRefusal.IsNotHereYet
            : state.Setup.Fighters[fighter].Side != state.Turn ? BattleRefusal.NotTheirTurn
            : who.IsFinished ? BattleRefusal.IsFinished
            : state.AddUpConditions(fighter).MissesTurn ? BattleRefusal.MissesTurn
            : BattleRefusal.None;
    }

    /// <summary>Says whether a command is allowed.</summary>
    public BattleRefusal Check(BattleState state, BattleCommand command)
    {
        if (FindEnd(state) != BattleEnd.None)
        {
            return BattleRefusal.BattleIsOver;
        }

        if (command.Kind == BattleCommandKind.EndTurn)
        {
            return BattleRefusal.None;
        }

        BattleRefusal refusal = CheckFighter(state, command.Fighter);

        if (refusal != BattleRefusal.None)
        {
            return refusal;
        }

        return command.Kind switch
        {
            BattleCommandKind.Go => CheckGo(state, command.Fighter, command.Place),
            BattleCommandKind.Act => CheckAct(state, command.Fighter, FindAction(state, command.Fighter, command.Action), command.Target),
            BattleCommandKind.Finish => BattleRefusal.None,
            BattleCommandKind.TakeBack => CheckTakeBack(state, command.Fighter),
            _ => throw new ArgumentOutOfRangeException(nameof(command), command.Kind, "There is no such kind of command."),
        };
    }

    /// <summary>Says whether somebody whose turn it is could do an action where they stand.</summary>
    /// <param name="state">The situation.</param>
    /// <param name="fighter">Who does it.</param>
    /// <param name="action">The number of the action, or -1 for one that they do not have.</param>
    /// <param name="target">Whom they do it to.</param>
    public static BattleRefusal CheckAct(BattleState state, int fighter, int action, int target)
    {
        return action < 0 ? BattleRefusal.DoesNotHaveAction
            : state[fighter].HasRun ? BattleRefusal.HasRun
            : ActionRules.Find(state, fighter, state[fighter].Place, action, target).Refusal;
    }

    /// <summary>Does what an allowed command says, but does not let the turn pass by itself.</summary>
    public void DoOnly(BattleState state, BattleCommand command)
    {
        switch (command.Kind)
        {
            case BattleCommandKind.Go:
                FindWays(state, command.Fighter);
                Go(state, command.Fighter, command.Place, ways.GetSteps(command.Place) > CountSteps(state, command.Fighter));
                break;

            case BattleCommandKind.Act:
                ActionRules.Do(state, command.Fighter, FindAction(state, command.Fighter, command.Action), command.Target);
                Finish(state, command.Fighter);
                break;

            case BattleCommandKind.Finish:
                Finish(state, command.Fighter);
                break;

            case BattleCommandKind.TakeBack:
                TakeBack(state, command.Fighter);
                break;

            case BattleCommandKind.EndTurn:
                PassTurn(state);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(command), command.Kind, "There is no such kind of command.");
        }
    }

    /// <summary>Lets the other side begin when nobody of this one can do anything more. Call it after each command.</summary>
    public static void PassTurnWhenFinished(BattleState state)
    {
        while (FindEnd(state) == BattleEnd.None && !CanAnybodyAct(state))
        {
            PassTurn(state);
        }

        BattleEnd end = FindEnd(state);

        if (FindWinner(end) is BattleSide winner)
        {
            state.Events?.Add(new BattleEvent { Kind = BattleEventKind.Ended, Fighter = BattleState.Nobody, Side = winner });
        }
    }

    /// <summary>Lists where somebody can go now, the nearest first. It is empty when they cannot go.</summary>
    /// <param name="state">The situation.</param>
    /// <param name="fighter">Who goes.</param>
    /// <param name="places">The list. What was in it is gone. Each place has whether they would have to run.</param>
    public void ListPlaces(BattleState state, int fighter, List<(GridPlace Place, bool IsRun)> places)
    {
        places.Clear();

        if (CheckFighter(state, fighter) != BattleRefusal.None || !CanGo(state, fighter))
        {
            return;
        }

        FindWays(state, fighter);
        int steps = CountSteps(state, fighter);
        int size = state.Setup.Fighters[fighter].Size;

        foreach (GridPlace place in ways.Reached)
        {
            if (place != state[fighter].Place && state.IsFree(new GridArea(place, size), except: fighter))
            {
                places.Add((place, ways.GetSteps(place) > steps));
            }
        }
    }

    /// <summary>Finds the way to a place where somebody can go.</summary>
    public void CopyWay(BattleState state, int fighter, GridPlace place, List<GridPlace> way)
    {
        FindWays(state, fighter);
        ways.CopyWay(place, way);
    }

    /// <summary>Lets somebody go to a place that <see cref="ListPlaces"/> gave.</summary>
    public static void Go(BattleState state, int fighter, GridPlace place, bool isRun)
    {
        GridPlace from = state[fighter].Place;
        state.MoveTo(fighter, place);
        state[fighter] = state[fighter] with { PlaceBefore = from, HasGone = true, HasRun = isRun };
        state.Events?.Add(new BattleEvent { Kind = BattleEventKind.Went, Fighter = fighter, From = from, To = place });
    }

    public static void Finish(BattleState state, int fighter)
    {
        state[fighter] = state[fighter] with { IsFinished = true };
    }

    /// <summary>Lets everybody arrive whose round has come and who has room.</summary>
    public static void LetSomebodyArrive(BattleState state)
    {
        for (int fighter = 0; fighter < state.FighterCount; fighter++)
        {
            FighterSetup setup = state.Setup.Fighters[fighter];

            if (!state[fighter].IsWaiting || setup.Round > state.Round)
            {
                continue;
            }

            foreach (GridPlace place in setup.Places)
            {
                if (state.IsFree(new GridArea(place, setup.Size)))
                {
                    state.Arrive(fighter, place);
                    state.Events?.Add(new BattleEvent { Kind = BattleEventKind.Arrived, Fighter = fighter, From = place, To = place });
                    break;
                }
            }
        }
    }

    /// <summary>Gives the number of an action of somebody, or -1 when they do not have it.</summary>
    public static int FindAction(BattleState state, int fighter, string? name)
    {
        ActionSetup[] actions = state.Setup.Fighters[fighter].Actions;

        for (int action = 0; action < actions.Length; action++)
        {
            if (actions[action].Name == name)
            {
                return action;
            }
        }

        return -1;
    }

    /// <summary>Says how far somebody goes and can still do something.</summary>
    public static int CountSteps(BattleState state, int fighter)
    {
        return Math.Max(state.Setup.Fighters[fighter].Kind.Steps + state.AddUpConditions(fighter).MoreSteps, 0);
    }

    private static int CountMostSteps(BattleState state, int fighter)
    {
        BattleFighterKind kind = state.Setup.Fighters[fighter].Kind;
        return Math.Max((kind.RunSteps ?? kind.Steps) + state.AddUpConditions(fighter).MoreSteps, 0);
    }

    private static bool CanGo(BattleState state, int fighter)
    {
        return !state[fighter].HasGone && !state.AddUpConditions(fighter).CannotGo;
    }

    private static bool CanAnybodyAct(BattleState state)
    {
        for (int fighter = 0; fighter < state.FighterCount; fighter++)
        {
            if (CheckFighter(state, fighter) == BattleRefusal.None)
            {
                return true;
            }
        }

        return false;
    }

    private static void PassTurn(BattleState state)
    {
        for (int fighter = 0; fighter < state.FighterCount; fighter++)
        {
            if (state.Setup.Fighters[fighter].Side == state.Turn && state[fighter].IsHere)
            {
                EndTurnOf(state, fighter);
            }
        }

        state.Turn = state.Turn.GetOther();
        state.Round += state.Turn == BattleSide.Heroes ? 1 : 0;

        if (FindEnd(state) != BattleEnd.None)
        {
            return;
        }

        state.Events?.Add(new BattleEvent { Kind = BattleEventKind.TurnBegan, Fighter = BattleState.Nobody, Side = state.Turn });

        if (state.Turn == BattleSide.Heroes)
        {
            LetSomebodyArrive(state);
        }
    }

    private static void EndTurnOf(BattleState state, int fighter)
    {
        state[fighter] = state[fighter] with { HasGone = false, HasRun = false, IsFinished = false };

        for (int condition = 0; condition < state.Setup.Conditions.Length; condition++)
        {
            int turns = state.GetTurnsLeft(fighter, condition);

            if (turns == 0)
            {
                continue;
            }

            state.SetTurnsLeft(fighter, condition, turns - 1);

            if (turns == 1)
            {
                GridPlace place = state[fighter].Place;
                state.Events?.Add(new BattleEvent
                {
                    Kind = BattleEventKind.ConditionEnded, Fighter = fighter, Name = state.Setup.ConditionNames[condition], From = place, To = place,
                });
            }
        }
    }

    private static BattleRefusal CheckTakeBack(BattleState state, int fighter)
    {
        GridArea before = new(state[fighter].PlaceBefore, state.Setup.Fighters[fighter].Size);
        return !state[fighter].HasGone ? BattleRefusal.HasNotGone
            : !state.IsFree(before, except: fighter) ? BattleRefusal.PlaceIsTaken
            : BattleRefusal.None;
    }

    private static void TakeBack(BattleState state, int fighter)
    {
        GridPlace from = state[fighter].Place;
        GridPlace to = state[fighter].PlaceBefore;
        state.MoveTo(fighter, to);
        state[fighter] = state[fighter] with { HasGone = false, HasRun = false };
        state.Events?.Add(new BattleEvent { Kind = BattleEventKind.WentBack, Fighter = fighter, From = from, To = to });
    }

    private BattleRefusal CheckGo(BattleState state, int fighter, GridPlace place)
    {
        if (!CanGo(state, fighter))
        {
            return state[fighter].HasGone ? BattleRefusal.HasGone : BattleRefusal.CannotGo;
        }

        if (state[fighter].Place == place)
        {
            return BattleRefusal.StandsThere;
        }

        FindWays(state, fighter);
        return !ways.IsReached(place) ? BattleRefusal.OutOfReach
            : !state.IsFree(new GridArea(place, state.Setup.Fighters[fighter].Size), except: fighter) ? BattleRefusal.PlaceIsTaken
            : BattleRefusal.None;
    }

    private void FindWays(BattleState state, int fighter)
    {
        ways.Find(new GroundForSide(state, state.Setup.Fighters[fighter].Side), state.GetArea(fighter), CountMostSteps(state, fighter));
    }

    /// <summary>The ground as somebody of one side finds it. They can go through friends, but not through the others.</summary>
    private readonly struct GroundForSide(BattleState state, BattleSide side) : IGridGround
    {
        public int GetSteps(GridPlace tile)
        {
            int fighter = state.FindFighterAt(tile);
            return fighter != BattleState.Nobody && state.Setup.Fighters[fighter].Side != side ? GridWays.Closed : state.Setup.Map.GetSteps(tile);
        }

        public bool EndsWay(GridPlace tile)
        {
            return false;
        }
    }
}
