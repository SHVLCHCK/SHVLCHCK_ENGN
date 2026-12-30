// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Paints a brick of clay, glass, metal or earth. The same picture is on all sides of a solid one.</summary>
internal static class BrickPicture
{
    /// <summary>How wide the border is that catches the light, in units of the world.</summary>
    private const float BorderWidth = 0.045f;

    /// <summary>Paints a brick.</summary>
    /// <param name="brick">What it is made of.</param>
    /// <param name="size">Its width and height, in units of the world.</param>
    /// <param name="pixelsPerUnit">How many pixels fit into a unit.</param>
    public static Image Paint(BrickEntry brick, Vector2 size, int pixelsPerUnit)
    {
        Image image = new((int)MathF.Round(size.X * pixelsPerUnit), (int)MathF.Round(size.Y * pixelsPerUnit));

        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                Vector2 place = new Vector2(x + 0.5f, image.Height - y - 0.5f) / pixelsPerUnit;
                float shade = FindShadeOfBorder(place, size) + FindShadeOfSurface(brick.Material, place, size);
                image.SetPixel(x, y, Shade(brick.Color, shade) with { Alpha = FindAlpha(brick, place, size) });
            }
        }

        return image;
    }

    /// <summary>The light comes from above on the left, so the upper and the left border are brighter and the others darker.</summary>
    private static float FindShadeOfBorder(Vector2 place, Vector2 size)
    {
        const float Strength = 0.28f;
        float fromLit = MathF.Min(place.X, size.Y - place.Y);
        float fromDark = MathF.Min(size.X - place.X, place.Y);

        if (MathF.Min(fromLit, fromDark) >= BorderWidth)
        {
            return 0f;
        }

        return fromLit < fromDark ? Strength : -Strength;
    }

    private static float FindShadeOfSurface(BreakMaterial material, Vector2 place, Vector2 size)
    {
        return material switch
        {
            BreakMaterial.Glass => FindShine(place, size),
            BreakMaterial.Metal => FindScratches(place) + FindRivets(place, size),
            BreakMaterial.Earth => (MakeNoise(place * 7f) - 0.5f) * 0.5f + ((MakeNoise(place * 24f) - 0.5f) * 0.35f),
            _ => (MakeNoise(place * 5f) - 0.5f) * 0.16f + ((MakeNoise(place * 40f) - 0.5f) * 0.14f),
        };
    }

    /// <summary>Two slanted stripes, as light on a pane.</summary>
    private static float FindShine(Vector2 place, Vector2 size)
    {
        const float Slant = 0.6f;
        float across = (place.X + (place.Y * Slant)) / size.X;
        return across is (> 0.3f and < 0.42f) or (> 0.47f and < 0.5f) ? 0.4f : 0f;
    }

    private static float FindScratches(Vector2 place)
    {
        return ((MakeNoise(new Vector2(place.X * 2.5f, place.Y * 70f)) - 0.5f) * 0.22f) + ((place.Y - 0.25f) * 0.3f);
    }

    private static float FindRivets(Vector2 place, Vector2 size)
    {
        const float FromCorner = 0.12f;
        const float Radius = 0.035f;
        Vector2 corner = new(
            place.X < size.X / 2f ? FromCorner : size.X - FromCorner,
            place.Y < size.Y / 2f ? FromCorner : size.Y - FromCorner);
        Vector2 way = place - corner;
        return way.Length() > Radius ? 0f : way.Y > way.X ? 0.35f : -0.3f;
    }

    /// <summary>One sees through glass, but less at its border.</summary>
    private static float FindAlpha(BrickEntry brick, Vector2 place, Vector2 size)
    {
        const float AtBorder = 0.92f;
        Vector2 fromSide = Vector2.Min(place, size - place);
        return MathF.Min(fromSide.X, fromSide.Y) < BorderWidth ? MathF.Max(brick.Color.Alpha, AtBorder) : brick.Color.Alpha;
    }

    private static Color Shade(Color color, float shade)
    {
        return Color.Blend(color, shade > 0f ? Color.White : Color.Black, Math.Clamp(MathF.Abs(shade), 0f, 1f));
    }

    /// <summary>Gives soft lumps from 0 to 1 that are always the same.</summary>
    private static float MakeNoise(Vector2 place)
    {
        Vector2 corner = new(MathF.Floor(place.X), MathF.Floor(place.Y));
        Vector2 share = place - corner;
        share = share * share * (new Vector2(3f) - (2f * share));
        float bottom = float.Lerp(FindNumber(corner), FindNumber(corner + Vector2.UnitX), share.X);
        float top = float.Lerp(FindNumber(corner + Vector2.UnitY), FindNumber(corner + Vector2.One), share.X);
        return float.Lerp(bottom, top, share.Y);
    }

    private static float FindNumber(Vector2 corner)
    {
        uint number = unchecked(((uint)(int)corner.X * 374761393u) + ((uint)(int)corner.Y * 668265263u));
        number = unchecked((number ^ (number >> 13)) * 1274126177u);
        return ((number ^ (number >> 16)) & 0xFFFF) / 65535f;
    }
}
