// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Dragging;

/// <summary>What the player does in one step, for <see cref="DragAndDrop{TThing, TPlace}.Step"/>. Leave out what a game does not offer.</summary>
public readonly record struct DragInput
{
    /// <summary>Gets where the mouse is, from <see cref="InputState.MousePosition"/>, or null when it has not been over the window yet.</summary>
    public Vector2? MousePosition { get; init; }

    /// <summary>Gets whether the mouse moved, from <see cref="InputState.HasMouseMoved"/>. Then the mouse leads until a key is pressed.</summary>
    public bool HasMouseMoved { get; init; }

    /// <summary>Gets the size of the picture that the mouse is on, from <see cref="InputState.ScreenSize"/>. A mouse always needs it.</summary>
    public ScreenSize ScreenSize { get; init; }

    /// <summary>Gets whether the mouse button that drags went down in this step. Leave it false while the mouse is over a button of the game.</summary>
    public bool IsGrabPressed { get; init; }

    /// <summary>Gets whether that mouse button was let go in this step.</summary>
    public bool IsGrabReleased { get; init; }

    /// <summary>Gets 1 when a key goes to the next thing or place, -1 when it goes to the one before, and otherwise 0.</summary>
    public int StepsToNext { get; init; }

    /// <summary>
    /// Gets 1 when a key goes to the right, -1 when it goes to the left, and otherwise 0. The game has to be an
    /// <see cref="IDragMap{TThing, TPlace}"/> for it, and <see cref="ScreenSize"/> has to be set.
    /// </summary>
    public int StepsRight { get; init; }

    /// <summary>Gets 1 when a key goes up, -1 when it goes down, and otherwise 0. It needs the same as <see cref="StepsRight"/>.</summary>
    public int StepsUp { get; init; }

    /// <summary>Gets whether a key picks up or drops in this step.</summary>
    public bool IsChoosePressed { get; init; }

    /// <summary>Gets whether a key or another mouse button puts the carried thing back in this step.</summary>
    public bool IsBackPressed { get; init; }

    /// <summary>True when the mouse is over the picture. While a button is held, it can also be outside.</summary>
    internal bool IsMouseInside => MousePosition is Vector2 mouse
        && mouse.X >= 0f && mouse.Y >= 0f && mouse.X < ScreenSize.Width && mouse.Y < ScreenSize.Height;

    /// <summary>True when a key goes up, down, left or right.</summary>
    internal bool HasDirection => StepsRight != 0 || StepsUp != 0;

    /// <summary>True when a key does anything but going back.</summary>
    internal bool HasKeys => StepsToNext != 0 || IsChoosePressed || HasDirection;

    /// <summary>Finds mistakes of the game that would otherwise only look as if dragging did nothing.</summary>
    internal void ThrowIfWrong()
    {
        if (MousePosition is not null && (ScreenSize.Width <= 0 || ScreenSize.Height <= 0))
        {
            throw new ArgumentException(
                $"{nameof(ScreenSize)} is {ScreenSize.Width} by {ScreenSize.Height}. Set it to input.ScreenSize together with {nameof(MousePosition)}.",
                nameof(ScreenSize));
        }

        ThrowIfNoStep(StepsToNext, nameof(StepsToNext));
        ThrowIfNoStep(StepsRight, nameof(StepsRight));
        ThrowIfNoStep(StepsUp, nameof(StepsUp));

        if (HasDirection && (ScreenSize.Width <= 0 || ScreenSize.Height <= 0))
        {
            throw new ArgumentException(
                $"{nameof(ScreenSize)} is {ScreenSize.Width} by {ScreenSize.Height}. Set it to input.ScreenSize together with {nameof(StepsRight)} and {nameof(StepsUp)}.",
                nameof(ScreenSize));
        }
    }

    private static void ThrowIfNoStep(int steps, string name)
    {
        if (steps is < -1 or > 1)
        {
            throw new ArgumentException($"{name} is {steps}, but it must be 1, -1 or 0.", name);
        }
    }
}
