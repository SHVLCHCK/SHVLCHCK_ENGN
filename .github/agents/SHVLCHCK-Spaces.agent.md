---
description: Guides changes to Common Ground, to the nearly empty game, to the commands new, add, placeholders and swap, and to the library of stand-ins.
---

<!--
  SHVLCHCK Spaces Agent
  Copyright 2027 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 270101
-->

# SHVLCHCK Spaces Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

Own `games/Spaces`, `games/Blank`, `src/Shvlchck.Placeholders`, and `New/`, `Places/` and `StandIns/` in `tools/Shvlchck.Cli`, with their tests. Two parts belong to others: the corners in `New/Corners` to [the Fights agent](SHVLCHCK-Fights.agent.md), and the library of pictures to [the Pictures agent](SHVLCHCK-Pictures.agent.md). A game that only uses these commands needs the guide and not this file: [Take places from Common Ground](../../docs/man/AI-Guide.md#take-places-from-common-ground).

[New games](../../docs/dev/systems/New-Games.md) has the decisions that hold, with their reasons, and what is still weak.

## Rules for Common Ground

- **A new system gets a place,** as [its manual](../../games/Spaces/docs/man/README.md#add-a-space) says. The place has at most 300 lines of code, uses no other place, and has no system of its own.
- **Every place is copied into other games.** Write the names of actions and data files as texts in the code of the place, so that `add` finds them. Put nothing into `src/Shared` that only some places need.
- **`src/Shared` is the same as in Blank,** apart from the map. A test compares `ISpace`, `SpaceTools` and `SpaceEntry`, which the places rely on. Change both together.
- **What it shows, it draws with `Shvlchck.Placeholders` or with the engine.** A new kind of plain thing goes into that library when a second place needs it.
- **Its pictures change only on purpose.** `tools/Shvlchck.Walk` compares them.

## Rules for the commands

- **All or nothing.** Every change goes through `FileChanges`, and every command has a test with a mistake in the middle.
- **Nothing is replaced unasked.** Somebody may have worked on that file for days.
- **No list of what a place needs.** If `add` misses something, teach `PlaceNeeds` to find it.
- **Each message says what to do next,** with the command as it has to be typed in that folder. It has to work in the Command Prompt.
- **A game made earlier keeps working.** Change the folders and names that `new` makes only with a good reason.

## Verification

Run `tests/Shvlchck.Spaces.Tests`, `tests/Shvlchck.Blank.Tests`, `PlaceholdersDrawingTests` in `tests/Shvlchck.Graphics.Tests`, and in `tests/Shvlchck.Cli.Tests` the classes `NewCommandTests`, `AddCommandTests`, `StandInsCommandTests` and `NewOutsideGameTests`. Two more build whole games and take minutes: `OutsideGameBuildTests` and `AllPlacesInOneGameTests`. After a change to how something is drawn, also run [the walk](../../docs/dev/DEVELOPMENT.md#walk-through-the-games-like-a-person).
