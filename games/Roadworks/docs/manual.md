# Roadworks

A 3D racing game that is not finished yet. So far you race against three computer drivers on three tracks, or drive alone against the clock. There is no title, no sound and no scenery. [The plan](../../../docs/dev/Engine-Design.md#the-racing-game) says what comes next.

## Start the game

There is no download yet. Run this in the folder of the repository. [Build and run](../../../docs/dev/DEVELOPMENT.md#build-and-run) says what you need first:

```sh
dotnet run --project games/Roadworks/src
```

## Controls

| | Keyboard | Gamepad |
|---|---|---|
| Throttle | Up arrow key or W | Right trigger |
| Brake, and drive backward when the car stands still | Down arrow key or S | Left trigger |
| Steer | Left and right arrow keys, or A and D | Left stick or direction buttons |
| Put the car back on the road | R | Top button |
| Change between the far and the close view | C | Left button |
| Pause | Escape or P | Start button |
| Race again after the finish | Enter or Space | Bottom button |
| Choose a line of the menu | Up and down arrow keys, W and S, or the mouse | Left stick or direction buttons |
| Do what the line says | Enter, Space or a click | Bottom button or Start button |
| Read the data files again | F5 | |

The triggers and the stick have a strength: the further you press, the more the car does. The game also pauses when you switch to another window. F5 is for making the game and does nothing in an exported one.

## Races

The game starts with a race on Meadow Loop. "Race" in the pause menu starts one on any of the three tracks.

- A race has three laps against Odette in green, Bram in blue and Hazel in red. Your car is yellow and starts at the back.
- The cars wait until the countdown is over. You can already steer.
- Your place and your lap are at the top right. The place follows how far each car has come on the road, so a shortcut does not help.
- All cars are the same. The drivers only steer and use the pedals, as you do. They see you, and go around you when you are slower.
- Cars push each other when they touch. They cannot break.
- After the finish, a list shows the places and times, and the others go on driving until they arrive. Your car drives on by itself. Enter starts the next race.
- "Start again" in the pause menu begins the race again. Your best lap also counts when you drive it in a race.

## Time trial

"Time trial" in the pause menu starts a drive alone against your best lap. There is no countdown and no end. It also has [the test area](#the-test-area).

## Laps

- The clock starts when you drive over the checkered line. The lap, the clock, your last lap and your best lap are at the top right.
- A lap counts only when you go through all checkpoints in order. You cannot see them. They are spread along the road and reach a little beside it, so sliding over the edge is fine and a shortcut is not. When you miss one, the game says so until you go back to it.
- R puts the car back to where it left the road, and to the start before the first lap. The clock goes on. When another car stands there, yours goes a little farther back.
- "Start again" in the pause menu begins at the start with a new clock.
- The game keeps your best lap on each track. "Race" and "Time trial" in the pause menu show them.

## The tracks

| Track | Length | What it is like |
|---|---|---|
| Meadow Loop | 1.6 kilometers | Easy. A wide road with fast corners and low hills |
| Ridge Road | 1.4 kilometers | Hilly. It climbs 35 meters and comes down again, with a stretch of gravel near the end |
| Old Town | 1 kilometer | Tight corners between houses, with cobbles behind the church |

A lap takes about a minute.

## Driving

- The car changes its four gears by itself. Its top speed is about 94 miles per hour.
- The faster you drive, the less the front wheels turn. Brake before a tight corner.
- In a fast corner, a short press on the brake lets the rear slide out. Steer less and give throttle to catch it.
- The car cannot roll over. In the air it turns level, so that it lands on its wheels.
- Grass slows the car down and has less grip. So does the brown ground of the test area. Gravel only has less grip.

## The test area

It is the last track of "Time trial", to try the car in. There are no laps. It is 300 meters wide and long, with a fence around it. The car starts at the near side.

| Where | What there is |
|---|---|
| Straight ahead | About 170 meters of flat ground, for speed and the brakes. It leads into the banked curve |
| Far right | The banked curve, a half circle whose outer side is 6 meters high |
| Right | A ramp to jump from, four walls at different angles, and two long walls with a lane between them |
| Far left | Five hills, up to 9 meters high |
| Near left | Rough ground |

## Change a track

Each track is a file in `src/data/tracks`. This is a part of `meadow-loop.json`:

```json
"points": [
  { "name": "gate", "x": -260, "z": 120, "height": 0, "width": 14, "radius": 70 },
  { "name": "poplars", "x": -290, "z": -90, "height": 2, "width": 13, "radius": 75 },
  { "name": "barn", "x": -90, "z": -200, "height": 5, "width": 13, "radius": 90 },
```

The road goes straight from point to point, and back from the last one to the first. Each point is a corner. All sizes are in meters.

| Value | What it does |
|---|---|
| `x` and `z` | Where the corner is. More `x` is farther to the right. More `z` is nearer, so the road goes away from you toward smaller numbers |
| `height` | How high the road is there. Between two points it rises or falls smoothly |
| `width` | How wide the road is there |
| `radius` | How round the corner is. 15 is a tight corner in a town, and 70 is a fast one |
| `name` | Your own name for the point. The start and the stretches refer to it, and mistakes are reported with it. It can be left out |

**To move a corner,** start the game on this track, change `x` and `z` of its point, save the file and press F5 in the game. The road, the ground, the walls and the checkpoints are built again, and the car goes on at the closest place on the new road.

When something does not fit, the game says what and goes on with the old track. For example, a corner can be too tight for the width of the road, two corners can need more room than there is between them, or the road can cross itself. The message names the points and says what to change.

The rest of the file:

| Part | What it does |
|---|---|
| `start` | The start line, some meters after a point |
| `checkpoints` | How many checkpoints there are. Use more where a shortcut is possible |
| `stretches` | From one point to another: a wall on the left or right, or another `surface` |
| `hills` | Round hills beside the road |
| `buildings` | Houses, each with a height and its corners in order |
| `surface`, `edgeSurface` and `groundSurface` | What the road, its edges and the ground are made of. `roads.json` has the names |

**To add a track,** copy a file in `tracks`, change its `name` and its points, and add the file to the list in `tracks.json`. Your best laps belong to the name of the file.

## Make the drivers easier or harder

How good the computer drivers are is in `src/data/drivers.json`. Change a number, save the file and press F5 in the game. The race goes on with it.

| Value of a driver | More of it |
|---|---|
| `cornering` | Faster through corners. **This changes a lap the most.** The three have 6.4, 7.4 and 8.6. In a trial, a driver with 13.6 still stayed on the road |
| `braking` | Brakes later before a corner |
| `topSpeed` | Faster on long straight parts, in meters per second. The car can do 42 |
| `side` | Drives farther to the right of the middle of the road. Below 0, it is on the left |
| `variation` | Its laps differ more from each other |
| `startDelay` | Starts later |

- To make a race easier, lower `cornering` of all three by 1. That makes a lap 2 to 4 seconds longer. To make it harder, raise it by 1.
- With `isOn` in `catchUp` set to `true`, drivers far ahead of you slow down a little, and those far behind try a little harder. It is off.
- `habits` has what all of them do in the same way, such as how much room they leave beside another car.
- You can add drivers to the list or take some away. Then the race starts over.

`race.json` has the number of laps, the length of the countdown, your place at the start, your name and the color of your car.

## Change how the car drives

All numbers are in `src/data`. Change one in a text editor, save the file, and press F5 in the game. The car goes on where it is, with the new number. When a file has a mistake, the game says which one and goes on with the old numbers.

| File | What is in it |
|---|---|
| `car.json` | The car: weight, wheels, springs, tires, gears, brakes, steering and balance |
| `drivers.json` | [How good the computer drivers are](#make-the-drivers-easier-or-harder) |
| `race.json` | The rules of a race |
| `world.json` | How strongly everything falls, how cars rub and bounce off each other, and how exact the physics is |
| `tracks.json` and `tracks` | [The tracks](#change-a-track) and their order |
| `roads.json` | How all roads are built, and the grip and colors of asphalt, grass, walls and the rest |
| `rules.json` | Where the car starts, how far checkpoints reach, and when the wrong way is noticed |
| `area.json` | The test area: the ground, the hills, the walls and what they are made of |
| `camera.json` | The two views. You can add more |
| `look.json` | Colors, light and the shape of the car |
| `hud.json` | The text on the screen. `speedPerMeter` changes the speed to kilometers per hour |

These values of `car.json` change the feel the most:

| Value | Now | More of it |
|---|---|---|
| `tires.rearGrip` | 1 | The rear holds better. Below `frontGrip`, which is 1.12, it slides first |
| `tires.slidingGrip` | 0.85 | A slide is shorter and easier to catch |
| `steering.fastDegrees` | 9 | The car turns more sharply at high speed, and slides sooner |
| `steering.secondsToSide` | 0.22 | Steering with keys is softer and slower |
| `springs.swingsPerSecond` | 1.9 | The car is harder and leans less. With less, it sways |

The files name every value and its limits when your editor knows JSON schemas, such as Visual Studio Code. This command checks the values and their limits. The game itself finds the rest when it starts, such as a road that crosses itself:

```sh
dotnet run --project tools/Shvlchck.Cli -- check games/Roadworks
```
