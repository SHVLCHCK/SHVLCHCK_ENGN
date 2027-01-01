❰ [The plan](Plan.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Taking a space into a game</h1>

</div>

This is the text that [the trial of step 129](Plan.md#what-step-129-settled) gave to fresh AIs in the place of "start from a corner". Step F16 builds the command `add` and moves what is still true of it into [the guide for AI models](../man/AI-Guide.md). Since step 132, the guide names `games/Spaces` as the game to copy from. How to copy a space is still only here, and the guide still says how to start from a corner.

## The text of the trial

`games/Spaces` in the engine shows each system with plain blocks and lines. It is a map of spaces, and each space has subspaces. A new game is made without a corner (`new <Name> <folder>`) and takes only what it needs from there.

[The manual of the spaces](../../games/Spaces/docs/man/README.md) lists what is built. Beside the code of each space is one page, such as `games/Spaces/src/Fights/README.md`. It says which files to change and what usually goes wrong. Read the page of every space that you take.

For each subspace that your game needs:

| What | Take it from `games/Spaces/src` | Notes |
|---|---|---|
| Its folder | `<Space>/<Subspace>/`, such as `Fights/FromAbove/` | Change the namespace `Shvlchck.Games.Spaces` to your game's |
| Its data | `data/<space>/<subspace>/` | Fix the `"$schema"` paths, and copy the schemas from `schemas/` that they name |
| What all spaces share | `Shared/` | `BlockPainter`, `BlocksLook`, `ISpace` (with `Rest` for the time behind a menu, and `KeepsAllKeys` while a page is open in the space), `SpaceTools`, `SpaceTexts`, `DataMistake`, `Steering`, `ViewSettings` and `data/placeholder_blocks.json`. Fights also need `FightPainter`. Rooms in 3D need `RoomPainter`, `RoomsLook`, `data/placeholder_rooms.json` and the pictures in `data/rooms/`. Open worlds in 3D need `WorldPainter`, `WorldsLook`, `WorldPlace` and `data/placeholder_worlds.json`, and those that are made from a map also `BlockWorld` and `BlockWorldSettings`. `GameFlow`, `MenusFile`, `SharedJson` and `SpaceMaps` belong to the frame around the map, so take them only if the space's code asks for them |
| Its sounds | `sounds/placeholder_*.json` | Copy the ones that its data names, and run the command `sounds` |
| Its libraries | The `ProjectReference` lines of `Spaces.csproj` | A game in a folder of its own already has all of them |
| Its keys | `data/input.json` and `data/menus.json` | Add the actions that its code asks for |

A space implements `ISpace`: it is made from `SpaceTools`, goes on with `Step`, draws with `Draw` and tells the tests what is true with `ReportState`. `SpacesGame.cs` shows how a game makes one and calls it. Your game does the same from its own frame, and can put several spaces' parts together.

## What the trial showed

- **No AI copied a space's files.** Both read the pages and the code, and wrote their own, shorter. The command `add` has to make copying easier than that, or it is not needed.
- **The spaces stop at blocks and lines.** A game needs pictures, and both AIs found the way in the guide: [a map seen from above](../man/AI-Guide.md#draw-a-map-seen-from-above), [heroes, enemies and hearts](../man/AI-Guide.md#draw-heroes-enemies-and-hearts), [night and lamps](../man/AI-Guide.md#night-lamps-and-glow) and [music that follows the game](../man/AI-Guide.md#music-that-follows-the-game). `add` or the guide has to lead there.
- **Each drew its own pictures with a program of its own,** and two of the four programs were left outside the game, where they get lost.

***

❰ [The plan](Plan.md)
