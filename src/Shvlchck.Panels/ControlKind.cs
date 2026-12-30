// 261230_code
// 261230_documentation
using Shvlchck.Graphics;

namespace Shvlchck.Panels;

/// <summary>What a control is, which says how the mouse and the keyboard treat it.</summary>
internal enum ControlKind
{
    Button,
    ToggleButton,
    CheckBox,
    Tabs,
    Slider,
    Field,
    List,
    Choice,
    Color,
    Border,
    Own,

    /// <summary>The bar of something that scrolls. The Tab key does not go to it, because the keyboard scrolls in other ways.</summary>
    ScrollBar,
}

/// <summary>What the player does with a control in this step.</summary>
/// <param name="Id">The number of the control.</param>
/// <param name="Area">Where it is.</param>
/// <param name="IsHovered">Whether the mouse is over it, and holds nothing else.</param>
/// <param name="WasPressed">Whether the mouse button went down on it.</param>
/// <param name="IsHeld">Whether the mouse button is held since then.</param>
/// <param name="WasClicked">Whether the mouse button was let go on it.</param>
/// <param name="WasDoubleClicked">Whether the press was the second one of two quick ones.</param>
/// <param name="HasFocus">Whether the keyboard steers it.</param>
/// <param name="IsDisabledUnderMouse">Whether the mouse is over it while it cannot be used, so that its hint can still say why.</param>
internal readonly record struct Touch(
    uint Id,
    ScreenArea Area,
    bool IsHovered,
    bool WasPressed,
    bool IsHeld,
    bool WasClicked,
    bool WasDoubleClicked,
    bool HasFocus,
    bool IsDisabledUnderMouse);

/// <summary>A control that is on the screen in this step.</summary>
internal readonly record struct ShownControl(
    uint Id, string Name, ControlKind Kind, ScreenArea Area, ScreenArea Visible, int Layer, uint Region);

/// <summary>A list, a color choice or a question that covers other controls.</summary>
internal sealed class OpenPopup(uint id, bool isQuestion)
{
    public uint Id { get; } = id;

    /// <summary>A question stays until it is answered. Everything else closes with a click beside it.</summary>
    public bool IsQuestion { get; } = isQuestion;

    /// <summary>What had the keyboard before, and gets it back.</summary>
    public uint FocusBefore { get; init; }

    public ScreenArea Area { get; set; }

    /// <summary>The last step in which the program had it on the screen.</summary>
    public long LastStep { get; set; }
}
