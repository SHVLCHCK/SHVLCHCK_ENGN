// 261228_code
// 261228_documentation
using Shvlchck.Graphics;

namespace Shvlchck.Panels;

/// <summary>What the player does with a control that the program draws itself, from <see cref="ToolScreen.AddOwnControl"/>.</summary>
/// <param name="Area">Where it is, in pixels.</param>
/// <param name="IsHovered">Whether the mouse is over it.</param>
/// <param name="IsHeld">Whether the mouse button went down on it and is still held, also when the mouse left it.</param>
/// <param name="HasFocus">Whether the keyboard steers it.</param>
/// <param name="WasClicked">Whether it was clicked in this step, or chosen with Enter or the space bar.</param>
/// <param name="WasDoubleClicked">Whether this was the second click of two quick ones.</param>
public readonly record struct OwnControl(
    ScreenArea Area, bool IsHovered, bool IsHeld, bool HasFocus, bool WasClicked, bool WasDoubleClicked);
