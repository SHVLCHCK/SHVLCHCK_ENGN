// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.RaceViews;

/// <summary>
/// A picture of lines and discs that is made again when the window gets another size. So each of its pixels is a pixel of the window, and
/// it is never blurred.
/// </summary>
/// <param name="graphics">The graphics card.</param>
/// <param name="size">Its size in units of the data file.</param>
/// <param name="paint">Adds the shapes, in the same units.</param>
internal sealed class SharpPicture(GraphicsDevice graphics, Vector2 size, Action<SmoothCanvas> paint) : IDisposable
{
    private SpriteSheet? sheet;
    private float scaleOfSheet;

    /// <summary>Draws it exactly on the pixels of the window. Use it for what stands still.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="middle">Where its middle is, in pixels.</param>
    /// <param name="color">Its color.</param>
    /// <param name="layer">The draw layer on the screen.</param>
    public void DrawStill(Frame frame, Vector2 middle, Color color, int layer)
    {
        Texture texture = GetSheet(frame).Texture;
        Vector2 half = new(texture.Width / 2f, texture.Height / 2f);
        DrawMoving(frame, Vector2.Round(middle - half) + half, color, layer);
    }

    /// <summary>Draws it also between the pixels. Use it for what moves, which would jump otherwise.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="middle">Where its middle is, in pixels.</param>
    /// <param name="color">Its color.</param>
    /// <param name="layer">The draw layer on the screen.</param>
    /// <param name="clockwise">How far it is turned, in radians.</param>
    public void DrawMoving(Frame frame, Vector2 middle, Color color, int layer, float clockwise = 0f)
    {
        frame.DrawOnScreen(new Sprite(GetSheet(frame))
        {
            Position = new Vector3(middle, 0f),
            Tint = color,
            Rotation = -clockwise,
            Layer = layer,
        });
    }

    public void Dispose()
    {
        sheet?.Texture.Dispose();
    }

    private SpriteSheet GetSheet(Frame frame)
    {
        float scale = WindowScale.Get(frame.ScreenSize);

        if (sheet is null || scaleOfSheet != scale)
        {
            SmoothCanvas canvas = new(CountPixels(size.X * scale), CountPixels(size.Y * scale), scale);
            paint(canvas);
            sheet?.Texture.Dispose();
            sheet = new SpriteSheet(graphics.CreateTexture(canvas.CreateImage()), pixelsPerUnit: 1f);
            scaleOfSheet = scale;
        }

        return sheet;
    }

    private static int CountPixels(float length)
    {
        return Math.Max((int)MathF.Ceiling(length), 1);
    }
}
