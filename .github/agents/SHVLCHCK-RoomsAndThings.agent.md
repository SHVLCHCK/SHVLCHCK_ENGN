---
description: Guides changes to the libraries for rooms in 3D, figures with joints, plans of rooms, inventories, numbers and upgrades, and traps.
---

<!--
  SHVLCHCK Rooms And Things Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 261231
-->

# SHVLCHCK Rooms And Things Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

Own `src/Shvlchck.MapRooms`, `src/Shvlchck.JointedFigures`, `src/Shvlchck.LevelPlans`, `src/Shvlchck.Inventory`, `src/Shvlchck.InventoryViews`, `src/Shvlchck.Numbers`, `src/Shvlchck.Traps` and `src/Shvlchck.TrapViews`, the test project of each (`TrapViews` has its tests in `tests/Shvlchck.Graphics.Tests`), and the command `figures` in `tools/Shvlchck.Cli/Figures`. Use this file with the [Development agent](SHVLCHCK-Development.agent.md), which has the rules for all of the engine, and with the [Game Data agent](SHVLCHCK-GameData.agent.md) for the formats of files. A game that only uses these libraries needs [the guide](../../docs/man/AI-Guide.md#rooms-in-3d) and not this file.

ActionRoguelite proved them. [Levels](../../docs/dev/systems/Levels.md), [Quests and things](../../docs/dev/systems/Quests-and-Things.md) and [Figures](../../docs/dev/systems/Figures.md) have the decisions that hold, with their reasons, and what is still weak.

## Boundaries

- **`Numbers`, `LevelPlans`, `Inventory`, `JointedFigures` and `MapRooms` do not know each other.** A game can take one alone. `PublicApiTests` checks what may depend on what.
- **`Inventory` draws nothing,** and `InventoryViews` never decides whether a thing may move. `Traps` draws nothing, and `TrapViews` decides nothing.
- **They know no story and no game.** What a thing is good for, what an upgrade is called and what a kind of room means is said by the game. A game answers with `IInventoryGame`.
- **`JointedFigures` knows no fight.** A movement has named moments, and `MovePart.KindName` gives the names of the parts of a move. The game connects them.
- **Finished figures come as two files, whoever made them.** The command `figures` and the painter of ActionRoguelite write the same format. Never add something to it that only one of them can fill.

## Rules to keep

Each of these has tests.

- **No thing is ever lost or doubled.** Whatever `ThingGrids` refuses changes nothing. A new way to move something needs its part in the random test.
- **The same number gives the same plan, on every computer.** A change to `LevelPlanMaker` that alters plans breaks saved games and the numbers that players tell each other. Ask the user first.
- **Every plan can be finished.** `LevelPlanCheck` says so for each one, and the tests go through many numbers.
- **The order in which numbers are changed is fixed:** groups in their order, in each first everything that is added and then everything that is multiplied, and the limits last.
- **Nothing makes garbage in a step or while drawing,** once it was created.
- **Every mistake in a file has its file, line and column,** and names what does exist.
- **The schemas in `schemas/` come from the C# records:** `inventory`, `inventory-look`, `jointed-figure`, `jointed-movements`, `block-figure` and `models`. A test says how to save them again.

## Verification

Run the tests of the library, `tests/Shvlchck.Samples.Tests` for the examples in the guide, `tests/Shvlchck.Spaces.Tests` for the spaces of Common Ground, and `tests/Shvlchck.ActionRoguelite.Tests`, whose recorded pictures and nights show whether something looks or plays differently. After a change to `figures`, make the figures of Common Ground again and look at them.
