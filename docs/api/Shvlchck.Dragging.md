❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Dragging</h1>

</div>

This library tracks picking up, carrying and dropping things by mouse, keys or gamepad. The game supplies items and destinations and applies accepted drops. It depends on [Shvlchck.Core](../../src/Shvlchck.Core/) for input and screen types.

| Type | What it does |
| --- | --- |
| [DragAndDrop](#draganddrop) | Tracks what the player points at and carries. |
| [DragInput](#draginput) | Supplies the input for one step. |
| [IDragGame](#idraggame) | Defines what can be picked up and where it may go. |
| [DragSettings](#dragsettings) | Sets how far a press can move and still count as a click. |
| [DragResult](#dragresult) | Reports how a carry ended in the current step. |
| [DragEnd](#dragend) | Lists the ways a carry can end. |
| [DragKind](#dragkind) | Lists the current carrying modes. |
| [IDragMap](#idragmap) | A game whose things lie in its places, and that says where each place is on the picture. |

## DragAndDrop

[Source](../../src/Shvlchck.Dragging/DragAndDrop.cs) · [AI guide](../man/AI-Guide.md#drag-things-to-places)

Construct `DragAndDrop<TThing, TPlace>(DragSettings settings)` and keep it across game steps. Use value types for both identifiers, such as integers or enums. It begins with nothing carried. Null settings throw `ArgumentNullException`. An invalid click distance throws `ArgumentException`.

| Property | Meaning |
| --- | --- |
| `TThing? Pointed { get; }` | Thing the next press could pick up, or `null`. Clears while carrying. |
| `TThing? Carried { get; }` | Thing being carried, or `null`. |
| `DragKind Kind { get; }` | How it is carried. Defaults to `None`. |
| `TPlace? Place { get; }` | Candidate destination, or `null`. |
| `bool IsAccepted { get; }` | Whether the destination currently accepts the thing. |
| `bool FollowsMouse { get; }` | Whether a held mouse drag has passed the click-distance threshold. |
| `Vector2 GrabbedAt { get; }` | Last mouse pickup point in pixels. Starts at zero. |

`DragResult<TThing, TPlace> Step(in DragInput input, IDragGame<TThing, TPlace> game)` handles one game step. It returns a default result when nothing ended. Apply changes to the game when `End` is `Dropped`. A null game throws `ArgumentNullException`. Invalid screen dimensions with a mouse position, or `StepsToNext` outside −1 through 1, throws `ArgumentException`. Exceptions from the game’s interface implementation propagate.

`DragResult<TThing, TPlace> Interrupt()` ends a carry with `Interrupted`, or returns a default result when idle. Call it instead of `Step` when the game pauses or loses focus.

*Not compiled.*

```csharp
DragAndDrop<int, int> drag = new(new DragSettings { ClickDistance = 0.01f });
DragResult<int, int> result = drag.Step(input, game);
if (result.End == DragEnd.Dropped && result.Thing is int thing && result.Place is int place)
{
    applyDrop(thing, place);
}
```

Directional steps require an `IDragMap<TThing, TPlace>`. Without it, a directional step throws `ArgumentException`.

| Member | What it does |
| --- | --- |
| `TPlace? KeyPlace { get; }` | Gets the place where the keys are, also when it is empty, or null while the mouse leads. Only a game that is an `IDragMap<TThing, TPlace>` has one. Show it to the player. While something is carried, look at `Place`. |

## DragInput

[Source](../../src/Shvlchck.Dragging/DragInput.cs) · [AI guide](../man/AI-Guide.md#drag-things-to-places)

Build this value for each step using an initializer. All properties are init-only. Booleans default to false, the step offset defaults to 0, the pointer defaults to `null` and the screen size defaults to the zero-initialized size.

| Property | Meaning |
| --- | --- |
| `Vector2? MousePosition` | Pointer position in pixels from the top left, or `null` when unavailable. |
| `bool HasMouseMoved` | Whether the mouse moved in this step. |
| `ScreenSize ScreenSize` | Picture size in pixels. Supply positive width and height whenever a pointer position is supplied. |
| `bool IsGrabPressed` | Grab button went down this step. Leave false when the press is handled by another game control. |
| `bool IsGrabReleased` | Grab button was released this step. |
| `int StepsToNext` | 1 for next, −1 for previous, 0 for no navigation. |
| `bool IsChoosePressed` | Pick up or drop with keys or a gamepad in this step. |
| `bool IsBackPressed` | Cancel the carry in this step. |

*Not compiled.*

```csharp
DragInput input = new()
{
    MousePosition = inputState.MousePosition,
    HasMouseMoved = inputState.HasMouseMoved,
    ScreenSize = inputState.ScreenSize,
    IsGrabPressed = grabPressed,
    IsGrabReleased = grabReleased
};
```

| Member | What it does |
| --- | --- |
| `int StepsRight { get; init; }` | Gets 1 when a key goes to the right, -1 when it goes to the left, and otherwise 0. The game has to be an `IDragMap<TThing, TPlace>` for it, and `ScreenSize` has to be set. |
| `int StepsUp { get; init; }` | Gets 1 when a key goes up, -1 when it goes down, and otherwise 0. It needs the same as `StepsRight`. |

## IDragGame

[Source](../../src/Shvlchck.Dragging/IDragGame.cs) · [AI guide](../man/AI-Guide.md#drag-things-to-places)

Implement `IDragGame<TThing, TPlace>` on the game object that the drag controller consults. Identifiers are value types. Give each thing a distinct identifier. The ordered lists should describe the current game state, since the controller consults them while carrying.

| Member | Meaning |
| --- | --- |
| `IReadOnlyList<TThing> Things { get; }` | Things available for pickup, in keyboard navigation order. If a carried item disappears from this list, the next step takes it back. |
| `IReadOnlyList<TPlace> Places { get; }` | Destinations in keyboard navigation order. Keyboard navigation skips destinations refused by `CanDrop`. |
| `TThing? FindThing(Vector2 mouse, ScreenSize screen)` | Returns the item from `Things` under the mouse, or `null`. Mouse coordinates are in pixels and `screen` is the picture size. |
| `TPlace? FindPlace(Vector2 mouse, ScreenSize screen)` | Returns the destination under the mouse even if it would refuse the item, or `null` if there is no destination. |
| `bool CanDrop(TThing thing, TPlace place)` | Returns whether the place accepts the given thing. Keep this free of game changes. It may be called several times per step. |

## DragSettings

[Source](../../src/Shvlchck.Dragging/DragSettings.cs) · [AI guide](../man/AI-Guide.md#drag-things-to-places)

Read this record from game data or initialize it when making a drag controller. Its required `float ClickDistance { get; init; }` is the maximum movement from the original press that still counts as a click, from 0 to 0.2 times the screen height. The controller changes to mouse-following when the movement exceeds that threshold. The property has no default.

## DragResult

[Source](../../src/Shvlchck.Dragging/DragResult.cs) · [AI guide](../man/AI-Guide.md#drag-things-to-places)

Read this value from `Step` or `Interrupt`. `DragResult<TThing, TPlace>(DragEnd End, TThing? Thing, TPlace? Place)` initializes three same-named init-only properties. The generated `Deconstruct` returns those values in constructor order. `End` describes the outcome, `Thing` identifies the item and `Place` identifies the last candidate destination. A dropped item has a place. A refused or interrupted carry can retain its candidate place. The default is `None` with both identifiers null.

## DragEnd

[Source](../../src/Shvlchck.Dragging/DragEnd.cs) · [AI guide](../man/AI-Guide.md#drag-things-to-places)

Read this enum from the result.

| Value | Meaning |
| --- | --- |
| `None = 0` | No carry ended. |
| `Dropped = 1` | The thing was released at an accepting place. |
| `Refused = 2` | The thing was released at a place that refused it. |
| `LetGoElsewhere = 3` | The thing was released without a place. |
| `LeftWindow = 4` | A held mouse drag lost an in-window pointer. |
| `Interrupted = 5` | The game interrupted the carry. |
| `TakenBack = 6` | The player canceled, or the item is no longer available. |

## DragKind

[Source](../../src/Shvlchck.Dragging/DragKind.cs) · [AI guide](../man/AI-Guide.md#drag-things-to-places)

Read this enum from `DragAndDrop.Kind`.

| Value | Meaning |
| --- | --- |
| `None = 0` | Nothing is carried. |
| `Held = 1` | The mouse is holding a thing. |
| `Clicked = 2` | A click carries the item until the next action. |
| `Keys = 3` | Keyboard or gamepad navigation controls the item. |

## IDragMap

[Source](../../src/Shvlchck.Dragging/IDragMap.cs) · [AI guide](../man/AI-Guide.md#drag-things-to-places)

`interface IDragMap<TThing, TPlace> : IDragGame<TThing, TPlace> where TThing : struct where TPlace : struct`

A game whose things lie in its places, and that says where each place is on the picture. So keys can go up, down, left and right through them, also through empty ones, such as through the squares of a bag and on into a chest beside it. See `DragInput.StepsRight`, `DragInput.StepsUp` and `DragAndDrop<TThing, TPlace>.KeyPlace`. `TThing` — What names a thing that can be carried. In a bag, that can be the number of its square. `TPlace` — What names a place for it.

Implement `IDragMap` in the game or pass an existing implementation.

| Member | What it does |
| --- | --- |
| `TThing? GetThingAt(TPlace place)` | Finds what lies in a place and can be picked up. `place` — One of `IDragGame<TThing, TPlace>.Places`. **Returns** One of `IDragGame<TThing, TPlace>.Things`, or null when the place is empty. |
| `Vector2 GetCenter(TPlace place, ScreenSize screen)` | Gives the middle of a place. `place` — One of `IDragGame<TThing, TPlace>.Places`. `screen` — The size of the picture. **Returns** Where it is on the picture, in pixels. |

Given `IDragMap<int, int> map, int place, ScreenSize screen`.

```csharp
Vector2 center = map.GetCenter(place, screen);
```

***

❰ [Back to the API reference](README.md)
