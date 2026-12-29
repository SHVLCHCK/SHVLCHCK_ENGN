# Controls

This is a test program and not a game. It makes a gamepad vibrate, so that you can feel what the engine can do.

## Start the program

There is no download. To start it from the source, run this in the folder of the repository. [Build and run](../../../../docs/dev/DEVELOPMENT.md#build-and-run) says what you need first:

```sh
dotnet run --project games/prototypes/Controls/src
```

Connect a gamepad before or after you start it. The window must have the focus, or nothing is felt.

## What you can do

Choose a line to feel it. Each press ends what still goes on and starts anew.

| Line | What you should feel |
|---|---|
| Light tap | A short, fine buzz |
| Small hit | A short knock |
| Heavy blow | A hard thud that fades into a shudder |
| Slow motor only | A heavy shudder for one second |
| Quick motor only | A fine buzz for one second |
| Long shudder | Five seconds, long enough to pause |
| Several at once | A hard start, then weaker and weaker |
| Vibration | How strong all of it is. Left and right change it, and 0 switches it off |

## What to try

- Start **Long shudder** and press **P** or Start. It stops.
- Start it again and click into another window. It stops.
- Set **Vibration** to 0 and choose a line. Nothing is felt.

## Controls

| | Keyboard | Gamepad |
|---|---|---|
| Choose a line | Arrow keys, or W and S | Left stick or directional pad |
| Press it | Enter or Space | Bottom button, such as A |
| Change a setting | Left and right arrow keys | Left stick or directional pad |
| Pause | P or Escape | Start button |
| Back from the pause | P, Escape or Backspace | Right button, such as B |

With the mouse, click a line. Close the window to end the program.

The numbers of each line are in [vibrations.json](../src/data/vibrations.json).
