// 270102_code
// 270102_documentation
using System.Numerics;

namespace Shvlchck.PaintedPlaces;

/// <summary>Works out what is there at a time of the round of a painting. The same time always gives the same.</summary>
internal static class ViewRound
{
    public const float UsualSeconds = 60f;
    private const float UsualSecondsOfFloating = 10f;

    /// <summary>The pieces do not all start and arrive together. The last one starts after this part of the way.</summary>
    private const float LatestStart = 0.35f;

    /// <summary>Gives how far one of some moments is there now, from 0 for not at all to 1.</summary>
    /// <param name="moments">The moments.</param>
    /// <param name="second">How many seconds of the round are over.</param>
    public static float FindShare(IReadOnlyList<ViewMoment> moments, float second)
    {
        float most = 0f;

        for (int index = 0; index < moments.Count; index++)
        {
            ViewMoment moment = moments[index];
            float share = MathF.Min(second - moment.From, moment.Until - second) / moment.Seconds;
            most = MathF.Max(most, Math.Clamp(share, 0f, 1f));
        }

        return most;
    }

    /// <summary>Gives which frame shows, when the first one is nearly shut and the last one is open.</summary>
    /// <param name="share">How far it is open, above 0.</param>
    /// <param name="count">How many frames there are.</param>
    public static int FindFrame(float share, int count)
    {
        return Math.Clamp((int)(Soften(share) * count), 0, count - 1);
    }

    /// <summary>Gives how far a thing that floats is from its place, upward.</summary>
    public static float FindFloating(ViewThing thing, double seconds, int number)
    {
        double turn = (seconds / (thing.Seconds ?? UsualSecondsOfFloating)) + (number * 0.37);
        return (thing.Way ?? 0f) * (float)Math.Sin(turn * Math.Tau);
    }

    /// <summary>Gives where a piece is, seen from its place in the whole thing, and how far it is turned.</summary>
    /// <param name="breaks">How the thing breaks.</param>
    /// <param name="chances">Two numbers from 0 to 1 that are different for each piece.</param>
    /// <param name="middle">The middle of the piece, seen from that of the thing.</param>
    /// <param name="height">The height of the thing.</param>
    /// <param name="whole">How far it is whole, from 0 to 1.</param>
    /// <param name="seconds">The time, for floating.</param>
    public static (Vector2 Offset, float Turn) FindPiece(ViewBreaks breaks, Vector2 chances, Vector2 middle, float height, float whole, double seconds)
    {
        float chance = chances.X;
        float otherChance = chances.Y;
        float start = chance * LatestStart;
        float apart = 1f - Soften(Math.Clamp((whole - start) / (1f - LatestStart), 0f, 1f));

        if (apart <= 0f)
        {
            return (default, 0f);
        }

        // Pieces near the middle fly nearly as far as the outer ones, so that one sees through the thing.
        float length = middle.Length();
        Vector2 way = length > 0.0001f ? middle / length : new Vector2(0f, 1f);
        float reach = breaks.Reach * height * (0.45f + (0.55f * chance) + (length / height));
        double turn = (seconds / (7.0 + (5.0 * otherChance))) + chance;
        Vector2 floating = new Vector2((float)Math.Sin(turn * Math.Tau), (float)Math.Cos(turn * 0.8 * Math.Tau)) * (height * 0.02f);
        float turned = float.DegreesToRadians(breaks.Turn) * ((2f * otherChance) - 1f);
        return (((way * reach) + floating) * apart, (turned + ((float)Math.Sin(turn * Math.Tau) * 0.06f)) * apart);
    }

    private static float Soften(float share)
    {
        return share * share * (3f - (2f * share));
    }
}
