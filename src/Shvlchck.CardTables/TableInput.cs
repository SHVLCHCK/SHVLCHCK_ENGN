// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.CardTables;

/// <summary>What the player does at a table in one step. A game with other keys, and a test, can fill it in without <see cref="Read"/>.</summary>
public readonly record struct TableInput
{
    /// <summary>Gets where the mouse is in pixels from the top left corner, or null when it was never over the window.</summary>
    public Vector2? MousePosition { get; init; }

    /// <summary>Gets whether the mouse moved since the step before.</summary>
    public bool HasMouseMoved { get; init; }

    /// <summary>Gets the size of the picture that the mouse is on.</summary>
    public ScreenSize ScreenSize { get; init; }

    /// <summary>Gets whether the window lost the focus, which lets go of everything.</summary>
    public bool WasFocusLost { get; init; }

    /// <summary>Gets whether the mouse button went down.</summary>
    public bool IsPressed { get; init; }

    /// <summary>Gets whether the mouse button was let go.</summary>
    public bool IsReleased { get; init; }

    /// <summary>Gets whether a key or a button presses what the player points at.</summary>
    public bool IsUsed { get; init; }

    /// <summary>Gets whether a key or a button presses the most important button of the turn, wherever the player points.</summary>
    public bool IsMainPressed { get; init; }

    /// <summary>Gets whether the player goes back, such as from choosing a target.</summary>
    public bool IsBackPressed { get; init; }

    /// <summary>Gets 1 to go to the next thing of all, -1 to go to the one before, and otherwise 0.</summary>
    public int StepsToNext { get; init; }

    /// <summary>Gets 1 to go to the right, -1 to go to the left, and otherwise 0.</summary>
    public int StepsRight { get; init; }

    /// <summary>Gets 1 to go up, -1 to go down, and otherwise 0.</summary>
    public int StepsUp { get; init; }

    internal bool HasSteps => StepsToNext != 0 || StepsRight != 0 || StepsUp != 0;

    /// <summary>Gets whether the player wants to go on without waiting for what is still shown.</summary>
    internal bool IsAnythingPressed => IsPressed || IsUsed || IsMainPressed || IsBackPressed;

    /// <summary>Reads what the player does.</summary>
    /// <param name="input">
    /// The input of this step. The game's <c>input.json</c> needs the actions press, use, main-button, go-back, next-page, previous-page, move-up,
    /// move-down, move-left and move-right.
    /// </param>
    /// <returns>What it means for a table.</returns>
    /// <exception cref="ShvlchckException">Thrown when one of the actions is missing.</exception>
    public static TableInput Read(InputState input)
    {
        ArgumentNullException.ThrowIfNull(input);
        return new TableInput
        {
            MousePosition = input.MousePosition,
            HasMouseMoved = input.HasMouseMoved,
            ScreenSize = input.ScreenSize,
            WasFocusLost = input.WasFocusLost,
            IsPressed = input.WasPressed("press"),
            IsReleased = input.WasReleased("press"),
            IsUsed = input.WasPressed("use"),
            IsMainPressed = input.WasPressed("main-button"),
            IsBackPressed = input.WasPressed("go-back"),
            StepsToNext = Count(input, "next-page", "previous-page"),
            StepsRight = Count(input, "move-right", "move-left"),
            StepsUp = Count(input, "move-up", "move-down"),
        };
    }

    private static int Count(InputState input, string forward, string back)
    {
        return (input.WasPressed(forward) ? 1 : 0) - (input.WasPressed(back) ? 1 : 0);
    }
}
