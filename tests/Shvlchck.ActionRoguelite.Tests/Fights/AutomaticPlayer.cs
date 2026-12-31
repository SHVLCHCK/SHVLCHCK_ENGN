// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.TopDown;

namespace Shvlchck.ActionRoguelite.Tests.Fights;

/// <summary>
/// Plays the fight as a person would: it uses eight directions, sees a warning only after a moment, and does not press a button more often than a
/// hand can.
/// </summary>
internal sealed class AutomaticPlayer
{
    /// <summary>A quarter of a second, as people need to see something and to press a button.</summary>
    private const int StepsToReact = 15;
    private const int StepsBetweenSwings = 20;

    /// <summary>In tiles: how far she wants to be from the edge of a warning, and from whom she can hit.</summary>
    private const float SafeDistance = 0.45f;
    private const float SwingDistance = 1.45f;

    /// <summary>It rolls when a blow is due sooner than she could walk out of it.</summary>
    private const int StepsForWalkingOut = 14;

    private static readonly Vector2[] Directions =
        [.. Enumerable.Range(0, 8).Select(index => Snap(new Vector2(MathF.Cos(index * MathF.PI / 4f), MathF.Sin(index * MathF.PI / 4f))))];

    private readonly Dictionary<int, int> warnedSince = [];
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
        Vector2 feet = visit.Heroine.Middle;
        int soonest = dangers.Where(danger => IsIn(danger.Area, feet)).Select(danger => danger.StepsLeft).DefaultIfEmpty(int.MaxValue).Min();

        if (soonest < int.MaxValue)
        {
            bool rolls = soonest < StepsForWalkingOut;
            Vector2 away = Directions.MaxBy(direction => RateWay(visit, feet, direction, rolls ? 2.8f : 1.2f));
            return new RoomWish(away, IsRolling: rolls && stepNumber % 2 == 0);
        }

        return FindNearest(visit) is Fighter nearest ? Attack(visit, nearest) : default;
    }

    private RoomWish Attack(RoomVisit visit, Fighter enemy)
    {
        Vector2 way = enemy.Middle - visit.Heroine.Middle;
        Vector2 toEnemy = Directions.MaxBy(direction => Vector2.Dot(direction, way));

        if (!visit.Map.IsLineFree(visit.Heroine.Middle, enemy.Middle))
        {
            return new RoomWish(FindWay(visit, enemy.Middle));
        }

        if (way.Length() > SwingDistance)
        {
            // Around a corner, any way that brings her nearer is good.
            Vector2 next = Directions.MaxBy(direction => RateWay(visit, visit.Heroine.Middle, direction, 0.6f)
                - Vector2.Distance(visit.Heroine.Middle + (direction * 0.6f), enemy.Middle));
            return new RoomWish(next);
        }

        if (stepNumber < nextSwing)
        {
            return default;
        }

        nextSwing = stepNumber + StepsBetweenSwings;
        return new RoomWish(toEnemy, IsSwinging: true);
    }

    private void SeeWarnings(RoomVisit visit)
    {
        dangers.Clear();

        foreach (Enemy enemy in visit.Enemies.All)
        {
            Fighter fighter = enemy.Fighter;

            if (fighter.Part is not WarnPart warn)
            {
                warnedSince.Remove(fighter.Number);
                continue;
            }

            warnedSince.TryAdd(fighter.Number, stepNumber);

            if (stepNumber - warnedSince[fighter.Number] >= StepsToReact)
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
        if (!visit.Map.IsLineFree(from, to + (direction * 0.3f)))
        {
            rating -= 5f;
        }

        rating -= 10f * dangers.Count(danger => IsIn(danger.Area, to));

        foreach (Enemy enemy in visit.Enemies.All)
        {
            rating -= Vector2.Distance(enemy.Fighter.Middle, to) < 1.2f ? 0.3f : 0f;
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

    private static Fighter? FindNearest(RoomVisit visit)
    {
        Fighter? nearest = null;

        foreach (Enemy enemy in visit.Enemies.All)
        {
            Fighter fighter = enemy.Fighter;

            if (!fighter.IsBeaten && !fighter.IsGone && (nearest is null || GetDistance(fighter) < GetDistance(nearest)))
            {
                nearest = fighter;
            }
        }

        return nearest;

        float GetDistance(Fighter fighter)
        {
            return Vector2.Distance(fighter.Middle, visit.Heroine.Middle);
        }
    }

    /// <summary>Straight ways are exactly straight.</summary>
    private static Vector2 Snap(Vector2 direction)
    {
        return new Vector2(MathF.Round(direction.X, 4), MathF.Round(direction.Y, 4));
    }
}
