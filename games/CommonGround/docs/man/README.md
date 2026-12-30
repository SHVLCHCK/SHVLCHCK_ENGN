<div align="center">

<h1>Common Ground</h1>

</div>

A game with a corner for each kind of enemy, move or fight that the engine has. Try one, look at its data, and copy it into a game of your own. There is one corner so far.

## The green

Three hundred rats want to be where you are. They go around walls and trees and through narrow doors, and they make room for each other instead of standing in one spot.

You have a shovel. A swing hits every rat in front of you, pushes them away and stops everything for a moment. A second hit drives a rat off, and a new one comes from the edge of the green. The rats do not bite yet, so nothing can happen to you.

The line at the top says how many rats there are and how many you drove off. You can have more or fewer of them, from 20 to 800.

## Controls

| | Keyboard | Mouse | Gamepad |
|---|---|---|---|
| Move | Arrow keys, or W, A, S and D | | Left stick or direction buttons |
| Swing | X or J | | Left face button |
| Roll | Space or K | | Bottom or right face button |
| More rats | E | | Right shoulder button |
| Fewer rats | Q | | Left shoulder button |
| Pause | Escape or P | | Start button |
| Choose a line of a menu | Up and down arrow keys, or W and S | Point at it | Left stick or direction buttons |
| Do what the line says | Enter or Space | Click | Bottom button |
| Change a setting that has a bar or choices | Left and right arrow keys, or A and D | Drag the bar, or click the choice | Left stick or direction buttons |
| Go back from a menu | Escape or Backspace | Click **Back** | Right face button |
| Turn the pages of **How to play** | Left and right arrow keys, or A and D | Click **< Previous** and **Next >** | Left stick or direction buttons |
| Go on after a pause | Escape, Backspace or P | | Right face button or Start button |

These are the keys and buttons at the start. You can choose others for playing in the settings. The keys of the menus stay as they are.

The game also pauses when you switch to another window. **Start again** in the pause menu begins the corner anew.

## Settings

The line **Settings** is on the title screen and in the pause menu. The game remembers what you choose.

| Line | What it does |
|---|---|
| Sounds | How loud the sounds are |
| Silent in the background | Nothing is heard while you use another program |
| Full screen | Fills the whole screen |
| Text size | Makes the texts larger |
| Keys and buttons | Which key or button does what |
| Open the save folder | Shows the folder with your files |
| Make portable | Keeps your files beside the game, in the folder `data`, so that you can take all of it with you |
| Original settings | Sets everything on this page back, also the keys |

## Start the game

There is no download yet. Run this in the folder of the repository. [Build and run](../../../../docs/dev/DEVELOPMENT.md#build-and-run) says what you need first:

```sh
dotnet run --project games/CommonGround/src
```

The name of a corner starts the game right there:

```sh
dotnet run --project games/CommonGround/src -- green
```
