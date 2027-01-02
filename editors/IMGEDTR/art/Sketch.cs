// 270101_code
// 270101_documentation
using System.Numerics;
using System.Text;
using Shvlchck.CartoonArt.Flat;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Graphics.Fonts;

namespace Shvlchck.Editors.IMGEDTR.Art;

/// <summary>A picture that is painted larger than it will be, so that everything in it gets smooth edges.</summary>
/// <param name="size">How many pixels wide and high the finished picture is. All places and sizes count in these pixels.</param>
internal sealed class Sketch(int size)
{
    /// <summary>So many pixels are painted for one of the finished picture, in each direction.</summary>
    private const int Times = 4;

    private readonly Image image = new(size * Times, size * Times);

    /// <summary>Colors each pixel. The color can be see-through.</summary>
    /// <param name="getColor">Gives the color of a place.</param>
    public void Paint(Func<Vector2, Color> getColor)
    {
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                Put(x, y, getColor(new Vector2(x + 0.5f, y + 0.5f) / Times));
            }
        }
    }

    public void Fill(Shape shape, Color color)
    {
        Paint(place => color with { Alpha = color.Alpha * Cover(shape, place) });
    }

    /// <summary>Darkens what is around a shape, as its shadow does.</summary>
    public void Shade(Shape shape, float softness, float darkness)
    {
        Paint(place => Color.Black with { Alpha = darkness * Math.Clamp(1f - (shape(place) / softness), 0f, 1f) });
    }

    /// <summary>Puts a part of another picture onto this one.</summary>
    /// <param name="picture">The other picture.</param>
    /// <param name="part">Where the part is in it.</param>
    /// <param name="corner">Where its upper left corner goes.</param>
    /// <param name="scale">How large one of its pixels gets.</param>
    /// <param name="isSmooth">Whether its pixels flow into each other. Those of pixel art stay squares.</param>
    /// <param name="change">Changes the color at a place, or null to leave all as they are.</param>
    /// <param name="inside">Nothing is painted outside of this shape.</param>
    public void Put(
        Image picture, PixelRegion part, Vector2 corner, float scale, bool isSmooth, Func<Vector2, Color, Color>? change = null, Shape? inside = null)
    {
        int left = Math.Max(0, (int)(corner.X * Times));
        int top = Math.Max(0, (int)(corner.Y * Times));
        int right = Math.Min(image.Width, (int)((corner.X + (part.Width * scale)) * Times) + 1);
        int bottom = Math.Min(image.Height, (int)((corner.Y + (part.Height * scale)) * Times) + 1);

        for (int y = top; y < bottom; y++)
        {
            for (int x = left; x < right; x++)
            {
                Vector2 place = new Vector2(x + 0.5f, y + 0.5f) / Times;
                Vector2 from = (place - corner) / scale;
                Color color = isSmooth ? ReadSmooth(picture, part, from) : Read(picture, part, (int)MathF.Floor(from.X), (int)MathF.Floor(from.Y));
                color = change is null ? color : change(place, color) with { Alpha = color.Alpha };
                Put(x, y, inside is null ? color : color with { Alpha = color.Alpha * Cover(inside, place) });
            }
        }
    }

    /// <summary>Writes a line of text around a middle.</summary>
    /// <param name="font">The font.</param>
    /// <param name="text">The text.</param>
    /// <param name="middle">The middle of the line, and where its letters stand.</param>
    /// <param name="width">How wide the whole line gets.</param>
    /// <param name="color">The color.</param>
    public void Write(TrueTypeFont font, string text, Vector2 middle, float width, Color color)
    {
        Dictionary<Rune, int> shapes = font.FindCharacters(0x7e).ToDictionary(found => found.Character, found => found.Shape);
        int[] letters = [.. text.EnumerateRunes().Select(letter => shapes[letter])];
        float scale = width * Times / letters.Sum(font.GetAdvance);
        float pen = (middle.X - (width / 2f)) * Times;
        int line = (int)MathF.Round(middle.Y * Times);

        foreach (int letter in letters)
        {
            if (OutlinePainter.Paint(font.GetOutline(letter), scale) is CharacterPicture painted)
            {
                PutLetter(painted, (int)MathF.Round(pen), line, color);
            }

            pen += font.GetAdvance(letter) * scale;
        }
    }

    /// <summary>Gives the finished picture.</summary>
    public Image Finish()
    {
        Image finished = new(size, size);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                finished.SetPixel(x, y, Average(x * Times, y * Times));
            }
        }

        return finished;
    }

    private static float Cover(Shape shape, Vector2 place)
    {
        return Math.Clamp(0.5f - (shape(place) * Times), 0f, 1f);
    }

    private static Color Read(Image picture, PixelRegion part, int x, int y)
    {
        bool isInside = x >= 0 && y >= 0 && x < part.Width && y < part.Height;
        return isInside ? picture.GetPixel(part.X + x, part.Y + y) : default;
    }

    private static Color ReadSmooth(Image picture, PixelRegion part, Vector2 place)
    {
        float left = MathF.Floor(place.X - 0.5f);
        float top = MathF.Floor(place.Y - 0.5f);
        float across = place.X - 0.5f - left;
        float down = place.Y - 0.5f - top;
        return Mix(
            (Read(picture, part, (int)left, (int)top), (1f - across) * (1f - down)),
            (Read(picture, part, (int)left + 1, (int)top), across * (1f - down)),
            (Read(picture, part, (int)left, (int)top + 1), (1f - across) * down),
            (Read(picture, part, (int)left + 1, (int)top + 1), across * down));
    }

    /// <summary>Mixes colors. What is see-through counts less, so that no dark edges show.</summary>
    private static Color Mix(params ReadOnlySpan<(Color Color, float Share)> parts)
    {
        Vector3 sum = Vector3.Zero;
        float alpha = 0f;

        foreach ((Color color, float share) in parts)
        {
            sum += new Vector3(color.Red, color.Green, color.Blue) * (color.Alpha * share);
            alpha += color.Alpha * share;
        }

        sum = alpha > 0f ? sum / alpha : sum;
        return new Color(sum.X, sum.Y, sum.Z, alpha);
    }

    private Color Average(int left, int top)
    {
        Span<(Color, float)> parts = stackalloc (Color, float)[Times * Times];

        for (int index = 0; index < parts.Length; index++)
        {
            parts[index] = (image.GetPixel(left + (index % Times), top + (index / Times)), 1f / parts.Length);
        }

        return Mix(parts);
    }

    private void PutLetter(CharacterPicture letter, int pen, int line, Color color)
    {
        for (int index = 0; index < letter.Coverage.Length; index++)
        {
            int x = pen + letter.Left + (index % letter.Width);
            int y = line + letter.Top + (index / letter.Width);

            if (x >= 0 && y >= 0 && x < image.Width && y < image.Height)
            {
                Put(x, y, color with { Alpha = color.Alpha * letter.Coverage[index] / byte.MaxValue });
            }
        }
    }

    private void Put(int x, int y, Color above)
    {
        if (above.Alpha <= 0f)
        {
            return;
        }

        Color below = image.GetPixel(x, y);
        float alpha = above.Alpha + (below.Alpha * (1f - above.Alpha));
        image.SetPixel(x, y, Color.Blend(below, above, above.Alpha / alpha) with { Alpha = alpha });
    }
}
