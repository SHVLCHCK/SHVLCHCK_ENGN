// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Panels;

/// <summary>The fonts, sizes and colors of a program's controls. It is the contents of the file <c>panels.json</c>.</summary>
/// <remarks>All sizes are for a screen that is set to 100 percent. The controls grow with the setting of the system.</remarks>
public sealed record PanelStyle
{
    /// <summary>The usual name of the file in the program's data folder.</summary>
    public const string FileName = "panels.json";

    /// <summary>Gets the format of the file, for <c>GameData.Read</c>.</summary>
    public static DataFormat<PanelStyle> Format { get; } = new(
        "panels", version: 1, "The fonts, sizes and colors of the controls of a program.", PanelsJson.Default.PanelStyle);

    /// <summary>Gets the fonts.</summary>
    [DataValue("The fonts.")]
    public required PanelFontNames Fonts { get; init; }

    /// <summary>Gets the sizes.</summary>
    [DataValue("The sizes, in pixels of a screen that is set to 100 percent.")]
    public required PanelSizes Sizes { get; init; }

    /// <summary>Gets the colors.</summary>
    [DataValue("The colors.")]
    public required PanelColors Colors { get; init; }
}

/// <summary>The fonts of a program's controls. Both are TrueType files, so that their letters are sharp in every size.</summary>
public sealed record PanelFontNames
{
    /// <summary>Gets the name of the font for nearly everything.</summary>
    [DataValue("The font for nearly everything.", FileExtension = ".ttf")]
    public required string Normal { get; init; }

    /// <summary>Gets the name of the font for headings and for what is on.</summary>
    [DataValue("The font for headings.", FileExtension = ".ttf")]
    public required string Bold { get; init; }
}

/// <summary>The sizes of a program's controls, in pixels of a screen that is set to 100 percent.</summary>
public sealed record PanelSizes
{
    /// <summary>Gets the height of a line of text.</summary>
    [DataValue("The height of a line of text. The letters are smaller.", Minimum = 8, Maximum = 100)]
    public required float TextHeight { get; init; }

    /// <summary>Gets the height of a line in a heading.</summary>
    [DataValue("The height of a line in a heading.", Minimum = 8, Maximum = 100)]
    public required float HeadingHeight { get; init; }

    /// <summary>Gets the height of buttons, fields and all other controls with one line.</summary>
    [DataValue("The height of buttons, fields and all other controls with one line.", Minimum = 10, Maximum = 200)]
    public required float ControlHeight { get; init; }

    /// <summary>Gets the space between the side of a control and its text.</summary>
    [DataValue("The space between the side of a control and its text.", Minimum = 0, Maximum = 100)]
    public required float ControlPadding { get; init; }

    /// <summary>Gets the space between two controls.</summary>
    [DataValue("The space between two controls.", Minimum = 0, Maximum = 100)]
    public required float Spacing { get; init; }

    /// <summary>Gets the space between the side of an area and what is in it.</summary>
    [DataValue("The space between the side of an area and what is in it.", Minimum = 0, Maximum = 100)]
    public required float AreaPadding { get; init; }

    /// <summary>Gets how round the corners are.</summary>
    [DataValue("How round the corners are. 0 makes them square.", Minimum = 0, Maximum = 50)]
    public required float CornerRadius { get; init; }

    /// <summary>Gets how thick the line around a control is.</summary>
    [DataValue("How thick the line around a control is.", Minimum = 0, Maximum = 10)]
    public required float LineWidth { get; init; }

    /// <summary>Gets how thick the line around the control is that the keyboard steers.</summary>
    [DataValue("How thick the line around the control is that the keyboard steers.", Minimum = 1, Maximum = 10)]
    public required float FocusWidth { get; init; }

    /// <summary>Gets how wide the border between two areas is for the mouse. The line on it is thinner.</summary>
    [DataValue("How wide the border between two areas is for the mouse. The line on it is thinner.", Minimum = 2, Maximum = 50)]
    public required float BorderWidth { get; init; }

    /// <summary>Gets the width of the bar that shows how far an area is scrolled.</summary>
    [DataValue("The width of the bar that shows how far an area is scrolled.", Minimum = 2, Maximum = 50)]
    public required float ScrollBarWidth { get; init; }

    /// <summary>Gets which part of a line the name of a slider or field takes.</summary>
    [DataValue("Which part of a line the name of a slider or field takes, from 0.1 to 0.8.", Minimum = 0.1, Maximum = 0.8)]
    public required float NamePart { get; init; }

    /// <summary>Gets the width of the number beside a slider.</summary>
    [DataValue("The width of the number beside a slider.", Minimum = 10, Maximum = 500)]
    public required float NumberWidth { get; init; }

    /// <summary>Gets the widest that a question or a hint can be.</summary>
    [DataValue("The widest that a question or a hint can be.", Minimum = 50, Maximum = 2000)]
    public required float QuestionWidth { get; init; }
}

/// <summary>The colors of a program's controls.</summary>
public sealed record PanelColors
{
    /// <summary>Gets what is behind everything.</summary>
    [DataValue("What is behind everything.")]
    public required Color Background { get; init; }

    /// <summary>Gets the color of lists that open and of questions.</summary>
    [DataValue("The lists that open, the questions and the hints.")]
    public required Color Popup { get; init; }

    /// <summary>Gets what covers the program while it asks something.</summary>
    [DataValue("What covers the program while it asks something.")]
    public required Color Shade { get; init; }

    /// <summary>Gets the lines around controls and between areas.</summary>
    [DataValue("The lines around controls and between areas.")]
    public required Color Line { get; init; }

    /// <summary>Gets the color of texts.</summary>
    [DataValue("The texts.")]
    public required Color Text { get; init; }

    /// <summary>Gets the color of texts that matter less.</summary>
    [DataValue("The texts that matter less, such as notes and the example in an empty field.")]
    public required Color FaintText { get; init; }

    /// <summary>Gets the color of buttons.</summary>
    [DataValue("The buttons.")]
    public required Color Button { get; init; }

    /// <summary>Gets the color of fields and lists.</summary>
    [DataValue("The fields and the lists.")]
    public required Color Field { get; init; }

    /// <summary>Gets the color of a control under the mouse.</summary>
    [DataValue("A control under the mouse, and the empty part of sliders.")]
    public required Color Hovered { get; init; }

    /// <summary>Gets the color of a control while it is pressed.</summary>
    [DataValue("A control while it is pressed.")]
    public required Color Pressed { get; init; }

    /// <summary>Gets the color of what is on, chosen or full.</summary>
    [DataValue("What is on, chosen or full.")]
    public required Color On { get; init; }

    /// <summary>Gets the color of texts on what is on.</summary>
    [DataValue("The texts on what is on, chosen or full.")]
    public required Color OnText { get; init; }

    /// <summary>Gets the line around the control that the keyboard steers.</summary>
    [DataValue("The line around the control that the keyboard steers.")]
    public required Color Focus { get; init; }

    /// <summary>Gets what is behind marked text.</summary>
    [DataValue("What is behind marked text.")]
    public required Color Marked { get; init; }

    /// <summary>Gets how much of a control can be seen that cannot be used at the moment, from 0 to 1.</summary>
    [DataValue("How much of a control can be seen that cannot be used at the moment, from 0 to 1.", Minimum = 0, Maximum = 1)]
    public required float DisabledStrength { get; init; }
}
