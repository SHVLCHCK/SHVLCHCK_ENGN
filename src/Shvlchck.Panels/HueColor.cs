// 261228_code
// 261228_documentation
using System.Globalization;
using Shvlchck.Core;

namespace Shvlchck.Panels;

/// <summary>A color as people choose one: which color it is, how strong and how bright. All parts are from 0 to 1.</summary>
/// <param name="Hue">Around the circle from red over yellow, green and blue back to red.</param>
/// <param name="Strength">0 is gray, and 1 the full color.</param>
/// <param name="Brightness">0 is black.</param>
/// <param name="Alpha">0 cannot be seen.</param>
internal readonly record struct HueColor(float Hue, float Strength, float Brightness, float Alpha)
{
    /// <summary>Turns an ordinary color into this kind.</summary>
    /// <param name="color">The color.</param>
    /// <param name="before">What was there before. Gray has no hue and black no strength, so they keep the old one.</param>
    public static HueColor From(Color color, HueColor before)
    {
        float most = Math.Max(color.Red, Math.Max(color.Green, color.Blue));
        float range = most - Math.Min(color.Red, Math.Min(color.Green, color.Blue));

        if (most <= 0f)
        {
            return before with { Brightness = 0f, Alpha = color.Alpha };
        }

        if (range <= 0f)
        {
            return new HueColor(before.Hue, 0f, most, color.Alpha);
        }

        float sixths = most == color.Red
            ? (color.Green - color.Blue) / range
            : most == color.Green
                ? 2f + ((color.Blue - color.Red) / range)
                : 4f + ((color.Red - color.Green) / range);
        float hue = sixths / 6f;
        return new HueColor(hue < 0f ? hue + 1f : hue, range / most, most, color.Alpha);
    }

    /// <summary>Gives the full color of a hue.</summary>
    public static Color ToFullColor(float hue)
    {
        return new HueColor(hue, 1f, 1f, 1f).ToColor();
    }

    public Color ToColor()
    {
        return new Color(FindPart(5f), FindPart(3f), FindPart(1f), Alpha);
    }

    /// <summary>Writes a color as in the data files, such as "#ff8a30", or with two more digits when it is see-through.</summary>
    public static string Write(Color color, bool hasAlpha)
    {
        string solid = $"#{ToByte(color.Red):x2}{ToByte(color.Green):x2}{ToByte(color.Blue):x2}";
        return hasAlpha && ToByte(color.Alpha) < byte.MaxValue ? $"{solid}{ToByte(color.Alpha):x2}" : solid;
    }

    /// <summary>Reads a typed color with 3, 6 or 8 digits. The # can be missing.</summary>
    /// <returns>The color, or null when it is something else.</returns>
    public static Color? Read(string text)
    {
        string digits = text.Trim().TrimStart('#');

        if (digits.Length == 3)
        {
            digits = string.Concat(digits.Select(digit => new string(digit, 2)));
        }

        bool isColor = digits.Length is 6 or 8
            && uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out _);
        return isColor
            ? new Color(ReadPart(digits, 0), ReadPart(digits, 2), ReadPart(digits, 4), digits.Length == 8 ? ReadPart(digits, 6) : 1f)
            : null;
    }

    /// <summary>Red, green and blue go up and down in the same way, but at other places of the circle.</summary>
    private float FindPart(float shift)
    {
        float place = (shift + (Hue * 6f)) % 6f;
        float missing = Math.Clamp(Math.Min(place, 4f - place), 0f, 1f);
        return Brightness - (Brightness * Strength * missing);
    }

    private static float ReadPart(string digits, int start)
    {
        return byte.Parse(digits.AsSpan(start, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture) / 255f;
    }

    private static byte ToByte(float part)
    {
        return (byte)MathF.Round(Math.Clamp(part, 0f, 1f) * 255f);
    }
}
