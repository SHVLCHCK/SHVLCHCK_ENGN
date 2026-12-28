// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Menus;

namespace Shvlchck.Scenes;

/// <summary>How a <see cref="SaidPage"/> looks, for data files. All places and sizes are in the unit of the design size of the box.</summary>
public sealed record SaidPageStyle
{
    /// <summary>Gets the words above the list.</summary>
    [DataValue("The words above the list.")]
    public required string Heading { get; init; }

    /// <summary>Gets the words below the list, which say how to use it.</summary>
    [DataValue("The words below the list, which say how to use it.")]
    public required string Help { get; init; }

    /// <summary>Gets the color over the picture behind the page.</summary>
    [DataValue("The color over the picture behind the page.")]
    public required Color Shade { get; init; }

    /// <summary>Gets where the left side of the list is.</summary>
    [DataValue("Where the left side of the list is.", Minimum = 0, Maximum = 10000)]
    public required float X { get; init; }

    /// <summary>Gets where the top of the heading is.</summary>
    [DataValue("Where the top of the heading is.", Minimum = 0, Maximum = 10000)]
    public required float HeadingTop { get; init; }

    /// <summary>Gets where the top of the help is.</summary>
    [DataValue("Where the top of the help is.", Minimum = 0, Maximum = 10000)]
    public required float HelpTop { get; init; }

    /// <summary>Gets where the top of the list is.</summary>
    [DataValue("Where the top of the list is.", Minimum = 0, Maximum = 10000)]
    public required float ListTop { get; init; }

    /// <summary>Gets the width of the list.</summary>
    [DataValue("The width of the list.", Minimum = 50, Maximum = 10000)]
    public required float Width { get; init; }

    /// <summary>Gets how many lines of text each thing that was said has room for, below the name.</summary>
    [DataValue("How many lines of text each thing that was said has room for, below the name.", Minimum = 1, Maximum = 10)]
    public required int TextLines { get; init; }

    /// <summary>Gets how the heading looks.</summary>
    [DataValue("How the heading looks.")]
    public required TextStyle HeadingText { get; init; }

    /// <summary>Gets how the help looks.</summary>
    [DataValue("How the help looks.")]
    public required TextStyle HelpText { get; init; }

    /// <summary>Gets how the names and the words look. Names have the colors of the cast.</summary>
    [DataValue("How the names and the words look. Names have the colors of the cast.")]
    public required TextStyle Words { get; init; }

    /// <summary>Gets the color of what the player chose.</summary>
    [DataValue("The color of what the player chose.")]
    public required Color AnswerColor { get; init; }

    /// <summary>Gets the list itself. The name of its text style is not used.</summary>
    [DataValue("The list itself. The name of its text style is not used.")]
    public required ScrollingListStyle List { get; init; }
}
