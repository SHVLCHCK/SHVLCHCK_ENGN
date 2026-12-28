// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.CallASpade.Art;

/// <summary>Draws shapes with smooth edges into one rectangle of a picture.</summary>
/// <param name="image">The picture.</param>
/// <param name="left">Where the rectangle begins.</param>
/// <param name="top">Where the rectangle begins.</param>
/// <param name="width">How many pixels wide it is.</param>
/// <param name="height">How many pixels high it is.</param>
/// <param name="scale">How many pixels one unit of the shapes has. Single pixels do not follow it.</param>
internal sealed class Canvas(Image image, int left, int top, int width, int height, float scale = 1f)
{
    /// <summary>Draws a shape. An edge is as smooth as the part of each pixel that is inside.</summary>
    public void Fill(Shape shape, Color color)
    {
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float cover = Math.Clamp(0.5f - (shape(new Vector2(x + 0.5f, y + 0.5f) / scale) * scale), 0f, 1f) * color.Alpha;

                if (cover > 0f)
                {
                    SetPixel(x, y, Cover(image.GetPixel(left + x, top + y), color, cover));
                }
            }
        }
    }

    public void SetPixel(int x, int y, Color color)
    {
        image.SetPixel(left + x, top + y, color);
    }

    private static Color Cover(Color below, Color above, float cover)
    {
        float alpha = cover + (below.Alpha * (1f - cover));
        return Color.Blend(below, above, cover / alpha) with { Alpha = alpha };
    }
}
