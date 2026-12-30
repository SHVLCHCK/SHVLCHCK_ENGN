<div align="center">

  <img src="../../img/Starter-Cartridge.png" alt="Starter" width="346">

</div>

A small game to start your own from. Steer a ball around a field until the time is up. At the end it says how often you ran into an edge. There is nothing to win yet.

## Controls

| | Keyboard | Mouse | Gamepad |
|---|---|---|---|
| Move the ball | Arrow keys, or W, A, S and D | | Left stick or direction buttons |
| Pause | Escape or P | | Start button |
| Choose a line of a menu | Up and down arrow keys, or W and S | Point at it | Left stick or direction buttons |
| Do what the line says | Enter or Space | Click | Bottom button |
| Change a setting that has a bar or choices | Left and right arrow keys, or A and D | Drag the bar, or click the choice | Left stick or direction buttons |
| Go back from a menu | Escape or Backspace | Click **Back** | Right face button |
| Turn the pages of **How to play** | Left and right arrow keys, or A and D | Click **< Previous** and **Next >** | Left stick or direction buttons |
| Go on after a pause | Escape, Backspace or P | | Right face button or Start button |

These are the keys and buttons at the start. You can choose others for moving and pausing in the settings. The keys of the menus stay as they are. The line under the field names the keys that you have now.

The game also pauses when you switch to another window.

The line **How to play** shows this manual inside the game. It is on the title screen and in the pause menu. The line **Licenses** on the title screen shows the licenses of the software inside the game.

## Settings

The line **Settings** is on the title screen and in the pause menu. The game remembers what you choose.

| Line | What it does |
|---|---|
| Sounds | How loud the sounds are |
| Silent in the background | Nothing is heard while you use another program |
| Full screen | Fills the whole screen |
| Text size | Makes the texts of the menus larger |
| Keys and buttons | Which key or button does what |
| Open the save folder | Shows the folder with your files |
| Make portable | Keeps your files beside the game. The next section explains it |
| Original settings | Sets everything on this page back, also the keys |

## Take it with you

The game can keep your files beside itself, so that you can play on another computer from a USB stick. Unpack the zip into a folder of your own first, and then choose **Make portable** in the settings.

- Your files are then in the folder `data` beside the game. To take everything with you, copy the whole folder that has the game.
- To install a new version, replace only the program and leave `data` where it is.
- **Stop being portable** is in the same place. It copies your files back to your own folder on this computer. If your own folder has different files, the game asks before replacing them. Keep a copy first if you want both sets. The old `data` folder stays beside the game under a name such as `data-unused`.

## Start the game

Only an exported game can keep files beside itself. When you run from the source, use **Open the save folder** to find your files.

Unpack the zip that you downloaded, and start the program inside. It is for 64-bit Windows 10 or newer, and nothing needs to be installed. The export command makes this zip in the folder `release`.

Windows may warn you, because the program is not signed. [What players see on Windows](../../../../../docs/man/Exporting.md#what-players-see-on-windows) explains the warning.

To start it from the source instead, run this in the folder of the repository. [Build and run](../../../../../docs/dev/DEVELOPMENT.md#build-and-run) says what you need first:

```sh
dotnet run --project games/prototypes/Starter/src
```
