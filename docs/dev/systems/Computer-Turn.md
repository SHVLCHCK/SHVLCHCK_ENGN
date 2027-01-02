❰ [Back to the engine design](../Engine-Design.md)

<div align="center">

  <img src="../../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>The computer's turn</h1>

</div>

These two libraries are for games in which sides take turns. One knows a grid of tiles: what is within reach, what can be seen, which tile is pointed at, and the view over the map. The other one is a computer opponent for any game with turns, also one without a grid, such as a card game.

## Libraries

| Library | What it does | Uses |
|---|---|---|
| `Shvlchck.Grids` | Ways, sight, what each side has seen, clear lines, pointing and the view over a map | `Core`, `Graphics` |
| `Shvlchck.TurnPlanning` | Finds a good turn for one side | `Core` |
| `tools/Shvlchck.Measuring` | Plays a game many times and says how sure a result is. It is for programs beside a game and not part of the engine | |

Battles in turns, which use both, are on the page [Fights](Fights.md).

## Public names

- **Grids:** `GridWays`, `IGridGround`, `GridSight`, `IGridCover`, `SideView`, `ISightWorld`, `SightPiece`, `SeenTile`, `SeenPiece`, `TileKnowledge`, `GridLine`, `GridPlace`, `GridArea`, `GridDirection`, `GridPointer`, `GridPointerInput`, `GridPointerSettings`, `MapCamera`, `MapCameraInput`, `MapCameraSettings`, `MapCameraSpace`
- **TurnPlanning:** `ITurnGame`, `TurnPlanner`, `TurnPlannerSettings`, `TurnPlan`, `TurnOutcome`

## Decisions that hold

**Two libraries,** because a card game wants the opponent and has no grid.

**The grid**

- **One measure for everything:** tiles are counted along the grid, for steps, sight and throws.
- **Seeing is generous, throwing is strict.** A tile is seen when any straight line reaches it. A throw needs the line between the two middles. So nobody is hit from the dark.
- **If A sees B, then B sees A,** when both see equally far.
- **Going needs one click, because it can be taken back. Striking needs two.** Whatever was used last leads, the mouse or the keys.
- **`MapCamera` is with the grid,** because it knows tiles. `LevelCamera` follows a character instead.

**What each side has seen**

- **It is in `Grids` and no library of its own,** because it needs nothing but the sight there.
- **The game answers with the whole truth, and a side gets only the view.** So there is one place at which a secret could get out, and a test of it is enough.
- **A hidden tile has the default value,** and somebody who is not seen is not in the list. Two views are the same when a side cannot tell two situations apart.
- **What a tile and somebody are like comes from the game,** also what a side may know about somebody whom it sees.
- **Looking, copying and comparing make no garbage,** because a planner does them thousands of times.

**The opponent**

- **A game explains itself through `ITurnGame`:** list the moves, do one, judge, copy, and give a key by which equal situations are found.
- **It keeps the best few beginnings of a turn after each move,** and imagines the best answer to the best of them.
- **The limit is a number of situations, not a time.** So the same battle gives the same turn on every computer. Easy, normal and hard differ in how many beginnings, answers and situations they look at.
- **Nothing hidden goes into the planning.** The game gives it only what its side can see. With `BeginWithGuesses`, it tries several guesses of what is hidden.
- **A pause must not tell that something happens in the dark.** Think the whole turn through before showing the first move.
- **Give the hearts of others a little more weight than one's own.** With equal weights, an even exchange is worth nothing, and somebody in reach waits forever. For the same reason, everybody dares more after some rounds.
- **Build with optimization, also while developing.** Without it, thinking took about ten times as long.

**How a game with turns is built well**

- One type never changes, the setup. One type holds only what does change, and copies itself without garbage.
- Nothing but a command changes the situation. The same code foresees a blow and does it, so the preview cannot differ from the result.

## What is still weak

- Squares only, no slanted ways, sight up to 12 tiles, and the view does not zoom.
- Two sides, one turn and one answer ahead.
- A `SideView` forgets where somebody was seen last, and knows no lamps and no noises. `Battles` does not use it yet, so nobody is hidden in its battles. Turned Earth, which is in the archive, has its own, older classes.
- `GridWays` and `WayFinder` do similar work, as [Moving](Moving.md) says.

## Read next

- [The space The computer's turn](../../../games/Spaces/src/TheComputersTurn/README.md) in Common Ground, to see a small board game against the computer with its plan as a line, and one in which nobody sees the whole board
- [Games with turns on a grid](../../man/AI-Guide.md#games-with-turns-on-a-grid) in the guide, with [what each side has seen](../../man/AI-Guide.md#remember-what-each-side-has-seen), [a computer opponent](../../man/AI-Guide.md#a-computer-opponent) and [measuring](../../man/AI-Guide.md#measure-whether-a-game-is-fair)
- [The rules for changing these parts](../../../.github/agents/SHVLCHCK-Turns.agent.md)

**History:** step 135 (F10), in [its making-of](../makingof/R27.01.00.10.md), and steps 54 to 57, 63, 65, in [the old design document](../Engine-Design.md#the-history-of-the-steps).

***

❰ [Back to the engine design](../Engine-Design.md)
