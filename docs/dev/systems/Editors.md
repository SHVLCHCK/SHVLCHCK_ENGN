❰ [Back to the engine design](../Engine-Design.md)

<div align="center">

  <img src="../../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>The editors</h1>

</div>

Editors make things that games use. They are in `editors/` and are built with the engine like a game. There are two today: **SFXEDTR** for special effects, and **the shelf**, which shows our editors and games as cartridges and starts new games. **IMGEDTR**, for images, and the rebuilt Soundtrack Editor come later, as [the plan](../Plan.md) says.

## Libraries

| Library | What it does |
|---|---|
| `Shvlchck.Panels` | Buttons, sliders, text fields and undo. [Menus](Menus.md) has its page |
| `Shvlchck.Effects` | What SFXEDTR shows and changes. [Effects](Effects.md) has its page |

## Public names

None. Editors are programs, and games never use their code.

## Decisions that hold

- **There is no editor for whole games.** Each editor makes one kind of thing.
- **Editors share `Shvlchck.Panels`,** and none depends on another one.
- **An editor comes with a manual, a cartridge, a download and web pages,** like a game.

**SFXEDTR**

- **It is one program that grows:** the library first, then simple controls, then the parts, then the timeline.
- **It changes the text of a file, one value at a time.** Saving without a change gives the same bytes, and undo keeps the text. It never writes a file that `check` would refuse.
- **From the repository it saves into the library itself.** The download saves into the player's folder.
- **What is not saved yet is in `unsaved.json`,** so nothing is lost when the program closes.
- **The bars of the timeline show what really plays.** Dragging one writes the value that causes it.
- **Scenes with several effects are for looking.** Games cannot use their files.
- **The table of all effects in the manual is made by a test,** and the pictures of the manual by `dotnet run --project editors/SFXEDTR/manual`. A step that changes the editor changes its manual and pictures too.
- **Bold text in the manual is only for names on the screen.** F1 opens the manual.

**The shelf**

- **`data/cartridges.json` lists the cartridges,** each a PNG of 346 by 461 pixels.
- **It starts with `start/Windows/Shelf.cmd` or `start/MacOS/Shelf.command`,** and uses the command `new`.
- **Its page about AI agents** shows the text of [New-Game-Prompt.md](../../man/New-Game-Prompt.md).

## What is still weak

- SFXEDTR and the effects library have about 4,200 tests, more than all old games together. Step F14 looks for some that check the same thing twice.
- A curve has at most 24 points.
- SFXEDTR builds with two files of Marble Run, and its fighters come from Turned Earth. Step F12 has to move both first.
- The page "Try the controls" shows what `Shvlchck.Panels` can do. It moves into Common Ground with step F7.

## Read next

- [The manual of SFXEDTR](../../../editors/SFXEDTR/docs/man/README.md) and [the list of editors](../../../editors/README.md)
- [The rules for SFXEDTR](../../../.github/agents/SHVLCHCK-Effects.agent.md), and [how to change the shelf](../DEVELOPMENT.md#change-the-shelf)

**History:** steps 78, 79, 82b, 83, 87, 98 to 100, 102, in [the old design document](../Engine-Design.md#the-history-of-the-steps).

***

❰ [Back to the engine design](../Engine-Design.md)
