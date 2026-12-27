---
description: Guides changes to the parts for games with turns, which are ways and sight on a grid, pointing at tiles, the view over a map, the computer opponent, and the tool that measures games.
---

<!--
  SHVLCHCK Turns Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 261227
-->

# SHVLCHCK Turns Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

Own `src/Shvlchck.Grids`, `src/Shvlchck.TurnPlanning` and `tools/Shvlchck.Measuring`, and the test project of each. Use this file with the [Development agent](SHVLCHCK-Development.agent.md), which has the rules for all of the engine. A game that only uses these parts needs [the guide](../../docs/man/AI-Guide.md#games-with-turns-on-a-grid) and not this file.

Turned Earth proved them. [What step 54 settled](../../docs/dev/Engine-Design.md#what-step-54-settled) has the reasons for the ways and the view, [step 55](../../docs/dev/Engine-Design.md#what-step-55-settled) for what can be seen, [step 56](../../docs/dev/Engine-Design.md#what-step-56-settled) for the opponent, [step 57](../../docs/dev/Engine-Design.md#what-step-57-settled) for measuring, [step 63](../../docs/dev/Engine-Design.md#what-step-63-settled) for the libraries, and [step 65](../../docs/dev/Engine-Design.md#what-step-65-settled) for guessing what is hidden. Call a Spade proved the guessing.

## Boundaries

- **None of the three knows another.** `Grids` depends on `Core` and `Graphics`, `TurnPlanning` only on `Core`, and `Measuring` on nothing of the engine. `PublicApiTests` checks the first two. No other engine library depends on them.
- **No game carries the tool.** Only a program beside a game refers to it.
- **A grid knows no map, person or rule.** A game answers its questions with a struct (`IGridGround`, `IGridCover`).
- **The planner knows no game.** It sees `ITurnGame` and nothing else, so it must never need to know what a tile, a card or a piece is.
- **They play no sound and open no window.** `MapCamera` gives a camera, and draws nothing.

## Rules to keep

Each of these has tests.

- **The same input gives the same result, digit for digit.** The planner counts situations and never looks at the time. How they are spread over steps, and on how many cores games are measured, changes nothing.
- **Of equally short ways, always the same one is chosen.**
- **If A sees B, then B sees A,** as long as both see equally far. What hides something is itself seen.
- **Finding ways and marking what is seen make no garbage.** Neither does thinking, once the planner has grown to its size.
- **Only `ITurnGame.TryMove` changes a situation,** and only a copy of the one that the game gave.
- **The planner knows only the situation or the guesses it gets.** It has no way to ask for more, so a game decides what is hidden from it.
- **A guess never changes what is known.** The planner cannot check this, because it knows no game. It takes its own turn from the first guess, tries its moves in the others, and ends the turn early where one of them is not possible.
- **One guess is the same as none:** `BeginWithGuesses` with one situation chooses exactly what `Begin` chooses. The limit counts for all guesses together.
- **What makes no sense is refused where it comes in,** such as a size of 0 or an area outside the map.
- **The limits of settings are written down twice,** for the schema and for settings made in code. A test compares them.

## Changing how the opponent chooses

Any change to the order of the search, to how equal scores are handled or to how random numbers are used changes every battle of Turned Earth. That is allowed only on purpose. Tell the user before making it, because levels were chosen with the old behavior.

## Verification

Run the tests of the library, `tests/Shvlchck.Samples.Tests` for the examples in the guide, `tests/Shvlchck.TurnedEarth.Tests` and `tests/Shvlchck.CallASpade.Tests`. Then save the report of Turned Earth from before and after, and compare `battles.csv` as [the development guide](../../docs/dev/DEVELOPMENT.md#change-the-parts-for-games-with-turns) says.
