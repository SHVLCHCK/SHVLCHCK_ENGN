---
description: Guides the games built to grow the engine, and decides when a feature has earned its place in the engine.
---

<!--
  SHVLCHCK Prototypes Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 261230
-->

# SHVLCHCK Prototypes Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

Own how prototype games are planned and built, and when their code moves into the engine. The engine grows through these games: each one exists to prove a technology that later games can reuse. The [Development agent](SHVLCHCK-Development.agent.md) owns the engine side of any move.

## Choosing and scoping a game

- Give each game one main technology to prove, such as physics or voice synthesis. State it, and what "proven" means, before writing code.
- We started with Breakout. It proved the window, drawing, input, sound, JSON loading and exporting on Windows and Apple Silicon Macs.
- Build the smallest complete game that proves the technology: it starts, plays, ends and restarts. List what is left out.
- The user chooses which game comes next. Suggest one, with the reason, when the current game is finished.

## Building a game

- Keep everything needed to work on the game in `games/prototypes/<Name>/src/`: the project, code, data, schemas and build output. The user decided this on 2026-12-23, and moved our prototypes into `games/prototypes/` on 2026-12-28. Since 27.1.0.12, the finished ones are in [an archive of their own](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES). Next to it are `docs/man/README.md`, a simple manual for players, and `release/`, where the export command puts the download, which is not committed: [downloads go on GitHub's Releases page](SHVLCHCK-Export.agent.md). List every game in `games/README.md`.
- Use only the engine's public API. If the game needs engine internals, record the gap and fix the API instead of working around it.
- Keep the game's rules, names and content in the game, and its data in its own folder as the [Game Data agent](SHVLCHCK-GameData.agent.md) describes.
- Write a new feature in the game first. Keep it apart from the game's rules so that it can move later, but do not generalize it yet.
- Basics that no game can run without, such as the window, main loop, drawing and input, may start in the engine. Build only as much as the current game uses.
- One game never depends on another game. Shared code belongs in the engine or stays separate.

## Moving a feature into the engine

A feature is ready to move when all of these are true:

- It works in a finished or playable game, and its tests pass.
- Another game could use it, with other names, numbers and pictures. Common Ground, which shows it, is the second game that uses it.
- It can be described without mentioning the game it came from.
- Its public API is small, documented and usable without knowing how it works inside.

Then:

- Move every part that another game could use, [also those that draw](../../AGENTS.md#systems-belong-in-the-engine). Leave in the game what makes it itself, such as its story and how points count.
- Do it in the last step of the game at the latest.
- Make it a separate module only when a game would really want to leave it out. Otherwise add it to the module it fits.
- Switch the original game to the engine's version in the same change, delete the old copy, and confirm that the game still behaves the same.
- Give [Common Ground](../../games/Spaces/docs/man/README.md) a subspace that shows the system, in the same step. Without it, the step is not done. Its manual says [how to add a space](../../games/Spaces/docs/man/README.md#add-a-space).
- If a feature does not meet the conditions, leave it in the game and say which condition it misses.

## Keeping games working

- Keep earlier games building and running as the engine changes, because they show whether a change broke something. Retiring one is the user's decision.
- Fix an engine defect in the engine, not with a workaround in one game.

## Workflow

1. State the technology to prove, the smallest game that proves it, and what is left out.
2. Build it in small steps that each leave a game that runs.
3. Check it on every platform it claims to support, and export it.
4. List each feature that could move, and whether it meets the conditions.
5. Record in the current making-of file what was proven, what was not, and what moved.
