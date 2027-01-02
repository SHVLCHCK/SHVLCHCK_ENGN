❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Platforming</h1>

</div>

Moves a character through a side view of a tile map. Settings control running, jumping and landing. It uses [Shvlchck.Core](Shvlchck.Core.md), [Shvlchck.TileMaps](Shvlchck.TileMaps.md).

| Type | What it does |
| --- | --- |
| [PlatformerCharacter](#platformercharacter) | Somebody who runs and jumps through a tile map that is seen from the side. |
| [PlatformerInput](#platformerinput) | What the player wants the character to do in one step. |
| [PlatformerSettings](#platformersettings) | Every value that changes how it feels to run and jump, for data files. |
| [RunSettings](#runsettings) | How a character speeds up and slows down, for data files. |
| [SpeedChange](#speedchange) | How long it takes to change the speed, for data files. |
| [JumpSettings](#jumpsettings) | How a character jumps and falls, for data files. |
| [JumpHelps](#jumphelps) | Helps for jumps that the player only just missed, for data files. |

## PlatformerCharacter

[Source](../../src/Shvlchck.Platforming/PlatformerCharacter.cs) · [AI guide](../man/AI-Guide.md#run-and-jump)

`sealed class PlatformerCharacter`

Somebody who runs and jumps through a tile map that is seen from the side. Call `Step` or `Glide` once in each step of the game: `Step` when the player steers, and `Glide` when something else carries the character, such as a push or a dash of a fight. It only knows where somebody is and draws nothing. Below the map is nothing, so whoever falls into a pit goes on falling: look at `Feet`, and make a new character where the game goes on. The same steps have the same result on every computer.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `PlatformerCharacter(TileMap map, PlatformerSettings feel, Vector2 feet, int stepsPerSecond, IReadOnlyList<MovingLedge>? movingLedges = null)` | Creates somebody who stands or falls at a place and looks to the right. `map` — The map. `feel` — How the character moves, from `PlatformerSettings.Load`. `feet` — Where the feet are, in tiles from the lower left corner of the map. There must be room. `stepsPerSecond` — How many steps make one second. `movingLedges` — Ledges that move and carry the character, or null for none. Move them before each step. `ArgumentException` — Thrown when values of the feel do not fit together. The message says what to do. `ArgumentNullException` if `map` is null. `ArgumentNullException` if `feel` is null. `ArgumentOutOfRangeException` if `stepsPerSecond` is below 1. |
| `Vector2 Feet { get; }` | Gets the middle of the box's lower side, in tiles from the lower left corner of the map. |
| `Vector2 PreviousFeet { get; }` | Gets where the feet were before the last step, for smooth drawing. |
| `Vector2 Velocity { get; }` | Gets the speed in tiles per second. On a slope it is the speed to the side, and Y is 0. |
| `bool IsOnGround { get; }` | Gets whether the character stands on something. A fight wants to know it too, see `Fighter.MoveTo`. |
| `bool FacesRight { get; } = true` | Gets whether the character looks to the right, which is where it last wanted to run. |
| `float WalkedDistance { get; }` | Gets how far the last step went to the side, in tiles, without the way on which something else carried the character. |
| `bool HasJumped { get; }` | Gets whether a jump began in the last step. |
| `bool HasLanded { get; }` | Gets whether the character went from the air to the ground in the last step. |
| `void Step(PlatformerInput input, float speedShare = 1f)` | Goes on for one step as the player steers: runs, jumps or falls. `input` — What the player wants. Give `default` while the player has no control. `speedShare` — How much of the running speed is left. 1 is all of it, and with 0 the character comes to a stop. In a fight, give `Fighter.SpeedShare`. `ArgumentException` if the direction is not finite or `speedShare` is negative or not finite. |
| `void Glide(Vector2 velocity)` | Goes for one step at a speed that has nothing to do with running, such as a push or a dash of a fight. Walls, the ground and ledges stop the character as always, and nothing pulls it down meanwhile, so it can also dash through the air. The next `Step` goes on from this speed, and the character falls again. `velocity` — How far to go in one second, in tiles. Y points up. `ArgumentException` if `velocity` has a nonfinite value. |
| `void Throw(float tilesHigh, float speedToTheRight, bool canBeCutShort = false)` | Throws the character up and to the side, whatever it was doing. `tilesHigh` — How high the feet get, in tiles. `speedToTheRight` — The speed to the side, in tiles per second. To the left it is below 0. `canBeCutShort` — Whether letting go of the jump button ends the way up early, as in a jump. `ArgumentOutOfRangeException` unless `tilesHigh` is finite and at least 0. `ArgumentException` if `speedToTheRight` has a nonfinite value. |
| `void Shift(float distance)` | Moves the character a little to the side, without a change of its speed. A wall stops it as always. `distance` — How far, in tiles. To the left it is below 0. `ArgumentException` if `distance` has a nonfinite value. |

Given `TileMap map, PlatformerSettings settings, Vector2 feet, int stepsPerSecond, PlatformerInput input`.

```csharp
var runner = new PlatformerCharacter(map, settings, feet, stepsPerSecond);
runner.Step(input);
```

## PlatformerInput

[Source](../../src/Shvlchck.Platforming/PlatformerInput.cs) · [AI guide](../man/AI-Guide.md#run-and-jump)

`readonly record struct PlatformerInput(float Direction, bool IsJumpPressed, bool IsJumpHeld, float Down)`

What the player wants the character to do in one step. `Direction` — Where to run, from -1 for full speed to the left to 1 for full speed to the right. `IsJumpPressed` — Whether the jump button went down in this step. `IsJumpHeld` — Whether the jump button is down. `Down` — How far the player points down, from 0 to 1. Far enough, a jump drops through a ledge.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## PlatformerSettings

[Source](../../src/Shvlchck.Platforming/PlatformerSettings.cs) · [AI guide](../man/AI-Guide.md#run-and-jump)

`sealed record PlatformerSettings`

Every value that changes how it feels to run and jump, for data files. It comes from a file in the game's data, such as `feel.json`. The format is `schemas/platformer.schema.json`. Heights and distances are in tiles, so that they can be compared with a map, and times in seconds.

Load it with `PlatformerSettings.Load`.

| Member | What it does |
| --- | --- |
| `required BoxSize Box { get; init; }` | Gets the size of the box that touches the ground and the walls. |
| `required RunSettings Run { get; init; }` | Gets how the character runs. |
| `required JumpSettings Jump { get; init; }` | Gets how the character jumps and falls. |
| `required JumpHelps Helps { get; init; }` | Gets the small helps for jumps that the player only just missed. |
| `static PlatformerSettings Load(GameData data, string fileName, int stepsPerSecond)` | Reads the file, and finds values that do not fit together. `data` — The game's data. `fileName` — The file, such as `feel.json`. `stepsPerSecond` — How many steps make one second, which is `stepsPerSecond` in `game.json`. `ShvlchckException` — Thrown when the file is missing or has a mistake. The message says how to correct it. **Returns** The values. `ArgumentNullException` if `data` is null. `ArgumentOutOfRangeException` if `stepsPerSecond` is below 1. |

Given `GameData data, string fileName, int stepsPerSecond`.

```csharp
var settings = PlatformerSettings.Load(data, fileName, stepsPerSecond);
```

## RunSettings

[Source](../../src/Shvlchck.Platforming/PlatformerSettings.cs) · [AI guide](../man/AI-Guide.md#run-and-jump)

`sealed record RunSettings`

How a character speeds up and slows down, for data files.

Create it with `new RunSettings { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float TilesPerSecond { get; init; }` | Gets the full speed. In a data file, minimum `0.1`, maximum `100`. |
| `required SpeedChange OnGround { get; init; }` | Gets how fast the speed changes on the ground. |
| `required SpeedChange InAir { get; init; }` | Gets how fast the speed changes in the air. |

## SpeedChange

[Source](../../src/Shvlchck.Platforming/PlatformerSettings.cs) · [AI guide](../man/AI-Guide.md#run-and-jump)

`sealed record SpeedChange`

How long it takes to change the speed, for data files. With 0 it happens at once.

Create it with `new SpeedChange { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float SecondsToFullSpeed { get; init; }` | Gets how long it takes to get from standing to full speed. In a data file, minimum `0`, maximum `10`. |
| `required float SecondsToStop { get; init; }` | Gets how long it takes to stop from full speed when the player lets go. In a data file, minimum `0`, maximum `10`. |
| `required float SecondsToTurn { get; init; }` | Gets how long it takes to stop from full speed when the player pushes the other way. In a data file, minimum `0`, maximum `10`. |

## JumpSettings

[Source](../../src/Shvlchck.Platforming/PlatformerSettings.cs) · [AI guide](../man/AI-Guide.md#run-and-jump)

`sealed record JumpSettings`

How a character jumps and falls, for data files. Gravity follows from these values.

Create it with `new JumpSettings { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float TilesHigh { get; init; }` | Gets how high the feet get when the button is held. In a data file, minimum `0.1`, maximum `50`. |
| `required float ShortestTilesHigh { get; init; }` | Gets how high the feet get when the button is only tapped. In a data file, minimum `0.1`, maximum `50`. |
| `required float SecondsToTop { get; init; }` | Gets how long the way up of the highest jump takes. In a data file, minimum `0.05`, maximum `10`. |
| `required float SecondsToFall { get; init; }` | Gets how long the way down of the highest jump takes. In a data file, minimum `0.05`, maximum `10`. |
| `required float FastestFallTilesPerSecond { get; init; }` | Gets the highest speed of a long fall. In a data file, minimum `0.1`, maximum `200`. |
| `required float DownToDrop { get; init; }` | Gets how far down the stick must point so that a jump drops through a ledge. In a data file, minimum `0.05`, maximum `1`. |

## JumpHelps

[Source](../../src/Shvlchck.Platforming/PlatformerSettings.cs) · [AI guide](../man/AI-Guide.md#run-and-jump)

`sealed record JumpHelps`

Helps for jumps that the player only just missed, for data files.

Create it with `new JumpHelps { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float SecondsToJumpAfterEdge { get; init; }` | Gets how long after walking off an edge a jump still works. In a data file, minimum `0`, maximum `1`. |
| `required float SecondsToJumpBeforeLanding { get; init; }` | Gets how long before landing a press still counts. In a data file, minimum `0`, maximum `1`. |
| `required float CornerNudgeTiles { get; init; }` | Gets how far the character slips to the side to pass a corner above. In a data file, minimum `0`, maximum `0.5`. |

***

❰ [Back to the API reference](README.md)
