// 261229_code
// 261229_documentation
using Shvlchck.Graphics;
using Shvlchck.Manuals;

namespace Shvlchck.Menus;

/// <summary>Measures the letters of the manual in the unit of the menus, with the text size that the player chose.</summary>
internal sealed class ManualLetters(Font font, ManualScreen screen, float textScale) : IManualLetters
{
    public float Measure(ReadOnlySpan<char> text, TextLook look)
    {
        return font.MeasureWidth(text, GetLineHeight(look));
    }

    public float GetLineHeight(TextLook look)
    {
        return look switch
        {
            // Titles are large already, just as the headings of all menus.
            TextLook.Title => MathF.Max(screen.Title.LineHeight, screen.Text.LineHeight * textScale),
            TextLook.Heading => screen.SmallHeading.LineHeight * textScale,
            _ => screen.Text.LineHeight * textScale,
        };
    }
}
