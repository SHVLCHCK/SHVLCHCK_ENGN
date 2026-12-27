// 261226_code
// 261226_documentation
namespace Shvlchck.Menus;

/// <summary>
/// Which lines of a list show, and which one is selected. The list can be longer than what shows at once. It only counts lines, so it
/// does not matter what they say.
/// </summary>
/// <remarks>
/// A menu whose lines are always the same is a <see cref="Menu{TAction}"/>. This is for lines that the game knows only while it runs, such
/// as what a hero carries. It scrolls only as far as it must to keep the selected line in view. <see cref="ScrollingListPainter"/> draws
/// it. The mouse cannot choose a line.
/// </remarks>
public sealed class ScrollingList
{
    /// <summary>Creates a list with its first line selected.</summary>
    /// <param name="visibleLines">How many lines show at once, such as <see cref="ScrollingListStyle.VisibleLines"/>.</param>
    /// <param name="count">How many lines there are.</param>
    public ScrollingList(int visibleLines, int count = 0)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(visibleLines, 1);
        VisibleLines = visibleLines;
        SetCount(count);
    }

    /// <summary>Gets how many lines show at once.</summary>
    public int VisibleLines { get; }

    /// <summary>Gets how many lines there are.</summary>
    public int Count { get; private set; }

    /// <summary>Gets the selected line, where 0 is the first one. In an empty list it is 0 too.</summary>
    public int Selected { get; private set; }

    /// <summary>Gets the line at the top of what shows.</summary>
    public int FirstVisible { get; private set; }

    /// <summary>Gets how many lines show now, which is fewer than <see cref="VisibleLines"/> in a short list.</summary>
    public int ShownCount => Math.Min(VisibleLines, Count - FirstVisible);

    /// <summary>Gets whether there are lines above what shows.</summary>
    public bool HasMoreAbove => FirstVisible > 0;

    /// <summary>Gets whether there are lines below what shows.</summary>
    public bool HasMoreBelow => FirstVisible + VisibleLines < Count;

    /// <summary>Selects another line. Past the last one comes the first one again, and the other way round.</summary>
    /// <param name="lines">How many lines down. Up is below 0.</param>
    public void MoveBy(int lines)
    {
        if (Count == 0)
        {
            return;
        }

        Selected = (((Selected + lines) % Count) + Count) % Count;
        ScrollToSelected();
    }

    /// <summary>Changes how many lines there are, such as after one was removed. The same number stays selected when it can.</summary>
    /// <param name="count">How many there are now.</param>
    public void SetCount(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        Count = count;
        Selected = Math.Clamp(Selected, 0, Math.Max(0, count - 1));
        ScrollToSelected();
    }

    private void ScrollToSelected()
    {
        // A list that became shorter must not leave empty room below its last line.
        FirstVisible = Math.Min(FirstVisible, Math.Max(0, Count - VisibleLines));
        FirstVisible = Math.Clamp(FirstVisible, Math.Max(0, Selected - VisibleLines + 1), Selected);
    }
}
