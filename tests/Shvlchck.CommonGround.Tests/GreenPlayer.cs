// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.CommonGround.Green;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.CommonGround.Tests;

/// <summary>
/// Plays the green like somebody who knows what helps, but sees all others a quarter of a second late. It leaves warned places, swings at whoever
/// is near, and stands behind a hole when the badger is there.
/// </summary>
internal sealed class GreenPlayer
{
    private const int StepsLate = 15;
    private const float SecondsLate = StepsLate / 60f;

    /// <summary>With less time than this until an attack, it rolls. With more, it goes on with what it does.</summary>
    private const float SecondsToRoll = 0.12f;
    private const float SwingTiles = 1.6f;
    private const float TilesBehindHole = 2.1f;
    private const float SafeTilesFromBurst = 2.9f;
    private const float SafeTilesFromCloud = 2.2f;
    private const float TilesOfCharge = 4f;

    private readonly GreenField field;
    private readonly WayFinder ways;
    private readonly Vector2[] holes;
    private readonly Queue<Sight[]> seen = [];
    private readonly List<HitArea> areas = [];

    public GreenPlayer(GreenField field)
    {
        this.field = field;
        ways = new WayFinder(field.Map, new BoxSize { TilesWide = field.Heroine.Body.X, TilesHigh = field.Heroine.Body.Y });
        holes = [.. field.Map.Marks.Where(mark => mark.Name == "hole").Select(mark => mark.BottomCenter + new Vector2(0f, 0.5f))];
    }

    private Vector2 Here => @field.Heroine.Middle;

    public GreenWish Choose()
    {
        seen.Enqueue([.. field.Enemies.All.ToArray().Where(enemy => !enemy.Fighter.IsBeaten).Select(See)]);

        if (seen.Count <= StepsLate)
        {
            return default;
        }

        Sight[] others = seen.Dequeue();

        foreach (Sight other in others)
        {
            if (other.SecondsUntilAttack - SecondsLate < SecondsToRoll && Array.Exists(other.Areas, area => Touches(area, Here)))
            {
                return Roll(new Vector2(-other.Aim.Y, other.Aim.X));
            }
        }

        if (others.FirstOrDefault(other => other.Name == "badger") is { } badger)
        {
            return FaceBadger(badger);
        }

        Sight? nearest = others.MinBy(other => Vector2.Distance(other.Middle, Here));
        return nearest is null ? default : Attack(nearest);
    }

    private Sight See(Enemy enemy)
    {
        Fighter fighter = enemy.Fighter;
        field.Fight.FindWarnedAreas(fighter, areas);
        float seconds = fighter.Part is WarnPart warn ? (1f - fighter.PartProgress) * warn.Seconds / fighter.Tempo : float.PositiveInfinity;
        return new Sight(enemy.Name, fighter.Middle, fighter.Body, fighter.Aim, fighter.Move, fighter.PartIndex, seconds, [.. areas]);
    }

    private GreenWish FaceBadger(Sight badger)
    {
        return badger switch
        {
            { Move: "stuck", Part: 0 } => Attack(badger),
            { Move: "badger-charge", Part: 1 } => StepAside(badger),
            { Move: "stuck" } or { Move: "dig" or "dig-and-stink", Part: < 5 } => KeepAway(badger.Middle),
            _ => StandBehindHole(badger),
        };
    }

    private GreenWish Attack(Sight other)
    {
        Vector2 half = other.Body / 2f;
        Vector2 nearest = Vector2.Clamp(Here, other.Middle - half, other.Middle + half);
        Vector2 way = other.Middle - Here;
        bool isNear = Vector2.Distance(nearest, Here) < SwingTiles - 0.3f;
        return isNear
            ? new GreenWish(way.Length() > 0.01f ? Vector2.Normalize(way) : Vector2.UnitX, IsSwinging: field.Heroine.Move is null)
            : new GreenWish(GoTo(other.Middle));
    }

    /// <summary>Picks the nearest hole into which the badger can run from where it is.</summary>
    private GreenWish StandBehindHole(Sight badger)
    {
        Vector2? best = null;

        foreach (Vector2 hole in holes)
        {
            Vector2 way = hole - badger.Middle;

            if (way.Length() is < 2.5f or > 11f)
            {
                continue;
            }

            Vector2 forward = Vector2.Normalize(way);
            Vector2 place = hole + (forward * TilesBehindHole);
            Vector2 aside = new(-forward.Y, forward.X);
            bool isFree = field.Map.IsLineFree(badger.Middle, place)
                && field.Map.IsLineFree(badger.Middle + aside, hole + aside)
                && field.Map.IsLineFree(badger.Middle - aside, hole - aside)
                && IsFree(place);

            if (isFree && (best is null || Vector2.Distance(place, Here) < Vector2.Distance(best.Value, Here)))
            {
                best = place;
            }
        }

        // Without a hole that works, it waits in the middle, so that the badger comes to where the holes are.
        Vector2 goal = best ?? new Vector2(24f, 15f);
        return Vector2.Distance(goal, Here) > 0.2f ? new GreenWish(GoTo(goal)) : default;
    }

