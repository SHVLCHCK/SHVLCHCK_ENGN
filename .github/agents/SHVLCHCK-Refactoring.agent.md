---
description: The rules for a refactoring round, one chunk of the repository at a time, for every model that does one.
---

<!--
  SHVLCHCK Refactoring Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 270102
-->

# SHVLCHCK Refactoring Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

**Every model that does a refactoring round follows these rules, Claude and ChatGPT alike.** A round is work on the engine, so `AGENTS.md` counts in full. The rules for [outside code reviews](SHVLCHCK-CodeReview.agent.md) and [documentation work](SHVLCHCK-Documentation.agent.md) do not apply to it. When ChatGPT does a round, it [works in a silo](../../AGENTS.md#chatgpt-works-in-a-silo), and Claude makes the changes in the repository.

A round cleans up one [chunk](#the-chunks). It looks for:

- things that nobody uses
- code that exists twice
- files that have grown too big
- slow code, only where a measurement shows that it matters, before and after

What looks alike and stays is in the making-of files of [27.1.0.14](../../docs/dev/makingof/R27.01.00.14.md#alike-and-it-stays), [27.1.0.15](../../docs/dev/makingof/R27.01.00.15.md) and [27.1.1.15](../../docs/dev/makingof/R27.01.01.15.md#alike-and-it-stays), with the reason for each pair. Do not look at those again without a new one.

It adds no features. A bug that you find is reported, not fixed in the round, unless the user says so.

## When

One chunk per round, between games, in this order:

1. The [code review](SHVLCHCK-CodeReview.agent.md) of the last game, and its fixes.
2. The refactoring round.
3. The [documentation round](SHVLCHCK-Documentation.agent.md), [status documents](SHVLCHCK-Documentation.agent.md#the-status-documents) included, so that the documents describe the cleaned-up code, and then the [API reference](SHVLCHCK-Documentation.agent.md#the-api-reference).
4. The user pushes.

Every chunk gets one turn per cycle, and after the sixth the cycle starts again. The order within a cycle may change to suit the next game: take the chunk that it builds on most among those that have not had their turn.

## A round

The user's usage is limited, so a round is what fits in one sitting.

1. **Check the start.** `git status` shows no changes of others in the chunk, and its tests pass. Ask before a long or heavy run, because it can disturb other work on the computer.
2. **List the findings first.** Read what was left over last time. For each finding give the place, the gain, the risk and roughly the size. [KNOWN-ISSUES.md](../../docs/KNOWN-ISSUES.md) and [the pages of the systems](../../docs/dev/Engine-Design.md#the-systems) explain many choices that look odd.
3. **Do the most useful ones.** You need not wait for an answer, except before changing a public engine name or removing something that the user might still want.
4. **Write down the rest** in [the chunk's row](#done-and-left-over), with the date and the version.

[Dotnet-Janitor.agent.md](Dotnet-Janitor.agent.md) says how to clean up safely.

## What must stay the same

- **Nothing changes for a player.** The tests that [Which tests to run](../../AGENTS.md#which-tests-to-run) asks for pass, and pictures and recorded runs are the same before and after. Do not change a test or a saved picture to make a change pass. A test of something that was removed or renamed changes with it.
- **Public engine names** that games or the AI guide use change only with a good reason, and then everywhere in the same commit: code, games, templates, tests, examples and documents.
- **Finished games stay as history.** Touch one only where it carries a copy of something that the engine now has, or where a changed engine name makes you. A round does not make downloads again.
- The [code rules](../../AGENTS.md#code-rules), the [date lines](../../AGENTS.md#date-lines-in-c-files) and [Record the work](../../AGENTS.md#record-the-work) apply.

## Commits

Make one commit for each library, tool or game, with its tests, so that each can be checked or undone alone. This needs the user's permission. Without it, stage as [Stage changes, never commit](../../AGENTS.md#stage-changes-never-commit) says. Never push.

## The chunks

Every project belongs to exactly one chunk. A library or tool brings its test project along.

| Chunk | Code | Tests |
|---|---|---|
| **1. Drawing** | `src/Shvlchck.Graphics`, `src/Shvlchck.Animation`, `src/Shvlchck.Figures`, `src/Shvlchck.Particles`, `src/Shvlchck.Effects` | `tests/Shvlchck.Graphics.Tests`, `tests/Shvlchck.Animation.Tests`, `tests/Shvlchck.Figures.Tests`, `tests/Shvlchck.Particles.Tests`, `tests/Shvlchck.Effects.Tests` |
| **2. Foundation** | `src/Shvlchck.Core`, `src/Shvlchck.Platform`, `src/Shvlchck.Engine`, `src/Shvlchck.Manuals`, `src/Shvlchck.Menus`, `src/Shvlchck.Dragging`, `src/Shvlchck.Cards`, `src/Shvlchck.CardViews`, `src/Shvlchck.CardFaces`, `src/Shvlchck.CardMatchViews`, `src/Shvlchck.CardTables`, `src/Shvlchck.CardCollections`, `src/Shvlchck.Conversations`, `src/Shvlchck.Scenes`, `src/Shvlchck.PaintedPlaces`, `src/Shvlchck.Tips`, `src/Shvlchck.SavedGames`, `tools/Shvlchck.Walk`, and `src/Shared`, which several libraries compile into themselves | `tests/Shvlchck.Core.Tests`, `tests/Shvlchck.Platform.Tests`, `tests/Shvlchck.Engine.Tests`, `tests/Shvlchck.Walk.Tests`, `tests/Shvlchck.Manuals.Tests`, `tests/Shvlchck.Menus.Tests`, `tests/Shvlchck.Dragging.Tests`, `tests/Shvlchck.Cards.Tests`, `tests/Shvlchck.CardViews.Tests`, `tests/Shvlchck.CardFaces.Tests`, `tests/Shvlchck.CardMatchViews.Tests`, `tests/Shvlchck.CardTables.Tests`, `tests/Shvlchck.Conversations.Tests`, `tests/Shvlchck.Scenes.Tests`, `tests/Shvlchck.PaintedPlaces.Tests`, `tests/Shvlchck.Tips.Tests`, `tests/Shvlchck.SavedGames.Tests` |
| **3. 2D worlds and pixel art** | `src/Shvlchck.TileMaps`, `src/Shvlchck.TopDown`, `src/Shvlchck.Travel`, `src/Shvlchck.Grids`, `src/Shvlchck.TurnPlanning`, `src/Shvlchck.LevelPlans`, `src/Shvlchck.Traps`, `src/Shvlchck.Inventory`, `src/Shvlchck.InventoryViews`, `src/Shvlchck.Numbers`, `tools/Shvlchck.PixelArt`, `tools/Shvlchck.CartoonArt`, `tools/Shvlchck.PictureLibrary`, `tools/Shvlchck.Measuring`, and `editors/IMGEDTR` | `tests/Shvlchck.TileMaps.Tests`, `tests/Shvlchck.TopDown.Tests`, `tests/Shvlchck.Travel.Tests`, `tests/Shvlchck.Grids.Tests`, `tests/Shvlchck.TurnPlanning.Tests`, `tests/Shvlchck.LevelPlans.Tests`, `tests/Shvlchck.Traps.Tests`, `tests/Shvlchck.Inventory.Tests`, `tests/Shvlchck.InventoryViews.Tests`, `tests/Shvlchck.Numbers.Tests`, `tests/Shvlchck.Measuring.Tests`, `tests/Shvlchck.PictureLibrary.Tests`, `tests/Shvlchck.IMGEDTR.Tests`. PixelArt and CartoonArt have no test project: the library of pictures and the art tests of the games check them |
| **4. 3D worlds** | `src/Shvlchck.Physics`, `src/Shvlchck.Cars`, `src/Shvlchck.Roads`, `src/Shvlchck.Roadsides`, `src/Shvlchck.Courses`, `src/Shvlchck.Races`, `src/Shvlchck.RaceViews`, `src/Shvlchck.ChaseCameras`, `src/Shvlchck.Floating`, `src/Shvlchck.MapRooms`, `src/Shvlchck.JointedFigures`, `src/Shvlchck.TrapViews`, `src/Shvlchck.Placeholders` | `tests/Shvlchck.Physics.Tests`, `tests/Shvlchck.Cars.Tests`, `tests/Shvlchck.Roads.Tests`, `tests/Shvlchck.Roadsides.Tests`, `tests/Shvlchck.Courses.Tests`, `tests/Shvlchck.Races.Tests`, `tests/Shvlchck.RaceViews.Tests`, `tests/Shvlchck.ChaseCameras.Tests`, `tests/Shvlchck.Floating.Tests`, `tests/Shvlchck.MapRooms.Tests`, `tests/Shvlchck.JointedFigures.Tests` |
| **5. Sound and command line** | `src/Shvlchck.Audio`, `src/Shvlchck.Music`, `src/Shvlchck.Composing`, `src/Shvlchck.Voices`, `tools/Shvlchck.Cli`, `tools/Shvlchck.SongReferences`, `tools/Shvlchck.ComposingReferences`, `tools/Shvlchck.VoiceReferences` | `tests/Shvlchck.Audio.Tests`, `tests/Shvlchck.Music.Tests`, `tests/Shvlchck.Composing.Tests`, `tests/Shvlchck.Voices.Tests`, `tests/Shvlchck.Cli.Tests` |
| **6. Games and shared parts** | everything in `games/`, and the shared build files (`Directory.*`, `global.json`, `Shvlchck.slnx`, `.github/workflows`) | `tests/Shared`, `tests/Shvlchck.Samples.Tests` and the test projects of the games |

In chunk 6, look for copies of what the engine has, for slow or doubled tests, and at `games/Blank`, which the `new` command copies, at `games/Starter`, and the shared test code. The finished games are in [the archive](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES) and need no round.

`tools/Shvlchck.SongReferences` and `tools/Shvlchck.ComposingReferences` need the Soundtrack Editor next to this repository, and `tools/Shvlchck.VoiceReferences` a copy of the voice editor. None of them is in the solution.

## Done and left over

| Chunk | Last done | Version | Left over |
|---|---|---|---|
| 1. Drawing | 2026-12-27 | 26.12.5.14 | Glow with smooth edges: the world and the glow each keep a depth with four samples, and sharing one could save about 59 MB at 2560 by 1440 for each picture in progress. `ScenePipelines` and `GlowPipelines` have the same three properties and `Dispose`. A `Font` cannot be freed, so reading the data again leaves the old one in memory. That happens only during development, and needs a new public method and a change in every game. In debug builds, reading pictures is slow: `<Optimize>` in the project file of `Shvlchck.Graphics` would take the slowest tests of IMGEDTR from 91 to 36 seconds, but makes debugging that library harder. |
| 2. Foundation | 2026-12-28 | 26.12.7.8 | `ValueFinder` and `JsonPlaceFinder` both follow a path through a JSON file, but one stops at the nearest place and gives a line, and the other gives an error and a column. Checking all data of a whole visual novel takes about 50 ms at its start, and remembering more patterns would save 5 to 7. `SceneReader` has 424 lines, but all of them share its state. |
| 3. 2D worlds and pixel art | 2027-01-02 | 27.1.1.15 | `Portraits` in `tools/Shvlchck.PixelArt` (five files, 610 lines) has no user since Well, Spoken left. It stays, because the user wants it to look better for a later game. `SolidPainter` and `PartPicture` go through the pixels around a shape in the same way, seven lines each. `ThingGrids` has 582 lines and `TileBox` 489, but each is one class that shares its state. In IMGEDTR, messages on the page for colors begin with their code, and those for adding a picture do not. |
| 4. 3D worlds | never | | |
| 5. Sound and command line | never | | |
| 6. Games and shared parts | never | |  |

Replace a row's left-over list at each round. Keep it to a short line per finding.

After Call a Spade, on 2026-12-27, the user skipped the code review, the refactoring round and the documentation round this one time, to go straight to Well, Spoken. The rules stay for later games. The release 27.1.1.0 has no refactoring round either (the user, 2027-01-01), because the foundation round had changed most of the code just before. From 27.1.2.0 on, every release has all three.

## Prompts

Paste one of these to start. The sentence about commits gives the permission; leave it out to commit yourself.

Chunk 1:

```text
Do a refactoring round for chunk 1, Drawing, as .github/agents/SHVLCHCK-Refactoring.agent.md says. You may commit, one commit per library, tool or game. Do not push.
```

Chunk 2:

```text
Do a refactoring round for chunk 2, Foundation, as .github/agents/SHVLCHCK-Refactoring.agent.md says. You may commit, one commit per library, tool or game. Do not push.
```

Chunk 3:

```text
Do a refactoring round for chunk 3, 2D worlds and pixel art, as .github/agents/SHVLCHCK-Refactoring.agent.md says. You may commit, one commit per library, tool or game. Do not push.
```

Chunk 4:

```text
Do a refactoring round for chunk 4, 3D worlds, as .github/agents/SHVLCHCK-Refactoring.agent.md says. You may commit, one commit per library, tool or game. Do not push.
```

Chunk 5:

```text
Do a refactoring round for chunk 5, Sound and command line, as .github/agents/SHVLCHCK-Refactoring.agent.md says. You may commit, one commit per library, tool or game. Do not push.
```

Chunk 6:

```text
Do a refactoring round for chunk 6, Games and shared parts, as .github/agents/SHVLCHCK-Refactoring.agent.md says. You may commit, one commit per library, tool or game. Do not push.
```

To check the chunk list, now and then:

```text
Check whether the chunk list in .github/agents/SHVLCHCK-Refactoring.agent.md still fits the repository: every project in src, tools, games and tests is in exactly one chunk, the folders exist, and no chunk has grown far bigger than the others. Propose changes to me and change nothing until I agree.
```
