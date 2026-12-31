// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Dragging;
using Shvlchck.Games.ActionRoguelite.Files;

namespace Shvlchck.Games.ActionRoguelite.Bag;

/// <summary>What the player does on the page with the bag in one step.</summary>
/// <param name="Drag">Where the mouse is and what the keys do.</param>
/// <param name="Command">What a key asks for, or null. The mouse presses the buttons of the page.</param>
/// <param name="IsUsingAtMouse">Whether the other mouse button uses what is below the mouse.</param>
internal readonly record struct BagInput(DragInput Drag, BagCommand? Command = null, bool IsUsingAtMouse = false)
{
    private const string Click = "menu-click";

    /// <summary>The action in <c>input.json</c> that opens and closes the page.</summary>
    public const string Open = "bag";

    /// <summary>The actions in <c>input.json</c> that only count on this page.</summary>
    public static IReadOnlyList<(string Action, BagCommand Command)> Commands { get; } =
    [
        ("bag-use", BagCommand.Use),
        ("bag-send", BagCommand.Send),
        ("bag-halve", BagCommand.Halve),
        ("bag-sort", BagCommand.Sort),
        ("bag-put-down", BagCommand.PutDown),
        (Open, BagCommand.Close),
    ];

    /// <summary>Reads what the player does.</summary>
    public static BagInput Read(InputState input)
    {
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
        BagCommand? command = null;

        foreach ((string action, BagCommand wanted) in Commands)
        {
            command = input.WasPressed(action) ? wanted : command;
        }

        return new BagInput(drag, command, input.WasPressed("bag-use-at-mouse"));

        int Count(string action)
        {
            return input.WasPressed(action) ? 1 : 0;
        }
    }
}
