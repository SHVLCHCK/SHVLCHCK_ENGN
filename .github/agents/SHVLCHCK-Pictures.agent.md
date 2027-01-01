---
description: Guides changes to the library of pictures, its cards, recipes, page and command, and to the tools that draw pixel art and cartoons.
---

<!--
  SHVLCHCK Pictures Agent
  Copyright 2027 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 270101
-->

# SHVLCHCK Pictures Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

Own IMGEDTR in `editors/IMGEDTR/src` with its test project, the library in `editors/IMGEDTR/src/data/pictures`, its schemas, `editors/IMGEDTR/art` with the cartridge, `editors/IMGEDTR/manual`, the command `pictures`, the code that copies, swaps and changes colors for the commands and IMGEDTR in `tools/Shvlchck.PictureLibrary`, and the tools `Shvlchck.PictureLibrary`, `Shvlchck.PixelArt` and `Shvlchck.CartoonArt`. A game that only needs a picture needs [the page](../../docs/man/Pictures.md) and [the command](../../docs/man/Command-Line.md#pictures), and not this file.

[The editors](../../docs/dev/systems/Editors.md) has the decisions that hold, with their reasons, and what is still weak. [The guide for developers](../../docs/dev/DEVELOPMENT.md#the-library-of-pictures) has the files of a picture, the commands, and the steps to add one.

## Rules to keep

Each of these has tests, but for the last three.

- **Every picture has a card, and every card a picture.** The name of the folder is the name of the picture.
- **Every recipe draws exactly its picture,** its file with movements or pieces, and its small image. After a change to a drawing tool, draw the library again and look at `git status`. A change that nobody asked for is a mistake.
- **The games keep their pictures.** They draw with the same tools, so run their art programs too. [The guide](../../docs/dev/DEVELOPMENT.md#the-library-of-pictures) lists them above the library.
- **Reserved pictures are only for our stories.** They are in no usual list. Only the user decides that a picture is Reserved, or no longer.
- **A picture in other colors is a new picture** with `recoloredFrom` on its card, and Reserved exactly when the first one is. The folder `Coloring` of `Shvlchck.PictureLibrary` reads and changes the colors of every kind of recipe. A new kind of recipe needs its colors there, and a new material a plain name in `ColorNames`.
- **Each piece of a set has a role,** in small words with `-` between them. A fence needs all sixteen ways it can go on, in the order up, right, down, left.
- **Cartoons for a map have one scale and one view,** which are in [The editors](../../docs/dev/systems/Editors.md). Each one is in the village of `CartoonVillageTests`. Look at it there beside the others, and not only alone.
- **Smooth pictures need room in their sheet.** Use `Images.LaySmooth` for cartoons, and let the edges go on only for pieces that join. Without it, faint lines show where a map is drawn small.
- **A cartoon that moves begins as the thing stands in its file.** A swing goes from there to its other end and back, a whole number of times, so a movement that repeats has no jump.
- **The page is made by the program.** Never write in `docs/man/Pictures.md`.
- **Words for filters** are in `PictureWords`. A new kind or theme also goes into the help and the manual of the command.
- **The engine reads the pieces.** `PicturePiecesFile` is in `Shvlchck.Graphics` and its schema in `schemas/`, so the library and the games use the same format. A new role for a ground or a fence needs `Shvlchck.MapViews` to know it.
- **Every picture can be copied,** and the game's `check` finds nothing wrong. A new kind of file beside a picture needs `PictureCopies`, a line in `PictureAdvice`, and an example in [the guide](../../docs/man/AI-Guide.md#pictures-from-the-library).
- **A new picture is marked `"isNew": true`** on its card, until the user keeps it. Pictures that you draw are new. Only a new picture may be removed, and the user decides, in IMGEDTR.
- **Wishes for a picture are in `"redo"`** on its `card.json`. Before you draw pictures, look for them with `git grep "\"redo\"" editors/IMGEDTR/src/data/pictures`. Draw such a picture again, remove the line, and leave `isNew`.
- **The library never refers to a game,** and a game never refers to the library. A game gets a copy.
- **A sentence says what can be seen,** in plain words, and how many sides or movements there are if that matters. Look at the picture on the page before you write it.
- **One picture has one style and one view.** The same thing in another style is another picture with its own card.

## Rules for the editor

- **It looks like SFXEDTR.** What both need is in `Shvlchck.Panels`, under [its rules](SHVLCHCK-Panels.agent.md), and never in two places.
- **A new picture needs no change in the editor.** Ask `PictureFiles` what a picture consists of, and never look for a name.
- **Nothing slow in a step:** files are read and cut in `BackgroundWork`, and only the finished picture goes to the graphics card.
- **Reserved pictures stay in their tab.** No list, number or sentence of another tab names one.
- **The map draws with `MapGround` only.** What it cannot do yet goes into `Shvlchck.MapViews`, with a test there, and never into the editor.
- **Pixel art gets larger only by whole numbers.**
- **No button for what does not work yet.**
- **A button does what the command does, with the same code.** A change to copying or swapping goes into `Shvlchck.PictureLibrary`, and a test compares the button with the command.
- **Only "Save as a new picture" and "Add to the library" add pictures,** and they never change a picture that is there. Keep and Redo change only `isNew` and `redo` on a card. Remove takes only a new picture, and only its own folder.
- **A file from outside is only read.** IMGEDTR never moves, changes or deletes it.
- **What changes the library needs the source.** In the download, a sentence from `SourceNeeded` stands in the place of the button. Every new button that writes into the library needs it, and a test in `PackedLibraryTests`.
- **A change to the editor changes its manual.** Run `editors/IMGEDTR/manual`, look at the pictures, and read the page of that task again.
- **Nothing of a game is replaced without a question.** Tests work with copies of games in temporary folders only.

## What a new game adds

With its last step, a game adds the pictures that another game could use:

1. Go through its `art` folder. Out stay marks and frames on the screen, cards, and painted scenes of its story.
2. Compare with the library. When the same thing is there in the same style, add it only if it has other movements, sides or a clearly different size.
3. Add each picture with its recipe, as [the guide](../../docs/dev/DEVELOPMENT.md#the-library-of-pictures) says. Main characters are Reserved.
4. Write the new pictures into the making-of file, and those that stay out with the reason.

## Checks

```sh
dotnet run -c Release --project editors/IMGEDTR/art -- .
dotnet run -c Release --project editors/IMGEDTR/manual
dotnet test -c Release --project tests/Shvlchck.PictureLibrary.Tests
dotnet test --project tests/Shvlchck.Cli.Tests -- --filter-class "*Pictures*"
dotnet test --project tests/Shvlchck.MapViews.Tests
dotnet test --project tests/Shvlchck.IMGEDTR.Tests
dotnet test --project tests/Shvlchck.Graphics.Tests -- --filter-class "*CartoonVillageTests"
```

Then look at the whole page in a browser.
