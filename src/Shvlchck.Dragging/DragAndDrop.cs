// 261228_code
// 261228_documentation
using System.Numerics;

namespace Shvlchck.Dragging;

/// <summary>
/// Lets the player carry things to places: by dragging with the mouse, by clicking one after the other, or with keys and a gamepad.
/// Whatever was used last leads.
/// </summary>
/// <remarks>
/// It does not know what the things are, where they are drawn or what a place does with them. It asks an
/// <see cref="IDragGame{TThing, TPlace}"/>, says how each way ended, and never changes the game itself. Call <see cref="Step"/> once in
/// every step in which the player can carry something, and <see cref="Interrupt"/> instead when the game pauses or loses the focus.
/// It makes no garbage.
/// </remarks>
/// <typeparam name="TThing">What names a thing that can be carried, such as its number. An <c>enum</c> or a record struct works too.</typeparam>
/// <typeparam name="TPlace">What names a place for it, such as the number of a square.</typeparam>
public sealed class DragAndDrop<TThing, TPlace>
    where TThing : struct
    where TPlace : struct
{
    private readonly float clickDistance;
    private bool isLedByMouse = true;
    private bool wasClickedBefore;
    private int keyIndex;

    /// <summary>Makes dragging, with nothing carried.</summary>
    /// <param name="settings">How it feels.</param>
    /// <exception cref="ArgumentException">Thrown when a setting is outside of its limits.</exception>
    public DragAndDrop(DragSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.ThrowIfWrong();
        clickDistance = settings.ClickDistance;
    }

    /// <summary>Gets what the next press would pick up, or null. Show it to the player. While something is carried, it is null.</summary>
    public TThing? Pointed { get; private set; }

    /// <summary>Gets what is carried, or null.</summary>
    public TThing? Carried { get; private set; }

    /// <summary>Gets how it is carried.</summary>
    public DragKind Kind { get; private set; }

    /// <summary>Gets the place where the carried thing would go now, or null. Look at <see cref="IsAccepted"/> too.</summary>
    public TPlace? Place { get; private set; }

    /// <summary>Gets whether <see cref="Place"/> accepts what is carried.</summary>
    public bool IsAccepted { get; private set; }

    /// <summary>
    /// Gets whether the mouse has moved so far with its button down that this is no click. Draw the thing below the mouse then, and
    /// otherwise at <see cref="Place"/> or a little above where it was.
    /// </summary>
    public bool FollowsMouse { get; private set; }

    /// <summary>Gets where the mouse picked something up last, in pixels.</summary>
    public Vector2 GrabbedAt { get; private set; }

    /// <summary>Plays one step.</summary>
    /// <param name="input">What the player does.</param>
    /// <param name="game">What can be picked up, and where it can go.</param>
    /// <returns>How the way of a thing ended in this step. Change the game only when it is <see cref="DragEnd.Dropped"/>.</returns>
    /// <exception cref="ArgumentException">Thrown when the input has a mouse without a screen, or more than one step to the next place.</exception>
    public DragResult<TThing, TPlace> Step(in DragInput input, IDragGame<TThing, TPlace> game)
    {
        ArgumentNullException.ThrowIfNull(game);
        input.ThrowIfWrong();

        if (Carried is not TThing thing)
        {
            Point(input, game);
            return default;
        }

        if (input.IsBackPressed || IndexOf(game.Things, thing) < 0)
        {
            return End(DragEnd.TakenBack);
        }

        return Kind switch
        {
            DragKind.Held => CarryHeld(input, game, thing),
            DragKind.Clicked => CarryClicked(input, game, thing),
            _ => CarryWithKeys(input, game, thing),
        };
    }

    /// <summary>Puts back what is carried, because the game does not go on. Call it instead of <see cref="Step"/>.</summary>
    /// <remarks>A button that is let go in the same step then drops nothing.</remarks>
    /// <returns><see cref="DragEnd.Interrupted"/> with the thing, or <see cref="DragEnd.None"/> when nothing was carried.</returns>
    public DragResult<TThing, TPlace> Interrupt()
    {
        return Carried is null ? default : End(DragEnd.Interrupted);
    }

    private static TPlace? FindAccepted(IDragGame<TThing, TPlace> game, TThing thing, TPlace? start, int steps)
    {
        IReadOnlyList<TPlace> places = game.Places;
        int index = start is TPlace place ? IndexOf(places, place) : steps > 0 ? -1 : places.Count;

        for (int count = 0; count < places.Count; count++)
        {
            index = Wrap(index + steps, places.Count);

            if (game.CanDrop(thing, places[index]))
            {
                return places[index];
            }
        }

        return null;
    }

    private static int IndexOf<T>(IReadOnlyList<T> items, T item)
        where T : struct
    {
        for (int index = 0; index < items.Count; index++)
        {
            if (AreSame(items[index], item))
            {
                return index;
            }
        }

        return -1;
    }

    private static bool AreSame<T>(T one, T other)
        where T : struct
    {
        return EqualityComparer<T>.Default.Equals(one, other);
    }

    private static int Wrap(int index, int count)
    {
        return ((index % count) + count) % count;
    }

    private void Point(in DragInput input, IDragGame<TThing, TPlace> game)
    {
        if (input is { IsGrabPressed: true, IsMouseInside: true, MousePosition: Vector2 mouse })
        {
            isLedByMouse = true;
            Pointed = game.FindThing(mouse, input.ScreenSize);

            if (Pointed is TThing grabbed)
            {
                PickUpWithMouse(grabbed, mouse);
            }

            return;
        }

        if (input.StepsToNext != 0 || input.IsChoosePressed)
        {
            PointWithKeys(input, game);
            return;
        }

        isLedByMouse |= input.HasMouseMoved;
        Pointed = isLedByMouse
            ? input is { IsMouseInside: true, MousePosition: Vector2 place } ? game.FindThing(place, input.ScreenSize) : null
            : GetThingOfKeys(game);
    }

    /// <summary>The first key only shows where the keys are, when nothing was pointed at.</summary>
    private void PointWithKeys(in DragInput input, IDragGame<TThing, TPlace> game)
    {
        if (game.Things.Count == 0)
        {
            Pointed = null;
            return;
        }

        isLedByMouse = false;

        if (Pointed is TThing pointed && IndexOf(game.Things, pointed) is int index and >= 0)
        {
            keyIndex = Wrap(index + input.StepsToNext, game.Things.Count);

            if (input.IsChoosePressed)
            {
                PickUp(game.Things[keyIndex], DragKind.Keys);
                Place = FindAccepted(game, game.Things[keyIndex], start: null, steps: 1);
                IsAccepted = Place is not null;
                return;
            }
        }

        Pointed = GetThingOfKeys(game);
    }

    private TThing? GetThingOfKeys(IDragGame<TThing, TPlace> game)
    {
        return game.Things.Count == 0 ? null : game.Things[Math.Min(keyIndex, game.Things.Count - 1)];
    }

    private void PickUp(TThing thing, DragKind kind)
    {
        wasClickedBefore = Kind == DragKind.Clicked && Carried is TThing carried && AreSame(carried, thing);
        Carried = thing;
        Kind = kind;
        Pointed = null;
        Place = null;
        IsAccepted = false;
        FollowsMouse = false;
    }

    private void PickUpWithMouse(TThing thing, Vector2 mouse)
    {
        PickUp(thing, DragKind.Held);
        GrabbedAt = mouse;
    }

    private DragResult<TThing, TPlace> CarryHeld(in DragInput input, IDragGame<TThing, TPlace> game, TThing thing)
    {
        if (input is not { IsMouseInside: true, MousePosition: Vector2 mouse })
        {
            return End(DragEnd.LeftWindow);
        }

        FollowsMouse |= Vector2.Distance(mouse, GrabbedAt) > clickDistance * input.ScreenSize.Height;

        if (FollowsMouse)
        {
            LookBelowMouse(input, game, thing, mouse);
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

        Kind = DragKind.Clicked;
        return default;
    }

    private DragResult<TThing, TPlace> CarryClicked(in DragInput input, IDragGame<TThing, TPlace> game, TThing thing)
    {
        if (input.StepsToNext != 0 || input.IsChoosePressed)
        {
            Kind = DragKind.Keys;
            return CarryWithKeys(input, game, thing);
        }

        if (input is not { IsMouseInside: true, MousePosition: Vector2 mouse })
        {
            Place = null;
            IsAccepted = false;
            return default;
        }

        LookBelowMouse(input, game, thing, mouse);

        if (!input.IsGrabPressed)
        {
            return default;
        }

        // A place with something in it can accept a thing too, such as to swap the two. Then this click means the place.
        if (!IsAccepted && game.FindThing(mouse, input.ScreenSize) is TThing other)
        {
            PickUpWithMouse(other, mouse);
            return default;
        }

        return LetGo();
    }

    private DragResult<TThing, TPlace> CarryWithKeys(in DragInput input, IDragGame<TThing, TPlace> game, TThing thing)
    {
        if (input.IsGrabPressed || input.HasMouseMoved)
        {
            isLedByMouse = true;
            Kind = DragKind.Clicked;
            return CarryClicked(input with { StepsToNext = 0, IsChoosePressed = false }, game, thing);
        }

        isLedByMouse = false;

        // The game can have changed since the last step, so that the place is gone or full. Then the player has to choose again.
        bool isPlaceThere = Place is TPlace chosen && IndexOf(game.Places, chosen) >= 0;
        IsAccepted = isPlaceThere && game.CanDrop(thing, Place!.Value);

        if (!IsAccepted || input.StepsToNext != 0)
        {
            Place = FindAccepted(game, thing, isPlaceThere ? Place : null, input.StepsToNext == 0 ? 1 : input.StepsToNext);
            IsAccepted = Place is not null;
            return default;
        }

        return input.IsChoosePressed ? LetGo() : default;
    }

    private void LookBelowMouse(in DragInput input, IDragGame<TThing, TPlace> game, TThing thing, Vector2 mouse)
    {
        Place = game.FindPlace(mouse, input.ScreenSize);
        IsAccepted = Place is TPlace place && game.CanDrop(thing, place);
    }

    private DragResult<TThing, TPlace> LetGo()
    {
        return End(Place is null ? DragEnd.LetGoElsewhere : IsAccepted ? DragEnd.Dropped : DragEnd.Refused);
    }

    private DragResult<TThing, TPlace> End(DragEnd end)
    {
        DragResult<TThing, TPlace> result = new(end, Carried, Place);
        Carried = null;
        Kind = DragKind.None;
        Place = null;
        IsAccepted = false;
        FollowsMouse = false;
        return result;
    }
}
