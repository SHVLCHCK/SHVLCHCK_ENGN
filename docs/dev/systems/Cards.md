❰ [Back to the engine design](../Engine-Design.md)

<div align="center">

  <img src="../../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Cards</h1>

</div>

Today the engine has the first half of a card game: picking up a thing, carrying it and putting it down in a place that accepts it, and movements that follow a goal softly. Decks, hands and piles are still only in the game Call a Spade. Step F9 of [the plan](../Plan.md) rebuilds them for the engine.

## Libraries

| Library | What it does | Uses |
|---|---|---|
| `Shvlchck.Dragging` | Moves things to places with the mouse, clicks, keys and a gamepad | `Core` |
| `Shvlchck.Graphics` | Has the soft movements: values, turns and poses that follow a goal | `Core`, `Platform` |

## Public names

- **Dragging:** `DragAndDrop`, `IDragGame`, `IDragMap`, `DragInput`, `DragKind`, `DragResult`, `DragEnd`, `DragSettings`
- **Soft movements, in Graphics:** `SmoothedValue`, `SmoothedTurn`, `SmoothedPose`, `Pose`, `BlendedValue`

## Decisions that hold

**Dragging**

- **It is a library of its own,** because most games never drag anything. It knows no cards and no table. A game answers its questions through `IDragGame`.
- **The place of the mouse decides which place is meant,** not the middle of the thing. The thing stays below the mouse where it was grabbed.
- **Only one of the six ways to end a drag changes something.** The others are: refused, let go elsewhere, left the window, interrupted, and taken back. Leaving the window ends it at once.
- **A press that hardly moves is a click.** The thing stays picked up, and the next click puts it down.
- **Keys and a gamepad go through the things, then through the places that accept the chosen one.** With `IDragMap` they go in four directions, also from one grid to another.
- **A second click on a place means the place,** when it accepts what is carried. So two things can change places.
- **Distances are shares of the height of the picture.** A recorded drag plays the same in a window of another size.

**Movement**

- **Movement only follows the rules, and nothing waits for it.** A card is played at once, and the picture comes a moment later.
- **What must stay secret has no name in the picture.** A hidden hand is a number of cards without names.
- **Calm movements** take less of the time, and nothing hops, tilts or shakes.

**Pictures of cards**

- **Keep the edges of all cards in one color.** Smaller copies of a picture mix neighbors at the edges.
- **A picture with clear pixels makes everything that uses it see-through.** It is then drawn later and throws no shadow. So a sheet with cards has no clear pixels.

## What is still weak

- No deck, no shuffling, no hand and no piles in the engine.
- One thing is carried at a time, to places from a list. A list does not scroll by itself meanwhile.
- Soft movements have no fixed end time and no curve to choose, and they hop only upward.

## Read next

- [Drag things to places](../../man/AI-Guide.md#drag-things-to-places) and [A value that follows a goal](../../man/AI-Guide.md#a-value-that-follows-a-goal) in the guide, and the manual [Dragging](../../man/Dragging.md)
- [The rules for changing dragging and soft movements](../../../.github/agents/SHVLCHCK-Dragging.agent.md)

**History:** steps 64, 67, 70, 119, 125 (K), in [the old design document](../Engine-Design.md#the-history-of-the-steps).

***

❰ [Back to the engine design](../Engine-Design.md)
