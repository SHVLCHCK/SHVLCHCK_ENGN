---
description: Guides changes to special effects: the file of an effect, the library that plays it, its checks, the recipes and the pages of SFXEDTR.
---

<!--
  SHVLCHCK Effects Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 261228
-->

# SHVLCHCK Effects Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

Own `src/Shvlchck.Effects` with its test project, `editors/SFXEDTR` with its tests and the effects in its data folder, `Amount` and `JsonTextPatch` in `src/Shvlchck.Core`, `DrawnPicture`, `Bend`, `BrightLight`, `BackgroundBlur` and `Lamp` in `src/Shvlchck.Graphics`, and the `effects` command. Use this file with the [Development agent](SHVLCHCK-Development.agent.md) and the [Game data agent](SHVLCHCK-GameData.agent.md). The controls of the editor belong to the [Panels agent](SHVLCHCK-Panels.agent.md). A game that only plays effects needs the guide and not this file: [Play an effect from the library](../../docs/man/AI-Guide.md#play-an-effect-from-the-library).

The parts of the plan about what [step 79](../../docs/dev/Engine-Design.md#what-step-79-settled), [step 80](../../docs/dev/Engine-Design.md#what-step-80-settled) and [step 81](../../docs/dev/Engine-Design.md#what-step-81-settled) settled have the reasons, and ["SFXEDTR"](../../docs/dev/Engine-Design.md#sfxedtr) the plan. The four rules for effects and recipes are in [the rules for a new game](SHVLCHCK-NewGame.agent.md#special-effects).

## Rules to keep

Each of these has tests.

- **Old files stay good.** Games have copies that nobody updates. A new kind of part, a new family and new values are optional additions. Never change what an existing value means.
- **An effect never changes the game.** It wishes for a shake, a flash or a sound, and the game does it. `Shvlchck.Effects` does not need the sound library, which `PublicApiTests` checks.
- **The same number for chance gives the same effect,** and each part has random numbers of its own.
- **There is a fixed number of particles and effects at once, and playing makes no garbage.**
- **Nothing flashes more than three times in one second,** also when several effects play. Calm effects shake and flash less and do not flicker.
- **What is wrong is found before it plays.** What a schema cannot say is in `EffectChecker`. The game, the `check` command and the editor use the same code.
- **`Files` needs nothing but `Core`.** The command line tool compiles this folder, because it must build before SDL3 is installed.
- **The editor changes the text of a file,** one value at a time. Everything else stays, byte for byte. It never writes a file that `check` would refuse, and never replaces a file of a game without asking.
- **A game pays only for what it asks for.** Bright light, distances and the copy of the picture exist only from the first frame that needs them. A game without them is drawn by the same shaders as before, and its pictures stay the same byte for byte. Compare all games before and after a change.
- **A bend never shows anything from beyond the edge of the picture,** and moves by whole pixels in pixel art.
- **A lamp only adds light, and none appears or goes out from one picture to the next.** It works with a flat camera and in a world with depth. The camera decides which, and the file is the same.
- **Tests, scripts and recordings change nothing outside.** The tests of the editor work on a copy of the library.

## A new recipe

- It is a complete file in `editors/SFXEDTR/src/data/effects/<theme>`. Its name is free in the whole library, because a game keeps all of its effects in one folder.
- `name`, `about` and `tags` are for people: a short name, one sentence that says what one sees, and everyday words.
- It has up to four controls that a person understands. Each one still looks sensible at both ends.
- Look at it in all three art styles, and on a dark and a bright backdrop. An effect that bends needs a backdrop with details, and bright light and blur need one with depth. Look at an effect with a lamp in the street at night and on the stage.
- Sounds are made by us. No recording is used without asking the user.
- Ideas from other projects go into `docs/dev/Inspiration.md`. Never copy their code or their numbers.

## Verification

Run the tests of `Effects`, `SFXEDTR`, `Cli`, `Core`, `Graphics` and `Samples`, and `check editors/SFXEDTR`. The tests play every file of the library in all styles, and move every control to both ends. Then open SFXEDTR in a real window and look, because no test can say whether an effect is beautiful.
