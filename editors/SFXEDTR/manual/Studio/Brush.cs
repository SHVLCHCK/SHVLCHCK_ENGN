// 261229_code
// 261229_documentation
using System.Numerics;
using System.Text;
using Shvlchck.Graphics;
using Shvlchck.Graphics.Fonts;

namespace Shvlchck.Editors.SFXEDTR.Manual;

/// <summary>Draws what a reader looks for onto a picture: frames, numbers in circles and the pointer of the mouse.</summary>
internal static class Brush
{
    /// <summary>How large a number in its circle is, in pixels.</summary>
    public const float BadgeSize = 24f;

    private const float FrameWidth = 2.5f;
    private const float FrameRoundness = 6f;
    private const float DigitHeight = 16f;

    /// <summary>No page of the editor uses this color, so nobody takes a mark for a part of the editor.</summary>
    private static readonly Rgb MarkColor = new(72, 232, 208);

    private static readonly Rgb DarkColor = new(20, 16, 8);
    private static readonly Rgb PointerColor = new(255, 255, 255);

    /// <summary>The corners of the pointer. The first one is its tip.</summary>
    private static readonly Vector2[] PointerCorners = [new(0f, 0f), new(0f, 17f), new(4.2f, 13.2f), new(7f, 19.5f), new(10f, 18.2f), new(7.2f, 12f), new(12.5f, 11.7f)];

    private static readonly Dictionary<char, CharacterPicture> Digits = ReadDigits();

    /// <summary>Draws a frame around an area.</summary>
    public static void DrawFrame(Pixels picture, ScreenArea area)
    {
        Vector2 half = new(area.Width / 2f, area.Height / 2f);
        Paint(picture, area, FrameWidth + 2f, DarkColor, place => FindFrame(place, FrameWidth + 2f), 0.65f);
        Paint(picture, area, FrameWidth, MarkColor, place => FindFrame(place, FrameWidth));

        float FindFrame(Vector2 place, float width)
        {
            Vector2 beyond = Vector2.Abs(place - area.Center) - half + new Vector2(FrameRoundness);
            float distance = Vector2.Max(beyond, Vector2.Zero).Length() + MathF.Min(MathF.Max(beyond.X, beyond.Y), 0f) - FrameRoundness;
            return MathF.Abs(distance) - (width / 2f);
        }
    }

    /// <summary>Draws a number in a circle.</summary>
    public static void DrawBadge(Pixels picture, int number, Vector2 middle)
    {
        const float Radius = BadgeSize / 2f;
        ScreenArea area = new(middle.X - Radius, middle.Y - Radius, BadgeSize, BadgeSize);
        Paint(picture, area, 2f, DarkColor, place => Vector2.Distance(place, middle) - Radius - 1.2f);
        Paint(picture, area, 2f, MarkColor, place => Vector2.Distance(place, middle) - Radius);
        CharacterPicture[] digits = [.. number.ToString(System.Globalization.CultureInfo.InvariantCulture).Select(digit => Digits[digit])];
        const float Gap = 1f;
        float x = middle.X - ((digits.Sum(digit => digit.Width) + (Gap * (digits.Length - 1))) / 2f);

        foreach (CharacterPicture digit in digits)
        {
            DrawDigit(picture, digit, (int)MathF.Round(x), (int)MathF.Round(middle.Y - (digit.Height / 2f)));
            x += digit.Width + Gap;
        }
    }

    /// <summary>Draws the pointer of the mouse, with a ring around its tip while its button is down.</summary>
    public static void DrawPointer(Pixels picture, Vector2 tip, bool isPressed)
    {
        const float RingRadius = 13f;

        if (isPressed)
        {
            ScreenArea ring = new(tip.X - RingRadius, tip.Y - RingRadius, RingRadius * 2f, RingRadius * 2f);
            Paint(picture, ring, 4f, DarkColor, place => MathF.Abs(Vector2.Distance(place, tip) - RingRadius) - 2.4f, 0.6f);
            Paint(picture, ring, 4f, MarkColor, place => MathF.Abs(Vector2.Distance(place, tip) - RingRadius) - 1.4f);
        }

        ScreenArea area = new(tip.X, tip.Y, 13f, 20f);
        Paint(picture, area, 3f, DarkColor, place => FindDistanceToPointer(place - tip) - 1.4f);
        Paint(picture, area, 3f, PointerColor, place => FindDistanceToPointer(place - tip));
    }

    private static float FindDistanceToPointer(Vector2 place)
    {
        float nearest = float.MaxValue;
        bool isInside = false;

        for (int index = 0; index < PointerCorners.Length; index++)
        {
            Vector2 from = PointerCorners[index];
            Vector2 to = PointerCorners[(index + 1) % PointerCorners.Length];
            Vector2 way = to - from;
            float share = Math.Clamp(Vector2.Dot(place - from, way) / way.LengthSquared(), 0f, 1f);
            nearest = MathF.Min(nearest, Vector2.Distance(place, from + (way * share)));

            if ((from.Y > place.Y) != (to.Y > place.Y) && place.X < from.X + (way.X * (place.Y - from.Y) / way.Y))
            {
                isInside = !isInside;
            }
        }

        return isInside ? -nearest : nearest;
    }

    /// <summary>Paints a shape with smooth edges.</summary>
    /// <param name="picture">The picture.</param>
    /// <param name="area">Where the shape is.</param>
    /// <param name="around">How far it can go beyond that area.</param>
    /// <param name="color">Its color.</param>
    /// <param name="findDistance">Gives how far a place is from the shape, below 0 inside.</param>
    /// <param name="strength">How much of what is behind it gets covered, up to 1.</param>
    private static void Paint(Pixels picture, ScreenArea area, float around, Rgb color, Func<Vector2, float> findDistance, float strength = 1f)
    {
        int bottom = Math.Min(picture.Height, (int)MathF.Ceiling(area.Bottom + around + 1f));
        int right = Math.Min(picture.Width, (int)MathF.Ceiling(area.Right + around + 1f));

        for (int y = Math.Max(0, (int)(area.Top - around - 1f)); y < bottom; y++)
        {
            for (int x = Math.Max(0, (int)(area.Left - around - 1f)); x < right; x++)
            {
                float covered = Math.Clamp(0.5f - findDistance(new Vector2(x + 0.5f, y + 0.5f)), 0f, 1f);

                if (covered > 0f)
                {
                    picture[x, y] = picture[x, y].Mix(color, covered * strength);
                }
            }
        }
    }

    private static void DrawDigit(Pixels picture, CharacterPicture digit, int left, int top)
    {
        for (int y = 0; y < digit.Height; y++)
        {
            for (int x = 0; x < digit.Width; x++)
            {
                if (left + x >= 0 && left + x < picture.Width && top + y >= 0 && top + y < picture.Height)
                {
                    picture[left + x, top + y] = picture[left + x, top + y].Mix(DarkColor, digit.Coverage[(y * digit.Width) + x] / 255f);
                }
            }
        }
    }

    private static Dictionary<char, CharacterPicture> ReadDigits()
    {
        TrueTypeFont font = new(File.ReadAllBytes(Path.Combine(ManualFiles.EditorFolder, "src/data/fonts/roboto-bold.ttf")));

        return font.FindCharacters('9').Where(character => Rune.IsDigit(character.Character))
            .ToDictionary(
                character => (char)character.Character.Value,
                character => OutlinePainter.Paint(font.GetOutline(character.Shape), DigitHeight / font.UnitsPerEm * 1.1f)!);
    }
}
