// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Halls;
using Shvlchck.TopDown;

namespace Shvlchck.ActionRoguelite.Tests.Fights;

/// <summary>
/// Plays the fight as a person would: it uses eight directions, sees a warning only after a moment, and does not press a button more often than a
/// hand can.
/// </summary>
/// <param name="hesitation">Decides how much longer than usual it needs to see each warning, up to half a second, or null for a player who is always awake.</param>
internal sealed class AutomaticPlayer(RandomNumbers? hesitation = null)
{
    /// <summary>A quarter of a second, as people need to see something and to press a button.</summary>
    private const int StepsToReact = 15;
    private const int MostStepsOfHesitation = 30;
    private const int StepsBetweenSwings = 20;

    /// <summary>In tiles: how far she wants to be from the edge of a warning, and from whom she can hit.</summary>
    private const float SafeDistance = 0.45f;
    private const float SwingDistance = 1.45f;

    /// <summary>It rolls when a blow is due sooner than she could walk out of it.</summary>
    private const int StepsForWalkingOut = 14;

    private static readonly Vector2[] Directions =
        [.. Enumerable.Range(0, 8).Select(index => Snap(new Vector2(MathF.Cos(index * MathF.PI / 4f), MathF.Sin(index * MathF.PI / 4f))))];

    private readonly Dictionary<int, int> seesWarningAt = [];
    private readonly List<HitArea> areas = [];
    private readonly List<(HitArea Area, int StepsLeft)> dangers = [];
    private int stepNumber;
    private int nextSwing;
    private RoomVisit? knownVisit;
    private WayFinder? ways;

    /// <summary>Finds the direction in which she gets to a place, around walls and pits.</summary>
    /// <param name="visit">The visit.</param>
    /// <param name="goal">A place in an empty tile.</param>
    public Vector2 FindWay(RoomVisit visit, Vector2 goal)
    {
        if (ways is null || knownVisit != visit)
        {
            knownVisit = visit;
            ways = new WayFinder(visit.Map, visit.WalkBox);
        }

        ways.SetGoal(goal);
        ways.UpdateAfterMapChange();
        Vector2 way = (ways.FindNextFeet(visit.Feet) ?? goal) - visit.Feet;
        return way.Length() < 0.02f ? Vector2.Zero : Vector2.Normalize(way);
    }

    /// <summary>Decides what to do in the next step.</summary>
    public RoomWish Decide(RoomVisit visit)
    {
        stepNumber++;
        SeeWarnings(visit);
        Vector2 feet = visit.Heroine.Center;
        int soonest = dangers.Where(danger => IsIn(danger.Area, feet)).Select(danger => danger.StepsLeft).DefaultIfEmpty(int.MaxValue).Min();

        if (soonest < int.MaxValue)
        {
            bool rolls = soonest < StepsForWalkingOut;
            Vector2 away = Directions.MaxBy(direction => RateWay(visit, feet, direction, rolls ? 2.8f : 1.2f));
            return new RoomWish(away, IsRolling: rolls && stepNumber % 2 == 0);
        }

        if (visit.Hall is LandlordFight { Landlord: Fighter landlord } hall)
        {
            return FightLandlord(visit, hall, landlord);
        }

        return FindNearest(visit) is Fighter nearest ? Attack(visit, nearest) : default;
    }

    /// <summary>
    /// It knows how the Landlord is beaten: it stands behind the bell, so that he has to come near it, strikes the bell, and hits him while he is dazed.
    /// </summary>
    private RoomWish FightLandlord(RoomVisit visit, LandlordFight hall, Fighter landlord)
    {
        if (landlord.Part is RestPart { IsOpen: true })
        {
            return Attack(visit, landlord);
        }

        Vector2 toBell = hall.Bell.Place - visit.Heroine.Center;

        if (hall.CanBeDazed && toBell.Length() < SwingDistance)
        {
            return Swing(toBell);
        }

        if (FindNearest(visit, except: landlord) is Fighter clod && Vector2.Distance(clod.Center, visit.Heroine.Center) < SwingDistance)
        {
            return Attack(visit, clod);
        }

        Vector2 fromLandlord = hall.Bell.Place - landlord.Center;
        Vector2 behindBell = hall.Bell.Place + (fromLandlord.Length() < 0.1f ? -Vector2.UnitY : Vector2.Normalize(fromLandlord));
        return Vector2.Distance(behindBell, visit.Heroine.Center) < 0.3f ? default : new RoomWish(FindWay(visit, behindBell));
    }

