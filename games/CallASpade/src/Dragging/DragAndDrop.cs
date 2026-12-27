// 261227_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Games.CallASpade.Dragging;

/// <summary>How something is carried.</summary>
internal enum CarryKind
{
    /// <summary>Nothing is carried.</summary>
    None,

    /// <summary>With the mouse button down.</summary>
    Held,

    /// <summary>It was clicked, and the next click says where it goes.</summary>
    Clicked,

    /// <summary>With the keys or a gamepad.</summary>
    Keys,
}

/// <summary>
/// Lets the player carry things to places: by dragging with the mouse, by clicking one after the other, or with keys and a gamepad.
/// Whatever was used last leads.
/// </summary>
/// <remarks>
/// It does not know what the things are, where they are drawn or what a place does with them. It asks an
/// <see cref="IDragTable{TThing, TPlace}"/>, and says how each way ended.
/// </remarks>
internal sealed class DragAndDrop<TThing, TPlace>(DragSettings settings)
    where TThing : struct, IEquatable<TThing>
    where TPlace : struct, IEquatable<TPlace>
{
    private bool isLedByMouse = true;
    private bool wasClickedBefore;
    private int keyIndex;

    /// <summary>What the next press would pick up, or null. While something is carried, it is null.</summary>
    public TThing? Pointed { get; private set; }

    /// <summary>What is carried, or null.</summary>
    public TThing? Carried { get; private set; }

    public CarryKind Kind { get; private set; }

    /// <summary>The place where the carried thing would go now, or null.</summary>
    public TPlace? Place { get; private set; }

    /// <summary>True when <see cref="Place"/> accepts what is carried.</summary>
    public bool IsAccepted { get; private set; }

    /// <summary>True when the mouse has moved so far with its button down that this is no click. Then the thing follows the mouse.</summary>
    public bool FollowsMouse { get; private set; }

    /// <summary>Where the mouse picked the thing up, in pixels.</summary>
    public Vector2 GrabbedAt { get; private set; }

    /// <summary>Plays one step.</summary>
    /// <returns>How something ended in this step.</returns>
    public DragResult<TThing, TPlace> Step(in DragInput input, IDragTable<TThing, TPlace> table)
    {
        if (Carried is not TThing thing)
        {
            Point(input, table);
            return default;
        }

        if (input.IsBackPressed || !table.Things.Contains(thing))
        {
            return End(DragEnd.TakenBack);
        }

        return Kind switch
        {
            CarryKind.Held => CarryHeld(input, table, thing),
            CarryKind.Clicked => CarryClicked(input, table, thing),
            _ => CarryWithKeys(input, table, thing),
        };
    }

    /// <summary>Puts back what is carried, because the game does not go on. Call it instead of <see cref="Step"/>.</summary>
    /// <remarks>A button that is let go in the same step then drops nothing.</remarks>
    public DragResult<TThing, TPlace> Interrupt()
    {
        return Carried is null ? default : End(DragEnd.Interrupted);
    }

    private static TPlace? FindAccepted(IDragTable<TThing, TPlace> table, TThing thing, TPlace? start, int steps)
    {
        IReadOnlyList<TPlace> places = table.Places;
        int index = start is TPlace place ? IndexOf(places, place) : steps > 0 ? -1 : places.Count;

        for (int count = 0; count < places.Count; count++)
        {
            index = Wrap(index + steps, places.Count);

            if (table.CanDrop(thing, places[index]))
            {
                return places[index];
            }
        }

        return null;
    }

    private static int IndexOf<T>(IReadOnlyList<T> items, T item)
        where T : struct, IEquatable<T>
    {
        for (int index = 0; index < items.Count; index++)
        {
            if (items[index].Equals(item))
            {
                return index;
            }
        }

        return -1;
    }

    private static int Wrap(int index, int count)
    {
        return ((index % count) + count) % count;
    }

    private void Point(in DragInput input, IDragTable<TThing, TPlace> table)
    {
        if (input is { IsGrabPressed: true, IsMouseInside: true, Mouse: Vector2 mouse })
        {
            isLedByMouse = true;
            Pointed = table.FindThing(mouse, input.ScreenSize);

            if (Pointed is TThing grabbed)
            {
                PickUpWithMouse(grabbed, mouse);
            }

            return;
        }

        if (input.Steps != 0 || input.IsChoosePressed)
        {
            PointWithKeys(input, table);
            return;
        }

        isLedByMouse |= input.HasMouseMoved;
        Pointed = isLedByMouse
            ? input is { IsMouseInside: true, Mouse: Vector2 place } ? table.FindThing(place, input.ScreenSize) : null
            : GetThingOfKeys(table);
    }

    /// <summary>The first key only shows where the keys are, when nothing was pointed at.</summary>
    private void PointWithKeys(in DragInput input, IDragTable<TThing, TPlace> table)
    {
        if (table.Things.Count == 0)
        {
            Pointed = null;
            return;
        }

        isLedByMouse = false;

        if (Pointed is TThing pointed && IndexOf(table.Things, pointed) is int index and >= 0)
        {
            keyIndex = Wrap(index + input.Steps, table.Things.Count);

            if (input.IsChoosePressed)
            {
                PickUp(table.Things[keyIndex], CarryKind.Keys);
                Place = FindAccepted(table, table.Things[keyIndex], start: null, steps: 1);
                IsAccepted = Place is not null;
                return;
            }
        }

        Pointed = GetThingOfKeys(table);
    }

    private TThing? GetThingOfKeys(IDragTable<TThing, TPlace> table)
    {
        return table.Things.Count == 0 ? null : table.Things[Math.Min(keyIndex, table.Things.Count - 1)];
    }

    private void PickUp(TThing thing, CarryKind kind)
    {
        wasClickedBefore = Kind == CarryKind.Clicked && Carried is TThing carried && carried.Equals(thing);
        Carried = thing;
        Kind = kind;
        Pointed = null;
        Place = null;
        IsAccepted = false;
        FollowsMouse = false;
    }

    private void PickUpWithMouse(TThing thing, Vector2 mouse)
    {
        PickUp(thing, CarryKind.Held);
        GrabbedAt = mouse;
    }

    private DragResult<TThing, TPlace> CarryHeld(in DragInput input, IDragTable<TThing, TPlace> table, TThing thing)
    {
        if (input is not { IsMouseInside: true, Mouse: Vector2 mouse })
        {
            return End(DragEnd.LeftWindow);
        }

        FollowsMouse |= Vector2.Distance(mouse, GrabbedAt) > settings.ClickDistance * input.ScreenSize.Height;

        if (FollowsMouse)
        {
            LookBelowMouse(input, table, thing, mouse);
        }

        if (!input.IsGrabReleased)
        {
            return default;
        }

        if (FollowsMouse)
        {
            return LetGo();
        }

        if (wasClickedBefore)
        {
            return End(DragEnd.TakenBack);
        }

        Kind = CarryKind.Clicked;
        return default;
    }

    private DragResult<TThing, TPlace> CarryClicked(in DragInput input, IDragTable<TThing, TPlace> table, TThing thing)
    {
        if (input.Steps != 0 || input.IsChoosePressed)
        {
            Kind = CarryKind.Keys;
            return CarryWithKeys(input, table, thing);
        }

        if (input is not { IsMouseInside: true, Mouse: Vector2 mouse })
        {
            Place = null;
            IsAccepted = false;
            return default;
        }

        LookBelowMouse(input, table, thing, mouse);

        if (!input.IsGrabPressed)
        {
            return default;
        }

        if (table.FindThing(mouse, input.ScreenSize) is TThing other)
        {
            PickUpWithMouse(other, mouse);
            return default;
        }

        return LetGo();
    }

    private DragResult<TThing, TPlace> CarryWithKeys(in DragInput input, IDragTable<TThing, TPlace> table, TThing thing)
    {
        if (input.IsGrabPressed || input.HasMouseMoved)
        {
            isLedByMouse = true;
            Kind = CarryKind.Clicked;
            return CarryClicked(input with { Steps = 0, IsChoosePressed = false }, table, thing);
        }

        isLedByMouse = false;

        if (Place is null || !IsAccepted || input.Steps != 0)
        {
            Place = FindAccepted(table, thing, Place, input.Steps == 0 ? 1 : input.Steps);
            IsAccepted = Place is not null;
            return default;
        }

        return input.IsChoosePressed ? LetGo() : default;
    }

    private void LookBelowMouse(in DragInput input, IDragTable<TThing, TPlace> table, TThing thing, Vector2 mouse)
    {
        Place = table.FindPlace(mouse, input.ScreenSize);
        IsAccepted = Place is TPlace place && table.CanDrop(thing, place);
    }

    private DragResult<TThing, TPlace> LetGo()
    {
        return End(Place is null ? DragEnd.LetGoElsewhere : IsAccepted ? DragEnd.Dropped : DragEnd.Refused);
    }

    private DragResult<TThing, TPlace> End(DragEnd end)
    {
        DragResult<TThing, TPlace> result = new(end, Carried!.Value, Place);
        Carried = null;
        Kind = CarryKind.None;
        Place = null;
        IsAccepted = false;
        FollowsMouse = false;
        return result;
    }
}