    private GreenWish StepAside(Sight badger)
    {
        Vector2 toHere = Here - badger.Middle;
        Vector2 aside = new(-badger.Aim.Y, badger.Aim.X);
        bool isComing = Vector2.Dot(toHere, badger.Aim) > 0f && MathF.Abs(Vector2.Dot(toHere, aside)) < 1.6f;
        return isComing && toHere.Length() < TilesOfCharge ? Roll(Vector2.Dot(toHere, aside) >= 0f ? aside : -aside) : default;
    }

    private GreenWish KeepAway(Vector2 danger)
    {
        Vector2 way = Here - danger;

        if (way.Length() > SafeTilesFromBurst)
        {
            return default;
        }

        // It takes the way out that is free and leads farthest away.
        Vector2 best = Enumerable.Range(0, 16)
            .Select(side => new Vector2(MathF.Cos(side * MathF.Tau / 16f), MathF.Sin(side * MathF.Tau / 16f)))
            .Where(side => IsFree(Here + side) && IsFree(Here + (2f * side)) && field.Map.IsLineFree(Here, Here + (2f * side)))
            .DefaultIfEmpty(Vector2.UnitX)
            .MaxBy(side => Vector2.Distance(Here + (2f * side), danger));
        return new GreenWish(best);
    }

    private GreenWish Roll(Vector2 aside)
    {
        return new GreenWish(field.Map.IsLineFree(Here, Here + (2.5f * aside)) ? aside : -aside, IsRolling: field.Heroine.Move is null);
    }

    private Vector2 GoTo(Vector2 goal)
    {
        ways.SetGoal(goal);
        Vector2 way = (ways.FindNextFeet(field.Heroine.Feet) ?? (goal - new Vector2(0f, field.Heroine.Body.Y / 2f))) - field.Heroine.Feet;

        if (way.Length() < 0.05f)
        {
            return Vector2.Zero;
        }

        way = Vector2.Normalize(way);

        foreach (Cloud cloud in field.Fight.Clouds)
        {
            Vector2 outward = Here - cloud.Place;

            if (outward.Length() < SafeTilesFromCloud && Vector2.Dot(outward, way) < 0f)
            {
                outward = Vector2.Normalize(outward + new Vector2(0.01f, 0f));
                Vector2 around = new(-outward.Y, outward.X);
                way = Vector2.Normalize((Vector2.Dot(around, way) >= 0f ? around : -around) + (0.4f * outward));
            }
        }

        return way;
    }

    private bool IsFree(Vector2 place)
    {
        const float Half = 0.35f;
        return new[] { new Vector2(Half, Half), new Vector2(-Half, Half), new Vector2(Half, -Half), new Vector2(-Half, -Half) }
                .All(corner => IsOpen(place + corner))
            && field.Fight.Clouds.ToArray().All(cloud => Vector2.Distance(cloud.Place, place) > SafeTilesFromCloud);

        bool IsOpen(Vector2 point)
        {
            (int column, int row) = ((int)MathF.Floor(point.X), (int)MathF.Floor(point.Y));
            return field.Map.Contains(column, row) && field.Map.GetShape(column, row) == TileShape.Empty;
        }
    }

    private static bool Touches(HitArea area, Vector2 middle)
    {
        const float HalfBody = 0.4f;
        Vector2 way = middle - area.Place;

        if (area.Shape != HitAreaShape.Strip)
        {
            return way.Length() < area.Tiles + HalfBody;
        }

        float along = Vector2.Dot(way, area.Direction);
        float across = MathF.Abs(Vector2.Dot(way, new Vector2(-area.Direction.Y, area.Direction.X)));
        return along > -HalfBody && along < area.Tiles + HalfBody && across < (area.TilesWide / 2f) + HalfBody;
    }

    private sealed record Sight(
        string Name, Vector2 Middle, Vector2 Body, Vector2 Aim, string? Move, int Part, float SecondsUntilAttack, HitArea[] Areas);
}
