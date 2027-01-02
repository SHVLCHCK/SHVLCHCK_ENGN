❰ [Back to the editors](../../../README.md)

<div align="center">

  <img src="../../img/IMGEDTR-Cartridge.png" alt="IMGEDTR" width="346">

</div>

IMGEDTR is the Image Editor. It shows every picture of our library. Look here for people, animals, houses, plants, fences and walls, things and ground. The **Reserved** tab holds six pictures of characters from our stories. You don't have to be able to draw or to program.

| Page | What you do there |
|---|---|
| [Find a picture](Find-a-Picture.md) | Search, choose kinds, and look at one picture large |
| [Copy it into a game](Copy-into-a-Game.md) | Put a picture into your game, also in the place of a stand-in |
| [Change its colors](Change-Colors.md) | Give a house a blue roof, and save it as a new picture |
| [Try it on a map](Try-on-a-Map.md) | Draw with a fence, a wall or a ground on a small map |
| [Add a picture of your own](Add-Your-Own.md) | Drag a PNG file onto the window |
| [Sort new pictures](Sort-New-Pictures.md) | Say whether a new picture stays |

## Start it

**From the engine's source.** You need the engine's folder and the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0). There are three ways:

- On [the shelf](../../../Shelf/docs/man/README.md), click the cartridge.
- Double-click `start/Windows/IMGEDTR.cmd` in the engine's folder, or `start/MacOS/IMGEDTR.command` on a Mac.
- In the Command Prompt, go to the engine's folder. If this is your first start, [get SDL3](../../../../docs/man/README.md#what-you-need) there first. Then type:

```sh
dotnet run --project editors/IMGEDTR/src
```

**As a download for Windows.** It comes with the next release of the engine, on [the page of releases](https://github.com/SHVLCHCK/SHVLCHCK_ENGN/releases). You then unpack `IMGEDTR.zip` into a folder of its own and double-click `IMGEDTR.exe`. Nothing has to be installed. It needs 64-bit Windows 10 or newer, and a graphics card with Direct3D 12. The program is not signed, so Windows can [warn you or block it](../../../../docs/man/Exporting.md#what-players-see-on-windows). There is no download for Macs.

## What works only from the source

The download has the library packed inside the program, and cannot change it. Where something needs the source, a sentence says so in the place of the button.

| | Source | Download |
|---|---|---|
| Search, and look at pictures | yes | yes |
| Copy into a game, and take the place of a stand-in | yes | yes |
| Try fences, walls and ground on a map | yes | yes |
| Look at other colors | yes | yes |
| Save other colors as a new picture | yes | no |
| Add a picture of your own | yes | no |
| Say whether a new picture stays | yes | no |
| Copy with a command, and open the folder of a picture | yes | no |

## Keys

| Key | What it does |
|---|---|
| Tab, Shift and Tab | Go to the next or the previous control. A blue frame shows where you are |
| Arrow keys | Go to the control beside this one, or move in a list |
| Enter, space bar | Press a button or choose a card |
| Escape | Closes an open choice |
| Arrow keys, space bar and Delete on the map | Choose a tile, draw there, and take away |
| Ctrl and Z | Takes back the last change of a color or on the map |
| Ctrl and Y, or Ctrl, Shift and Z | Does it again |
| F1 | Opens this manual at the page about what is on the screen, and closes it again |

**Size** at the top makes all texts and controls larger or smaller.

***

❰ [Back to the editors](../../../README.md)
