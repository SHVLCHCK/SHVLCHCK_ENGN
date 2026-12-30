// 261229_code
// 261229_documentation
namespace Shvlchck.Manuals;

/// <summary>How a text on the page looks. What draws it chooses the font and the color.</summary>
internal enum TextLook
{
    Plain,

    /// <summary>Bold and slanted words. Most games have one font without either, so both have the same look.</summary>
    Bold,

    Code,

    /// <summary>What stands before a value when a wide table is shown as lines.</summary>
    Label,

    /// <summary>The title of the manual or of a page.</summary>
    Title,

    /// <summary>A heading inside a page.</summary>
    Heading,
}

/// <summary>Measures letters for whoever draws the page. All results are in the unit in which the page is laid out.</summary>
internal interface IManualLetters
{
    /// <summary>Gives the width of a text without line breaks. It must be the sum of the widths of its parts.</summary>
    float Measure(ReadOnlySpan<char> text, TextLook look);

    /// <summary>Gives the distance from one line to the next.</summary>
    float GetLineHeight(TextLook look);
}
