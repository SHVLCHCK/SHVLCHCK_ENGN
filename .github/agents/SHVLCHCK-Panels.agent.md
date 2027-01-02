---
description: Guides changes to buttons, sliders, text fields and undo for editors and tools, and to typing, windows for files and fonts from TrueType files.
---

<!--
  SHVLCHCK Panels Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 270101
-->

# SHVLCHCK Panels Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

Own `src/Shvlchck.Panels` with its test project, `src/Shvlchck.Graphics/Fonts` as far as it reads and paints `.ttf` files, and the parts of `Platform`, `Core` and `Engine` for typed text, the mouse wheel, copying and pasting, and windows for files. Use this file with the [Development agent](SHVLCHCK-Development.agent.md), which has the rules for all of the engine. A program that only uses the controls needs the guide and not this file: [Buttons, sliders and text fields](../../docs/man/AI-Guide.md#buttons-sliders-and-text-fields).

[Menus](../../docs/dev/systems/Menus.md) has the decisions that hold, with their reasons, and what is still missing for the Soundtrack Editor.

## Boundaries

- **`Panels` depends on `Core`, `Graphics` and `Manuals`,** which `PublicApiTests` checks. It knows no window: the program hands over `Typing` and `CopiedText`.
- **It is for editors and tools.** Menus of a game are in `Shvlchck.Menus`, which also works with a gamepad.
- **`ToolScreen.Manual` shows a manual.** Everything except the drawing is shared with the page for games: reading, pages, places on the page and going around in it are in `Shvlchck.Manuals`. A change there needs a look at both. The page asks before it leads to the web, and the program opens the address.
- **Add a control only when a program uses it.** SFXEDTR, IMGEDTR and the Soundtrack Editor decide what is needed.
- **What two editors need is here.** The bar at the top with the manual (`ProgramBar`, `TopBar`) and the cards of a library (`Card`) are shared, so a change shows in both.
- **It should stay easy to bring the Soundtrack Editor here.** Its way to describe controls is the model: a call changes a value and says so, `##` hides the end of a name, and `SameLine` and `SetNextWidth` say where things go.

## Rules to keep

Each of these has tests.

- **`Update` describes, `Draw` only draws.** `Draw` changes nothing, so a picture can be drawn twice or not at all.
- **Everything works with the keyboard alone,** and a frame shows where the keyboard is. A new control gets a test with the mouse and one with keys.
- **A step in which nobody touches anything makes no garbage,** and drawing it neither.
- **Typing steers nothing else.** While a field has the cursor, keys do no actions, apart from F1 to F12. A key that was pressed in a field does nothing until it is let go.
- **No letter that a player typed is lost,** also when the font does not have it.
- **What is above everything gets the mouse and the keys alone,** such as a question or an open choice.
- **Dragging counts as one change** for undo, and so does typing one word after another in a field.
- **Any window works,** also one of a single pixel.
- **Letters are painted in the size in which they are drawn,** on whole pixels. That keeps them sharp.
- **Colors, sizes and fonts are in `panels.json`** and never in the code.
- **Old recordings play.** New input is an optional part of the file.
- **While a recording plays or nobody is there, nothing outside changes:** no window for files opens, no file is written, and nothing is copied.
- **A program reads and writes only a file that the player chose.**

## Verification

Run the tests of `Panels`, `SFXEDTR`, `IMGEDTR`, `Core`, `Platform`, `Engine` and `Graphics`, and `tests/Shvlchck.Samples.Tests` for the example in the guide. [The development guide](../../docs/dev/DEVELOPMENT.md#change-buttons-and-text-fields) says how to change the saved pictures. Then open SFXEDTR in a real window and type, paste and choose a file, because no test reaches the windows of the system.
