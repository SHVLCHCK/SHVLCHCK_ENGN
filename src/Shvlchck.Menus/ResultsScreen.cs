// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Menus;

/// <summary>What the page with results says, for data files. It is a part of a <see cref="ResultsScreen"/>.</summary>
public sealed record ResultsTexts
{
    /// <summary>Gets how the place of a result is written.</summary>
    [DataValue("The place of a result, where {place} is the number.")]
    public required string Place { get; init; }

    /// <summary>Gets what an empty list says.</summary>
    [DataValue("What a list says as long as it is empty.")]
    public required string Empty { get; init; }

    /// <summary>Gets the text of the button that leaves the page with all lists.</summary>
    [DataValue("The button that leaves the page with all lists.")]
    public required string Back { get; init; }

    /// <summary>Gets the text of the button that goes on after a game.</summary>
    [DataValue("The button that goes on after a game.")]
    public required string GoOn { get; init; }

    /// <summary>Gets what the page says after a game that is the best one.</summary>
    [DataValue("What the page says after a game that is the best one so far.")]
    public required string NewBest { get; init; }

    /// <summary>Gets what the page says after a game with another place in the list.</summary>
    [DataValue("What the page says after a game that came into the list, where {place} is its place.")]
    public required string NewPlace { get; init; }

    /// <summary>Gets what the page says after a game that is not in the list.</summary>
    [DataValue("What the page says after a game that was not good enough for the list. {value} is its result.")]
    public required string NoPlace { get; init; }
}

/// <summary>
/// The page with the best results, for data files. Put it into the menu file of the game and give it to a <see cref="ResultsMenu"/>.
/// </summary>
/// <remarks>Its texts, colors and margins come from the <see cref="MenuStyle"/>.</remarks>
public sealed record ResultsScreen
{
    /// <summary>Gets the heading.</summary>
    [DataValue("The heading.")]
    public required string Heading { get; init; }

    /// <summary>Gets the top of the heading.</summary>
    [DataValue("The top of the heading.", Minimum = 0, Maximum = 10000)]
    public required float HeadingTop { get; init; }

    /// <summary>Gets the top of the line with the name of the list.</summary>
    [DataValue("The top of the line with the name of the list. When there are several lists, it has an arrow at each end.", Minimum = 0, Maximum = 10000)]
    public required float NameTop { get; init; }

    /// <summary>Gets the top of the results.</summary>
    [DataValue("The top of the first result.", Minimum = 0, Maximum = 10000)]
    public required float ListTop { get; init; }

    /// <summary>Gets how many results show at once.</summary>
    [DataValue("How many results show at once. A longer list scrolls. With larger text, fewer show.", Minimum = 1, Maximum = 100)]
    public required int VisibleLines { get; init; }

    /// <summary>Gets the distance from one line to the next.</summary>
    [DataValue("The distance from one line to the next, and the height of the button.", Minimum = 1, Maximum = 1000)]
    public required float RowHeight { get; init; }

    /// <summary>Gets the width of a line.</summary>
    [DataValue("The width of a line.", Minimum = 1, Maximum = 10000)]
    public required float RowWidth { get; init; }

    /// <summary>Gets how much of a line the place has.</summary>
    [DataValue("The width of the place at the left of a line.", Minimum = 1, Maximum = 10000)]
    public required float PlaceWidth { get; init; }

    /// <summary>Gets the top of what the page says after a game.</summary>
    [DataValue("The top of what the page says after a game.", Minimum = 0, Maximum = 10000)]
    public required float MessageTop { get; init; }

    /// <summary>Gets the top of the button.</summary>
    [DataValue("The top of the button at the bottom.", Minimum = 0, Maximum = 10000)]
    public required float ButtonTop { get; init; }

    /// <summary>Gets the color of the result of the game that was just played.</summary>
    [DataValue("The color of the result of the game that was just played.")]
    public required Color NewColor { get; init; }

    /// <summary>Gets what the page says.</summary>
    [DataValue("What the page says.")]
    public required ResultsTexts Texts { get; init; }
}
