// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Dragging;

namespace Shvlchck.CardTables;

/// <summary>
/// Follows what the mouse, the keys or a gamepad point at, and lets the mouse drag. A click, a key or a button does not carry anything here: it presses
/// what it points at.
/// </summary>
/// <param name="settings">How dragging feels.</param>
/// <param name="stepSeconds">How long a step is, in seconds.</param>
public sealed class TablePointer(DragSettings settings, float stepSeconds)
{
    private readonly DragAndDrop<TableSpot, TableSpot> drag = new(settings);

    /// <summary>Whether the player went somewhere with the keys, and not the page because something in it changed.</summary>
    private bool isOwnWay;

    /// <summary>Gets what the player points at, also when it cannot be used, or null.</summary>
    public TableSpot? Pointed { get; private set; }

    /// <summary>Gets for how long that has been the same, in seconds.</summary>
    public float PointedSeconds { get; private set; }

    /// <summary>Gets whether the player came to something else with the keys in this step.</summary>
    public bool HasMovedWithKeys { get; private set; }

    /// <summary>Gets whether the keys lead and not the mouse.</summary>
    public bool IsLedByKeys => drag.KeyPlace is not null;

    /// <summary>Gets where the keys are, or null while the mouse leads.</summary>
    public TableSpot? KeySpot => drag.KeyPlace;

    /// <summary>Gets what the mouse holds, or null.</summary>
    public TableSpot? Carried => drag.Carried;

    /// <summary>Gets what the mouse holds and has moved already, or null.</summary>
    public TableSpot? Dragged => drag.FollowsMouse ? drag.Carried : null;

    /// <summary>Lets go of everything.</summary>
    public void Interrupt()
    {
        drag.Interrupt();
    }

    /// <summary>Takes the keys to a spot, because the player went there.</summary>
    /// <param name="spot">The spot.</param>
    public void PointAt(TableSpot spot)
    {
        drag.PointAt(spot);
        isOwnWay = true;
    }

    /// <summary>Takes the keys to a spot because the page changed. So nobody hears it beside the sound of what changed the page.</summary>
    /// <param name="spot">The spot.</param>
    public void LeadTo(TableSpot spot)
    {
        drag.PointAt(spot);
    }

    /// <summary>Begins the time again after which a card is shown large, such as because the player pressed something.</summary>
    public void WaitAgain()
    {
        PointedSeconds = 0f;
    }

    /// <summary>Goes on by one step.</summary>
    /// <param name="input">What the player does.</param>
    /// <param name="page">What can be reached now.</param>
    /// <returns>What was pressed, or what was dragged to another place.</returns>
    public (TableSpot? Pressed, DragResult<TableSpot, TableSpot> Dropped) Step(in TableInput input, TablePage page)
    {
        if (input.WasFocusLost)
        {
            drag.Interrupt();
        }

        DragResult<TableSpot, TableSpot> result = drag.Step(
            new DragInput
            {
                MousePosition = input.MousePosition,
                HasMouseMoved = input.HasMouseMoved,
                ScreenSize = input.ScreenSize,
                IsGrabPressed = input.IsPressed,
                IsGrabReleased = input.IsReleased,
                StepsToNext = input.StepsToNext,
                StepsRight = input.StepsRight,
                StepsUp = input.StepsUp,
                IsChoosePressed = input.IsUsed,
            },
            page);

        isOwnWay |= input.HasSteps;
        TableSpot? pressed = null;

        if (drag.Carried is not null && drag.Kind is DragKind.Clicked or DragKind.Keys)
        {
            pressed = drag.Carried;
            result = default;
            drag.Interrupt();
        }

        Point(input, page);
        return (pressed, result);
    }

    private void Point(in TableInput input, TablePage page)
    {
        TableSpot? before = Pointed;
        Pointed = drag.Carried is not null ? drag.Place
            : drag.KeyPlace is TableSpot keys ? page.Reachable.Contains(keys) ? keys : null
            : input.MousePosition is Vector2 place ? page.FindSpot(place, input.ScreenSize) : null;
        PointedSeconds = Pointed == before ? PointedSeconds + stepSeconds : 0f;
        HasMovedWithKeys = Pointed != before && Pointed is not null && IsLedByKeys && isOwnWay;
        isOwnWay = false;
    }
}
