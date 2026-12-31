// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Draws boxes and lines of one color on the screen. All places are in pixels.</summary>
/// <param name="graphics">The graphics card, which keeps one white pixel.</param>
internal sealed class PlainShapes(GraphicsDevice graphics)
{
    private readonly SpriteSheet white = new(graphics.CreateTexture(CreateWhite()), 1f);

    /// <summary>Covers the whole screen.</summary>
    public void Cover(Frame frame, Color color)
    {
        Vector2 size = new(frame.ScreenSize.Width, frame.ScreenSize.Height);
        DrawBox(frame, size / 2f, size, color);
    }

    public void DrawBox(Frame frame, Vector2 middle, Vector2 size, Color color)
    {
        frame.DrawOnScreen(new Sprite(white) { Position = new Vector3(middle, 0f), Size = size, Tint = color });
    }

    public void DrawLine(Frame frame, Vector2 from, Vector2 to, float width, Color color)
    {
        Vector2 way = to - from;

        // On the screen Y points down, but a sprite turns counterclockwise.
        frame.DrawOnScreen(new Sprite(white)
        {
            Position = new Vector3((from + to) / 2f, 0f),
            Size = new Vector2(way.Length(), width),
            Rotation = MathF.Atan2(-way.Y, way.X),
            Tint = color,
        });
    }

    private static Image CreateWhite()
    {
        Image image = new(1, 1);
        image.SetPixel(0, 0, Color.White);
        return image;
    }
}
