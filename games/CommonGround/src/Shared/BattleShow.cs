// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Battles;
using Shvlchck.Core;
using Shvlchck.Games.CommonGround.Shared.Drawing;
using Shvlchck.Grids;

namespace Shvlchck.Games.CommonGround.Shared;

/// <summary>How somebody looks.</summary>
internal sealed record BattleFigure
{
    [DataValue("The name on the screen.")]
    public required string Name { get; init; }

    [DataValue("The pictures.")]
    public required FigureLook Look { get; init; }

    [DataValue("How far the squares for the health are above the feet, in tiles.", Minimum = 0, Maximum = 10)]
    public required float SignsTilesUp { get; init; }

    [DataValue("The movement of an action.")]
    public required string Act { get; init; }

    [DataValue("The movement of somebody who loses health.")]
    public required string Hurt { get; init; }

    [DataValue("The movement of somebody who is out.")]
    public required string Out { get; init; }
}

/// <summary>How long everything takes, in seconds.</summary>
internal sealed record BattleTimes
{
    [DataValue("Going one tile.", Minimum = 0.01, Maximum = 5)]
    public required float Tile { get; init; }

    [DataValue("Being pushed or charging one tile.", Minimum = 0.01, Maximum = 5)]
    public required float FastTile { get; init; }

    [DataValue("The whole movement of an action.", Minimum = 0.01, Maximum = 5)]
    public required float Act { get; init; }

    [DataValue("From its beginning until it hits.", Minimum = 0.01, Maximum = 5)]
    public required float ToHit { get; init; }

    [DataValue("Losing or getting health, or a new condition.", Minimum = 0.01, Maximum = 5)]
    public required float Change { get; init; }

    [DataValue("Leaving the yard, and coming into it.", Minimum = 0.01, Maximum = 5)]
    public required float Leave { get; init; }

    [DataValue("The break between two turns.", Minimum = 0.01, Maximum = 5)]
    public required float Turn { get; init; }
}

/// <summary>Somebody as the picture shows them now, which is a little behind the rules.</summary>
internal sealed class ShownFighter(FigureMotion motion, BattleFigure figure)
{
    public const string Stand = "stand";
    public const string Walk = "walk";

    public FigureMotion Motion { get; } = motion;

    public BattleFigure Figure { get; } = figure;

    public bool IsHere { get; set; }

    public int Health { get; set; }

    /// <summary>The conditions that show.</summary>
    public HashSet<string> Conditions { get; } = [];

    /// <summary>The tile, with parts of tiles on the way to another one.</summary>
    public Vector2 Place { get; set; }

    public Vector2 PreviousPlace { get; set; }

    public Vector2 Look { get; set; }

    /// <summary>What they do besides standing and walking, and for how long.</summary>
    public (string Name, float Seconds, float SecondsLeft) Movement { get; set; } = (Stand, 0f, 0f);
}

/// <summary>Shows what happened in the battle one after the other. It never changes the battle.</summary>
internal sealed class BattleShow
{
    private readonly BattleTimes times;
    private readonly float stepSeconds;
    private readonly Queue<BattleEvent> events = [];
    private readonly List<GridPlace> way = [];
    private float secondsIntoEvent;

    public BattleShow(Battle battle, Func<BattleFighter, ShownFighter> create, BattleTimes times, int stepsPerSecond)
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

    public IReadOnlyList<ShownFighter> Fighters { get; }

    public bool IsShowing => events.Count > 0;

    /// <summary>What began to show in this step, for the sounds.</summary>
    public List<BattleEvent> Begun { get; } = [];

    /// <summary>Goes on by one step.</summary>
    /// <param name="happened">What happened in the battle in this step.</param>
    /// <param name="wayOfWalker">The way of whoever went.</param>
    public void Step(IReadOnlyList<BattleEvent> happened, IReadOnlyList<GridPlace> wayOfWalker)
    {
        Begun.Clear();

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
        Begun.Add(one);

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
                fighter.Conditions.Add(one.Name!);
                break;

            case BattleEventKind.ConditionEnded:
                fighter.Conditions.Remove(one.Name!);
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
