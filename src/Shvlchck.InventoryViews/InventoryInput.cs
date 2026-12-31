// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Dragging;

namespace Shvlchck.InventoryViews;

/// <summary>What the player does on an <see cref="InventoryPage"/> in one step.</summary>
/// <param name="Drag">Where the mouse is and what the keys do.</param>
/// <param name="Command">What a key asks for, or null. The mouse presses the buttons of the page.</param>
/// <param name="IsUsingAtMouse">Whether another mouse button uses what is below the mouse.</param>
public readonly record struct InventoryInput(DragInput Drag, InventoryCommand? Command = null, bool IsUsingAtMouse = false)
{
    /// <summary>The action in <c>input.json</c> that opens the page and closes it again.</summary>
    public const string Open = "bag";

    private const string Click = "menu-click";
    private const string UseAtMouse = "bag-use-at-mouse";

    /// <summary>
    /// Gets the actions in <c>input.json</c> that only count on this page. The page also uses <c>menu-left</c>, <c>menu-right</c>, <c>menu-up</c>,
    /// <c>menu-down</c>, <c>menu-select</c>, <c>menu-back</c> and <c>menu-click</c>, and <c>bag-use-at-mouse</c> for the other mouse button.
    /// </summary>
    public static IReadOnlyList<(string Action, InventoryCommand Command)> Commands { get; } =
    [
        ("bag-use", InventoryCommand.Use),
        ("bag-send", InventoryCommand.Send),
        ("bag-halve", InventoryCommand.Halve),
        ("bag-sort", InventoryCommand.Sort),
        ("bag-put-down", InventoryCommand.PutDown),
        (Open, InventoryCommand.Close),
    ];

    /// <summary>Reads what the player does. The names of the actions have to be in <c>input.json</c>, each with a key and a button.</summary>
    /// <param name="input">What the engine gives a game in each step.</param>
    /// <returns>What it means on the page.</returns>
    public static InventoryInput Read(InputState input)
    {
        ArgumentNullException.ThrowIfNull(input);
        DragInput drag = new()
        {
            MousePosition = input.MousePosition,
            HasMouseMoved = input.HasMouseMoved,
            ScreenSize = input.ScreenSize,
            IsGrabPressed = input.WasPressed(Click),
            IsGrabReleased = input.WasReleased(Click),
            StepsRight = Count("menu-right") - Count("menu-left"),
            StepsUp = Count("menu-up") - Count("menu-down"),
            IsChoosePressed = input.WasPressed("menu-select"),
            IsBackPressed = input.WasPressed("menu-back"),
        };
        InventoryCommand? command = null;

        // A list is asked by its numbers, because going through it with foreach would make garbage in every step.
        for (int index = 0; index < Commands.Count; index++)
        {
            command = input.WasPressed(Commands[index].Action) ? Commands[index].Command : command;
        }

        return new InventoryInput(drag, command, input.WasPressed(UseAtMouse));

        int Count(string action)
        {
            return input.WasPressed(action) ? 1 : 0;
        }
    }
}
