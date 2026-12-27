// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Conversations;

/// <summary>What the player does in a conversation in one step.</summary>
/// <param name="IsGoOnPressed">Whether the button went down that shows the whole text, reads on and chooses.</param>
/// <param name="IsUpPressed">Whether the player goes to the choice above.</param>
/// <param name="IsDownPressed">Whether the player goes to the choice below.</param>
public readonly record struct ConversationInput(bool IsGoOnPressed, bool IsUpPressed = false, bool IsDownPressed = false)
{
    /// <summary>
    /// Gets whether the mouse button went down in this step. A click on a choice chooses it, and while there are no choices a click
    /// anywhere does what <see cref="IsGoOnPressed"/> does. A game with buttons of its own on the screen leaves this false for a click
    /// on one of them.
    /// </summary>
    public bool IsClickPressed { get; init; }

    /// <summary>Gets whether the mouse moved since the step before. A mouse that rests does not take the selection from the keys.</summary>
    public bool HasMouseMoved { get; init; }

    /// <summary>Gets where the mouse is in pixels from the top left corner, or null when the mouse is not used.</summary>
    public Vector2? Pointer { get; init; }

    /// <summary>Gets the size of the picture that <see cref="Pointer"/> is on.</summary>
    public ScreenSize ScreenSize { get; init; }
}
