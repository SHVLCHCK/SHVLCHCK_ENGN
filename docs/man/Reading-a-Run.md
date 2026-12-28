❰ [Back to the manual](README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Read the results of a run</h1>

</div>

Did the ball reach the wall, or does it just look close? You can answer that from one short run of [your first game](README.md#your-first-game). Use the original rules for StarCatch here. If you changed `playerSize`, see [what changes with a bigger ball](#try-a-bigger-ball).

| CONTENTS |
|---|
| [Take four pictures](#take-four-pictures) |
| [Follow the ball](#follow-the-ball) |
| [Try a bigger ball](#try-a-bigger-ball) |
| [If the result surprises you](#if-the-result-surprises-you) |

***

## Take four pictures

Open a terminal in the game's own folder, the one with `engine-folder.txt`. Save these three lines as `play.txt` there. They use the names in [the starting game's input file](../../games/prototypes/Starter/src/data/input.json).

```text
press menu-select
hold move-left for 45 steps
hold move-up for 30 steps
```

Choose an unused folder for the results. A second run with the same output path can replace files there.

```sh
dotnet run --project engine -- run . --input play.txt --screenshots 0,2,47,end --output artifacts/first-run
```

Open `artifacts/first-run/state.json`. The last state is in `state`. Each entry in `screenshots` has its own `step`, `file` and `state`. Open the picture named by that entry beside the report.

## Follow the ball

A press takes two steps, one with the button down and one with it released. The two holds then take 45 and 30 steps. That is why the last picture is numbered 77.

| Picture | What to look for | What the game reports |
|---|---|---|
| `step-0.png` | The title before any input | `screen` is `title` |
| `step-2.png` | Play has begun | `screen` is `playing` and the ball is at the center |
| `step-47.png` | The ball has gone left | `position.x` is about −5.25 and `position.y` is 0 |
| `step-77.png` | The ball has gone straight up | X stays near −5.25, Y is about 3.5 and `bumps` is 1 |

The [field](../../games/prototypes/Starter/src/data/rules.json) is eight units high. The ball is one unit across. Its center stops half a unit short of the top, at Y = 3.5. At seven units a second and [60 steps a second](../../games/prototypes/Starter/src/data/game.json), the last 30 steps take it just that far.

## Try a bigger ball

In `src/data/rules.json`, set `playerSize` to `2`. Keep the speed and field size as they were. Run the same script into a different folder.

```sh
dotnet run --project engine -- check .
dotnet run --project engine -- run . --input play.txt --screenshots 0,2,47,end --output artifacts/bigger-ball
```

Compare the two last pictures. The new ball stops at Y = 3. The player keeps pressing up, but there is still only one bump. Look for `sounds/bump.wav` in the report's `sounds` list and compare its step in the two runs. The bigger ball touches the top sooner. The report tells you when the sound started. Play in a window to hear it.

## If the result surprises you

- **Still on the title?** Check the first line of the script against `src/data/input.json`. The menu listens for `menu-select`. The movement actions steer the ball once play begins.
- **A different last step?** Check the two hold lengths. If you supplied a step count too, [run](Command-Line.md#run) can stop early or wait after the script ends.
- **A different position?** Check the size, speed and field in `src/data/rules.json`. [Match.cs](../../games/prototypes/Starter/src/Match.cs) shows how the game stops the ball at the edge.
- **A value is missing?** Each game chooses what to put in [its report](AI-Guide.md#report-the-state). Compare [StarterGame.cs](../../games/prototypes/Starter/src/StarterGame.cs) with [the tests for the starting game](../../tests/Shvlchck.Starter.Tests/StarterGameTests.cs).

***

❰ [Back to the manual](README.md)
