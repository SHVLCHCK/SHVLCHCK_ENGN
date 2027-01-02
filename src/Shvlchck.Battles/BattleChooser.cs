// 270101_code
// 270101_documentation
using Shvlchck.Grids;

namespace Shvlchck.Battles;

/// <summary>
/// Lets a player choose who does what in a battle, with the mouse, the keys or a gamepad. It says all the time what a confirmation would do now,
/// so that a game can show it before.
/// </summary>
/// <remarks>
/// It draws nothing and changes nothing in the battle. <see cref="Step"/> gives the commands that the player confirmed, and the game does them
/// with <see cref="Battle.Do"/>. Pointing means:
/// <list type="bullet">
/// <item>at a free tile: go there</item>
/// <item>at somebody whom the action is for: do it, and go to the nearest tile for it first when that is needed</item>
/// <item>at the fighter: do the action that is only for themselves, or do nothing more in this turn</item>
/// <item>at a friend whom the action is not for, or who needs nothing: choose that friend</item>
/// </list>
/// </remarks>
public sealed class BattleChooser
{
    private readonly Battle battle;
    private readonly BattleState rehearsal;
    private readonly GridPointer pointer;
    private readonly List<BattlePlace> places = [];
    private readonly List<int> targets = [];
    private readonly List<GridPlace> way = [];
    private readonly List<BattleCommand> commands = [];

    /// <summary>For each fighter the number of the action that was chosen last.</summary>
    private readonly int[] actions;

    /// <summary>What everything was worked out for. It is worked out again only when something in it changes.</summary>
    private (int Change, int? Fighter, int Action, GridPlace? Tile) shown = (-1, null, 0, null);

    /// <summary>In which turn a fighter was chosen for the player.</summary>
    private int chosenInTurn = -1;

    /// <summary>Creates a chooser.</summary>
    /// <param name="battle">The battle.</param>
    /// <param name="settings">How the pointer moves while a direction is held.</param>
    /// <param name="side">The side of the player.</param>
    public BattleChooser(Battle battle, GridPointerSettings settings, BattleSide side = BattleSide.Heroes)
    {
        ArgumentNullException.ThrowIfNull(battle);
        this.battle = battle;
        Side = side;
        rehearsal = battle.State.Copy();
        actions = new int[battle.Fighters.Count];
        BattleFighter? first = battle.Fighters.FirstOrDefault(fighter => fighter.Side == side && fighter.IsHere);
        pointer = new GridPointer(settings, battle.Columns, battle.Rows, first?.Area.Place ?? new GridPlace(0, 0));
        Refresh();
    }

    /// <summary>Gets the side of the player.</summary>
    public BattleSide Side { get; }

    /// <summary>Gets whether it is the turn of the player.</summary>
    public bool IsTurn => battle.End == BattleEnd.None && battle.Turn == Side;

    /// <summary>Gets the tile that the player points at, or null when the mouse is not over the map.</summary>
    public GridPlace? Tile => pointer.Tile;

    /// <summary>Gets whether the mouse was used last, and not the keys or a gamepad.</summary>
    public bool IsLedByMouse => pointer.IsLedByMouse;

    /// <summary>Gets the chosen fighter, or null.</summary>
    public BattleFighter? Fighter { get; private set; }

    /// <summary>Gets the name of the chosen action, or null when nobody is chosen who has one.</summary>
    public string? Action => Fighter is { Kind.Actions.Count: > 0 } ? Fighter.Kind.Actions[actions[Fighter.Number]] : null;

    /// <summary>Gets where the chosen fighter can go, the nearest first.</summary>
    public IReadOnlyList<BattlePlace> Places => places;

    /// <summary>Gets the numbers of those whom the chosen action can get at in this turn, also after going.</summary>
    public IReadOnlyList<int> Targets => targets;

    /// <summary>Gets what a confirmation would do now. Going and acting are two commands. It is empty when it would do nothing.</summary>
    public IReadOnlyList<BattleCommand> Commands => commands;

    /// <summary>Gets the way that the fighter would take, with both ends, or nothing.</summary>
    public IReadOnlyList<GridPlace> Way => way;

    /// <summary>Gets exactly what <see cref="Commands"/> would do, or null when there are none.</summary>
    public BattleForecast? Forecast { get; private set; }

    /// <summary>Gets why a confirmation would do nothing, or <see cref="BattleRefusal.None"/> when it would or when nothing was asked for.</summary>
    public BattleRefusal Refusal { get; private set; }

    /// <summary>Gets the friend whom a confirmation would choose, or null.</summary>
    public BattleFighter? FriendToChoose { get; private set; }

