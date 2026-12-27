// 261226_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.Menus;

namespace Shvlchck.Games.DeepSett.Listing;

/// <summary>How a scrolling list looks, for data files.</summary>
internal sealed record ScrollingListStyle
{
    [DataValue("How many lines show at once. A longer list scrolls.", Minimum = 1, Maximum = 50)]
    public required int VisibleLines { get; init; }

    [DataValue("The distance from one line to the next.", Minimum = 1, Maximum = 1000)]
    public required float RowHeight { get; init; }

    [DataValue("The words of a line.")]
    public required TextStyle Text { get; init; }

    [DataValue("The color of the words of the selected line.")]
    public required Color SelectedColor { get; init; }

    [DataValue("The color behind the selected line.")]
    public required Color SelectedRowColor { get; init; }

    [DataValue("The width of the bar at the right edge that shows which part of a long list is in view.", Minimum = 1, Maximum = 100)]
    public required float BarWidth { get; init; }

    [DataValue("The color of the whole bar.")]
    public required Color BarColor { get; init; }

    [DataValue("The color of the part of the bar for what is in view.")]
    public required Color BarThumbColor { get; init; }
}