    private RoomWish Attack(RoomVisit visit, Fighter enemy)
    {
        Vector2 way = enemy.Center - visit.Heroine.Center;

        if (!visit.IsLineFree(visit.Heroine.Center, enemy.Center))
        {
            return new RoomWish(FindWay(visit, enemy.Center));
        }

        if (way.Length() > SwingDistance)
        {
            // Around a corner, any way that brings her nearer is good.
            Vector2 next = Directions.MaxBy(direction => RateWay(visit, visit.Heroine.Center, direction, 0.6f)
                - Vector2.Distance(visit.Heroine.Center + (direction * 0.6f), enemy.Center));
            return new RoomWish(next);
        }

        return Swing(way);
    }

    private RoomWish Swing(Vector2 way)
    {
        if (stepNumber < nextSwing)
        {
            return default;
        }

        nextSwing = stepNumber + StepsBetweenSwings;
        return new RoomWish(Directions.MaxBy(direction => Vector2.Dot(direction, way)), IsSwinging: true);
    }

    private void SeeWarnings(RoomVisit visit)
    {
        dangers.Clear();

        foreach (Enemy enemy in visit.Enemies.All)
        {
            Fighter fighter = enemy.Fighter;

            if (fighter.Part is not WarnPart warn)
            {
                seesWarningAt.Remove(fighter.Number);
                continue;
            }

            if (!seesWarningAt.ContainsKey(fighter.Number))
            {
                seesWarningAt.Add(fighter.Number, stepNumber + StepsToReact + (hesitation?.NextInteger(0, MostStepsOfHesitation) ?? 0));
            }

            if (stepNumber >= seesWarningAt[fighter.Number])
            {
                visit.Fight.FindWarnedAreas(fighter, areas);
                int stepsLeft = (int)((1f - fighter.PartProgress) * warn.Seconds * TestRoom.StepsPerSecond);
                dangers.AddRange(areas.Select(area => (area, stepsLeft)));
            }
        }
    }

    private float RateWay(RoomVisit visit, Vector2 from, Vector2 direction, float tiles)
    {
        Vector2 to = from + (direction * tiles);
        float rating = 0f;

        // Along a wall, she only goes as far as there is room.
        if (!visit.IsLineFree(from, to + (direction * 0.3f)))
        {
            rating -= 5f;
        }

        rating -= 10f * dangers.Count(danger => IsIn(danger.Area, to));

        foreach (Enemy enemy in visit.Enemies.All)
        {
            rating -= Vector2.Distance(enemy.Fighter.Center, to) < 1.2f ? 0.3f : 0f;
        }

        return rating;
    }

    private static bool IsIn(in HitArea area, Vector2 place)
    {
        Vector2 way = place - area.Place;

        if (area.Shape != HitAreaShape.Strip)
        {
            return way.Length() < area.Tiles + SafeDistance;
        }

        float along = Vector2.Dot(way, area.Direction);
        float aside = MathF.Abs((way.X * area.Direction.Y) - (way.Y * area.Direction.X));
        return along > -SafeDistance && along < area.Tiles + SafeDistance && aside < (area.TilesWide / 2f) + SafeDistance;
    }

    private static Fighter? FindNearest(RoomVisit visit, Fighter? except = null)
    {
        Fighter? nearest = null;

        foreach (Enemy enemy in visit.Enemies.All)
        {
            Fighter fighter = enemy.Fighter;

            if (fighter != except && !fighter.IsBeaten && !fighter.IsGone && (nearest is null || GetDistance(fighter) < GetDistance(nearest)))
            {
                nearest = fighter;
            }
        }

        return nearest;

        float GetDistance(Fighter fighter)
        {
            return Vector2.Distance(fighter.Center, visit.Heroine.Center);
        }
    }

    /// <summary>Straight ways are exactly straight.</summary>
    private static Vector2 Snap(Vector2 direction)
    {
        return new Vector2(MathF.Round(direction.X, 4), MathF.Round(direction.Y, 4));
    }
}
