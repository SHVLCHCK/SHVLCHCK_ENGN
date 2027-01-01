❰ [Back to the engine design](../Engine-Design.md)

<div align="center">

  <img src="../../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>The crowd</h1>

</div>

The crowd is not a library. It is the place where everything is on the screen at once, to see when something gets slow. This page has the numbers that were measured, and what gets slow first. [The space The crowd](../../../games/Spaces/src/TheCrowd/README.md) in Common Ground shows it with up to 1,000 blocks, and writes down how long the rules and the picture take.

## Libraries

All of them. The ones that decide the speed are `Shvlchck.Enemies` and `Shvlchck.TopDown` for the rules, and `Shvlchck.Graphics`, `Shvlchck.MapViews` and `Shvlchck.JointedFigures` for the picture.

## Public names

It has none of its own. `EnemyGroup`, `EnemyCrowd`, `EnemyCrowdSettings` and `MakingRoom` lead a crowd, and `WayFinder` counts its ways.

## What was measured

A step and a picture together have 16.7 milliseconds at 60 a second. All numbers are from one PC with a GeForce RTX 4070, in a release build. They are not a promise for another one.

| What | Rules, one step | Picture |
|---|---|---|
| 300 rats, flat | 0.39 ms | 0.77 ms |
| 800 rats, flat | 1.1 ms | About 1 ms |
| 5,000 rats, flat | 9.8 ms | Not measured |
| 300 enemies with joints in 3D | 0.6 ms | About 5 ms more than without them |
| 1,000 enemies with joints in 3D | 3.1 ms | About 15 ms more |
| 180,000 sprites that move | | Just under 16.7 ms |
| 50 crates on water | 1.2 ms | Not measured |
| 8 balls in one heap | 0.7 ms | |
| A whole turn of the computer, on hard | 120 ms on average, 350 at most | |

## Decisions that hold

- **One count of the ways serves everybody with the same goal.** So 300 enemies cost little more than 30.
- **A crowd goes to places around its goal, not to the goal itself.** Otherwise everybody would push into one point.
- **Speeds differ a little,** by 12 %, so that a crowd does not walk in step.
- **Drawing makes no garbage** once the lists have grown.
- **Things that share one picture are drawn together.** Put what is drawn often on few sheets.
- **A goal for effects is less than 4 milliseconds** at 2560 by 1440.
- **A test fails only for a large slowdown.** The one of the space takes the best of eight tries and allows many times the usual time, so that a busy PC does not turn it red. For small differences, measure by hand before and after.
- **Measure in a release build.** Without optimization, rules can take ten times as long.

## What gets slow first

1. **Sprites and joints:** the processor puts them in order, one by one. Flat figures reach the limit at about 5,000, figures with joints at about 1,000.
2. **Many see-through effects at 2560 by 1440:** the graphics card fills the same pixels again and again.
3. **Heaps in the physics.**

## What is still weak

- Nothing was ever tried on a weak graphics card, or on a Mac.
- There are no settings for the quality of the picture. [The plan](../Plan.md#not-in-a-step-yet) has them without a date.
- The first pictures after the start can take 15 to 60 milliseconds, because .NET is still getting ready.

## Read next

- [The space The crowd](../../../games/Spaces/src/TheCrowd/README.md) in Common Ground
- [A crowd, and enemies with a home](../../man/AI-Guide.md#a-crowd-and-enemies-with-a-home) in the guide
- [Performance rules](../../../.github/agents/SHVLCHCK-Development.agent.md) for the engine

**History:** steps 81, 89, 103, 104, 119, 121, 123, in [the old design document](../Engine-Design.md#the-history-of-the-steps).

***

❰ [Back to the engine design](../Engine-Design.md)
