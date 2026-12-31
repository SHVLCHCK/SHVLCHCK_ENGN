// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Fights;

/// <summary>Finds out whether an area touches a body. Nothing here is rounded to tiles or to points of a body.</summary>
/// <remarks>
/// Only plain arithmetic and square roots have the same result on every computer. The methods of <see cref="Vector2"/> for lengths, and
/// sines and cosines of the system, do not promise it.
/// </remarks>
internal static class AreaCheck
{
    /// <summary>Cutting a rectangle with two lines adds at most one corner each.</summary>
    private const int MostCorners = 6;

    /// <summary>Says whether an area reaches a body.</summary>
    /// <param name="area">The area, or null for the body of the attacker.</param>
    /// <param name="tilesAroundBody">How far it reaches beyond the body, when there is no area.</param>
    /// <param name="attacker">The body of the attacker.</param>
    /// <param name="aim">Where the attacker aims, one tile long.</param>
    /// <param name="target">The body that may be reached.</param>
    public static bool Reaches(FightArea? area, float tilesAroundBody, Rectangle attacker, Vector2 aim, Rectangle target)
    {
        Vector2 middle = (attacker.Lowest + attacker.Highest) / 2f;

        return area switch
        {
            null => attacker.Grow(tilesAroundBody).Overlaps(target),
            BodyArea body => attacker.Grow(body.TilesAround ?? 0f).Overlaps(target),
            CircleArea circle => IsWithin(middle, circle.Tiles, target),
            SliceArea slice => ReachesWithSlice(slice, middle, aim, target),
            StripArea strip => ReachesWithStrip(strip, middle, aim, target),
            BoxArea box => FindBox(box, attacker, aim).Overlaps(target),
            _ => throw new ArgumentOutOfRangeException(nameof(area), area, "This shape has no calculation yet."),
        };
    }

    /// <summary>Finds a rectangle that holds the whole area, for finding out quickly who is far away.</summary>
    public static Rectangle FindBounds(FightArea? area, float tilesAroundBody, Rectangle attacker, Vector2 aim)
    {
        Vector2 middle = (attacker.Lowest + attacker.Highest) / 2f;

        return area switch
        {
            null => attacker.Grow(tilesAroundBody),
            BodyArea body => attacker.Grow(body.TilesAround ?? 0f),
            CircleArea circle => new Rectangle(middle, middle).Grow(circle.Tiles),
            SliceArea slice => new Rectangle(middle, middle).Grow(slice.Tiles + (2f * (slice.TilesBehind ?? 0f))),
            StripArea strip => new Rectangle(middle, middle).Grow(strip.Tiles + strip.TilesWide),
            BoxArea box => FindBox(box, attacker, aim),
            _ => throw new ArgumentOutOfRangeException(nameof(area), area, "This shape has no calculation yet."),
        };
    }

    public static float GetLength(Vector2 vector)
    {
        return MathF.Sqrt((vector.X * vector.X) + (vector.Y * vector.Y));
    }

    /// <summary>Calculates the direction that is turned to the left by an angle from the right side.</summary>
    /// <param name="degrees">The angle, from 0 to 180.</param>
    internal static Vector2 GetDirection(float degrees)
    {
        // The rows for sine and cosine are most exact near 0, so only an eighth of a circle is calculated and then doubled three times.
        const int Doublings = 3;
        double angle = degrees * (Math.PI / 180.0) / (1 << Doublings);
        double square = angle * angle;
        double cosine = 1.0 - (square / 2.0 * (1.0 - (square / 12.0 * (1.0 - (square / 30.0 * (1.0 - (square / 56.0)))))));
        double sine = angle * (1.0 - (square / 6.0 * (1.0 - (square / 20.0 * (1.0 - (square / 42.0 * (1.0 - (square / 72.0))))))));

        for (int doubling = 0; doubling < Doublings; doubling++)
        {
            (cosine, sine) = ((cosine * cosine) - (sine * sine), 2.0 * sine * cosine);
        }

        return new Vector2((float)cosine, (float)sine);
    }

    internal static bool IsWithin(Vector2 middle, float tiles, Rectangle target)
    {
        Vector2 way = target.FindNearest(middle) - middle;
        return (way.X * way.X) + (way.Y * way.Y) <= tiles * tiles;
    }

    /// <summary>A box looks to the right or to the left. Somebody who aims exactly up or down hits to the right.</summary>
    internal static Rectangle FindBox(BoxArea box, Rectangle attacker, Vector2 aim)
    {
        float middle = (attacker.Lowest.X + attacker.Highest.X) / 2f;
        float bottom = attacker.Lowest.Y + (box.TilesUp ?? 0f);
        float left = aim.X < 0f ? middle - box.Tiles : middle;
        return new Rectangle(new Vector2(left, bottom), new Vector2(left + box.Tiles, bottom + box.TilesHigh));
    }