    /// <summary>Lets the player choose. Call it once in every step, also while the other side has its turn.</summary>
    /// <param name="input">What the player does.</param>
    /// <param name="stepSeconds">How long the step is.</param>
    /// <returns>What the game has to do now, one after the other, or nothing.</returns>
    public IReadOnlyList<BattleCommand> Step(in BattleChooserInput input, float stepSeconds)
    {
        bool wasLedByMouse = pointer.IsLedByMouse;
        pointer.Step(input.Pointer, stepSeconds);

        // A click that brings the mouse back only points, because the player has not seen yet what it would do there.
        bool isConfirmed = input.IsConfirmed && wasLedByMouse == pointer.IsLedByMouse;

        if (!IsTurn)
        {
            Refresh();
            return [];
        }

        ChooseSomebodyWhenNeeded();

        if (input.StepsToFighter != 0)
        {
            ChooseNextFighter(Math.Sign(input.StepsToFighter));
        }

        if (input.StepsToAction != 0 && Fighter is { Kind.Actions.Count: > 0 } fighter)
        {
            int count = fighter.Kind.Actions.Count;
            actions[fighter.Number] = (actions[fighter.Number] + Math.Sign(input.StepsToAction) + count) % count;
        }

        IReadOnlyList<BattleCommand> wanted = [];

        if (input.EndsTurn)
        {
            wanted = [BattleCommand.EndTurn()];
        }
        else if (input.IsCancelled)
        {
            wanted = GoBack();
        }

        Refresh();

        if (isConfirmed && wanted.Count == 0 && !input.IsCancelled)
        {
            wanted = Confirm();
            Refresh();
        }

        return wanted;
    }

    /// <summary>Chooses a fighter, such as when their picture beside the map was clicked.</summary>
    /// <param name="fighter">The number of the fighter.</param>
    /// <returns>Whether it is somebody of the player who can do something now. Otherwise nothing changes.</returns>
    public bool ChooseFighter(int fighter)
    {
        if (!CanChoose(fighter))
        {
            return false;
        }

        Fighter = battle.Fighters[fighter];
        Refresh();
        return true;
    }

    /// <summary>Chooses an action of the chosen fighter, such as when its button was clicked.</summary>
    /// <param name="action">The name of the action.</param>
    /// <returns>Whether the fighter has it. Otherwise nothing changes.</returns>
    public bool ChooseAction(string action)
    {
        int number = Fighter is null ? -1 : Fighter.Kind.Actions.ToList().IndexOf(action);

        if (number < 0)
        {
            return false;
        }

        actions[Fighter!.Number] = number;
        Refresh();
        return true;
    }

    private bool CanChoose(int fighter)
    {
        return IsTurn && fighter >= 0 && fighter < battle.Fighters.Count && battle.Fighters[fighter].Side == Side && battle.Fighters[fighter].CanAct;
    }

    /// <summary>At the beginning of a turn, and when the chosen one is finished, somebody else is chosen, so that nobody is forgotten.</summary>
    private void ChooseSomebodyWhenNeeded()
    {
        int turn = battle.Round;
        bool isFinished = Fighter is not null && !CanChoose(Fighter.Number);

        if (isFinished || chosenInTurn != turn)
        {
            chosenInTurn = turn;
            ChooseNextFighter(1, isPlayers: false);
        }
    }

    private void ChooseNextFighter(int step, bool isPlayers = true)
    {
        int count = battle.Fighters.Count;
        int current = Fighter?.Number ?? (step > 0 ? count - 1 : 0);
        Fighter = null;

        for (int tried = 1; tried <= count && Fighter is null; tried++)
        {
            int number = (current + (step * tried) + (count * count)) % count;
            Fighter = CanChoose(number) ? battle.Fighters[number] : null;
        }

        // The mouse stays where the hand has it, unless the player asked for somebody else.
        if (Fighter is not null && (isPlayers || !pointer.IsLedByMouse))
        {
            pointer.JumpTo(Fighter.Area.Place);
        }
    }

    private IReadOnlyList<BattleCommand> GoBack()
    {
        if (Fighter is null)
        {
            return [];
        }

        BattleCommand takeBack = BattleCommand.TakeBack(Fighter.Number);

        if (battle.Check(takeBack) == BattleRefusal.None)
        {
            return [takeBack];
        }

        Fighter = null;
        return [];
    }

    private IReadOnlyList<BattleCommand> Confirm()
    {
        if (FriendToChoose is not null)
        {
            Fighter = FriendToChoose;
            return [];
        }

        return [.. commands];
    }

    private void Refresh()
    {
        if (Fighter is not null && !CanChoose(Fighter.Number))
        {
            Fighter = null;
        }

        (int, int?, int, GridPlace?) now = (battle.ChangeCount, Fighter?.Number, Fighter is null ? 0 : actions[Fighter.Number], Tile);

        if (now == shown)
        {
            return;
        }

        bool isOnlyTile = (now.Item1, now.Item2, now.Item3) == (shown.Change, shown.Fighter, shown.Action);
        shown = now;

        if (!isOnlyTile)
        {
            FindPlacesAndTargets();
        }

        FindChoice();
    }

    private void FindPlacesAndTargets()
    {
        places.Clear();
        targets.Clear();

        if (Fighter is null)
        {
            return;
        }

        battle.ListPlaces(Fighter.Number, places);

        for (int target = 0; target < battle.Fighters.Count; target++)
        {
            if (Action is not null && (CheckActFrom(null, target) == BattleRefusal.None || FindPlaceToAct(target) is not null))
            {
                targets.Add(target);
            }
        }
    }

