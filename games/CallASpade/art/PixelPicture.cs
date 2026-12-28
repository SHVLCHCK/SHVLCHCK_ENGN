// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.CallASpade.Art;

/// <summary>A picture of single pixels with hard edges. Pixels that nobody drew are clear.</summary>
/// <param name="width">Its width in pixels.</param>
/// <param name="height">Its height in pixels.</param>
internal sealed class PixelPicture(int width, int height)
{
    private readonly Color[] pixels = new Color[width * height];

    public int Width => width;

    public int Height => height;

    public Color this[int x, int y]
    {
        get => Contains(x, y) ? pixels[(y * width) + x] : default;
        set
        {
            if (Contains(x, y))
            {
                pixels[(y * width) + x] = value;
            }
        }
    }

    public bool Contains(int x, int y)
    {
        return x >= 0 && x < width && y >= 0 && y < height;
    }

    /// <summary>Says whether somebody drew a pixel.</summary>
    public bool IsDrawn(int x, int y)
    {
        return this[x, y].Alpha > 0f;
    }

    /// <summary>Chooses a color for every pixel.</summary>
    public void Fill(Func<int, int, Color> chooseColor)
    {
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                this[x, y] = chooseColor(x, y);
            }
        }
    }

    /// <summary>Fills a shape with one color.</summary>
    public void Fill(Shape shape, Color color)
    {
        Fill(shape, (_, _) => color);
    }

    /// <summary>Fills a shape, with a color for each pixel. The middle of a pixel decides whether it belongs to the shape.</summary>
    public void Fill(Shape shape, Func<int, int, Color> chooseColor)
    {
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (shape(GetMiddle(x, y)) < 0f)
                {
                    this[x, y] = chooseColor(x, y);
                }
            }
        }
    }

    /// <summary>Fills a shape so that it looks solid: its edge toward the light at the upper left is bright, and the other one is dark.</summary>
    /// <param name="shape">The shape.</param>
    /// <param name="ramp">The colors.</param>
    /// <param name="edge">How wide the bright and the dark edges are, in pixels.</param>
    public void FillSolid(Shape shape, Ramp ramp, float edge = 1.4f)
    {
        Vector2 light = new(-edge * 0.8f, -edge);
        Fill(shape, (x, y) =>
        {
            Vector2 place = GetMiddle(x, y);
            return shape(place + light) >= 0f ? ramp.Light
                : shape(place - light) >= 0f ? ramp.Dark
                : ramp.Middle;
        });
    }

    /// <summary>Draws rows of letters. Each letter is a color, and one without a color is nothing.</summary>
    public void DrawSigns(string[] rows, int left, int top, int squareWidth, int squareHeight, IReadOnlyDictionary<char, Color> colors)
    {
        for (int y = 0; y < rows.Length * squareHeight; y++)
        {
            string row = rows[y / squareHeight];

            for (int x = 0; x < row.Length * squareWidth; x++)
            {
                if (colors.TryGetValue(row[x / squareWidth], out Color color))
                {
                    this[left + x, top + y] = color;
                }
            }
        }
    }

    /// <summary>Lays another picture over this one. Its clear pixels change nothing.</summary>
    public void Draw(PixelPicture other, int left, int top)
    {
        for (int y = 0; y < other.Height; y++)
        {
            for (int x = 0; x < other.Width; x++)
            {
                if (other.IsDrawn(x, y))
                {
                    this[left + x, top + y] = other[x, y];
                }
            }
        }
    }

    /// <summary>Copies the picture into an image, with a square for each pixel. Clear pixels leave the image as it is.</summary>
    public void CopyTo(Image image, int left, int top, int pixelSize = 1)
    {
        for (int y = 0; y < height * pixelSize; y++)
        {
            for (int x = 0; x < width * pixelSize; x++)
            {
                Color color = this[x / pixelSize, y / pixelSize];

                if (color.Alpha > 0f)
                {
                    image.SetPixel(left + x, top + y, color);
                }
            }
        }
    }

    private static Vector2 GetMiddle(int x, int y)
    {
        return new Vector2(x + 0.5f, y + 0.5f);
    }
}
