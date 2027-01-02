---
description: Guides changes to the parts for games with turns, which are ways and sight on a grid, what each side has seen, pointing at tiles, the view over a map, battles in turns, the computer opponent, and the tool that measures games.
---

<!--
  SHVLCHCK Turns Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 270101
-->

# SHVLCHCK Turns Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

Own `src/Shvlchck.Grids`, `src/Shvlchck.TurnPlanning`, `src/Shvlchck.Battles`, `src/Shvlchck.BattleViews` and `tools/Shvlchck.Measuring`, and the test project of each. Use this file with the [Development agent](SHVLCHCK-Development.agent.md), which has the rules for all of the engine. A game that only uses these parts needs [the guide](../../docs/man/AI-Guide.md#games-with-turns-on-a-grid) and not this file.

Turned Earth proved them, and Call a Spade the guessing. [The computer's turn](../../docs/dev/systems/Computer-Turn.md) and, for battles, [Fights](../../docs/dev/systems/Fights.md) have the decisions that hold, with their reasons, and what is still weak. [The trials](../../tests/Shvlchck.Battles.Tests/Trials/README.md) show which kinds of games the format of battles was tried with.

## Boundaries

- **`Grids`, `TurnPlanning` and `Measuring` do not know each other.** `Grids` depends on `Core` and `Graphics`, `TurnPlanning` only on `Core`, and `Measuring` on nothing of the engine. Only `Battles` and `BattleViews` depend on them. `PublicApiTests` checks it.
- **`Battles` draws nothing and does not know `Shvlchck.Fights`,** in which everybody moves at the same time. `BattleViews` shows a battle, with `MapViews` for the map and the figures. It never decides anything: it follows the events and tells `BattleTurns` whether it still shows them. `BarnGame.cs` of the guide's examples and the space `fights/on-a-grid` of Common Ground show it.
- **No game carries the tool.** Only a program beside a game refers to it.
- **A grid knows no map, person or rule.** A game answers its questions with a struct (`IGridGround`, `IGridCover`).
- **The planner knows no game.** It sees `ITurnGame` and nothing else, so it must never need to know what a tile, a card or a piece is.
- **All but `BattleViews` play no sound and open no window.** `MapCamera` gives a camera, and draws nothing.

## Rules to keep

Each of these has tests.

- **The same input gives the same result, digit for digit.** The planner counts situations and never looks at the time. How they are spread over steps, and on how many cores games are measured, changes nothing.
- **Of equally short ways, always the same one is chosen.**
- **If A sees B, then B sees A,** as long as both see equally far. What hides something is itself seen.
- **A view never says anything about what is hidden.** A hidden tile has the default value, somebody out of sight is not in the list, and a change that a side cannot see leaves its `SideView` the same. Thousands of random moves check it. A new member of `SideView` must not ask the game on its own.
- **A remembered tile stays as it was** when it was last seen.
- **Looking, copying and comparing views make no garbage.**
- **Finding ways and marking what is seen make no garbage.** Neither does thinking, once the planner has grown to its size.
- **Only `ITurnGame.TryMove` changes a situation,** and only a copy of the one that the game gave.
- **The planner knows only the situation or the guesses it gets.** It has no way to ask for more, so a game decides what is hidden from it.
- **A guess never changes what is known.** The planner cannot check this, because it knows no game. It takes its own turn from the first guess, tries its moves in the others, and ends the turn early where one of them is not possible.
- **One guess is the same as none:** `BeginWithGuesses` with one situation chooses exactly what `Begin` chooses. The limit counts for all guesses together.
- **What makes no sense is refused where it comes in,** such as a size of 0 or an area outside the map.
- **The limits of settings are written down twice,** for the schema and for settings made in code. A test compares them.

## Rules for battles

Each of these has tests.

- **Checking, foreseeing and doing are the same code.** `Foresee` does the commands on a copy. Never write a second calculation of what an action will do, not even for a text.
- **Every "no" has a name** in `BattleRefusal`. A new rule that forbids something gets a new one, and Common Ground a text for it.
- **Every battle ends,** because every aim has a `lastRound`.
- **Nobody stands in a wall or on somebody else,** and health stays between 0 and what a fighter began with.
- **There is no chance in the rules.** Only the opponent draws random numbers, to choose among turns that are nearly equal.
- **A turn of a condition counts only for whoever could still do something in it.**
- **New fields of the files are optional,** so that files from before stay right. Write a battle that needs them into the trials first.
- **Turned Earth has rules of its own.** It is in [the archive](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES), and no test compares the two any more.

## Changing how the opponent chooses

Any change to the order of the search, to how equal scores are handled or to how random numbers are used changes every battle of every game. That is allowed only on purpose. Tell the user before making it, because the levels of games were chosen with the old behavior.

## Verification

Run the tests of the library, `tests/Shvlchck.Samples.Tests` for the examples in the guide, and `tests/Shvlchck.Spaces.Tests`. For a change to battles alone, `tests/Shvlchck.Battles.Tests`, `tests/Shvlchck.BattleViews.Tests` and `BarnGameTests` of the guide's examples are enough. Then compare battles from before and after as [the development guide](../../docs/dev/DEVELOPMENT.md#change-the-parts-for-games-with-turns) says.
