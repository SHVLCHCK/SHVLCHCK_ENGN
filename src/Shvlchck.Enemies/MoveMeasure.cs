// 270101_code
// 261230_documentation
using Shvlchck.Fights;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Enemies;

/// <summary>Finds out from the parts of a move how far it reaches, whether it warns, and whether it has an open moment.</summary>
internal static class MoveMeasure
{
    /// <summary>Says whether a warning comes before the first part that hurts. A move that hurts nobody needs none.</summary>
    public static bool WarnsBeforeItHurts(IReadOnlyList<MovePart> parts)
    {
        MovePart? first = parts.FirstOrDefault(part => part is WarnPart || Hurts(part));
        return first is null or WarnPart;
    }

    /// <summary>Says how far from the middle of the attacker the move hurts, or gives null when it hurts nobody.</summary>
    public static float? FindReach(MovesFile moves, IReadOnlyList<MovePart> parts, BoxSize box)
    {
        float halfBody = MathF.Max(box.TilesWide, box.TilesHigh) / 2f;
        float gone = 0f;
        float? reach = null;

        foreach (MovePart part in parts)
        {
            float? own = part switch
            {
                StrikePart strike => GetReach(strike.Area, halfBody),
                DashPart { Damage: not null } dash => dash.Tiles + halfBody + (dash.TilesAround ?? 0f),
                JumpPart { Damage: not null } jump => GetTiles(jump) + halfBody + (jump.TilesAround ?? 0f),
                ShootPart shoot => moves.Shots?.GetValueOrDefault(shoot.Shot)?.Tiles,
                LeavePart leave => moves.Clouds?.GetValueOrDefault(leave.Cloud)?.Tiles,
                _ => null,
            };

            reach = own is float tiles ? MathF.Max(reach ?? 0f, gone + tiles) : reach;
            gone += part switch
            {
                DashPart dash => dash.Tiles,
                JumpPart jump => GetTiles(jump),
                _ => 0f,
            };
        }

        return reach;
    }

    /// <summary>Says whether a move, or one that follows it, has a rest in which blows count.</summary>
    public static bool IsEverOpen(MovesFile moves, string move)
    {
        HashSet<string> seen = [];
        Queue<string> waiting = new([move]);

        while (waiting.TryDequeue(out string? next))
        {
            if (!seen.Add(next) || !moves.Moves.TryGetValue(next, out IReadOnlyList<MovePart>? parts))
            {
                continue;
            }

            if (parts.Any(part => part is RestPart { IsOpen: true }))
            {
                return true;
            }

            foreach (DashPart dash in parts.OfType<DashPart>().Where(dash => dash.AtWall is not null))
            {
                waiting.Enqueue(dash.AtWall!);
            }
        }

        return false;
    }

    /// <summary>One that lands at its target gets anywhere, unless it says how far at most.</summary>
    private static float GetTiles(JumpPart jump)
    {
        return jump.Tiles ?? (jump.LandsAtTarget == true ? float.PositiveInfinity : 0f);
    }

    private static bool Hurts(MovePart part)
    {
        return part is StrikePart or BodyPart { Damage: not null } or ShootPart or LeavePart;
    }

    private static float GetReach(FightArea area, float halfBody)
    {
        return area switch
        {
            CircleArea circle => circle.Tiles,
            SliceArea slice => slice.Tiles,
            StripArea strip => strip.Tiles,
            BoxArea box => box.Tiles,
            BodyArea body => halfBody + (body.TilesAround ?? 0f),
            _ => throw new ArgumentOutOfRangeException(nameof(area), area, "This shape has no calculation yet."),
        };
    }
}
