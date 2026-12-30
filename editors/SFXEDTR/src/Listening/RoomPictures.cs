// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Paints the round things of the house with the rooms: a disk and a ring.</summary>
internal sealed class RoomPictures
{
    private const int PixelsAcross = 256;

    /// <summary>How much of the way from the middle to the edge the line of a ring takes.</summary>
    private const float RingWidth = 0.05f;

    private readonly SpriteSheet disk;
    private readonly SpriteSheet ring;

    public RoomPictures(GraphicsDevice graphics)
    {
        disk = CreateSheet(distance => 1f - distance);
        ring = CreateSheet(distance => MathF.Min(1f - distance, distance - (1f - RingWidth)));

        SpriteSheet CreateSheet(Func<float, float> findInside)
        {
            return new SpriteSheet(graphics.CreateTexture(Paint(findInside), TextureFilter.Smooth), PixelsAcross);
        }
    }

    public void DrawDisk(Frame frame, Vector2 middle, float width, Color color, int layer)
    {
        frame.Draw(new Sprite(disk) { Position = new Vector3(middle, 0f), Size = new Vector2(width), Tint = color, Layer = layer });
    }

    public void DrawRing(Frame frame, Vector2 middle, float width, Color color, int layer)
    {
        frame.Draw(new Sprite(ring) { Position = new Vector3(middle, 0f), Size = new Vector2(width), Tint = color, Layer = layer });
    }

    /// <summary>Paints everything white that is inside, with a soft edge of one pixel.</summary>
    /// <param name="findInside">Gives how far inside a pixel is, for its distance from the middle. The edge of the picture has 1.</param>
    private static Image Paint(Func<float, float> findInside)
    {
        const float Radius = (PixelsAcross / 2f) - 1f;
        Image image = new(PixelsAcross, PixelsAcross);

        for (int y = 0; y < PixelsAcross; y++)
        {
            for (int x = 0; x < PixelsAcross; x++)
            {
                Vector2 way = new(x + 0.5f - (PixelsAcross / 2f), y + 0.5f - (PixelsAcross / 2f));
                float inside = findInside(way.Length() / Radius) * Radius;
                image.SetPixel(x, y, Color.White with { Alpha = Math.Clamp(inside + 0.5f, 0f, 1f) });
            }
        }

        return image;
    }
}
