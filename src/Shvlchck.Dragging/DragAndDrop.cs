// 270102_code
// 270102_documentation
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

    /// <summary>The place where the keys are or were last, or null before they were anywhere.</summary>
    private TPlace? keyPlace;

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

    /// <summary>
    /// Gets the place where the keys are, also when it is empty, or null while the mouse leads. Only a game that is an
    /// <see cref="IDragMap{TThing, TPlace}"/> has one. Show it to the player. While something is carried, look at <see cref="Place"/>.
    /// </summary>
    public TPlace? KeyPlace => isLedByMouse || Carried is not null ? null : keyPlace;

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
    /// <exception cref="ArgumentException">
    /// Thrown when the input has a mouse without a screen, more than one step to the next place, or a step to a side although the game is no
    /// <see cref="IDragMap{TThing, TPlace}"/>.
    /// </exception>
    public DragResult<TThing, TPlace> Step(in DragInput input, IDragGame<TThing, TPlace> game)
    {
        ArgumentNullException.ThrowIfNull(game);
        input.ThrowIfWrong();

        if (input.HasDirection && game is not IDragMap<TThing, TPlace>)
        {
            throw new ArgumentException(
                $"Keys can only go up, down, left and right when the game says where everything is. Let it be an {nameof(IDragMap<,>)}.", nameof(game));
        }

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

    /// <summary>
    /// Puts the keys onto a place, such as after the game turned a page or opened a window of its own. The keys lead then, until the mouse moves.
    /// While something is carried, nothing happens.
    /// </summary>
    /// <param name="place">The place. When <see cref="IDragGame{TThing, TPlace}.Places"/> does not have it in the next step, the first one counts.</param>
    public void PointAt(TPlace place)
    {
        if (Carried is null)
        {
            keyPlace = place;
            isLedByMouse = false;
            Pointed = null;
        }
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

        if (input.HasKeys)
        {
            if (game is IDragMap<TThing, TPlace> map)
            {
                PointOnMap(input, map);
            }
            else
            {
                PointWithKeys(input, game);
            }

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

    /// <summary>Where things lie in places, the keys go through the places. The first key only shows where they are, when nothing was pointed at.</summary>
    private void PointOnMap(in DragInput input, IDragMap<TThing, TPlace> map)
    {
        bool wasShown = !isLedByMouse || Pointed is not null;
        keyPlace = (Pointed is TThing pointed ? FindPlaceOf(map, pointed) : null) ?? GetKeyPlaceIn(map);
        isLedByMouse = false;

        if (wasShown && keyPlace is TPlace from)
        {
            if (input.HasDirection)
            {
                keyPlace = DragDirections.Find(map, from, input, carried: null) ?? from;
            }
            else if (input.StepsToNext != 0)
            {
                keyPlace = FindNextFull(map, from, input.StepsToNext);
            }

            if (input.IsChoosePressed && map.GetThingAt(keyPlace!.Value) is TThing thing)
            {
                PickUp(thing, DragKind.Keys);
                Place = map.CanDrop(thing, keyPlace.Value) ? keyPlace : FindAccepted(map, thing, keyPlace, steps: 1);
                IsAccepted = Place is not null;
                return;
            }
        }

        Pointed = GetThingOfKeys(map);
    }

    private static TPlace? FindPlaceOf(IDragMap<TThing, TPlace> map, TThing thing)
    {
        for (int index = 0; index < map.Places.Count; index++)
        {
            if (map.GetThingAt(map.Places[index]) is TThing there && AreSame(there, thing))
            {
                return map.Places[index];
            }
        }

        return null;
    }

    /// <summary>The place where the keys were can be gone, such as when a chest was shut.</summary>
    private TPlace? GetKeyPlaceIn(IDragMap<TThing, TPlace> map)
    {
        return keyPlace is TPlace place && IndexOf(map.Places, place) >= 0 ? place : map.Places.Count > 0 ? map.Places[0] : null;
    }

    private static TPlace FindNextFull(IDragMap<TThing, TPlace> map, TPlace from, int steps)
    {
        int index = IndexOf(map.Places, from);

        for (int count = 0; count < map.Places.Count; count++)
        {
            index = Wrap(index + steps, map.Places.Count);

            if (map.GetThingAt(map.Places[index]) is not null)
            {
                return map.Places[index];
            }
        }

        return from;
    }

    private TThing? GetThingOfKeys(IDragGame<TThing, TPlace> game)
    {
        if (game is IDragMap<TThing, TPlace> map)
        {
            keyPlace = GetKeyPlaceIn(map);
            return keyPlace is TPlace place ? map.GetThingAt(place) : null;
        }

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
        if (input.HasKeys)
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
            return CarryClicked(input with { StepsToNext = 0, StepsRight = 0, StepsUp = 0, IsChoosePressed = false }, game, thing);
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

        if (input.HasDirection)
        {
            Place = DragDirections.Find((IDragMap<TThing, TPlace>)game, Place!.Value, input, thing) ?? Place;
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
        keyPlace = end == DragEnd.Dropped ? Place : keyPlace;
        Carried = null;
        Kind = DragKind.None;
        Place = null;
        IsAccepted = false;
        FollowsMouse = false;
        return result;
    }
}
