// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.RaceViews;

/// <summary>
/// A white picture of lines and discs with smooth edges. The sprite that shows it gives it its color. Where shapes cover each other, the
/// picture does not get more solid, so a road of many lines looks like one shape.
/// </summary>
/// <param name="width">The width in pixels.</param>
/// <param name="height">The height in pixels.</param>
/// <param name="scale">How many pixels one unit of the shapes has.</param>
internal sealed class SmoothCanvas(int width, int height, float scale)
{
    /// <summary>How much of each pixel is covered, from 0 to 1, row by row.</summary>
    private readonly float[] covered = new float[width * height];

    /// <summary>Adds a line with round ends. Places and sizes are in units, from the top left corner.</summary>
    public void AddLine(Vector2 start, Vector2 end, float thickness)
    {
        (start, end) = (start * scale, end * scale);
        float radius = thickness * scale / 2f;
        Vector2 low = Vector2.Max(Vector2.Min(start, end) - new Vector2(radius + 1f), Vector2.Zero);
        Vector2 high = Vector2.Min(Vector2.Max(start, end) + new Vector2(radius + 1f), new Vector2(width, height));

        for (int y = (int)low.Y; y < high.Y; y++)
        {
            for (int x = (int)low.X; x < high.X; x++)
            {
                // A pixel through which the edge goes is covered in part.
                float inside = radius - GetDistance(new Vector2(x + 0.5f, y + 0.5f), start, end);
                int index = (y * width) + x;
                covered[index] = MathF.Max(covered[index], Math.Clamp(inside + 0.5f, 0f, 1f));
            }
        }
    }

    public void AddDisc(Vector2 middle, float radius)
    {
        AddLine(middle, middle, 2f * radius);
    }

    public Image CreateImage()
    {
        Image image = new(width, height);

        for (int index = 0; index < covered.Length; index++)
        {
            image.SetPixel(index % width, index / width, Color.White with { Alpha = covered[index] });
        }

        return image;
    }

    private static float GetDistance(Vector2 place, Vector2 start, Vector2 end)
    {
        Vector2 way = end - start;
        float length = way.LengthSquared();
        float share = length > 0f ? Math.Clamp(Vector2.Dot(place - start, way) / length, 0f, 1f) : 0f;
        return Vector2.Distance(place, start + (way * share));
    }
}
