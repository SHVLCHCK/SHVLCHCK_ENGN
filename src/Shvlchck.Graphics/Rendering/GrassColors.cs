// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Works out what color grass has from far away.</summary>
internal static class GrassColors
{
    private const int Places = 16;

    /// <summary>Mixes the colors along a blade on the scale of light. Wide and high places are seen more than the thin tip and the root.</summary>
    public static Color FindAverage(GrassLook look)
    {
        Vector3 root = ToVector(look.RootColor);
        Vector3 tip = Vector3.Lerp(ToVector(look.TipColor), ToVector(look.DryColor), look.Dryness);
        Vector3 sum = Vector3.Zero;
        float weights = 0f;

        for (int index = 0; index < Places; index++)
        {
            float up = (index + 0.5f) / Places;
            float weight = (1f - (up * up)) * up;
            Vector3 color = Vector3.Lerp(root, tip, up);
            sum += ColorScale.ToLinear(new Color(color.X, color.Y, color.Z)) * weight;
            weights += weight;
        }

        Vector3 average = sum / weights;
        return new Color(ColorScale.FromLinear(average.X), ColorScale.FromLinear(average.Y), ColorScale.FromLinear(average.Z));
    }

    private static Vector3 ToVector(Color color)
    {
        return new Vector3(color.Red, color.Green, color.Blue);
    }
}
