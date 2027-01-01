❰ [Back to the manual](README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Move things with a mouse, keys or a gamepad</h1>

</div>

In [the five squares](AI-Guide.md#drag-things-to-places), the last square takes only food. Try putting the shovel there and then the apple. The same rule works for all three ways of playing.

## Say what can move

Add the `Shvlchck.Dragging` reference from the example. Implement `IDragGame<TThing, TPlace>` as in [Inventory.cs](../../tests/Shvlchck.Samples.Tests/Guide/Inventory.cs). Use value types for both names. A square number tells two identical apples apart.

| Member | What the game supplies |
|---|---|
| `Things` | Everything the player can pick up now, in order for the keys |
| `Places` | Destinations in order. Keys skip those that refuse the thing |
| `FindThing` | A member of `Things` under the mouse, or null |
| `FindPlace` | The place under the mouse, even if it refuses the thing, or null for a gap |
| `CanDrop` | Whether that move is legal. Leave the game unchanged each time it asks |

The mouse position is in screen pixels. Use `Camera.ScreenToWorld` with the current screen size for squares in the world. For a level table in 3D, `Camera.ScreenToGround` finds the point below the mouse, as [CarryGame.cs](../../tests/Shvlchck.Samples.Tests/Guide/CarryGame.cs) shows. For cards, [the engine finds them](AI-Guide.md#drag-a-card), flat and in 3D.

Ask `ScreenToGround` once for the height of the table, to find the place below the mouse, and once for the height at which a thing is carried, to draw it there. Handle a null result when the view misses the plane. Where cards overlap, test the top card first.

## Read one step

For a bag or a chest in a game, `Shvlchck.InventoryViews` has [a finished page](AI-Guide.md#the-page-with-the-bag). For everything else, keep one `DragAndDrop` as in [InventoryGame.cs](../../tests/Shvlchck.Samples.Tests/Guide/InventoryGame.cs). Its `ClickDistance` of 0.012 allows 12 pixels of travel in a window 1,000 pixels high. Moving farther with the button down makes the thing follow the mouse. A short click leaves it picked up for a second click.

- Pass `MousePosition`, `HasMouseMoved` and `ScreenSize` in `DragInput`. Use the press and release of the mouse action for `IsGrabPressed` and `IsGrabReleased`. Suppress the press over a menu button.
- Bind keys and gamepad buttons to the same actions. Set `StepsToNext` to −1, 0 or 1 for previous, neither or next. Set `IsChoosePressed` to pick up or drop and `IsBackPressed` to cancel.
- For squares in rows and columns, give the four directions instead, as [below](#go-up-down-left-and-right).
- Call `Step` once per update while playing. On pause or loss of focus call `Interrupt` instead, even if a release arrived in that step.

## Go up, down, left and right

In a bag of several rows, going to the next square one after the other is tiring. Implement `IDragMap<TThing, TPlace>`, which has two more members:

| Member | What the game supplies |
|---|---|
| `GetThingAt` | What lies in a place, as a member of `Things`, or null when it is empty |
| `GetMiddle` | The middle of a place on the picture, in pixels |

Then set `StepsRight` and `StepsUp` to −1, 0 or 1, and leave `StepsToNext` at 0. The keys go to the nearest place in that direction, also into another field of squares beside or below. While nothing is carried, they stop at empty squares too, and `KeyPlace` says where they are. While something is carried, they leave out places that refuse it.

## Show the move before making it

Highlight `Pointed` before pickup. While carrying, draw `Carried` at the mouse when `FollowsMouse` is true. Otherwise show its destination or lift it above its old spot. Use `Place` and `IsAccepted` together so a refused square looks different from a gap.

Only `DragEnd.Dropped` means move the returned `Thing` to the returned `Place` and update the lists. Check the shovel again. A mouse drop on the food square gives `Refused`, a drop in a gap gives `LetGoElsewhere`, and the keys skip the food square. All three should leave the shovel where it was until a legal drop.

***

❰ [Back to the manual](README.md)
