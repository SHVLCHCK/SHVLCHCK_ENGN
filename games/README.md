❰ [Back to repository main page](../README.md)

# Games

The games that live beside the SHVLCHCK engine: the one that shows everything it can do, the one that a new game begins with, a small example, and our newest.

**Our older games are in [an archive of their own](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES):** ten games and five test programs, each with its source, its manual and a download to play. We made each one to build and prove a part of the engine. They stay as they are, and no test compares them with the engine any more. Some have systems of their own that are older than the engine's, so do not copy those.

The downloads are for 64-bit Windows 10 or newer. Unpack the zip and start the program inside. Windows may warn you, because the programs are not signed. [What players see on Windows](../docs/man/Exporting.md#what-players-see-on-windows) explains the warning. There are no downloads for Macs yet.

The downloads of these games are on [the Releases page](https://github.com/SHVLCHCK/SHVLCHCK_ENGN/releases) of GitHub, as soon as they are published there.

## Common Ground

<a href="Spaces/docs/man/README.md"><img src="CommonGround/img/CommonGround-Cartridge.png" alt="Common Ground" width="192"></a>

[Common Ground](Spaces/docs/man/README.md) is not a prototype. It is a map of everything that the engine can do, with a small space for each part: moving, fights, quests, stories, levels, figures, the computer's turn, racing, physics, light and weather, sound, effects, menus and a crowd. It is made of plain blocks and lines, and is **the one game here that is made to be copied from**. [The command `add`](../docs/man/Command-Line.md#add) copies each space into a game of yours. What is still missing has a dashed line on the map. It has no download, but [the shelf](../editors/Shelf/docs/man/README.md) starts it. [Manual](Spaces/docs/man/README.md) · [Source](Spaces/src)

[The Common Ground before it](CommonGround/README.md) has five corners with pictures: three kinds of fights, a lane with a quest, and a cellar in 3D. It stays for now, because [a new game can also start from one of its corners](../docs/man/Command-Line.md#start-from-a-corner-of-the-old-common-ground). [Manual](CommonGround/docs/man/README.md) · [Source](CommonGround/src)

## Blank

[Blank](Blank/docs/man/README.md) is the nearly empty game that [the `new` command](../docs/man/Command-Line.md#new) copies: a title screen, settings, a manual, a pause menu and one empty screen to play on. It also has the music, the best times and the village that a new game can begin with. It is no game to play. [Manual](Blank/docs/man/README.md) · [Source](Blank/src)

## Games with pictures

| Game&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | What it is | | | |
|---|---|---|---|---|
| <a href="prototypes/ActionRoguelite/README.md"><img src="prototypes/ActionRoguelite/img/ActionRoguelite-Cartridge.png" alt="ActionRoguelite" width="192"></a> | A dungeon game with a village, with drawn people in a 3D world. A heroine goes down through three kinds of tunnel that are different every night, and fights five kinds of enemies with three tools, jars and holes that she digs. After each fight she chooses an upgrade, and a bag holds what she finds and can wear, and hats and boots show on her. What she brings home builds up the village. Below everything waits the Landlord, who pushes the walls of his hall | [Manual](prototypes/ActionRoguelite/docs/man/README.md) | [Source](prototypes/ActionRoguelite/src) | [Releases page](https://github.com/SHVLCHCK/SHVLCHCK_ENGN/releases) |
| <a href="Starter/README.md"><img src="Starter/img/Starter-Cartridge.png" alt="Starter" width="192"></a> | A small finished game, as an example: a title screen, a ball to steer until the time is up, a pause menu and a result screen | [Manual](Starter/docs/man/README.md) | [Source](Starter/src) | [Download](https://github.com/SHVLCHCK/SHVLCHCK_ENGN/releases/latest/download/Starter.zip) |

## How the folders work

| Folder | What is in it |
|---|---|
| `<Name>/src/` | Everything needed to work on the program: the project, the code and the data |
| `<Name>/docs/man/` | The manual, whose first page `README.md` explains the program and its controls |
| `<Name>/release/` | The finished program, as `<Name>.zip` for Windows and `<Name>-macOS.zip` for a Mac. Git ignores both. For ActionRoguelite, also the text of its release on GitHub |

A game that we make to grow the engine is a prototype, and has these folders in `prototypes/<Name>/`, like ActionRoguelite.

To make a game of your own, see [the guide for AI models](../docs/man/AI-Guide.md). It is the shortest introduction for people too. A new game of yours goes into `<Name>/`, beside the folder `prototypes`, with the same three folders. Add every new game to this page. Copy only from Common Ground. [A game that begins as a copy](../docs/man/Engine-Systems.md#a-game-that-begins-as-a-copy) says what that means for yours.

***

❰ [Back to repository main page](../README.md)
