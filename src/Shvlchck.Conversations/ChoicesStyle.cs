// 261226_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.Menus;

namespace Shvlchck.Conversations;

/// <summary>How the choices look, for data files.</summary>
public sealed record ChoicesStyle
{
    /// <summary>Gets the width of the box with the choices.</summary>
    [DataValue("The width of the box with the choices.", Minimum = 50, Maximum = 10000)]
    public required float Width { get; init; }

    /// <summary>Gets the space between this box and the one with the text.</summary>
    [DataValue("The space between this box and the one with the text.", Minimum = 0, Maximum = 1000)]
    public required float SpaceBelow { get; init; }

    /// <summary>Gets the distance from one choice to the next.</summary>
    [DataValue("The distance from one choice to the next.", Minimum = 1, Maximum = 1000)]
    public required float RowHeight { get; init; }

    /// <summary>Gets how the words of a choice look.</summary>
    [DataValue("The words of a choice.")]
    public required TextStyle Text { get; init; }

    /// <summary>Gets the color of the words of the selected choice.</summary>
    [DataValue("The color of the words of the selected choice.")]
    public required Color SelectedColor { get; init; }

    /// <summary>Gets the color behind the selected choice.</summary>
    [DataValue("The color behind the selected choice.")]
    public required Color SelectedRowColor { get; init; }
}
