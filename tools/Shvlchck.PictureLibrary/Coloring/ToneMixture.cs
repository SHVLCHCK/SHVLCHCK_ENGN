// 270101_code
// 270101_documentation
using System.Numerics;

namespace Shvlchck.PictureLibrary.Coloring;

/// <summary>What one color of a finished picture is made of: a tone, or something between two of them.</summary>
/// <param name="First">The number of the one tone.</param>
/// <param name="Second">The number of the other tone.</param>
/// <param name="Share">How much there is of the second one, from 0 to 1.</param>
/// <param name="Rest">What is missing to the color, such as in a part that is drawn lighter than its tone.</param>
internal readonly record struct ToneMixture(int First, int Second, float Share, Vector3 Rest)
{
    /// <summary>Two tones of different materials have to fit this much better than two of the same one, in distance times distance.</summary>
    private const float OtherMaterialPenalty = 0.0004f;

    /// <summary>Finds the tones between which a color lies. Where two fit equally well, the earlier one counts.</summary>
    /// <param name="color">Red, green and blue from 0 to 1.</param>
    /// <param name="tones">All tones of the picture.</param>
    /// <param name="materials">For each tone, the number of its material.</param>
    public static ToneMixture Find(Vector3 color, ReadOnlySpan<Vector3> tones, ReadOnlySpan<int> materials)
    {
        ToneMixture best = default;
        float least = float.MaxValue;

        for (int first = 0; first < tones.Length; first++)
        {
            Vector3 toColor = color - tones[first];

            for (int second = first; second < tones.Length; second++)
            {
                Vector3 way = tones[second] - tones[first];
                float length = way.LengthSquared();
                float share = length > 0f ? Math.Clamp(Vector3.Dot(toColor, way) / length, 0f, 1f) : 0f;
                Vector3 rest = toColor - (way * share);
                float distance = rest.LengthSquared() + (materials[first] == materials[second] ? 0f : OtherMaterialPenalty);

                if (distance < least)
                {
                    least = distance;
                    best = new ToneMixture(first, second, share, rest);
                }
            }
        }

        return best;
    }

    /// <summary>Gives the same mixture of other tones.</summary>
    public Vector3 Mix(ReadOnlySpan<Vector3> tones)
    {
        return Vector3.Clamp(Vector3.Lerp(tones[First], tones[Second], Share) + Rest, Vector3.Zero, Vector3.One);
    }
}
