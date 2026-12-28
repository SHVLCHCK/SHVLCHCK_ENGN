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

The mouse position is in screen pixels. Use `Camera.ScreenToWorld` with the current screen size for squares in the world. For a table in 3D, see [CardDragTable.cs](../../games/prototypes/CallASpade/src/CardDragTable.cs).

In [TableLayout](../../games/prototypes/CallASpade/src/Drawing/TableLayout.cs), `Camera.ScreenToGround` finds a point on the table for a hole and a point at carry height for a moving card. Handle a null result when the view misses the plane. Where cards overlap, test the top card first.

## Read one step

Keep one `DragAndDrop` as in [InventoryGame.cs](../../tests/Shvlchck.Samples.Tests/Guide/InventoryGame.cs). Its `ClickDistance` of 0.012 allows 12 pixels of travel in a window 1,000 pixels high. Moving farther with the button down makes the thing follow the mouse. A short click leaves it picked up for a second click.

- Pass `MousePosition`, `HasMouseMoved` and `ScreenSize` in `DragInput`. Use the press and release of the mouse action for `IsGrabPressed` and `IsGrabReleased`. Suppress the press over a menu button.
- Bind keys and gamepad buttons to the same actions. Set `StepsToNext` to −1, 0 or 1 for previous, neither or next. Set `IsChoosePressed` to pick up or drop and `IsBackPressed` to cancel.
- Call `Step` once per update while playing. On pause or loss of focus call `Interrupt` instead, even if a release arrived in that step.

## Show the move before making it

Highlight `Pointed` before pickup. While carrying, draw `Carried` at the mouse when `FollowsMouse` is true. Otherwise show its destination or lift it above its old spot. Use `Place` and `IsAccepted` together so a refused square looks different from a gap.

Only `DragEnd.Dropped` means move the returned `Thing` to the returned `Place` and update the lists. Check the shovel again. A mouse drop on the food square gives `Refused`, a drop in a gap gives `LetGoElsewhere`, and the keys skip the food square. All three should leave the shovel where it was until a legal drop.

***

❰ [Back to the manual](README.md)
