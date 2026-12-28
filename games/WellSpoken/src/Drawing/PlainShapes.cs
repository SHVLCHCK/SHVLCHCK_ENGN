// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Menus;

namespace Shvlchck.Games.WellSpoken.Drawing;

/// <summary>Draws boxes and ellipses of one color. On the screen they are in the unit of a design picture, and in the world in its own.</summary>
internal sealed class PlainShapes
{
    private const int DiscSize = 256;

    private readonly SpriteSheet white;
    private readonly SpriteSheet disc;

    public PlainShapes(GraphicsDevice graphics)
    {
        Image pixel = new(1, 1);
        pixel.SetPixel(0, 0, Color.White);
        white = new SpriteSheet(graphics.CreateTexture(pixel), pixelsPerUnit: 1f);
        disc = new SpriteSheet(graphics.CreateTexture(CreateDisc(), smallerCopies: 4), pixelsPerUnit: 1f);
    }

    public void DrawBox(Frame frame, in DesignFit fit, in MenuBox box, Color color)
    {
        Draw(frame, white, fit.ToScreen(box.Center), new Vector2(box.Width, box.Height) * fit.Scale, color);
    }

    public void DrawBoxInWorld(Frame frame, Vector2 center, Vector2 size, Color color)
    {
        frame.Draw(new Sprite(white) { Position = new Vector3(center, 0f), Size = size, Tint = color });
    }

    public void DrawEllipseInWorld(Frame frame, Vector2 center, Vector2 size, Color color)
    {
        frame.Draw(new Sprite(disc) { Position = new Vector3(center, 0f), Size = size, Tint = color });
    }

    /// <summary>Covers the whole window, also what is beside the design picture.</summary>
    public void Fill(Frame frame, Color color)
    {
        Vector2 size = new(frame.ScreenSize.Width, frame.ScreenSize.Height);
        Draw(frame, white, size / 2f, size, color);
    }

    private static void Draw(Frame frame, SpriteSheet sheet, Vector2 center, Vector2 size, Color color)
    {
        frame.DrawOnScreen(new Sprite(sheet) { Position = new Vector3(center, 0f), Size = size, Tint = color });
    }

    /// <summary>Makes a white disc whose edge is soft, one pixel wide.</summary>
    private static Image CreateDisc()
    {
        Image image = new(DiscSize, DiscSize);
        float radius = (DiscSize / 2f) - 1f;

        for (int y = 0; y < DiscSize; y++)
        {
            for (int x = 0; x < DiscSize; x++)
            {
                float distance = (new Vector2(x + 0.5f, y + 0.5f) - new Vector2(DiscSize / 2f)).Length();
                image.SetPixel(x, y, Color.White with { Alpha = Math.Clamp(radius - distance + 0.5f, 0f, 1f) });
            }
        }

        return image;
    }
}
