❰ [Back to the engine design](../Engine-Design.md)

<div align="center">

  <img src="../../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Moving</h1>

</div>

Moving lets somebody walk, run and jump, find a way around walls, and go from one area to the next. Its three libraries read no keys and draw nothing. A game says where somebody wants to go, and draws them where the library puts them.

## Libraries

| Library | What it does | Uses |
|---|---|---|
| `Shvlchck.TopDown` | Walking seen from above, and finding a way | `Core`, `TileMaps` |
| `Shvlchck.Platforming` | Running and jumping seen from the side | `Core`, `TileMaps` |
| `Shvlchck.Travel` | Exits, places to arrive, and the fade between two areas | `Core` |

The ground that all of them stand on is `TileMap` on the page [Levels](Levels.md).

## Public names

- **TopDown:** `Walker`, `WalkSettings`, `CornerHelp`, `Facing`, `FacingExtensions`, `WayFinder`
- **Platforming:** `PlatformerCharacter`, `PlatformerInput`, `PlatformerSettings`, `RunSettings`, `SpeedChange`, `JumpSettings`, `JumpHelps`
- **Travel:** `AreaExit`, `AreaLinks`, `AreaJourney`, `ExitWatcher`, `ExitCheck`, `FadeSettings`

Errors: `SHV10001` for an exit that leads nowhere, `SHV21001` for a feel that cannot work.

## Decisions that hold

**Seen from above**

- **Speed is one arrow, not two numbers.** Walking diagonally is exactly as fast as walking straight, and a stick that is pushed a little walks slowly.
- **Getting going, stopping and turning around each have a time.** The way within a step is calculated exactly, so the number of steps in a second does not change where somebody stops.
- **Somebody who walks straight at a corner goes aside by themselves.** So a door of one tile needs no aiming. Steering diagonally turns this off.
- **Another side must be steered to clearly** before somebody looks there. A stick between two sides does not make them flicker.
- **The box is only at the feet.** The picture stands on it and is taller. What stands on the ground is sorted by the lower edge of its box.
- **`WayFinder` counts from the goal outward,** so one count leads everybody with the same goal. It counts again when the goal enters another tile. After the map has changed, the game calls `UpdateAfterMapChange`.
- **Whoever follows a way uses `Walker.StepTo`,** which goes exactly straight. With the hero's way of turning, a slow enemy swung to and fro in front of a door forever.

**Seen from the side**

- **A jump is a height and two times,** up and down. Speed and gravity follow from them, so the height is right with any number of steps in a second.
- **The helps are part of the library:** a jump shortly after an edge, a jump pressed shortly before landing, and a slip past a corner. Somebody who runs slips only forward.
- **Down and jump drop through a ledge.** On solid ground they jump.
- **`Glide` carries somebody who is thrown or pushed,** in both views.

**Between areas**

- **An exit is a mark on the map, and so is a place to arrive.** All exits of all areas are checked before the game starts.
- **Only stepping into an exit counts.** Whoever already stands in one has to step out first, so nobody is sent back and forth.
- **Everything stands still during the fade.** The game changes the area when `IsTimeToChangeArea` says so.

## What is still weak

- `WayFinder` works for boxes up to 0.95 tiles wide and high, and for one goal. A larger one can get stuck in gaps of one tile.
- Two path finders do similar work: this one, and `GridWays` for [games with turns](Computer-Turn.md). This one leads many to one goal, and the other finds all places within some steps. They stay apart: only ten lines of the search are the same, and each keeps other data in them.
- No ladders and no swimming.
- Nobody notices anybody else. Pushing people apart is part of [Fights](Fights.md).

## Read next

- [The space Moving](../../../games/Spaces/src/Moving/README.md) in Common Ground, to see all three libraries with plain blocks
- [Games seen from above](../../man/AI-Guide.md#games-seen-from-above), [Run and jump](../../man/AI-Guide.md#run-and-jump) and [Go from one area to another](../../man/AI-Guide.md#go-from-one-area-to-another) in the guide
- [The rules for changing the view from above](../../../.github/agents/SHVLCHCK-SeenFromAbove.agent.md), and [those for fights and jumping](../../../.github/agents/SHVLCHCK-Fights.agent.md)

**History:** steps 25, 33, 35, 37, 39, 46, 105, in [the old design document](../Engine-Design.md#the-history-of-the-steps).

***

❰ [Back to the engine design](../Engine-Design.md)
