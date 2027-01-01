// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.CartoonArt.Flat;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.IMGEDTR.Art;

/// <summary>Draws the icon of the editor: a house in a frame, half of whose roof has a new color, above the colors to choose from.</summary>
internal static class IconArt
{
    /// <summary>The export command needs exactly this size.</summary>
    private const int Size = 1024;

    private const float Margin = 64f;
    private const float RoundingRadius = 180f;
    private const float Middle = Size / 2f;

    private const float FrameLeft = 212f;
    private const float FrameTop = 166f;
    private const float FrameSize = 600f;
    private const float FrameThickness = 44f;

    private const float PaintHeight = 862f;
    private const float PaintRadius = 52f;
    private const float PaintDistance = 150f;

    private static readonly Color Night = FromBytes(20, 22, 38);
    private static readonly Color Gold = FromBytes(255, 190, 70);
    private static readonly Color Sky = FromBytes(150, 212, 240);
    private static readonly Color Meadow = FromBytes(112, 172, 76);
    private static readonly Color Wall = FromBytes(255, 244, 214);
    private static readonly Color Door = FromBytes(122, 74, 44);
    private static readonly Color OldRoof = FromBytes(226, 72, 62);
    private static readonly Color NewRoof = FromBytes(66, 128, 224);

    private static readonly Color[] Paints = [OldRoof, Gold, FromBytes(104, 200, 92), NewRoof];

    public static Image Draw()
    {
        Image image = new(Size, Size);
        Canvas canvas = new(image, 0, 0, Size);
        canvas.Fill(Shapes.RoundedSquare(Margin, Margin, Size - (2f * Margin), RoundingRadius), Night);
        DrawPicture(canvas);
        DrawPaints(canvas);
        return image;
    }

    private static void DrawPicture(Canvas canvas)
    {
        const float InsideSize = FrameSize - (2f * FrameThickness);
        Shape inside = Shapes.RoundedSquare(FrameLeft + FrameThickness, FrameTop + FrameThickness, InsideSize, 24f);
        canvas.Fill(Shapes.RoundedSquare(FrameLeft, FrameTop, FrameSize, 60f), Gold);
        canvas.Fill(inside, Sky);
        canvas.Fill(Shapes.Inside(inside, Shapes.Ellipse(Middle, 800f, 520f, 200f)), Meadow);

        canvas.Fill(Shapes.Polygon(new(364f, 440f), new(660f, 440f), new(660f, 672f), new(364f, 672f)), Wall);
        canvas.Fill(Shapes.Polygon(new(468f, 536f), new(556f, 536f), new(556f, 672f), new(468f, 672f)), Door);

        // The two halves of the roof overlap a little, so that no line shows between them.
        Vector2 top = new(Middle, 262f);
        canvas.Fill(Shapes.Polygon(top, new(Middle + 4f, 464f), new(312f, 464f)), OldRoof);
        canvas.Fill(Shapes.Polygon(top, new(712f, 464f), new(Middle, 464f)), NewRoof);
    }

    private static void DrawPaints(Canvas canvas)
    {
        float left = Middle - (PaintDistance * (Paints.Length - 1) / 2f);

        for (int index = 0; index < Paints.Length; index++)
        {
            canvas.Fill(Shapes.Circle(left + (index * PaintDistance), PaintHeight, PaintRadius), Paints[index]);
        }
    }

    private static Color FromBytes(byte red, byte green, byte blue)
    {
        return new Color(red / 255f, green / 255f, blue / 255f);
    }
}
