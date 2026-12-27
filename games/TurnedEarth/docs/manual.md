# Turned Earth

A small turn-based strategy game that is not finished yet. So far there is one small battle in plain colored shapes, and you lead both sides. There is no digging, no computer opponent and no sound. [The plan](../../../docs/dev/Engine-Design.md#the-strategy-game) says what comes next.

## Start the game

There is no download yet. Run this in the folder of the repository. [Build and run](../../../docs/dev/DEVELOPMENT.md#build-and-run) says what you need first:

```sh
dotnet run --project games/TurnedEarth/src
```

## Controls

The game is made for the mouse, and the keyboard and a gamepad can do everything too.

| | Mouse | Keyboard | Gamepad |
|---|---|---|---|
| Point at a tile | Move | Arrow keys | Left stick or direction buttons |
| Choose somebody or a tile, and confirm | Left button | Enter or Space | Bottom button |
| Undo the last thing | Right button, or **Take back** for a way | Escape or Backspace | Right face button |
| Choose the next or the previous one who can still do something | | Tab or Q | Shoulder buttons |
| Let the chosen one do nothing more | **Finish** | F | Left face button |
| End the turn of the whole side | **End turn** | E | Top button |
| Move the view | Go to the edge of the window | W, A, S and D | Right stick |
| Pause | | P, or Escape when nothing is left to undo | Start button |
| Read the data files again | | F5 | |

The game also pauses when you switch to another window. The pause menu can begin the battle again, switch to full screen and show the licenses. F5 is for making the game and does nothing in an exported one.

## A turn

1. **Click somebody** of the side that has its turn. The panel at the upper left says which one it is. Blue tiles show where they can go, and red ones whom they can strike.
2. **Point at a tile.** Dots show the way, and the text at the bottom says exactly what a click will do: how many steps it takes, how many hearts a strike costs, and whether it pushes. White hearts are the ones that would be lost.
3. **Click.** Going happens at once, because it can be taken back. A strike waits for a second click on the same tile.
4. When everybody has struck or finished, the other side begins. **End turn** ends it earlier, and asks once more while somebody could still do something.

You can click an enemy who is farther away but on a red tile. Then the chosen one goes to the nearest place first. To choose the side from which they strike, go there yourself.

## The rules

- Everybody goes up, down, left or right, once in a turn, and then does one thing: strike or nothing. Whoever has struck is finished.
- A road, a floor and grass take one step. A field and rough ground take two. Nobody can enter water, walls and trees.
- One can go through friends, but not stop on them, and not go through the others.
- A strike reaches only somebody right beside, not across a corner. It always does what the text says. There is no chance.
- The hammer of the smith and the tusks of the boar push by one tile. Whoever is pushed against a wall, water, a tree, the edge of the map or somebody else stays there and loses one more heart.
- Whoever has no hearts left is out. The side with nobody left has lost.
- A way can be taken back until that person has struck or finished, as long as nobody stands on the old tile.

| Who | Letter | Hearts | Steps | Strikes with |
|---|---|---|---|---|
| Heroine | H | 5 | 4 | Shovel, 2 hearts |
| Smith | S | 6 | 3 | Hammer, 2 hearts, and pushes |
| Rat | R | 2 | 5 | Bite, 1 heart |
| Boar | B | 5 | 3 | Tusks, 2 hearts, and pushes |

A blue ring means a villager, and a red one a raider.

## Change the game

All numbers, texts and colors are in `games/TurnedEarth/src/data`. Change a file, save it and press F5 in the game. The battle goes on, unless its map or its people have changed. When a file has a mistake, the game says so at the top and keeps the old numbers.

| File | What it changes |
|---|---|
| `pieces.json` | Hearts, steps and strikes of everybody, and what a push against something costs |
| `ground.json` | How many steps each kind of ground takes |
| `battles/test-map.json` | The map as a drawing made of text, and who stands where. To move somebody, move their letter |
| `battles.json` | Which battle is played |
| `pointing.json` | What needs a second click, and how fast the chosen tile moves with the keys |
| `camera.json` | How much of the map is visible, and how fast the view moves |
| `look.json` | Colors and sizes of everything on the map |
| `hud.json` | Texts, panels and buttons |
| `menus.json`, `input.json` | The menus, and the keys and buttons |

This command checks the files without starting the game:

```sh
dotnet run --project tools/Shvlchck.Cli -- check games/TurnedEarth
```
