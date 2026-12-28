---
description: Guides changes to stories told in scenes, and to large people made of parts with feelings, blinking and mouths.
---

<!--
  SHVLCHCK Scenes Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 261228
-->

# SHVLCHCK Scenes Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

Own `src/Shvlchck.Scenes` and `src/Shvlchck.Figures` with their test projects, and `BlendedValue` in `src/Shvlchck.Graphics`. Use this file with the [Development agent](SHVLCHCK-Development.agent.md), which has the rules for all of the engine, and with the [Game Data agent](SHVLCHCK-GameData.agent.md) when a file format changes. A game that only tells a story needs the guide and not this file: [Stories with scenes and large figures](../../docs/man/AI-Guide.md#stories-with-scenes-and-large-figures).

Well, Spoken proved them. [What step 72 settled](../../docs/dev/Engine-Design.md#what-step-72-settled) has the reasons for scenes, [step 74](../../docs/dev/Engine-Design.md#what-step-74-settled) for the people, and [step 77](../../docs/dev/Engine-Design.md#what-step-77-settled) for their places in the engine.

## Boundaries

- **`Scenes` depends on `Core`, `Graphics`, `Menus`, `Conversations` and `SavedGames`,** and `Figures` on `Core` and `Graphics`. `PublicApiTests` checks both.
- **Neither knows the other, and neither knows voices or music.** A game connects them: `ILineSpeaker` for a voice, `IDirectionHandler` for whatever a direction does, and a `FigurePlace` for everybody on the stage.
- **What only one game has is a direction of that game.** Jars, tunes and painted places belong to Well, Spoken.
- **A figure knows no art program.** Its file says where each part is, and anything can draw it.
- **Scenes draw only the page with everything said.** The box is drawn by `Conversations`, and people and places by the game.

## Rules to keep

Each of these has tests.

- **A story is only its way.** Facts, the stage and everything said are worked out from the way, so going back, skipping, saving and loading always agree. Never keep something beside it.
- **A direction changes the stage without a picture or a sound,** because `StoryExplorer`, `StoryWays` and loading use it too.
- **Each direction is exactly one thing.** Those of a game are counted too.
- **Every mistake names its file and how to correct it,** and all of them come at once.
- **A saved story of an older version goes on** at the last part of its way that still exists.
- **A saved story misses nothing.** Directions that have not happened yet happen after loading, and a task that is done is not asked for again. A line counts as read once its words begin.
- **One button is enough,** and skipping never passes a line that was not read before.
- **A figure moves by whole pixels** and is never turned or scaled between them.
- **A face is only numbers.** A feeling has those that differ, and a number without pictures does nothing.
- **People move the same in every run,** also when they blink and shift their weight.
- **A step makes no garbage** while nothing new begins.

## Verification

Run the tests of both libraries, `tests/Shvlchck.WellSpoken.Tests`, `tests/Shvlchck.Graphics.Tests`, and `tests/Shvlchck.Samples.Tests` for the examples in the guide. [The development guide](../../docs/dev/DEVELOPMENT.md#change-scenes-and-large-figures) says how to show that nothing changed for players.
