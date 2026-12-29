// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Effects;

/// <summary>One strike of lightning.</summary>
/// <param name="Second">When it comes, in seconds from the beginning.</param>
/// <param name="Direction">Where it is, seen from above, as a part of all directions from 0 to 1.</param>
/// <param name="Distance">How far away it is, from 0 for the nearest to 1 for the farthest.</param>
/// <param name="FlashesTwice">Whether its light comes back once.</param>
/// <param name="Chance">A number for how its way looks.</param>
internal readonly record struct LightningStrike(double Second, float Direction, float Distance, bool FlashesTwice, int Chance);

/// <summary>Says when and where lightning strikes. The same number of a strike always gives the same one, so that a second run is like the first.</summary>
internal static class LightningPlan
{
    /// <summary>One sees that light comes back when it was dark for this long.</summary>
    public const float SecondsToSecondFlash = 0.19f;

    /// <summary>In units each second.</summary>
    public const float SpeedOfSound = 340f;

    /// <summary>How long the light of one flash takes to fade to about a third.</summary>
    private const float FadeSeconds = 0.075f;
    private const float StrengthOfSecondFlash = 0.75f;

    /// <summary>A strike comes in this part of its time, so that two never come right after each other.</summary>
    private const float PartOfTime = 0.65f;

    /// <summary>Gives a strike. Each has the same time for itself, and comes at another moment in it.</summary>
    /// <param name="index">The number of the strike, from 0.</param>
    /// <param name="secondsBetween">How long it takes on average from one to the next.</param>
    public static LightningStrike Find(long index, double secondsBetween)
    {
        uint bits = Mix((uint)index);
        uint more = Mix(bits ^ 0x9E3779B9u);
        double second = (index + (PartOfTime * ToPart(bits))) * secondsBetween;
        return new LightningStrike(second, ToPart(bits >> 16), ToPart(more), ((more >> 16) & 3) != 0, (int)(more >> 8) & 0xFFFF);
    }

    /// <summary>Gives how bright a strike is some seconds after it came, from 0 to 1.</summary>
    public static float FindBrightness(in LightningStrike strike, float seconds)
    {
        if (seconds < 0f)
        {
            return 0f;
        }

        float first = MathF.Exp(-seconds / FadeSeconds);
        float later = seconds - SecondsToSecondFlash;
        return strike.FlashesTwice && later >= 0f ? MathF.Max(first, StrengthOfSecondFlash * MathF.Exp(-later / FadeSeconds)) : first;
    }

    /// <summary>Gives the way from the viewer to a direction, seen from above. 0 is right and a quarter is away from the viewer.</summary>
    public static Vector3 FindWay(float degrees)
    {
        (float sine, float cosine) = MathF.SinCos(float.DegreesToRadians(degrees));
        return new Vector3(cosine, 0f, -sine);
    }

    private static float ToPart(uint bits)
    {
        return (bits & 0xFFFF) / 65536f;
    }

    private static uint Mix(uint value)
    {
        value = (value ^ (value >> 15)) * 2246822519u;
        value = (value ^ (value >> 13) ^ 0x5BD1E995u) * 3266489917u;
        return value ^ (value >> 16);
    }
}
