// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Fights;

/// <summary>Finds out what a move will hit, with the same numbers that decide who is hit.</summary>
internal static class HitAreaFinder
{
    /// <summary>How exactly the end of a way at a wall is found, in tiles.</summary>
    private const float StepAlongWay = 0.125f;

    /// <summary>Adds everything that the move hits between its warning and the next one.</summary>
    public static void AddWarned(Fighter fighter, FightGround ground, List<HitArea> areas)
    {
        IReadOnlyList<MovePart> parts = fighter.Parts!;
        Vector2 feet = fighter.Feet;

        for (int index = fighter.PartIndex + 1; index < parts.Count && parts[index] is not WarnPart; index++)
        {
            switch (parts[index])
            {
                case StrikePart strike:
                    areas.Add(FindArea(strike.Area, Rectangle.OfBody(feet, fighter.Body), fighter.Aim));
                    break;

                case DashPart dash:
                    float tiles = FindFreeTiles(ground, GetMiddle(feet, fighter), fighter.Aim, dash.Tiles);

                    if (dash.Damage is not null)
                    {
                        areas.Add(FindWay(Rectangle.OfBody(feet, fighter.Body).Grow(dash.TilesAround ?? 0f), fighter.Aim, tiles));
                    }

                    feet += fighter.Aim * tiles;
                    break;

                case ShootPart shoot:
                    AddShots(fighter, GetMiddle(feet, fighter), shoot, ground, areas);
                    break;

                case LeavePart leave:
                    areas.Add(HitArea.Circle(GetMiddle(feet, fighter), fighter.Moves!.GetCloud(leave.Cloud).Tiles));
                    break;
            }
        }
    }

    /// <summary>Gives the area of an attack that goes on.</summary>
    public static HitArea FindCurrent(Fighter fighter, Blow blow)
    {
        return blow.Area is FightArea area
            ? FindArea(area, fighter.Rectangle, fighter.Aim)
            : HitArea.OfRectangle(fighter.Rectangle.Grow(blow.TilesAroundBody));
    }

    private static Vector2 GetMiddle(Vector2 feet, Fighter fighter)
    {
        return feet + new Vector2(0f, fighter.Body.Y / 2f);
    }

    private static HitArea FindArea(FightArea area, Rectangle body, Vector2 aim)
    {
        Vector2 middle = (body.Lowest + body.Highest) / 2f;

        return area switch
        {
            BodyArea around => HitArea.OfRectangle(body.Grow(around.TilesAround ?? 0f)),
            CircleArea circle => HitArea.Circle(middle, circle.Tiles),
            SliceArea slice => new HitArea(
                HitAreaShape.Slice,
                middle - (aim * (slice.TilesBehind ?? 0f)),
                aim,
                slice.Tiles + (slice.TilesBehind ?? 0f),
                TilesWide: 0f,
                slice.Degrees),
            StripArea strip => HitArea.Strip(middle, aim, strip.Tiles, strip.TilesWide),
            BoxArea box => HitArea.OfRectangle(AreaCheck.FindBox(box, body, aim)),
            _ => throw new ArgumentOutOfRangeException(nameof(area), area, "This shape has no calculation yet."),
        };
    }

    /// <summary>Gives the strip that holds a body on its whole straight way.</summary>
    private static HitArea FindWay(Rectangle body, Vector2 aim, float tiles)
    {
        Vector2 size = body.Highest - body.Lowest;
        float halfLength = ((size.X * MathF.Abs(aim.X)) + (size.Y * MathF.Abs(aim.Y))) / 2f;
        float width = (size.X * MathF.Abs(aim.Y)) + (size.Y * MathF.Abs(aim.X));
        Vector2 middle = (body.Lowest + body.Highest) / 2f;
        return HitArea.Strip(middle - (aim * halfLength), aim, tiles + (2f * halfLength), width);
    }

    private static void AddShots(Fighter fighter, Vector2 middle, ShootPart shoot, FightGround ground, List<HitArea> areas)
    {
        ShotSettings shot = fighter.Moves!.GetShot(shoot.Shot);

        for (int index = 0; index < (shoot.Count ?? 1); index++)
        {
            Vector2 direction = FlyingShots.GetDirection(shoot, fighter.Aim, index);
            areas.Add(HitArea.Strip(middle, direction, FindFreeTiles(ground, middle, direction, shot.Tiles) + (shot.Size / 2f), shot.Size));
        }
    }

    /// <summary>Says how far a way goes until a wall is there.</summary>
    private static float FindFreeTiles(FightGround ground, Vector2 from, Vector2 direction, float tiles)
    {
        if (ground.IsLineFree(from, from + (direction * tiles)))
        {
            return tiles;
        }

        float free = 0f;

        while (free + StepAlongWay < tiles && ground.IsLineFree(from, from + (direction * (free + StepAlongWay))))
        {
            free += StepAlongWay;
        }

        return free;
    }
}
