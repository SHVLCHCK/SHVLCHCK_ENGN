// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Menus;

/// <summary>Writes texts of one font on the screen, for every painter that also draws <see cref="PlainBoxes"/>.</summary>
internal sealed class PlainTexts(Font font)
{
    /// <summary>Writes a text whose place and size are in the unit of the design.</summary>
    public void Draw(
        Frame frame,
        in DesignFit fit,
        string content,
        TextStyle look,
        Color color,
        Vector2 place,
        TextAlignment alignment = TextAlignment.Left)
    {
        DrawPixels(frame, content, look.LineHeight * fit.Scale, color, fit.ToScreen(place), alignment);
    }

    /// <summary>Writes a text whose place and size are in pixels.</summary>
    public void DrawPixels(Frame frame, string content, float lineHeight, Color color, Vector2 place, TextAlignment alignment)
    {
        frame.DrawOnScreen(new Text(font, content)
        {
            Position = new Vector3(place, 0f),
            LineHeight = lineHeight,
            Color = color,
            Alignment = alignment,
        });
    }
}