    /// <summary>Two shapes without dents are apart exactly when one of their sides has the whole other shape on its far side.</summary>
    private static bool ReachesWithStrip(StripArea strip, Vector2 middle, Vector2 aim, Rectangle target)
    {
        Vector2 aside = new Vector2(-aim.Y, aim.X) * (strip.TilesWide / 2f);
        Vector2 end = middle + (aim * strip.Tiles);
        Vector2 reach = new(MathF.Abs(aside.X), MathF.Abs(aside.Y));
        Rectangle bounds = new(Vector2.Min(middle, end) - reach, Vector2.Max(middle, end) + reach);

        if (!bounds.Overlaps(target))
        {
            return false;
        }

        // Now the same along the strip and across it.
        Vector2 targetMiddle = ((target.Lowest + target.Highest) / 2f) - middle;
        Vector2 targetHalf = (target.Highest - target.Lowest) / 2f;
        float shadow = (targetHalf.X * MathF.Abs(aim.X)) + (targetHalf.Y * MathF.Abs(aim.Y));
        float shadowAcross = (targetHalf.X * MathF.Abs(aim.Y)) + (targetHalf.Y * MathF.Abs(aim.X));
        float along = (targetMiddle.X * aim.X) + (targetMiddle.Y * aim.Y);
        float across = (targetMiddle.Y * aim.X) - (targetMiddle.X * aim.Y);
        return along + shadow >= 0f && along - shadow <= strip.Tiles && MathF.Abs(across) <= shadowAcross + (strip.TilesWide / 2f);
    }

    private static bool ReachesWithSlice(SliceArea slice, Vector2 middle, Vector2 aim, Rectangle target)
    {
        float behind = slice.TilesBehind ?? 0f;
        Vector2 tip = middle - (aim * behind);
        float tiles = slice.Tiles + behind;

        // The two halves on both sides of the aim are at most half a circle each, so none of them has a dent.
        Vector2 turn = GetDirection(slice.Degrees / 2f);
        Vector2 left = new((aim.X * turn.X) - (aim.Y * turn.Y), (aim.X * turn.Y) + (aim.Y * turn.X));
        Vector2 right = new((aim.X * turn.X) + (aim.Y * turn.Y), (aim.Y * turn.X) - (aim.X * turn.Y));
        return ReachesWithHalf(tip, tiles, aim, left, target) || ReachesWithHalf(tip, tiles, right, aim, target);
    }

    /// <summary>Cuts away what is outside of the angle between two directions, and looks how near the rest is to the tip.</summary>
    /// <param name="tip">The tip of the slice.</param>
    /// <param name="tiles">How far it reaches.</param>
    /// <param name="from">The one edge.</param>
    /// <param name="to">The other edge. It is at most half a turn to the left of the first one.</param>
    /// <param name="target">The body.</param>
    private static bool ReachesWithHalf(Vector2 tip, float tiles, Vector2 from, Vector2 to, Rectangle target)
    {
        Span<Vector2> corners = stackalloc Vector2[MostCorners];
        Span<Vector2> rest = stackalloc Vector2[MostCorners];
        corners[0] = target.Lowest - tip;
        corners[1] = new Vector2(target.Highest.X, target.Lowest.Y) - tip;
        corners[2] = target.Highest - tip;
        corners[3] = new Vector2(target.Lowest.X, target.Highest.Y) - tip;

        // The left side of the first edge, and then the right side of the second one.
        int count = Cut(corners[..4], new Vector2(-from.Y, from.X), rest);
        count = Cut(rest[..count], new Vector2(to.Y, -to.X), corners);
        return count > 0 && GetSquareOfDistance(corners[..count]) <= tiles * tiles;
    }

    /// <summary>Keeps the part of a shape that lies on one side of a line through 0.</summary>
    /// <param name="corners">The corners of the shape, one after the other.</param>
    /// <param name="side">Points to the side that stays.</param>
    /// <param name="rest">Gets the corners of what stays.</param>
    /// <returns>How many corners the rest has.</returns>
    private static int Cut(ReadOnlySpan<Vector2> corners, Vector2 side, Span<Vector2> rest)
    {
        int count = 0;

        for (int index = 0; index < corners.Length; index++)
        {
            Vector2 corner = corners[index];
            Vector2 next = corners[index + 1 == corners.Length ? 0 : index + 1];
            float height = GetPart(corner, side);
            float nextHeight = GetPart(next, side);

            if (height >= 0f)
            {
                rest[count++] = corner;
            }

            if ((height > 0f && nextHeight < 0f) || (height < 0f && nextHeight > 0f))
            {
                rest[count++] = corner + ((next - corner) * (height / (height - nextHeight)));
            }
        }

        return count;
    }

    /// <summary>Finds the square of the distance from 0 to a shape. It is 0 when the shape covers that place.</summary>
    private static float GetSquareOfDistance(ReadOnlySpan<Vector2> corners)
    {
        float least = float.PositiveInfinity;
        bool isInside = corners.Length > 2;

        for (int index = 0; index < corners.Length; index++)
        {
            Vector2 corner = corners[index];
            Vector2 side = corners[index + 1 == corners.Length ? 0 : index + 1] - corner;

            // The corners go around to the left, so whatever is inside is to the left of every side.
            isInside &= (side.Y * corner.X) - (side.X * corner.Y) >= 0f;
            float square = GetPart(side, side);
            float share = square > 0f ? MathF.Min(MathF.Max(-GetPart(corner, side) / square, 0f), 1f) : 0f;
            Vector2 nearest = corner + (side * share);
            least = MathF.Min(least, GetPart(nearest, nearest));
        }

        return isInside ? 0f : least;
    }

    private static float GetPart(Vector2 way, Vector2 axis)
    {
        return (way.X * axis.X) + (way.Y * axis.Y);
    }
}
