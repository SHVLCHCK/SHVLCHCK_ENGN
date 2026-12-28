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

```csharp
DragAndDrop<int, int> drag = new(new DragSettings { ClickDistance = 0.01f });
DragResult<int, int> result = drag.Step(input, game);
if (result.End == DragEnd.Dropped && result.Thing is int thing && result.Place is int place)
{
    applyDrop(thing, place);
}
```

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

***

❰ [Back to the API reference](README.md)
