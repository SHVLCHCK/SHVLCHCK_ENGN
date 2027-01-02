// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.PictureLibrary.Coloring;

/// <summary>A color in the way that eyes see it, after Björn Ottosson's Oklab. Equal steps in it look equally large.</summary>
/// <param name="Lightness">From 0 for black to 1 for white.</param>
/// <param name="A">From green below 0 to red above it.</param>
/// <param name="B">From blue below 0 to yellow above it.</param>
internal readonly record struct OkColor(float Lightness, float A, float B)
{
    /// <summary>How often the search for the strongest possible color halves what is left.</summary>
    private const int SearchSteps = 12;

    /// <summary>How far a part of a color may be outside because of rounding.</summary>
    private const float Tolerance = 0.00002f;

    /// <summary>Gets how colorful it is. Gray has 0.</summary>
    public float Strength => MathF.Sqrt((A * A) + (B * B));

    public static OkColor From(Color color)
    {
        float red = ToLight(color.Red);
        float green = ToLight(color.Green);
        float blue = ToLight(color.Blue);
        float cone1 = MathF.Cbrt((0.4122214708f * red) + (0.5363325363f * green) + (0.0514459929f * blue));
        float cone2 = MathF.Cbrt((0.2119034982f * red) + (0.6806995451f * green) + (0.1073969566f * blue));
        float cone3 = MathF.Cbrt((0.0883024619f * red) + (0.2817188376f * green) + (0.6299787005f * blue));
        return new OkColor(
            (0.2104542553f * cone1) + (0.7936177850f * cone2) - (0.0040720468f * cone3),
            (1.9779984951f * cone1) - (2.4285922050f * cone2) + (0.4505937099f * cone3),
            (0.0259040371f * cone1) + (0.7827717662f * cone2) - (0.8086757660f * cone3));
    }

    /// <summary>Gives the color for a screen. One that no screen can show gets weaker, and keeps its lightness.</summary>
    /// <param name="alpha">How solid it is.</param>
    public Color ToColor(float alpha)
    {
        float lightness = Math.Clamp(Lightness, 0f, 1f);
        (float Red, float Green, float Blue) light = ToLights(lightness, A, B);

        if (!IsPossible(light))
        {
            float possible = 0f;
            float impossible = 1f;

            for (int step = 0; step < SearchSteps; step++)
            {
                float share = (possible + impossible) / 2f;

                if (IsPossible(ToLights(lightness, A * share, B * share)))
                {
                    possible = share;
                }
                else
                {
                    impossible = share;
                }
            }

            light = ToLights(lightness, A * possible, B * possible);
        }

        return new Color(FromLight(light.Red), FromLight(light.Green), FromLight(light.Blue), alpha);
    }

    private static bool IsPossible((float Red, float Green, float Blue) light)
    {
        return Math.Min(light.Red, Math.Min(light.Green, light.Blue)) >= -Tolerance
            && Math.Max(light.Red, Math.Max(light.Green, light.Blue)) <= 1f + Tolerance;
    }

    private static (float Red, float Green, float Blue) ToLights(float lightness, float a, float b)
    {
        float cone1 = Cube(lightness + (0.3963377774f * a) + (0.2158037573f * b));
        float cone2 = Cube(lightness - (0.1055613458f * a) - (0.0638541728f * b));
        float cone3 = Cube(lightness - (0.0894841775f * a) - (1.2914855480f * b));
        return (
            (4.0767416621f * cone1) - (3.3077115913f * cone2) + (0.2309699292f * cone3),
            (-1.2684380046f * cone1) + (2.6097574011f * cone2) - (0.3413193965f * cone3),
            (-0.0041960863f * cone1) - (0.7034186147f * cone2) + (1.7076147010f * cone3));
    }

    private static float Cube(float value)
    {
        return value * value * value;
    }

    /// <summary>Files write colors for screens. Light adds up in another way.</summary>
    private static float ToLight(float part)
    {
        return part <= 0.04045f ? part / 12.92f : MathF.Pow((part + 0.055f) / 1.055f, 2.4f);
    }

    private static float FromLight(float light)
    {
        float part = light <= 0.0031308f ? light * 12.92f : (1.055f * MathF.Pow(light, 1f / 2.4f)) - 0.055f;
        return Math.Clamp(part, 0f, 1f);
    }
}
