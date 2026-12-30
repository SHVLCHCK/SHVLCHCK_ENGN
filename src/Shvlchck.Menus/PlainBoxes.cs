// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Menus;

/// <summary>Draws boxes of one color on the screen. Every painter has its own, so that each can be disposed on its own.</summary>
internal sealed class PlainBoxes : IDisposable
{
    /// <summary>One white pixel, which becomes every box.</summary>
    private readonly SpriteSheet white;

    public PlainBoxes(GraphicsDevice graphics)
    {
        Image pixel = new(1, 1);
        pixel.SetPixel(0, 0, Color.White);
        white = new SpriteSheet(graphics.CreateTexture(pixel), pixelsPerUnit: 1f);
    }

    public void Dispose()
    {
        white.Texture.Dispose();
    }

    /// <summary>Draws a box whose place and size are in the unit of the design.</summary>
    public void Draw(Frame frame, in DesignFit fit, in MenuBox box, Color color)
    {
        DrawPixels(frame, fit.ToScreen(box.Center), new Vector2(box.Width, box.Height) * fit.Scale, color);
    }

    /// <summary>Draws a box whose place and size are in pixels.</summary>
    public void DrawPixels(Frame frame, Vector2 center, Vector2 size, Color color)
    {
        frame.DrawOnScreen(CreateSprite(center, size, color));
    }

    /// <summary>Draws the part of a rectangle that is inside an area. Everything is in pixels.</summary>
    public void DrawPixels(Frame frame, Vector2 center, Vector2 size, Color color, ScreenArea clip)
    {
        frame.DrawOnScreen(CreateSprite(center, size, color), clip);
    }

    private Sprite CreateSprite(Vector2 center, Vector2 size, Color color)
    {
        return new Sprite(white)
        {
            Position = new Vector3(center, 0f),
            Size = size,
            Tint = color,
        };
    }
}
