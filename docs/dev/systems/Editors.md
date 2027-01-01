❰ [Back to the engine design](../Engine-Design.md)

<div align="center">

  <img src="../../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>The editors</h1>

</div>

Editors make things that games use. They are in `editors/` and are built with the engine like a game. There are two today: **SFXEDTR** for special effects, and **the shelf**, which shows our editors and games as cartridges and starts new games. **IMGEDTR**, for images, has its [library of pictures](../../man/Pictures.md) already, but the editor itself comes later, like the rebuilt Soundtrack Editor. [The plan](../Plan.md) says when.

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

**The library of pictures**

- **It is in `editors/IMGEDTR/src/data/pictures`,** because it is the data of the editor that will show it. It stays when the old games leave, `export` puts it into the download of IMGEDTR, and no game refers to it, because a game gets a copy.
- **Each picture is a folder:** a card, the picture with the file for its movements or pieces, and the recipe from which a program draws it again. The eight cartoon plants and stones of Marble Run are drawn by code, and their cards say `code`.
- **A recipe is a file of the same kind as in the `art` folders of the games,** with only what one picture needs. Changing its colors changes no other picture.
- **The drawing code is in three tools:** `PixelArt`, `CartoonArt` and `PictureLibrary`. The games draw with the first two as well.
- **A set is a picture whose pieces have roles.** The roles of the fence are the ways it can go on, as `Shvlchck.MapViews` names them.
- **Reserved pictures are our main characters.** No list shows them unless somebody asks.
- **[The page with every picture](../../man/Pictures.md) is made from the cards,** and a test says when it is old.
- **`pictures <picture> <program>` copies,** like `effects`. `PictureCopies` finds what is beside a picture by its schema and changes only `$schema`, because all other paths already start at the data folder. `PictureAdvice` has the lines that say how to show it.
- **All files are copied or none.** `GameFolder` in `Shvlchck.Core` knows the folder of a game, its schemas and what is there. Effects use it too, and so will the button in IMGEDTR.
- **The command does not draw.** It shares the code as source, because the tools that draw need SDL3, which `setup` may not have brought yet.

**The shelf**

- **`data/cartridges.json` lists the cartridges,** each a PNG of 346 by 461 pixels.
- **It starts with `start/Windows/Shelf.cmd` or `start/MacOS/Shelf.command`,** and uses the command `new`, so it makes [a nearly empty game](New-Games.md).
- **Its page about AI agents** shows the text of [New-Game-Prompt.md](../../man/New-Game-Prompt.md).

## What is still weak

- SFXEDTR and the effects library have about 4,200 tests, more than all old games together. None of them checks the same thing twice: one side tests the library, and the other what somebody does in the editor.
- A curve has at most 24 points.
- Few houses, one fence and no realistic pictures are in the library.
- Drawing the whole library takes about a minute and a half, so name the pictures that changed.

## Read next

- [The manual of SFXEDTR](../../../editors/SFXEDTR/docs/man/README.md) and [the list of editors](../../../editors/README.md)
- [The rules for SFXEDTR](../../../.github/agents/SHVLCHCK-Effects.agent.md), [the rules for the pictures](../../../.github/agents/SHVLCHCK-Pictures.agent.md), [how to add a picture](../DEVELOPMENT.md#the-library-of-pictures), and [how to change the shelf](../DEVELOPMENT.md#change-the-shelf)

**History:** steps 78, 79, 82b, 83, 87, 98 to 100, 102, in [the old design document](../Engine-Design.md#the-history-of-the-steps).

***

❰ [Back to the engine design](../Engine-Design.md)
