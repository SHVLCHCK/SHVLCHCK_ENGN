---
description: Guides changes to stories told in scenes, to large people made of parts with feelings, blinking and mouths, to painted places, and to first-time tips.
---

<!--
  SHVLCHCK Scenes Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 270101
-->

# SHVLCHCK Scenes Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

Own `src/Shvlchck.Scenes`, `src/Shvlchck.Figures`, `src/Shvlchck.PaintedPlaces` and `src/Shvlchck.Tips` with their test projects, and `BlendedValue` in `src/Shvlchck.Graphics`. Use this file with the [Development agent](SHVLCHCK-Development.agent.md), which has the rules for all of the engine, and with the [Game Data agent](SHVLCHCK-GameData.agent.md) when a file format changes. A game that only tells a story needs the guide and not this file: [Stories with scenes and large figures](../../docs/man/AI-Guide.md#stories-with-scenes-and-large-figures), [Painted places](../../docs/man/AI-Guide.md#painted-places), [A title with a painting that lives](../../docs/man/AI-Guide.md#a-title-with-a-painting-that-lives) and [Tips for the first time](../../docs/man/AI-Guide.md#tips-for-the-first-time).

Well, Spoken proved scenes, figures and painted places, and Call a Spade the tips. [Story](../../docs/dev/systems/Story.md) and [Figures](../../docs/dev/systems/Figures.md) have the decisions that hold, with their reasons, and what is still weak.

## Boundaries

- **`Scenes` depends on `Core`, `Graphics`, `Menus`, `Conversations` and `SavedGames`,** `Figures` on `Core` and `Graphics`, `PaintedPlaces` on `Core`, `Graphics` and `Particles`, and `Tips` only on `Core`. `PublicApiTests` checks all of them.
- **None knows another one, and none knows voices or music.** A game connects them: `ILineSpeaker` for a voice, `IDirectionHandler` for whatever a direction does, a `FigurePlace` for everybody on the stage, and `PlaceShow.GoTo` for the place of the stage.
- **What only one game has is a direction of that game.** Jars and tunes belong to Well, Spoken.
- **A figure knows no art program.** Its file says where each part is, and anything can draw it.
- **Scenes draw only the page with everything said.** The box is drawn by `Conversations`, people by the game, and places by the game or `PaintedPlaces`.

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
- **A painted place draws no people and keeps no facts.** The game does both. `FindShown` only answers which place shows.
- **Between two places with one picture, nothing gets dark,** and going on in the middle of the way never jumps.
- **Calm movements** have less air, no shaking, and a view that stands still.
- **A tip shows once,** also after a restart, one at a time and the most important one first. Only closing it, or its full time, makes it read.
- **A damaged or full disk never stops a game** because of its tips.

## Verification

Run the tests of the library that you changed, `tests/Shvlchck.Graphics.Tests`, `tests/Shvlchck.Spaces.Tests`, and `tests/Shvlchck.Samples.Tests` for the examples in the guide. [The development guide](../../docs/dev/DEVELOPMENT.md#change-scenes-and-large-figures) says how to show that nothing changed for players.