    private void FindChoice()
    {
        commands.Clear();
        way.Clear();
        Forecast = null;
        Refusal = BattleRefusal.None;
        FriendToChoose = null;

        if (Tile is not GridPlace tile || !IsTurn)
        {
            return;
        }

        BattleFighter? pointedAt = battle.FindFighterAt(tile);

        if (Fighter is null)
        {
            FriendToChoose = pointedAt is not null && CanChoose(pointedAt.Number) ? pointedAt : null;
        }
        else if (pointedAt is null)
        {
            TryToGo(Fighter, tile);
        }
        else if (pointedAt == Fighter)
        {
            ChooseForSelf(Fighter);
        }
        else if (pointedAt.Side == Side && !IsActionFor(ActionTarget.Friends))
        {
            FriendToChoose = CanChoose(pointedAt.Number) ? pointedAt : null;
            Refusal = FriendToChoose is null ? BattleRefusal.IsFinished : BattleRefusal.None;
        }
        else
        {
            TryToAct(Fighter, pointedAt);

            // A friend who needs nothing, or is too far away, can still be chosen.
            FriendToChoose = Refusal != BattleRefusal.None && CanChoose(pointedAt.Number) ? pointedAt : null;
            Refusal = FriendToChoose is null ? Refusal : BattleRefusal.None;
        }

        if (commands.Count > 0)
        {
            Forecast = battle.Foresee([.. commands]);
        }
    }

    private bool IsActionFor(ActionTarget target)
    {
        BattleAction? action = Action is null ? null : battle.Setup.FightersFile.GetAction(Action);
        return action is not null && action.Way != ActionWay.Self && action.IsForFriends == (target == ActionTarget.Friends);
    }

    private void TryToGo(BattleFighter fighter, GridPlace tile)
    {
        // Somebody large is pointed at with any of their tiles, so a tile is meant for the place that has it and is the nearest.
        GridPlace place = tile;

        if (fighter.Area.Size > 1)
        {
            foreach (BattlePlace candidate in places)
            {
                if ((fighter.Area with { Place = candidate.Place }).Contains(tile))
                {
                    place = candidate.Place;
                    break;
                }
            }
        }

        BattleCommand go = BattleCommand.Go(fighter.Number, place);
        Refusal = battle.Check(go);

        if (Refusal == BattleRefusal.None)
        {
            battle.CopyWay(fighter.Number, place, way);
            commands.Add(go);
        }
    }

    private void ChooseForSelf(BattleFighter fighter)
    {
        if (Action is string action && battle.Setup.FightersFile.GetAction(action).Way == ActionWay.Self)
        {
            BattleCommand act = BattleCommand.Act(fighter.Number, action, fighter.Number);
            Refusal = battle.Check(act);

            if (Refusal == BattleRefusal.None)
            {
                commands.Add(act);
            }

            return;
        }

        commands.Add(BattleCommand.Finish(fighter.Number));
    }

    private void TryToAct(BattleFighter fighter, BattleFighter target)
    {
        if (Action is not string action)
        {
            Refusal = BattleRefusal.DoesNotHaveAction;
            return;
        }

        BattleRefusal refusal = CheckActFrom(null, target.Number);

        if (refusal != BattleRefusal.None)
        {
            if (FindPlaceToAct(target.Number) is not GridPlace place)
            {
                Refusal = refusal;
                return;
            }

            battle.CopyWay(fighter.Number, place, way);
            commands.Add(BattleCommand.Go(fighter.Number, place));
        }

        commands.Add(BattleCommand.Act(fighter.Number, action, target.Number));
    }

    /// <summary>Finds the nearest place from where the chosen action gets at somebody, or gives null.</summary>
    private GridPlace? FindPlaceToAct(int target)
    {
        foreach (BattlePlace place in places)
        {
            if (!place.IsRun && CheckActFrom(place.Place, target) == BattleRefusal.None)
            {
                return place.Place;
            }
        }

        return null;
    }

    /// <summary>
    /// Says whether the chosen action gets at somebody from a place, or from where the fighter stands. After going, a charge against a wall does
    /// not count, because nobody means that when they point at somebody.
    /// </summary>
    private BattleRefusal CheckActFrom(GridPlace? place, int target)
    {
        int fighter = Fighter!.Number;
        int action = actions[fighter];
        rehearsal.CopyFrom(battle.State);

        if (place is GridPlace goal)
        {
            BattleRules.Go(rehearsal, fighter, goal, isRun: false);
        }

        BattleRefusal refusal = BattleRules.CheckAct(rehearsal, fighter, action, target);
        return refusal == BattleRefusal.None
            && place is GridPlace from
            && ActionRules.Find(rehearsal, fighter, from, action, target).EndsAtWall
            ? BattleRefusal.SomethingIsInTheWay
            : refusal;
    }
}
