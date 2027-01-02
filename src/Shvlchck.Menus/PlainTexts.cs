// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Menus;

/// <summary>Writes texts of one font on the screen, for every painter that also draws <see cref="PlainBoxes"/>.</summary>
/// <param name="font">The font.</param>
/// <param name="outline">The line around the letters, or null for none. It needs a font with sharp letters.</param>
internal sealed class PlainTexts(Font font, MenuOutline? outline = null)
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
        Text text = new(font, content)
        {
            Position = new Vector3(place, 0f),
            LineHeight = lineHeight,
            Color = color,
            Alignment = alignment,
        };
        frame.DrawOnScreen(outline is null ? text : text with { Outline = outline.Color, OutlineWidth = outline.Width });
    }
}
