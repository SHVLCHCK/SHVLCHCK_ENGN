---
description: Guides changes to the libraries for games with cars, which are how a car drives, the camera behind it, and building roads and land from points.
---

<!--
  SHVLCHCK Driving Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 261227
-->

# SHVLCHCK Driving Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

Own `src/Shvlchck.Cars`, `src/Shvlchck.ChaseCameras` and `src/Shvlchck.Roads`, and the test project of each. Use this file with the [Development agent](SHVLCHCK-Development.agent.md), which has the rules for all of the engine, and with the [Physics agent](SHVLCHCK-Physics.agent.md) for anything that changes how a body moves. A game that only uses these libraries needs [the guide](../../docs/man/AI-Guide.md#cars-and-roads) and not this file.

Roadworks proved them. [What step 47 settled](../../docs/dev/Engine-Design.md#what-step-47-settled) has the reasons for how the car drives, [step 48](../../docs/dev/Engine-Design.md#what-step-48-settled) for the roads, and [step 53](../../docs/dev/Engine-Design.md#what-step-53-settled) for the libraries.

## Boundaries

- **None of the three knows another.** `Cars` depends on `Core` and `Physics`, `ChaseCameras` on `Core`, `Graphics` and `Physics`, and `Roads` only on `Core`. `PublicApiTests` checks it. No other engine library depends on them.
- **A game names each one in its project,** so that other games do not carry it.
- **A car knows no road, player or race.** It gets `CarControls` and pushes a body. A computer driver uses the same controls as a player, and nothing else.
- **A road knows no car and no color.** The name of a surface means something only to the game. Lines on the road, trees, laps, places and drivers belong in the game.
- **They draw nothing, play no sound and open no window.**

## Rules to keep

Each of these has tests.

- **The same steps give the same result, digit for digit.** A car's step depends on its controls and on the world, and not on time, order or random numbers. The same plan gives the same land.
- **A step of a car makes no garbage.**
- **The ground of a road has no hole,** and every triangle faces up. The builder looks for holes itself and refuses to give a land that has one.
- **The weight of a car changes only how cars push each other.** Springs, engine and brakes are given for each kilogram.
- **A car that stands stays where it is,** also on a slope.
- **The camera never goes through a wall.**
- **Every mistake in a car file has its line and column.** Every mistake in a road names its points. All of them come at once.
- **The limits of a car's numbers are written down twice,** for the schema and for settings made in code. A test compares them.
- **The schema in `schemas/car.schema.json` comes from the C# records.** A test says how to save it again.

## Changing how a car drives

Treat it as a change of every game with a car, and tell the user before making it. A value in a game's `car.json` is nearly always the better place. No test can tell how driving feels.

## Verification

Run the tests of the library, `tests/Shvlchck.Samples.Tests` for the examples in the guide, and `tests/Shvlchck.Roadworks.Tests`. Compare `Roadworks.txt`, `Roadworks-tracks.txt` and `Roadworks-race.txt` in `artifacts/recorded-runs` from before and after, as [the development guide](../../docs/dev/DEVELOPMENT.md#change-the-parts-for-cars-and-roads) says.
