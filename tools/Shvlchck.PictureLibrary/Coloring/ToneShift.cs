// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.PictureLibrary.Coloring;

/// <summary>Finds the darker and lighter tones of a new color from those of the old one, so that the shading of a picture stays.</summary>
internal static class ToneShift
{
    /// <summary>From about this strength on, a color has a hue that can be turned. Below it, it is nearly gray.</summary>
    private const float ClearStrength = 0.04f;

    /// <summary>So much stronger a tone can be than the main color, compared with the new one.</summary>
    private const float MostStrength = 2f;

    /// <summary>Gives the tone that belongs to a new color.</summary>
    /// <param name="tone">The tone of the old color, such as the one in the shade.</param>
    /// <param name="from">The old color.</param>
    /// <param name="to">The new color.</param>
    /// <returns>The new tone, as see-through as the old one.</returns>
    public static Color Shift(Color tone, Color from, Color to)
    {
        OkColor old = OkColor.From(tone);
        OkColor oldMain = OkColor.From(from);
        OkColor newMain = OkColor.From(to);
        (float a, float b) = Turn(old, oldMain, newMain);
        return new OkColor(FindLightness(old.Lightness, oldMain.Lightness, newMain.Lightness), a, b).ToColor(tone.Alpha);
    }

    /// <summary>Keeps the distance between two lightnesses, or makes it smaller where there is less room up to white or down to black.</summary>
    private static float FindLightness(float tone, float from, float to)
    {
        float moved = tone + (to - from);

        if (tone <= from)
        {
            return to >= from ? moved : tone * to / from;
        }

        return to <= from ? moved : 1f - ((1f - tone) * (1f - to) / (1f - from));
    }

    /// <summary>
    /// A tone of a clear color keeps how far its hue is turned from it, and how much stronger or weaker it is. Gray has no hue, so there the
    /// difference itself stays. Between both, one goes over into the other.
    /// </summary>
    private static (float A, float B) Turn(OkColor tone, OkColor from, OkColor to)
    {
        float strength = (from.A * from.A) + (from.B * from.B);
        float share = strength / (strength + (ClearStrength * ClearStrength));
        float movedA = tone.A + to.A - from.A;
        float movedB = tone.B + to.B - from.B;

        if (strength <= 0f)
        {
            return (movedA, movedB);
        }

        // How the tone is turned and stretched against the old color, as one complex number.
        float along = ((tone.A * from.A) + (tone.B * from.B)) / strength;
        float across = ((tone.B * from.A) - (tone.A * from.B)) / strength;
        float stretch = MathF.Sqrt((along * along) + (across * across));
        float limit = stretch > MostStrength ? MostStrength / stretch : 1f;
        float turnedA = ((to.A * along) - (to.B * across)) * limit;
        float turnedB = ((to.B * along) + (to.A * across)) * limit;
        return (movedA + ((turnedA - movedA) * share), movedB + ((turnedB - movedB) * share));
    }
}
