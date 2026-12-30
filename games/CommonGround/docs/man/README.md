<div align="center">

<h1>Common Ground</h1>

</div>

A game with a corner for each kind of enemy, move or fight that the engine has. Try one, look at its data, and copy it into a game of your own. So far there are two corners.

## The green

You have a shovel, and rats, boars and toads want you off their green. Nobody is really hurt: the village only trains here.

**Everybody warns before they attack.** An orange area on the ground shows what will be hit, and fills until it happens. Leave it, or roll through.

| Who | What they do | What helps |
|---|---|---|
| Rat | Comes from everywhere, waits a little away from you, and leaps. At most two at once | Step aside, or hit it first |
| Boar | Strolls at its home until it sees you, then charges far. It also runs over rats | Step aside. When it runs into a wall, it is stunned for a moment |
| Toad | Keeps away from you and spits | Step aside, or swing at the spit to sweep it away |

Boars and toads give up when you are far away, and go home. A while after you drove one off, a new one comes to its home.

The hearts at the top show how much you can take. After the last one you are driven off, and a swing begins the green again.

There are 10 rats at the start. The line at the top says how many there are and how many enemies you drove off. You can have from 5 to 800 rats.

## The hillside

You see it from the side. Run and jump to the flag at its other end, and throw clods of earth on the way.

| Who | What they do | What helps |
|---|---|---|
| Beetle | Walks to and fro | Jump on it, jump over it, or throw |
| Frog | Sits, crouches and hops | Jump on it, throw, or run past after it has landed |
| Bee | Flies to and fro in waves | Throw, jump on it, or wait until it is away |
| Toad | Stands still and spits when you come near. An orange strip shows where | Jump over the spit, throw twice, or jump on it |

**Beetles, frogs and bees hurt when you touch them,** except from above: whoever falls on an enemy hits it and bounces. Hold the jump to bounce higher. A toad does not hurt when you touch it.

You have four hearts. After the last one, a throw begins the hillside again, and so it does at the flag. Down and jump together drop you through a wooden ledge.

## Controls

| | Keyboard | Mouse | Gamepad |
|---|---|---|---|
| Move | Arrow keys, or W, A, S and D | | Left stick or direction buttons |
| Swing | X or J | | Left face button |
| Roll | Space or K | | Bottom or right face button |
| Jump, on the hillside | Space, W or the up arrow key. Longer for higher | | Bottom face button |
| Throw, on the hillside | X or J | | Left face button |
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
dotnet run --project games/CommonGround/src -- hillside
```

With `--show-boxes` you see what the rules see: everybody's box, what a warning will hit, and what hits right now. [The guide](../../../../docs/man/AI-Guide.md#see-the-boxes-of-a-fight) explains the colors:

```sh
dotnet run --project games/CommonGround/src -- green --show-boxes
```
