// 261229_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Menus;

/// <summary>An action whose keys and buttons a player can change, for data files.</summary>
public sealed record ChangeableAction
{
    /// <summary>Gets the name of the action in <c>input.json</c>.</summary>
    [DataValue(
        "The name of the action in input.json, such as \"jump\". Those that start with \"menu-\" cannot be here, because nobody could use "
            + "the menus without them.")]
    public required string Action { get; init; }

    /// <summary>Gets what players read.</summary>
    [DataValue("What players read, such as \"Jump\".")]
    public required string Text { get; init; }
}

/// <summary>The page on which players choose their keys and buttons, for data files. Colors and text sizes come from the <see cref="MenuStyle"/>.</summary>
/// <remarks>Give it to a <see cref="ControlsKeeper"/> and a <see cref="ControlsMenu"/>.</remarks>
public sealed record ControlsScreen
{
    /// <summary>Gets the large text.</summary>
    [DataValue("The large text.")]
    public required string Heading { get; init; }

    /// <summary>Gets where the top of the heading is.</summary>
    [DataValue("Where the top of the heading is.", Minimum = 0, Maximum = 10000)]
    public required float HeadingTop { get; init; }

    /// <summary>Gets the actions that can be changed.</summary>
    [DataValue("The actions that can be changed, from top to bottom. All others stay as they are in input.json.")]
    public required IReadOnlyList<ChangeableAction> Actions { get; init; }

    /// <summary>Gets where the top of the first line is.</summary>
    [DataValue("Where the top of the first line is. The names of the devices are above it.", Minimum = 0, Maximum = 10000)]
    public required float ListTop { get; init; }

    /// <summary>Gets how many lines show at once.</summary>
    [DataValue(
        "How many lines show at once. There is one for each action, and two more to reset everything and to go back. When there are more, "
            + "the list scrolls.",
        Minimum = 1,
        Maximum = 100)]
    public required int VisibleLines { get; init; }

    /// <summary>Gets the height of a line.</summary>
    [DataValue("The height of a line.", Minimum = 1, Maximum = 1000)]
    public required float RowHeight { get; init; }

    /// <summary>Gets the width of a line.</summary>
    [DataValue("The width of a line. The three devices share what the name and the reset button leave.", Minimum = 10, Maximum = 10000)]
    public required float RowWidth { get; init; }

    /// <summary>Gets the width for the name of an action.</summary>
    [DataValue("The width for the name of an action, at the left end of a line.", Minimum = 1, Maximum = 10000)]
    public required float NameWidth { get; init; }

    /// <summary>Gets the width for the button that resets one action.</summary>
    [DataValue("The width for the button that resets one action, at the right end of a line.", Minimum = 1, Maximum = 10000)]
    public required float ResetWidth { get; init; }

    /// <summary>Gets where the top of the message is.</summary>
    [DataValue("Where the top of the message is, such as the one that asks for a key.", Minimum = 0, Maximum = 10000)]
    public required float MessageTop { get; init; }

    /// <summary>Gets the color for something that the player should notice.</summary>
    [DataValue("The color of a key or button that does two things, and of the message about it.")]
    public required Color WarningColor { get; init; }

    /// <summary>Gets the texts.</summary>
    [DataValue("The texts.")]
    public required ControlsTexts Texts { get; init; }
}

/// <summary>What the page for keys and buttons says, for data files. It is a part of a <see cref="ControlsScreen"/>.</summary>
/// <remarks>The names of the keys and buttons themselves come from the engine and are in English.</remarks>
public sealed record ControlsTexts
{
    /// <summary>Gets the title of the first column.</summary>
    [DataValue("The title above the keys.")]
    public required string Keyboard { get; init; }

    /// <summary>Gets the title of the second column.</summary>
    [DataValue("The title above the mouse buttons.")]
    public required string Mouse { get; init; }

    /// <summary>Gets the title of the third column.</summary>
    [DataValue("The title above the buttons of the gamepad.")]
    public required string Gamepad { get; init; }

    /// <summary>Gets the text of the button that resets one action.</summary>
    [DataValue("The button that resets one action. It shows only where something was changed.")]
    public required string Reset { get; init; }

    /// <summary>Gets the text of the line that resets everything.</summary>
    [DataValue("The line that resets all actions.")]
    public required string ResetAll { get; init; }

    /// <summary>Gets the text of the line that leaves the page.</summary>
    [DataValue("The line that leaves the page.")]
    public required string Back { get; init; }

    /// <summary>Gets the message that asks for a key or button.</summary>
    [DataValue(
        "The message that asks for a key or button. {action} becomes the text of the action, and {seconds} the time that is left. Say that "
            + "Escape leaves everything as it is.")]
    public required string Press { get; init; }

    /// <summary>Gets the message about a key that also does something else on the page.</summary>
    [DataValue("The message when a key or button does two things. {control} becomes its name, and {action} the text of the other action.")]
    public required string UsedTwice { get; init; }

    /// <summary>Gets the message about a key that also does something that is not on the page.</summary>
    [DataValue("The same for another action that is not on the page. {control} becomes the name of the key or button.")]
    public required string UsedElsewhere { get; init; }

    /// <summary>Gets the message about a key that the menus need.</summary>
    [DataValue(
        "The message when a key or button cannot pause the game, because it moves or chooses in menus. {control} becomes its name. The "
            + "page then waits for another one.")]
    public required string NeededInMenus { get; init; }
}
