❰ [Back to the engine design](../Engine-Design.md)

<div align="center">

  <img src="../../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>The editors</h1>

</div>

Editors make things that games use. They are in `editors/` and are built with the engine like a game. There are three today: **SFXEDTR** for special effects, **IMGEDTR** for images, which shows its [library of pictures](../../man/Pictures.md), changes their colors and copies them into games, and **the shelf**, which shows our editors and games as cartridges and starts new games. The rebuilt Soundtrack Editor comes later. [The plan](../Plan.md) says when.

## Libraries

| Library | What it does |
|---|---|
| `Shvlchck.Panels` | Buttons, sliders, text fields and undo. [Menus](Menus.md) has its page |
| `Shvlchck.Effects` | What SFXEDTR shows and changes. [Effects](Effects.md) has its page |

## Public names

None. Editors are programs, and games never use their code.

## Decisions that hold

- **There is no editor for whole games.** Each editor makes one kind of thing.
- **Editors share `Shvlchck.Panels`,** and none depends on another one. The bar at the top, the page with the manual and the cards of a library are there too, so all editors look alike.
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

**IMGEDTR**

- **It reads pictures beside the program,** two at a time, first those in sight. So it opens in about a second, and scrolling never waits.
- **Only the frames of one movement go to the graphics card.** `MovementFrames` cuts them out of the sheet, which can have thousands.
- **Pixel art gets larger only by whole numbers,** and where it does not fit, it is made smaller and smooth.
- **A person stands beside what has a size:** pixel art with pieces or movements, seen from above or from the side. The files of cartoons do not say how large they are.
- **Reserved pictures are only in their own tab.** When a search finds nothing in one tab but something in the other, the page says so.
- **The map for trying sets is a `MapGround`,** the same class as in a game. `Trying/MapFiles` writes the `ground.json` that a game would have into memory, and only `SetMark` changes tiles. So the editor has no rules of its own for pieces.
- **A drawing knows no picture.** Its tiles say fence, gate or the role of a ground, so it stays when the set or the ground changes. A set without a gate shows its fence there, and the gate comes back with the next set that has one.
- **Cartoons and pixel art are never on one map,** because their tiles have other sizes. Each style has its own person: the baker in pixel art, and the cartoon baker with joints, drawn 1.85 tiles high.
- **Nothing of the map is saved.** It stays until the editor closes.
- **A new picture needs no change in the editor.** One that the editor saves or adds is there at once, and any other after the next start.
- **The colors of a picture are those of its recipe.** A new color shows at once, also while somebody drags: the editor changes the colors of the finished picture, which comes close. Then the picture is drawn again from its recipe beside the program, and replaces the close one. The newest colors win.
- **One color of a material moves all its tones,** so the shading stays. Colors move in Oklab, by how people see them. Each tone can also be set alone.
- **A picture in new colors is a new picture.** The first one never changes. The card names it as `recoloredFrom`, and the new one is Reserved exactly when the first one is.
- **All files of a new picture are saved or none,** and only after the library would accept them.
- **The editor says when the page with all pictures is old,** with the command that makes it and the web pages again. It does not run it.
- **The download changes no library.** `PictureShelf.IsPacked` says that the library is in the program. A sentence from `SourceNeeded` then stands in the place of each button that needs the source, and `Refuse` stops a change that comes another way, such as a dropped file. Everything else works as in the source.
- **The command under a picture is for the engine's folder,** and names the chosen game. The download shows a sentence there.
- **A game says where its engine is.** `GameSources.FindEngineFolder` reads it, so the download finds the stand-ins that are drawn by code too.
- **The cartridge is made of pictures of the library,** by `dotnet run -c Release --project editors/IMGEDTR/art -- . --cartridge`, and a test draws it again.
- **The pictures of the manual are made by `editors/IMGEDTR/manual`,** with a small library of its own, so a new picture in the library does not change them. It shares the files that draw with the manual program of SFXEDTR. F1 opens the page about what is on the screen.
- **The button does what the command does, with the same code.** A copy and a swap are in `Shvlchck.PictureLibrary`, and tests compare the files. Only reserved pictures differ: the button asks first, and the command needs `--reserved`.
- **A swap takes no main character,** as the command takes none.
- **A file from outside is only read.** `Adding/` in `PictureLibrary` checks it, guesses its card and copies its bytes. One PNG at a time, and no JPG, because the library has see-through pictures. Up to 4096 pixels in each direction.
- **A picture of one's own is one finished picture,** without a recipe. It has no pieces for a map, because they would need a tile size and a footprint, which are two questions more.
- **A new picture is marked `isNew`,** when somebody adds it or saves it in other colors. The tab New shows them, and Keep takes the mark away. Wishes of Redo are in `redo` on the card.
- **Remove takes only a picture that is marked as new,** and only the files of its folder. The editor keeps them in memory until it closes, so that they can come back.
- **New reserved pictures are sorted in the Reserved tab,** because no other tab shows them.
- **Nothing is written while the editor is only tested,** without a player folder, as in SFXEDTR.
- **Choosing a game is shared,** as `GameList` and `GameChoice` in `Shvlchck.Panels`.

