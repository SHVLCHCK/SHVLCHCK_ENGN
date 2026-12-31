---
description: Guides changes to the libraries for fights, enemies, quests, things to find, best results and music that follows the game, and to Common Ground, the game that shows them.
---

<!--
  SHVLCHCK Fights Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 261230
-->

# SHVLCHCK Fights Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

Own `src/Shvlchck.Fights`, `src/Shvlchck.Enemies`, `src/Shvlchck.FightViews`, `src/Shvlchck.Platforming`, `src/Shvlchck.Finds`, `src/Shvlchck.Quests` and `src/Shvlchck.Records`, the test project of each, `GameMusic` in `src/Shvlchck.Music`, and `games/CommonGround` with the part of the `new` command that copies its corners. Use this file with the [Development agent](SHVLCHCK-Development.agent.md), which has the rules for all of the engine, and with the [Game Data agent](SHVLCHCK-GameData.agent.md) for the formats of files. Battles in turns belong to the [Turns agent](SHVLCHCK-Turns.agent.md). A game that only uses these libraries needs [the guide](../../docs/man/AI-Guide.md#fights-and-enemies) and not this file.

The reasons are in what the steps settled: [crowds](../../docs/dev/Engine-Design.md#what-step-103-settled), [minds and warnings](../../docs/dev/Engine-Design.md#what-step-104-settled), [the view from the side](../../docs/dev/Engine-Design.md#what-step-105-settled), [waves, bosses and weapons](../../docs/dev/Engine-Design.md#what-step-106-settled), [music and results](../../docs/dev/Engine-Design.md#what-step-108-settled), [quests and finds](../../docs/dev/Engine-Design.md#what-step-109-settled), and [names and copies of corners](../../docs/dev/Engine-Design.md#what-step-110-settled).

## Boundaries

- **`Fights` knows only `Core`.** It does not know how somebody walks, so it works from above and from the side. `Enemies` moves them, and `FightViews` draws, with `MapViews` for maps and figures, and plays the sounds of a fight. `AttackSigns` there is the second view of the same attacks, on the ground of a 3D world. Holes, soft walls, moving walls and the bell are in `Traps`, which the [Rooms and Things agent](SHVLCHCK-RoomsAndThings.agent.md) owns. `PublicApiTests` checks what may depend on what.
- **`Finds`, `Quests`, `Records` and `Menus` do not need each other.** What connects them are facts, numbers and lines of text, and the game hands them over.
- **They know no story and no game.** A thing, a fact, a mood and a mark are only names. What a heart does when it is picked up is a rule of the game.
- **`Fights`, `Enemies`, `Finds` and `Quests` draw nothing and play no sound.** They say what happened in this step. `FightViews` shows it and lets it be heard, from pictures and sounds that the game names.
- **A picture never changes a fight.** What `FightViews` does is worked out from the fight in each step.
- **Deep Sett, Spadework and Turned Earth keep fights of their own,** which are older. Do not switch them over, and do not copy from them. csb decided this.

## Rules for fights and enemies

Each of these has tests.

- **The same steps give the same result, digit for digit.** Nothing looks at a clock, and random numbers come from outside.
- **A step makes no garbage,** also with 800 enemies.
- **A warning shows exactly what will hit.** It is worked out from the parts that follow it, with the same code that decides who is hit. Never describe a warning a second time, in a file or in a picture.
- **An attack of an enemy without a warning is a mistake,** unless the file says that it is on purpose. No tempo makes a warning shorter than 0.4 seconds.
- **Nobody appears beside the hero,** in waves, crowds or homes. When no place is free, nobody comes.
- **Every wave ends,** also when somebody is behind a wall.
- **A boss that can only be hit when it is open has an open moment in each stage.**
- **New fields of the files are optional,** so that files from before stay right.
- **Write the enemies of other kinds of games as files first,** in [the trials](../../tests/Shvlchck.Enemies.Tests/Trials/README.md), before a format changes. One idea, the move, is for everybody. Do not add a part to a move for a single game.

## Rules for finds, quests, results and music

Each of these has tests.

- **Quests and finds keep everything in facts and numbers of the saved game.** They have no file of their own for the player, so an old saved game goes on working.
- **A new way to get or to lose something needs its part in `FindsCheck`.** Otherwise the check says that a game can be finished when it cannot.
- **Results of players are never lost.** A damaged file is copied before a new one is written, and the name of a list never changes.
- **The game says what is true, and the file says what is heard.** Never let a game name a state of the song.

## Rules for Common Ground

- **It is the one game that others copy from.** So it has no system of its own. When a corner needs one, it goes into the engine, or the corner does without. That includes everything that draws: `src/Shared` has only what connects the corners to the menus, the music and the story. [Step 112b](../../docs/dev/Engine-Design.md#what-step-112b-settled) lists what was moved and what stayed, and why.
- **When a system moves into the engine, its corner is made in the same step.** Without it, the step is not done. It is written fresh and kept short, and is no piece of the game that proved the system. When it fits into a corner that exists, put it there.
- **No corner uses another one,** and none has more than 700 lines of C#. `CornerRulesTests` checks both. When a corner gets longer, move what another game could use into the engine, and do not raise the limit.
- **`new --like` makes its copies from the real files.** What nobody uses any more is left out by itself. Only a paragraph of a shared file that belongs to some corners needs a mark:

  | Mark | What it does |
  |---|---|
  | `// Only with the lane.` above a paragraph | The paragraph, up to the next empty line, is only in games like the lane |
  | `// Only with the green or the hillside.` as the third line of a file | The whole file is only in games like these |
  | `// Only in Common Ground.` | No new game gets it |

- **A new corner** needs a folder in `src` with a `README.md`, a folder in `src/data` with the same name in small letters, a line in `CornerList.cs`, in `MenuAction` and in `menus.json`, a section in the manual, and a line in `LikeCornerBuildTests`. In the manual, say "the" and the name of the corner wherever something belongs only there, because the copy keeps or drops paragraphs and rows by that.

- **The pictures of the fence are drawn** by `games/CommonGround/art`. A test compares them. New games get the pictures and not the program.

## Changing a public name

Games that others made keep these names. Change one only with the user's yes, with every place that uses it, and write it into the changelog.

## Verification

Run the tests of the library, `tests/Shvlchck.Samples.Tests` for the examples in the guide, and `tests/Shvlchck.CommonGround.Tests`. In addition:

- **For `Enemies` or `Fights`,** `SameEnemiesTests` in `tests/Shvlchck.DeepSett.Tests`, and what [the development guide](../../docs/dev/DEVELOPMENT.md#change-fights-and-enemies) lists. Measure how long a step of a large crowd takes before and after.
- **For `Platforming`,** `tests/Shvlchck.Spadework.Tests`.
- **For `GameMusic` and `Records`,** the tests of the finished games that use them.
- **For Common Ground or the copies of its corners,** `NewLikeCornerTests`, `CornerMarksTests` and `LikeCornerBuildTests` in `tests/Shvlchck.Cli.Tests`. The last one builds a game from each corner and takes a few minutes.
