// 261229_code
// 261229_documentation
using Shvlchck.Manuals;

namespace Shvlchck.Panels;

/// <summary>Measures the letters of the manual in pixels, with the fonts of the program's controls.</summary>
internal sealed class PanelLetters(ToolLook look) : IManualLetters
{
    /// <summary>A long text is easier to read with more room between its lines than controls have.</summary>
    private const float LineShare = 1.3f;

    public float Measure(ReadOnlySpan<char> text, TextLook textLook)
    {
        return look.MeasureWidth(text, FindLettering(textLook));
    }

    public float GetLineHeight(TextLook textLook)
    {
        return MathF.Round(look.FindLineHeight(FindLettering(textLook)) * LineShare);
    }

    public static Lettering FindLettering(TextLook textLook)
    {
        return textLook switch
        {
            TextLook.Title => Lettering.Heading,
            TextLook.Bold or TextLook.Label or TextLook.Heading => Lettering.Bold,
            _ => Lettering.Normal,
        };
    }
}