**The library of pictures**

- **It is in `editors/IMGEDTR/src/data/pictures`,** because it is the data of the editor that shows it. It stays when the old games leave, `export` puts it into the download of IMGEDTR, and no game refers to it, because a game gets a copy.
- **Each picture is a folder:** a card, the picture with the file for its movements or pieces, and the recipe from which a program draws it again. The eight cartoon plants and stones of Marble Run are drawn by code, and their cards say `code`.
- **A recipe is a file of the same kind as in the `art` folders of the games,** with only what one picture needs. Changing its colors changes no other picture.
- **The drawing code is in three tools:** `PixelArt`, `CartoonArt` and `PictureLibrary`. The games draw with the first two as well.
- **A set is a picture whose pieces have roles.** The roles of the fence are the ways it can go on, as `Shvlchck.MapViews` names them.
- **All cartoons from above have one scale and one view.** A tile has 96 pixels. One looks down by about 37 degrees, so a wall shows 4/5 of its height. The light comes from the upper left, and shadows fall to the right and a little down. The line is 3 pixels thick around a thing and 2 inside. A person is a little less than two tiles high.
- **A cartoon without joints can move too.** The recipe `cartoonMotions` adds `motions.json` to `things.json`: which parts swing, around which place, how far and how often. It makes a sheet of frames like those in pixel art, with 96 pixels for a tile. Use joints for somebody who is seen from several sides.
- **Smooth pictures have room around their pieces:** 8 pixels at the edge of the sheet and 16 between pieces. For fences and grounds, the outer pixels go on into that room, so that no seam shows.
- **Reserved pictures are our main characters.** No list shows them unless somebody asks.
- **[The page with every picture](../../man/Pictures.md) is made from the cards,** and a test says when it is old.
- **`pictures <picture> <program>` copies,** like `effects`. `PictureCopies` finds what is beside a picture by its schema and changes only `$schema`, because all other paths already start at the data folder. `PictureAdvice` has the lines that say how to show it.
- **All files are copied or none.** `GameFolder` in `Shvlchck.Core` knows the folder of a game, its schemas and what is there. Effects use it too, and so does the button in IMGEDTR.
- **`PictureFiles` says what a picture consists of:** pieces, movements or joints. The command, the editor and the page ask it, and `PieceShow` lays pieces side by side for the page and the editor.
- **The swap code is shared as source** with the command line, which must build before SDL3 is there: `StandIns/` has the finder, the swap and the folders of a game, and `PictureAdvice` is beside it.
- **The command does not draw.** It shares the code as source, because the tools that draw need SDL3, which `setup` may not have brought yet.

**The shelf**

- **`data/cartridges.json` lists the cartridges,** each a PNG of 346 by 461 pixels.
- **It starts with `start/Windows/Shelf.cmd` or `start/MacOS/Shelf.command`,** and uses the command `new`, so it makes [a nearly empty game](New-Games.md).
- **Its page about AI agents** shows the text of [New-Game-Prompt.md](../../man/New-Game-Prompt.md).

## What is still weak

- SFXEDTR and the effects library have about 4,200 tests, more than all old games together. None of them checks the same thing twice: one side tests the library, and the other what somebody does in the editor.
- IMGEDTR shows the names of movements and pieces as the files have them, such as `attack` and `down-2`.
- IMGEDTR shows a new color at once, but draws the exact picture slowly when it has many movements: the boar takes about 6 seconds, and the cartoon heroine 18. Until then, a few cartoon walls and grounds look a little different. Colors that were not saved are gone when it closes.
- A name of a color comes from the recipe, so a few are general, such as Cloth 1 and Cloth 2.
- The map in IMGEDTR takes one set at a time, and shows only its middle, without scrolling. Houses and trees cannot be put on it. Opening it with cartoons stops the window once for about 80 milliseconds.
- A picture of one's own in IMGEDTR has no recipe and no pieces, so its colors stay, and it cannot stand on a map. Taking back a removed picture works only until the editor closes.
- The exported IMGEDTR was tried on one PC only. Nobody has dropped a file onto it in a real window.
- A curve has at most 24 points.
- The library has no realistic pictures, and no cartoon people or animals for a map seen from above. So a cartoon village has nobody in it yet.
- Drawing the whole library takes about a minute and a half, so name the pictures that changed.

## Read next

- The manuals of [SFXEDTR](../../../editors/SFXEDTR/docs/man/README.md) and [of IMGEDTR](../../../editors/IMGEDTR/docs/man/README.md), and [the list of editors](../../../editors/README.md)
- [The rules for SFXEDTR](../../../.github/agents/SHVLCHCK-Effects.agent.md), [the rules for the pictures](../../../.github/agents/SHVLCHCK-Pictures.agent.md), [how to add a picture](../DEVELOPMENT.md#the-library-of-pictures), and [how to change the shelf](../DEVELOPMENT.md#change-the-shelf)

**History:** steps 78, 79, 82b, 83, 87, 98 to 100, 102, in [the old design document](../Engine-Design.md#the-history-of-the-steps).

***

❰ [Back to the engine design](../Engine-Design.md)
