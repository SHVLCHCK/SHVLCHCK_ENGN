// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>Turns the few places that a <see cref="RibbonTrail"/> remembers into a round way, and draws the band on it.</summary>
internal sealed class RibbonDrawer
{
    /// <summary>Between two places there are at most so many more.</summary>
    private const int MostBetween = 5;

    private readonly (Vector3 Place, float Share)[] places = new (Vector3, float)[RibbonTrail.MostPlaces + 1];
    private readonly RibbonPoint[] points = new RibbonPoint[((RibbonTrail.MostPlaces + 1) * MostBetween) + 1];

    /// <summary>Works out where the band is and how it looks there, from its front to its back.</summary>
    /// <param name="trail">Where its thing was.</param>
    /// <param name="style">The style.</param>
    /// <param name="blend">How far the drawn moment is between the last two steps.</param>
    /// <param name="opacity">How solid all of it is.</param>
    /// <returns>The points, until the next call. There are fewer than two when nothing can be drawn.</returns>
    public ReadOnlySpan<RibbonPoint> FindPoints(RibbonTrail trail, ArtStyle style, float blend, float opacity)
    {
        int placeCount = CollectPlaces(trail, blend);
        int count = 0;

        for (int index = 0; index < placeCount - 1; index++)
        {
            Vector3 before = places[Math.Max(index - 1, 0)].Place;
            (Vector3 from, float fromShare) = places[index];
            (Vector3 to, float toShare) = places[index + 1];
            Vector3 after = places[Math.Min(index + 2, placeCount - 1)].Place;
            int pieces = CountPieces(before, from, to, after);

            for (int piece = 0; piece < pieces; piece++)
            {
                float share = (float)piece / pieces;
                points[count] = CreatePoint(
                    trail, style, FindBetween(before, from, to, after, share), float.Lerp(fromShare, toShare, share), opacity);
                count++;
            }
        }

        if (placeCount > 1)
        {
            points[count] = CreatePoint(trail, style, places[placeCount - 1].Place, places[placeCount - 1].Share, opacity);
            count++;
        }

        return points.AsSpan(0, count);
    }

    /// <summary>Moves the points that <see cref="FindPoints"/> gave last to where they are in the picture.</summary>
    public ReadOnlySpan<RibbonPoint> ChangePlaces(int count, Func<Vector3, Vector3> change)
    {
        for (int index = 0; index < count; index++)
        {
            points[index] = points[index] with { Position = change(points[index].Position) };
        }

        return points.AsSpan(0, count);
    }

    private int CollectPlaces(RibbonTrail trail, float blend)
    {
        float life = trail.Ribbon.Life;
        places[0] = (Vector3.Lerp(trail.PreviousHead, trail.Head, blend), MathF.Min(trail.HeadAge / life, 1f));
        int count = 1;

        for (int index = 0; index < trail.Count; index++)
        {
            (Vector3 place, float age) = trail.GetPlace(index);
            places[count] = (place, MathF.Min(age / life, 1f));
            count++;
        }

        return count;
    }

    /// <summary>A straight way needs no places in between.</summary>
    private static int CountPieces(Vector3 before, Vector3 from, Vector3 to, Vector3 after)
    {
        const float StraightCosine = 0.996f;
        float cosine = MathF.Min(FindCosine(from - before, to - from), FindCosine(to - from, after - to));
        return cosine > StraightCosine ? 1 : cosine > 0.9f ? 3 : MostBetween;
    }

    private static float FindCosine(Vector3 way, Vector3 nextWay)
    {
        float lengths = way.Length() * nextWay.Length();
        return lengths < 1e-9f ? 1f : Vector3.Dot(way, nextWay) / lengths;
    }

    /// <summary>
    /// Gives a place on a round way through all places. At each place, the way goes in the direction from the last one to the next one.
    /// </summary>
    private static Vector3 FindBetween(Vector3 before, Vector3 from, Vector3 to, Vector3 after, float share)
    {
        // No direction is longer than the way itself, or a sharp turn would get a loop.
        float length = Vector3.Distance(from, to);
        Vector3 start = Limit((to - before) / 2f, length);
        Vector3 end = Limit((after - from) / 2f, length);
        float squared = share * share;
        float cubed = squared * share;
        return (from * ((2f * cubed) - (3f * squared) + 1f))
            + (start * (cubed - (2f * squared) + share))
            + (to * ((3f * squared) - (2f * cubed)))
            + (end * (cubed - squared));
    }

    private static Vector3 Limit(Vector3 direction, float mostLength)
    {
        float length = direction.Length();
        return length > mostLength ? direction * (mostLength / length) : direction;
    }

    private static RibbonPoint CreatePoint(RibbonTrail trail, ArtStyle style, Vector3 place, float share, float opacity)
    {
        ReadyRibbon ribbon = trail.Ribbon;
        float solid = Math.Clamp(trail.Opacity * ribbon.Opacity.GetFactor(share) * opacity, 0f, 1f);
        Color color = Color.Blend(ribbon.Color, ribbon.EndColor, StyleSteps.Along(share, style.ColorSteps));
        return new RibbonPoint(
            place,
            MathF.Max(trail.Width * ribbon.Width.GetFactor(share), 0f),
            color with { Alpha = color.Alpha * StyleSteps.Up(solid, style.ColorSteps) });
    }
}

/// <summary>Cuts smooth changes into the few steps of an art style.</summary>
internal static class StyleSteps
{
    /// <summary>Rounds up, so that something stays until it is really gone.</summary>
    public static float Up(float part, int? steps)
    {
        return steps is int count ? MathF.Ceiling(part * count) / count : part;
    }

    /// <summary>Goes from 0 to 1 in steps. With one step, nothing changes at all.</summary>
    public static float Along(float share, int? steps)
    {
        return steps switch
        {
            null => share,
            1 => 0f,
            int count => MathF.Min(MathF.Floor(share * count), count - 1) / (count - 1),
        };
    }
}
