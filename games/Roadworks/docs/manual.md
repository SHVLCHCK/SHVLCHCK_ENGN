# Roadworks

A 3D racing game that is not finished yet. So far there is one gray car and a gray area to drive it in. There are no tracks, no other cars and no sounds. [The plan](../../../docs/dev/Engine-Design.md#the-racing-game) says what comes next.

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
| Put the car back to the start | R | Top button |
| Change between the far and the close view | C | Left button |
| Pause | Escape or P | Start button |
| Choose a line of the menu | Up and down arrow keys, W and S, or the mouse | Left stick or direction buttons |
| Do what the line says | Enter, Space or a click | Bottom button or Start button |
| Read the data files again | F5 | |

The triggers and the stick have a strength: the further you press, the more the car does. The game also pauses when you switch to another window. F5 is for making the game and does nothing in an exported one.

## Driving

- The car changes its four gears by itself. Its top speed is about 94 miles per hour.
- The faster you drive, the less the front wheels turn. Brake before a tight corner.
- In a fast corner, a short press on the brake lets the rear slide out. Steer less and give throttle to catch it.
- The car cannot roll over. In the air it turns level, so that it lands on its wheels.
- The brown ground is rough. It slows the car down and has less grip.

## The area

It is 300 meters wide and long, with a fence around it. The car starts at the near side.

| Where | What there is |
|---|---|
| Straight ahead | About 170 meters of flat ground, for speed and the brakes. It leads into the banked curve |
| Far right | The banked curve, a half circle whose outer side is 6 meters high |
| Right | A ramp to jump from, four walls at different angles, and two long walls with a lane between them |
| Far left | Five hills, up to 9 meters high |
| Near left | Rough ground |

## Change how the car drives

All numbers are in `src/data`. Change one in a text editor, save the file, and press F5 in the game. The car goes on where it is, with the new number. When a file has a mistake, the game says which one and goes on with the old numbers.

| File | What is in it |
|---|---|
| `car.json` | The car: weight, wheels, springs, tires, gears, brakes, steering and balance |
| `world.json` | How strongly everything falls, and how exact the physics is |
| `area.json` | The ground, the hills, the walls and what they are made of |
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

The files name every value and its limits when your editor knows JSON schemas, such as Visual Studio Code. This command checks all of them:

```sh
dotnet run --project tools/Shvlchck.Cli -- check games/Roadworks
```
