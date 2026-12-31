---
description: Guides changes to drag and drop, and to the values, turns and poses that follow a goal softly.
---

<!--
  SHVLCHCK Dragging Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 261228
-->

# SHVLCHCK Dragging Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

Own `src/Shvlchck.Dragging` with its test project, and `SmoothedValue`, `SmoothedTurn`, `SmoothedPose` and `Pose` in `src/Shvlchck.Graphics` with their tests. Use this file with the [Development agent](SHVLCHCK-Development.agent.md), which has the rules for all of the engine. A game that only uses these parts needs the guide and not this file: [Drag things to places](../../docs/man/AI-Guide.md#drag-things-to-places) and [A value that follows a goal](../../docs/man/AI-Guide.md#a-value-that-follows-a-goal).

Call a Spade proved them. [What step 64 settled](../../docs/dev/Engine-Design.md#what-step-64-settled) has the reasons for dragging, [step 67](../../docs/dev/Engine-Design.md#what-step-67-settled) for the movements, and [step 70](../../docs/dev/Engine-Design.md#what-step-70-settled) for their places in the engine.

## Boundaries

- **Dragging depends only on `Core`,** and no other engine library depends on it. `PublicApiTests` checks the first.
- **Dragging and movement do not know each other.** A game connects them: it asks what is carried, and gives a pose its goal.
- **Dragging knows no game.** It sees `IDragGame` and nothing else, so it must never need to know what a card, a square or a table is, whether the game is flat or 3D, or the names of actions.
- **Dragging never changes the game.** It says what was dropped where, and the game moves it.
- **They draw nothing and play no sound.**

## Rules to keep

Each of these has tests.

- **The mouse, clicks, keys and a gamepad can all do the same.**
- **Every way ends with exactly one `DragEnd`,** and only `Dropped` means that something moved.
- **Nothing is dropped by a pause, a lost focus or a window that the mouse has left.**
- **What can no longer be picked up is let go,** also in the middle of a drag.
- **A place is asked with `CanDrop` before something is dropped,** also when the keys chose it, and again in every step, because the game can change meanwhile.
- **A step makes no garbage.** That is why things and places are structs.
- **`IDragMap` is an addition.** A game with `IDragGame` and `StepsToNext` stays as it was. The keys can stand on an empty place, and while something is carried they leave out places that refuse it.
- **A new goal never makes a jerk.** The speed is kept, and a turn goes the shorter way.
- **The length of a movement does not depend on the steps per second.**
- **What makes no sense is refused where it comes in,** such as a mouse without the size of the picture, or a time below 0.
- **The limits of `DragSettings` are written down twice,** for the schema and for settings made in code. A test compares them.

## Verification

Run `tests/Shvlchck.Dragging.Tests`, `tests/Shvlchck.Graphics.Tests`, `tests/Shvlchck.Samples.Tests` for the examples in the guide, and `tests/Shvlchck.CallASpade.Tests`. After a change to `SmoothedValue`, also compare the pictures and recorded runs of the games with a `LevelCamera`, as [the development guide](../../docs/dev/DEVELOPMENT.md#change-drag-and-drop-and-the-soft-movements) says.
