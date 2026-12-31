// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Fights;

/// <summary>Finds out what a move will hit, with the same numbers that decide who is hit.</summary>
internal static class HitAreaFinder
{
    /// <summary>How exactly the end of a way at a wall is found, in tiles.</summary>
    private const float StepAlongWay = 0.125f;

    /// <summary>In how many straight pieces the way of a jump is shown.</summary>
    private const int PiecesOfJump = 12;

    /// <summary>Adds everything that the move hits between its warning and the next one.</summary>
    /// <param name="attack">The attack.</param>
    /// <param name="parts">The parts of its move.</param>
    /// <param name="partIndex">Which of them warns.</param>
    /// <param name="ground">The walls.</param>
    /// <param name="areas">Gets the areas.</param>
    public static void AddWarned(in Attack attack, IReadOnlyList<MovePart> parts, int partIndex, FightGround ground, List<HitArea> areas)
    {
        Fighter fighter = attack.Attacker;
        Vector2 aim = attack.Aim;
        Vector2 feet = fighter.Feet;

        for (int index = partIndex + 1; index < parts.Count && parts[index] is not WarnPart; index++)
        {
            switch (parts[index])
            {
                case StrikePart strike:
                    areas.Add(FindArea(strike.Area, Rectangle.OfBody(feet, fighter.Body), aim));
                    break;

                case DashPart dash:
                    float tiles = FindFreeTiles(ground, GetMiddle(feet, fighter), aim, dash.Tiles);

                    if (dash.Damage is not null)
                    {
                        areas.Add(FindWay(Rectangle.OfBody(feet, fighter.Body).Grow(dash.TilesAround ?? 0f), aim, tiles));
                    }

                    feet += aim * tiles;
                    break;

                case JumpPart jump:
                    feet = AddJump(fighter, feet, jump, ground, areas);
                    break;

                case ShootPart shoot:
                    AddShots(attack, shoot.FindBeginning(feet, fighter.Body), shoot, ground, areas);
                    break;

                case LeavePart leave:
                    areas.Add(HitArea.Circle(GetMiddle(feet, fighter), attack.Moves.GetCloud(leave.Cloud).Tiles));
                    break;
            }
        }
    }

    /// <summary>Gives the area of an attack that goes on.</summary>
    public static HitArea FindCurrent(Fighter fighter, Vector2 aim, Blow blow)
    {
        return blow.Area is FightArea area
            ? FindArea(area, fighter.Rectangle, aim)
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

    /// <summary>
    /// Adds the way of a jump, piece by piece, and then the place where it ends. At a wall it goes on straight up or down, as whoever jumps
    /// does. It ends on the ground.
    /// </summary>
    /// <returns>Where the feet are at its end.</returns>
    private static Vector2 AddJump(Fighter fighter, Vector2 feet, JumpPart jump, FightGround ground, List<HitArea> areas)
    {
        float tiles = fighter.CountTilesOfJump(jump, feet);

        for (int piece = 0; piece < PiecesOfJump; piece++)
        {
            Vector2 way = jump.GetPlace((piece + 1f) / PiecesOfJump, fighter.Aim, tiles)
                - jump.GetPlace((float)piece / PiecesOfJump, fighter.Aim, tiles);
            way = IsFree(feet, way) ? way : new Vector2(0f, way.Y);

            if (!IsFree(feet, way))
            {
                break;
            }

            if (jump.Damage is not null && way != Vector2.Zero)
            {
                float length = AreaCheck.GetLength(way);
                areas.Add(FindWay(Rectangle.OfBody(feet, fighter.Body).Grow(jump.TilesAround ?? 0f), way / length, length) with { IsWayOfJump = true });
            }

            feet += way;
        }

        if (jump.Damage is not null)
        {
            areas.Add(HitArea.OfRectangle(Rectangle.OfBody(feet, fighter.Body).Grow(jump.TilesAround ?? 0f)));
        }

        return feet;

        bool IsFree(Vector2 from, Vector2 way)
        {
            Vector2 middle = GetMiddle(from, fighter);
            return ground.IsLineFree(middle, middle + way);
        }
    }

    private static void AddShots(in Attack attack, Vector2 beginning, ShootPart shoot, FightGround ground, List<HitArea> areas)
    {
        ShotSettings shot = attack.Moves.GetShot(shoot.Shot);

        for (int index = 0; index < (shoot.Count ?? 1); index++)
        {
            Vector2 direction = FlyingShots.GetDirection(shoot, attack.Aim, index);
            areas.Add(HitArea.Strip(beginning, direction, FindFreeTiles(ground, beginning, direction, shot.Tiles) + (shot.Size / 2f), shot.Size));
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
