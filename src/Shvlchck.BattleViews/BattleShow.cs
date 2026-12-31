// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Battles;
using Shvlchck.Grids;

namespace Shvlchck.BattleViews;

/// <summary>Shows what happened in the battle one after the other. It never changes the battle.</summary>
/// <remarks><see cref="BattlePicture"/> has one. Ask it whether something still shows, and let nothing new happen until then.</remarks>
public sealed class BattleShow
{
    private readonly BattleTimes times;
    private readonly float stepSeconds;
    private readonly Queue<BattleEvent> events = [];
    private readonly List<GridPlace> way = [];
    private readonly List<BattleEvent> begun = [];
    private float secondsIntoEvent;

    internal BattleShow(Battle battle, Func<BattleFighter, ShownFighter> create, BattleTimes times, int stepsPerSecond)
    {
        this.times = times;
        stepSeconds = 1f / stepsPerSecond;
        Fighters = [.. battle.Fighters.Select(fighter =>
        {
            ShownFighter shown = create(fighter);
            shown.Health = fighter.Health;
            shown.IsHere = fighter.IsHere;
            shown.Place = shown.PreviousPlace = ToPoint(fighter.Area.Place);
            shown.Look = fighter.Side == BattleSide.Heroes ? new Vector2(0f, -1f) : new Vector2(-1f, 0f);
            shown.Motion.Restart(ShownFighter.Stand, shown.Look);
            return shown;
        })];
    }

    /// <summary>Gets everybody, with the numbers that they have in the battle.</summary>
    public IReadOnlyList<ShownFighter> Fighters { get; }

    /// <summary>Gets whether something still shows that happened before.</summary>
    public bool IsShowing => events.Count > 0;

    /// <summary>Gets what began to show in the last step, for the sounds.</summary>
    public IReadOnlyList<BattleEvent> Begun => begun;

    /// <summary>Goes on by one step.</summary>
    /// <param name="happened">What happened in the battle in this step.</param>
    /// <param name="wayOfWalker">The way of whoever went.</param>
    internal void Step(IReadOnlyList<BattleEvent> happened, IReadOnlyList<GridPlace> wayOfWalker)
    {
        begun.Clear();

        foreach (ShownFighter fighter in Fighters)
        {
            fighter.PreviousPlace = fighter.Place;
        }

        if (happened.Count > 0)
        {
            way.Clear();
            way.AddRange(wayOfWalker);

            foreach (BattleEvent one in happened)
            {
                events.Enqueue(one);
            }

            Begin(events.Peek());
        }

        StepEvents();
        bool isWalking = events.TryPeek(out BattleEvent current) && current.Kind == BattleEventKind.Went;

        for (int index = 0; index < Fighters.Count; index++)
        {
            StepMotion(Fighters[index], isWalking && current.Fighter == index);
        }
    }

    private void StepEvents()
    {
        secondsIntoEvent += stepSeconds;

        while (events.TryPeek(out BattleEvent current))
        {
            float seconds = GetSeconds(current);

            if (secondsIntoEvent < seconds)
            {
                Move(current, secondsIntoEvent / seconds);
                return;
            }

            Move(current, 1f);
            End(events.Dequeue());

            if (events.TryPeek(out BattleEvent next))
            {
                secondsIntoEvent -= seconds;
                Begin(next, secondsIntoEvent);
            }
        }
    }

    private float GetSeconds(in BattleEvent one)
    {
        return one.Kind switch
        {
            BattleEventKind.Went => times.Tile * Math.Max(way.Count - 1, 0),
            BattleEventKind.Charged or BattleEventKind.WasPushed => times.FastTile * one.From.GetStepsTo(one.To),
            BattleEventKind.Acted => times.ToHit,
            BattleEventKind.LostHealth or BattleEventKind.GotHealth or BattleEventKind.ConditionBegan or BattleEventKind.HitWall => times.Change,
            BattleEventKind.WentOut or BattleEventKind.Arrived => times.Leave,
            BattleEventKind.TurnBegan or BattleEventKind.Ended => times.Turn,
            _ => 0f,
        };
    }

    private void Begin(in BattleEvent one, float secondsBefore = 0f)
    {
        secondsIntoEvent = secondsBefore;
        begun.Add(one);

        if (one.Fighter < 0)
        {
            return;
        }

        ShownFighter fighter = Fighters[one.Fighter];

        switch (one.Kind)
        {
            case BattleEventKind.Acted:
                Vector2 toTarget = Fighters[one.Target].Place - fighter.Place;
                fighter.Look = toTarget == Vector2.Zero ? fighter.Look : toTarget;
                Play(fighter, fighter.Figure.Act, times.Act);
                break;

            case BattleEventKind.LostHealth:
                fighter.Health -= one.Health;
                Play(fighter, fighter.Figure.Hurt, times.Change);
                break;

            case BattleEventKind.GotHealth:
                fighter.Health += one.Health;
                break;

            case BattleEventKind.ConditionBegan:
                if (!fighter.ShownConditions.Contains(one.Name!))
                {
                    fighter.ShownConditions.Add(one.Name!);
                }

                break;

            case BattleEventKind.ConditionEnded:
                fighter.ShownConditions.Remove(one.Name!);
                break;

            case BattleEventKind.WentOut:
                Play(fighter, fighter.Figure.Out, times.Leave);
                break;

            case BattleEventKind.Arrived:
                fighter.Place = fighter.PreviousPlace = ToPoint(one.To);
                fighter.IsHere = true;
                break;

            default:
                break;
        }
    }

    /// <summary>Moves whoever goes, charges or is pushed.</summary>
    private void Move(in BattleEvent one, float share)
    {
        if (one.Kind is BattleEventKind.Charged or BattleEventKind.WasPushed or BattleEventKind.WentBack)
        {
            Fighters[one.Fighter].Place = Vector2.Lerp(ToPoint(one.From), ToPoint(one.To), share);
        }
        else if (one.Kind == BattleEventKind.Went && way.Count > 1)
        {
            ShownFighter fighter = Fighters[one.Fighter];
            float along = share * (way.Count - 1);
            int tile = Math.Min((int)along, way.Count - 2);
            fighter.Look = ToPoint(way[tile + 1]) - ToPoint(way[tile]);
            fighter.Place = ToPoint(way[tile]) + (fighter.Look * (along - tile));
        }
    }

    private void End(in BattleEvent one)
    {
        if (one.Kind == BattleEventKind.WentOut)
        {
            Fighters[one.Fighter].IsHere = false;
        }
    }

    private void StepMotion(ShownFighter fighter, bool isWalking)
    {
        (string name, float seconds, float left) = fighter.Movement;
        float? progress = left > 0f ? 1f - (left / seconds) : null;
        string movement = isWalking ? ShownFighter.Walk : progress is null ? ShownFighter.Stand : name;
        fighter.Motion.Step(movement, fighter.Look, Vector2.Distance(fighter.PreviousPlace, fighter.Place), isWalking ? null : progress);
        fighter.Movement = (name, seconds, left - stepSeconds);
    }

    private static void Play(ShownFighter fighter, string movement, float seconds)
    {
        fighter.Movement = (movement, seconds, seconds);
    }

    private static Vector2 ToPoint(GridPlace place)
    {
        return new Vector2(place.Column, place.Row);
    }
}
