❰ [Back to repository main page](../README.md)

# Editors

Programs for making things that games use. They are built with the SHVLCHCK engine, like the [games](../games/README.md), and every command that works for a game works for them too.

| Editor&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | What it is | | |
|---|---|---|---|
| <a href="SFXEDTR/README.md"><img src="SFXEDTR/img/SFXEDTR-Cartridge.png" alt="SFXEDTR" width="192"></a> | An editor for special effects with a library of fire, smoke, explosions, fireworks, swings, shots, hits, street lamps, moods, skies, light that dazzles, and shock waves. Change one while it plays, or build one from parts, save it, and copy it into a game | [Manual](SFXEDTR/docs/man/README.md) | [Source](SFXEDTR/src) · [Download](https://github.com/SHVLCHCK/SHVLCHCK_ENGN/releases/latest/download/SFXEDTR.zip) |
| <a href="IMGEDTR/README.md"><img src="IMGEDTR/img/IMGEDTR-Cartridge.png" alt="IMGEDTR" width="192"></a> | The Image Editor. It shows [187 pictures](../docs/man/Pictures.md), including six [reserved for our stories](../docs/man/Pictures.md#reserved-our-main-characters): people, animals, houses, plants, fences and walls, things and ground, with kinds, filters and a search. A button copies a picture into a game, you can save one in other colors, and you can try fences and walls on a small map. Start it from the shelf, or with `start/Windows/IMGEDTR.cmd` in the engine's folder, or `start/MacOS/IMGEDTR.command` on a Mac. It has [a download](https://github.com/SHVLCHCK/SHVLCHCK_ENGN/releases/latest/download/IMGEDTR.zip) for Windows | [Manual](IMGEDTR/docs/man/README.md) | [Source](IMGEDTR/src) |
| <a href="Shelf/README.md"><img src="Shelf/img/Shelf.png" alt="The shelf" width="192"></a> | A shelf of cartridges that starts an editor or makes a new game. Start it with `start/Windows/Shelf.cmd` in the engine's folder, or `start/MacOS/Shelf.command` on a Mac. It has no download, because it needs the engine's source | [Manual](Shelf/docs/man/README.md) | [Source](Shelf/src) |

To [add a PNG](IMGEDTR/docs/man/Add-Your-Own.md) or save new colors in the library, use IMGEDTR from the source. [The comparison](IMGEDTR/docs/man/README.md#what-works-only-from-the-source) shows what works in the download.

[The plan of IMGEDTR](../docs/dev/IMGEDTR-Plan.md) says how it was planned, and what was left out.

## How the folders work

They are the same as for games:

| Folder | What is in it |
|---|---|
| `<Name>/src/` | Everything needed to work on the program: the project, the code and the data |
| `<Name>/docs/man/` | The manual, whose first page `README.md` explains the program and its controls |
| `<Name>/art/` | A small program that draws the icon, and in IMGEDTR also the cartridge and the library |
| `<Name>/manual/` | A small program that makes the pictures of the manual |
| `<Name>/release/` | The finished program |

Buttons, fields and lists come from the library `Shvlchck.Panels`. [The guide](../docs/man/AI-Guide.md#buttons-sliders-and-text-fields) shows how to use it. Add every new editor to this page.

***

❰ [Back to repository main page](../README.md)
