// 261229_code
// 261229_documentation
namespace Shvlchck.SoundMaking;

/// <summary>A bubble of air in water. What we hear of drops, streams and splashes is mostly bubbles.</summary>
/// <remarks>
/// A bubble with a radius of 3 millimeters rings at about 1000 hertz, and one that is half as large an octave higher, as Marcel Minnaert
/// found in 1933. Small ones die away sooner. A bubble that comes close to the surface rings higher and higher.
/// </remarks>
internal static class Bubble
{
    /// <summary>The height times the radius in meters.</summary>
    private const float HertzTimesRadius = 3f;

    /// <summary>By how much of its loss in a second a bubble rises, which is what makes it sound like water.</summary>
    private const float RiseForLoss = 0.1f;

    /// <summary>A sound that loses this much in each second is a thousandth as loud after a second.</summary>
    private const float LogOfThousand = 6.9078f;

    public static void AddTo(GrainCloud grains, ref Chance chance, float hertz, float loudness, float pan, int wait)
    {
        float radius = HertzTimesRadius / hertz;
        float loss = (0.13f / radius) + (0.0072f * MathF.Pow(radius, -1.5f));
        float rise = chance.IsLikely(0.7f) ? RiseForLoss * loss * chance.Between(0.3f, 1.6f) : 0f;
        grains.AddRing(hertz, LogOfThousand / loss, loudness, pan, wait, rise, attackSeconds: 0.0006f);
    }
}
