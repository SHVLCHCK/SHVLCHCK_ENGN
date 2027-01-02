<div align="center">

  <img src="../../img/Starter-Cartridge.png" alt="Starter" width="346">

</div>

Choose **Play** on the title screen. Steer a ball around a field until the time is up. At the end it says how often you ran into an edge. There is nothing to win yet. Try holding Left until the ball stops at the edge. Stay there, then move away and come back. Reaching the edge again counts another bump. Holding the key against the same edge does not.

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
- **Stop being portable** is in the same place. It copies your saves and settings back to your own folder on this computer. If your own folder has different files, the game asks before replacing them. Keep a copy first if you want both sets. The folder `data` is then packed into a file such as `data-2026-12-30.zip` beside the game.

## Change the game

You can change the pictures, sounds, texts and numbers of the game.

1. Choose **Make portable** in the settings. All files of the game are then in the folder `data/game` beside it.
2. Change a file there. Texts and numbers are in files that end with `.json`, which every text editor opens.
3. Start the game again.

- You can also make a folder `mods` beside the game and put only the changed files there, with the same names and folders as in `data/game`. This works without making the game portable, and `mods` counts first.
- When a file has a mistake, the game says which file and line it is, and uses its own file.
- To have the original again, delete the changed file.
- A new version of the game keeps the files that you changed, and renews all others.

## Start the game

Only an exported game can keep files beside itself. When you run from the source, use **Open the save folder** to find your files.

Unpack the zip that you downloaded, and start the program inside. It is for 64-bit Windows 10 or newer, and nothing needs to be installed. The export command makes this zip in the folder `release`.

Windows may warn you, because the program is not signed. [What players see on Windows](../../../../docs/man/Exporting.md#what-players-see-on-windows) explains the warning.

To start it from the source instead, run this in the folder of the repository. [Build and run](../../../../docs/dev/DEVELOPMENT.md#build-and-run) says what you need first:

```sh
dotnet run --project games/Starter/src
```
