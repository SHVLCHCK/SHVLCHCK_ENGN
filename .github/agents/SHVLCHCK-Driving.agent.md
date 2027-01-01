---
description: Guides changes to the libraries for games with cars, which are how a car drives, the camera behind it, building roads and land from points, things beside a road, races with computer drivers, what a race shows, and the clock with laps and checkpoints.
---

<!--
  SHVLCHCK Driving Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 270101
-->

# SHVLCHCK Driving Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

Own `src/Shvlchck.Cars`, `src/Shvlchck.ChaseCameras`, `src/Shvlchck.Roads`, `src/Shvlchck.Roadsides`, `src/Shvlchck.Courses`, `src/Shvlchck.Races` and `src/Shvlchck.RaceViews`, and the test project of each. Use this file with the [Development agent](SHVLCHCK-Development.agent.md), which has the rules for all of the engine, and with the [Physics agent](SHVLCHCK-Physics.agent.md) for anything that changes how a body moves. A game that only uses these libraries needs [the guide](../../docs/man/AI-Guide.md#cars-and-roads) and not this file.

Roadworks proved them. The last four were rebuilt from it in step 133, and the clock also from Marble Run and Spadework. [Racing](../../docs/dev/systems/Racing.md) has the decisions that hold, with their reasons, and what is still weak.

## Boundaries

- **Cars, the camera and roads do not know each other.** `Cars` depends on `Core` and `Physics`, `ChaseCameras` on `Core`, `Graphics` and `Physics`, and `Roads` only on `Core`. `Roadsides` adds only `Roads`, `Races` uses `Cars`, `Courses`, `Physics` and `Roads`, and `RaceViews` uses `Races`. `PublicApiTests` checks it. No other engine library depends on them.
- **The clock knows nothing of cars and roads.** `Courses` depends only on `Core`, because it is also for a ball and for somebody who runs.
- **A game names each one in its project,** so that other games do not carry it.
- **A car knows no road, player or race.** It gets `CarControls` and pushes a body. A computer driver uses the same controls as a player, and nothing else.
- **A road knows no car and no color.** The name of a surface means something only to the game. Lines on the road and the look of things beside it belong in the game.
- **Only `RaceViews` draws.** The others draw nothing, and none of them plays a sound or opens a window.

## Rules to keep

Each of these has tests.

- **The same steps give the same result, digit for digit.** A car's step depends on its controls and on the world, and not on time, order or random numbers. The same plan gives the same land.
- **A step of a car makes no garbage.**
- **The ground of a road has no hole,** and every triangle faces up. The builder looks for holes itself and refuses to give a land that has one.
- **The weight of a car changes only how cars push each other.** Springs, engine and brakes are given for each kilogram.
- **A car that stands stays where it is,** also on a slope.
- **The camera never goes through a wall.**
- **Computer drivers get no help.** They use only `CarControls`, and they finish each track of the tests without standing still for long. A harder level is faster on every track.
- **Every race ends,** and the same settings, seed and controls give the same race.
- **No shortcut brings a car ahead.** Places follow the way on the road without a checkpoint left out.
- **Nothing stands on the road, in a building or in the view of a corner.**
- **Every mistake in a car file has its line and column.** Every mistake in a road names its points. All of them come at once.
- **The limits of a car's numbers are written down twice,** for the schema and for settings made in code. A test compares them.
- **The schemas `schemas/car.schema.json` and `schemas/race.schema.json` come from the C# records.** A test says how to save them again. The looks of `RaceViews`, `RoadsidePlan`, `TrackSettings` and `CourseRules` are parts of a game's own file, and have no schema.

## Changing how a car drives

Treat it as a change of every game with a car, and tell the user before making it. A value in a game's `car.json` is nearly always the better place. No test can tell how driving feels.

## Verification

Run the tests of the library, `tests/Shvlchck.Samples.Tests` for the examples in the guide, `RaceTests` and `DrivingTests` in `tests/Shvlchck.Spaces.Tests`, and, after a change to cars, the camera or roads, `tests/Shvlchck.Roadworks.Tests`. Roadworks does not use the other four. Compare `Roadworks.txt`, `Roadworks-tracks.txt` and `Roadworks-race.txt` in `artifacts/recorded-runs` from before and after, as [the development guide](../../docs/dev/DEVELOPMENT.md#change-the-parts-for-cars-and-roads) says.
