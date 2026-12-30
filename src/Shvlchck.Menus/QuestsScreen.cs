// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Menus;

/// <summary>The words of the page with the quests, such as in the language of a game.</summary>
public sealed record QuestsTexts
{
    /// <summary>Gets the line above what is open.</summary>
    [DataValue("The line above what is open.")]
    public required string Open { get; init; }

    /// <summary>Gets the line above what is done.</summary>
    [DataValue("The line above what is done.")]
    public required string Done { get; init; }

    /// <summary>Gets what the page says while there is nothing on it.</summary>
    [DataValue("What the page says while there is nothing on it.")]
    public required string Empty { get; init; }

    /// <summary>Gets the button that leaves the page.</summary>
    [DataValue("The button that leaves the page.")]
    public required string Back { get; init; }
}

/// <summary>Where the things of the page with the quests are, which <see cref="QuestsMenu"/> shows.</summary>
/// <remarks>
/// All places are in the picture of the <see cref="MenuStyle"/>. The page has a heading, the lines of what is open and what is done, and a
/// button. A sentence that is too long for a line takes up to three of them.
/// </remarks>
public sealed record QuestsScreen
{
    /// <summary>Gets the heading.</summary>
    [DataValue("The heading.")]
    public required string Heading { get; init; }

    /// <summary>Gets the top of the heading.</summary>
    [DataValue("The top of the heading.", Minimum = 0, Maximum = 10000)]
    public required float HeadingTop { get; init; }

    /// <summary>Gets the top of the first line.</summary>
    [DataValue("The top of the first line.", Minimum = 0, Maximum = 10000)]
    public required float ListTop { get; init; }

    /// <summary>Gets how many lines show at once.</summary>
    [DataValue("How many lines show at once. A longer list scrolls. With larger text, fewer show.", Minimum = 3, Maximum = 100)]
    public required int VisibleLines { get; init; }

    /// <summary>Gets the distance from one line to the next.</summary>
    [DataValue("The distance from one line to the next, and the height of the button.", Minimum = 1, Maximum = 1000)]
    public required float RowHeight { get; init; }

    /// <summary>Gets the width of a line.</summary>
    [DataValue("The width of a line.", Minimum = 100, Maximum = 10000)]
    public required float RowWidth { get; init; }

    /// <summary>Gets the top of the button.</summary>
    [DataValue("The top of the button at the bottom.", Minimum = 0, Maximum = 10000)]
    public required float ButtonTop { get; init; }

    /// <summary>Gets the color of what is done.</summary>
    [DataValue("The color of what is done.")]
    public required Color DoneColor { get; init; }

    /// <summary>Gets the words of the page.</summary>
    [DataValue("What the page says.")]
    public required QuestsTexts Texts { get; init; }
}
