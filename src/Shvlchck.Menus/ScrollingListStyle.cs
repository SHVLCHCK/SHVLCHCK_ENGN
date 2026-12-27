// 261226_code
// 261226_documentation
using Shvlchck.Core;

namespace Shvlchck.Menus;

/// <summary>How a scrolling list looks, for data files. Sizes have the unit of the picture that the screen was designed for.</summary>
public sealed record ScrollingListStyle
{
    /// <summary>Gets how many lines show at once.</summary>
    [DataValue("How many lines show at once. A longer list scrolls.", Minimum = 1, Maximum = 50)]
    public required int VisibleLines { get; init; }

    /// <summary>Gets the distance from one line to the next.</summary>
    [DataValue("The distance from one line to the next.", Minimum = 1, Maximum = 1000)]
    public required float RowHeight { get; init; }

    /// <summary>Gets the space between the left and right edge of a line and its words.</summary>
    [DataValue("The space between the edges of a line and its words.", Minimum = 0, Maximum = 1000)]
    public required float RowMargin { get; init; }

    /// <summary>Gets how the words of a line look.</summary>
    [DataValue("The words of a line.")]
    public required TextStyle Text { get; init; }

    /// <summary>Gets the color of the words of the selected line.</summary>
    [DataValue("The color of the words of the selected line.")]
    public required Color SelectedColor { get; init; }

    /// <summary>Gets the color behind the selected line.</summary>
    [DataValue("The color behind the selected line.")]
    public required Color SelectedRowColor { get; init; }

    /// <summary>Gets the width of the bar at the right edge.</summary>
    [DataValue("The width of the bar at the right edge that shows which part of a long list is in view.", Minimum = 1, Maximum = 100)]
    public required float BarWidth { get; init; }

    /// <summary>Gets the color of the whole bar.</summary>
    [DataValue("The color of the whole bar.")]
    public required Color BarColor { get; init; }

    /// <summary>Gets the color of the part of the bar for what is in view.</summary>
    [DataValue("The color of the part of the bar for what is in view.")]
    public required Color BarThumbColor { get; init; }
}
