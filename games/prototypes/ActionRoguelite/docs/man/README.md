# ActionRoguelite

The beginning of a dungeon game. A heroine with a shovel goes down into tunnels that are different every night, and living clods of earth climb out of the ground around her. Three levels lead down to the hall of the Landlord.

The village, the upgrades and the Landlord himself are still missing. People and enemies are drawn pictures that stand in a 3D world. She can go behind a pillar, and then a line shows where she is.

## Controls

| | Keyboard | Mouse | Gamepad |
|---|---|---|---|
| Walk | Arrow keys, or W, A, S and D | | Left stick or direction buttons |
| Swing the shovel or the pickaxe | Space | | Bottom button |
| Roll | Shift | | Right shoulder button or right trigger |
| Dig a hole | E | | Left shoulder button or left trigger |
| Change between shovel and pickaxe | Q | | Right face button |
| Look from another height | V | | Top button |
| Change the light | L | | Left face button |
| Climb up a rope | Space, beside the rope | | Bottom button |
| Pause | Escape or P | | Start button |
| Choose a line of a menu | Up and down arrow keys, or W and S | Point at it | Left stick or direction buttons |
| Do what the line says | Enter or Space | Click | Bottom button |
| Change a setting that has a bar or choices | Left and right arrow keys, or A and D | Drag the bar, or click the choice | Left stick or direction buttons |
| Go back from a menu | Escape or Backspace | Click **Back** | Right face button |
| Turn the pages of **How to play** | Left and right arrow keys, or A and D | Click **< Previous** and **Next >** | Left stick or direction buttons |
| Go on after a pause | Escape, Backspace or P | | Right face button or Start button |

These are the keys and buttons at the start. You can choose others in the settings, except for the menus. The line at the bottom of the picture names the keys that you have now, and says which view, which light and which tool you have.

She can swing while she runs. When you press again during a swing, the next one follows at once.

Push the stick a little to walk slowly. The game also pauses when you switch to another window.

## A night in the tunnels

Each level has four rooms and a resting place. Below the third level is the hall of the Landlord, which is still empty.

**Two or three ways** lead on at the back of a room, and a sign above each one says what is behind it. When she comes near, its name appears too.

| Sign | What is there |
|---|---|
| Shovel and pickaxe | A fight |
| Chest | A treasure with guards. The chest opens when they are beaten. So far there is only a heart in it |
| House | Something that the village has lost, also with guards. Walk up to it to take it. Nobody can take it back yet |
| Mole | A quiet visitor. Nobody fights here, and he has something to say |
| Lantern | A resting place with two hearts and a rope |
| Key | The hall of the Landlord |

- **The ways close when a fight begins** and open when it is won. Bars and dark signs show that they are closed.
- **She walks through a way,** without pressing anything. No way leads back.
- **Her hearts and her tool** stay as they are from room to room.
- **The rope** ends the night. A page then shows what she did.
- **Some rooms have walls of soft earth** with something behind them. No sign says so, but they are lighter than other walls.

**When all hearts are gone,** a new night begins in other tunnels.

### The number of a night

Every night has a number from 1 to 10,000. The same number always gives the same tunnels. The pause menu shows it.

**Choose a night** on the title screen shows the map of a night and lets you play it. Type the number, or change each digit with up and down. With the mouse, click the upper or lower half of a digit. **Map of this night** in the pause menu shows the night that you play. A star marks where she is.

### Stop and go on

The game saves by itself whenever she comes into a room. When you choose **Play** and a night is saved, you can go on with it or begin a new one. It goes on at the beginning of the room, with the hearts that she had there.

## The fight

She has five hearts, at the top left.

**Touching an enemy never hurts.** Only an attack does, and each one shows on the ground first where it will hit. An enemy that is about to attack also gets an orange line around it. Only a few attack at the same time, however many there are.

| | What it does |
|---|---|
| Shovel | Fast and wide. It hits everybody in half a circle in front of her |
| Pickaxe | Slow and narrow, but it hits three times as hard |
| Roll | Goes through everybody, and for most of it nothing can hurt her. It also breaks off a swing |
| Hole | She digs it in front of her. Whoever walks into it is stuck for about two seconds, and the next blow finds them there |

**Holes:** there can be three at once, and each holds up to three enemies. A hole closes after 12 seconds, or as soon as the first one gets out of it. When she digs a fourth, the oldest closes. She walks over holes herself. Nobody falls into the large pit.

| Enemy | How it attacks |
|---|---|
| Clod | Butts with its head, a short way straight ahead. One hit of the shovel breaks it |
| Big clod | Jumps, and hits everything in a circle around it. When it breaks, four small ones come out |
| Rat | Leaps farther than a clod, and warns for a shorter time |

Enemies sometimes leave a heart. It flies to her when she comes near, and goes away after a while.

**A wall of soft earth** breaks after three blows with the shovel or one with the pickaxe.

## Three views and two lights

| | Choices |
|---|---|
| View | From the middle (50 degrees), lower (38) and higher (62). The game starts with the middle one |
| Light | Torches, or cold moonlight. The game starts with torches |

They are only there to compare. The finished game will have one view.

The line **How to play** shows this manual inside the game. It is on the title screen and in the pause menu. The line **Licenses** on the title screen shows the licenses of the software inside the game.

## Settings

The line **Settings** is on the title screen and in the pause menu. The game remembers what you choose.

| Line | What it does |
|---|---|
| Sounds | How loud the sounds are |
| Silent in the background | Nothing is heard while you use another program |
| Full screen | Fills the whole screen |
| Text size | Makes the texts of the menus larger |
| Calm effects | The picture shakes and flashes much less after a hit |
| Vibration | How strongly the gamepad vibrates after a hit |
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

You can change the pictures, texts and numbers of the game:

| Where | What |
|---|---|
| `rooms` | One file for each room, with a map made of letters. A new file there is a new room, and the game uses it by itself. Then every number gives another night than before |
| `tunnels.json` | How many levels and rooms a night has, and how often each kind of room comes |
| `fight` | How fast everybody is and how hard they hit. `fight/waves` says who comes in a room. Each room names its files there, one for each level |
| `night-look.json` | The signs, and what is written on the screen in the tunnels |


1. Choose **Make portable** in the settings. All files of the game are then in the folder `data/game` beside it.
2. Change a file there. Texts and numbers are in files that end with `.json`, which every text editor opens.
3. Start the game again.

- You can also make a folder `mods` beside the game and put only the changed files there, with the same names and folders as in `data/game`. This works without making the game portable, and `mods` counts first.
- When a file has a mistake, the game says which file and line it is, and uses its own file.
- To have the original again, delete the changed file.
- A new version of the game keeps the files that you changed, and renews all others.

## Start the game

Only an exported game can keep files beside itself. When you run from the source, use **Open the save folder** to find your files.

There is no download yet. To start it from the source, run this in the folder of the repository. [Build and run](../../../../../docs/dev/DEVELOPMENT.md#build-and-run) says what you need first:

```sh
dotnet run --project games/prototypes/ActionRoguelite/src
```
