❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.TopDown</h1>

</div>

This library moves walkers through tile maps seen from above and finds routes around walls. A walker tracks movement and facing, and a way finder can serve many walkers with the same box size and goal. It depends on [Shvlchck.Core](../../src/Shvlchck.Core/) and [Shvlchck.TileMaps](../../src/Shvlchck.TileMaps/).

| Type | What it does |
| --- | --- |
| [Walker](#walker) | Moves one character and keeps its feet, speed and facing. |
| [WalkSettings](#walksettings) | Sets a walker’s speed, movement response and facing. |
| [CornerHelp](#cornerhelp) | Sets how a walker slips around the end of a wall. |
| [Facing](#facing) | Names the four directions a walker can face. |
| [FacingExtensions](#facingextensions) | Converts those directions to vectors. |
| [WayFinder](#wayfinder) | Finds routes for walkers of one size to one goal. |

Coordinates are in tiles from the lower-left corner, with positive X right and positive Y up. Feet means the center of the lower edge of the walker’s collision box. Use a map of empty and solid tiles, and set `TileMap.IsSolidAboveAndBelow` to true before creating a walker or way finder. The settings records have init-only properties. Required settings have no defaults.

[BoxSize](Shvlchck.TileMaps.md#boxsize) comes from TileMaps.

## Walker

[Source](../../src/Shvlchck.TopDown/Walker.cs) · [AI guide](../man/AI-Guide.md#games-seen-from-above)

Create one with `Walker(TileMap map, WalkSettings settings, Vector2 feet, int stepsPerSecond)`. Use the game step rate, at least 1. The walker stays with that map. To place it in another area, construct another walker. Check `IsFree` if the starting position could overlap a wall.

The constructor throws `ArgumentNullException` for null map or settings, `ArgumentException` for an open map, nonfinite feet or settings outside their accepted numeric ranges, and `ArgumentOutOfRangeException` for a nonpositive step rate or nonpositive or nonfinite box dimensions.

| Property | Meaning |
| --- | --- |
| `Vector2 Feet { get; }` | Current bottom center of the collision box. |
| `Vector2 PreviousFeet { get; }` | Feet before the last step, for smooth drawing. Initially the starting feet. |
| `Vector2 Velocity { get; }` | Movement velocity in tiles per second before collision limits the displacement. Initially zero. Can stay pointed into a wall while steering that way. |
| `Vector2 WantedVelocity { get; }` | Requested walking velocity in tiles per second. Initially zero. `Glide` clears it. |
| `Facing Facing { get; }` | Current cardinal facing. Initially `Down`. |
| `bool IsFree { get; }` | Whether the collision box fits without overlapping walls. Movement stays blocked when a wall occupies the box. |

Choose one of `Step`, `StepTo`, `StepWithoutTurning` and `Glide` per game step. The methods below take finite vectors. Nonfinite vectors throw `ArgumentException`.

| Method | Meaning |
| --- | --- |
| `void Step(Vector2 steering, bool isSlow = false)` | Moves toward the requested direction and updates facing. Use axis values from −1 to 1. Longer vectors are shortened to length 1, so diagonal input does not increase speed. Short vectors give partial speed. The slow flag applies `SlowShare`. |
| `void StepTo(Vector2 feet, bool isSlow = false)` | Moves toward target feet this step. It limits speed to stop at the target. Corner help can still move the box sideways around an obstruction. Give it a waypoint from `WayFinder` to go around walls. |
| `void StepWithoutTurning(Vector2 steering, float speedShare)` | Moves as in `Step` while keeping facing. Uses the supplied multiplier on usual speed. 0 requests a stop and 1 requests usual speed. Values above 1 are accepted. A negative or nonfinite share throws `ArgumentException`. |
| `float Glide(Vector2 velocity, bool helpsAroundCorners = false)` | Uses the given velocity in tiles per second for one step. Returns actual movement projected onto that direction, in tiles. Zero velocity returns 0. Walls limit displacement. Corner help is optional. The next walking step starts from the resulting velocity. |
| `void MoveAside(Vector2 way)` | Moves by X then Y as far as walls permit. `way` is a displacement in tiles. Leaves speed and facing alone. Use it after a step to resolve overlap with another walker. |
| `void TurnTo(Vector2 direction)` | Faces the dominant axis when it exceeds the threshold set by `LeanToTurn`. Zero direction leaves the facing unchanged. |

*Not compiled.*

```csharp
map.IsSolidAboveAndBelow = true;
Walker walker = new(map, settings, feet, stepsPerSecond);
walker.Step(steering, isSlow);
```

To move to another position on this map, call `PlaceAt`.

| Member | What it does |
| --- | --- |
| `void PlaceAt(Vector2 feet)` | Puts the walker somewhere else on the map, where it stands still and looks to the same side. So one walker can be used again for somebody else, such as in a crowd. `feet` — The middle of the lower side of the box, in tiles. Look at `IsFree` afterward when there may be no room. `ArgumentException` if `feet` has a nonfinite value. |

## WalkSettings

[Source](../../src/Shvlchck.TopDown/WalkSettings.cs) · [AI guide](../man/AI-Guide.md#games-seen-from-above)

Read this record as part of game data or create it with an initializer. All properties are required. The numeric ranges include both endpoints. The walker checks these settings when constructed.

| Property | Meaning |
| --- | --- |
| `BoxSize Box` | Collision box around the feet. |
| `float TilesPerSecond` | Usual full speed, 0.1 to 100 tiles per second. |
| `float SlowShare` | Slow speed multiplier, 0.05 to 1. |
| `float SecondsToFullSpeed` | Time from stationary to normal full speed, 0 to 5 seconds. |
| `float SecondsToStop` | Time to stop from normal full speed, 0 to 5 seconds. |
| `float SecondsToTurn` | Time to shed normal full speed when steering in an opposing direction, 0 to 5 seconds. |
| `CornerHelp CornerHelp` | Limits on moving sideways to pass corners. |
| `float LeanToTurn` | Ratio the new facing component must exceed relative to the current facing component, from 1 to 10. |

A zero movement timing makes that speed change immediate.

## CornerHelp

[Source](../../src/Shvlchck.TopDown/CornerHelp.cs) · [AI guide](../man/AI-Guide.md#games-seen-from-above)

Read this record from data or initialize both required floats. The walker checks both ranges.

| Property | Meaning |
| --- | --- |
| `float TilesAside` | Maximum sideways distance to try, 0 to 2 tiles. Zero disables the help. |
| `float MostLean` | Largest ratio of sideways to forward steering that still counts as straight, 0 to 1. A value of 1 includes a diagonal. |

## Facing

[Source](../../src/Shvlchck.TopDown/Facing.cs) · [AI guide](../man/AI-Guide.md#games-seen-from-above)

Read the current value from `Walker.Facing`. Values in game data use the engine’s enum converter.

| Value | Direction |
| --- | --- |
| `Down = 0` | Lower side of the picture, toward the player. |
| `Up = 1` | Upper side, away from the player. |
| `Left = 2` | Left side. |
| `Right = 3` | Right side. |

## FacingExtensions

[Source](../../src/Shvlchck.TopDown/FacingExtensions.cs) · [AI guide](../man/AI-Guide.md#games-seen-from-above)

Use `static Vector2 GetDirection(this Facing facing)` on a facing value. It returns a vector one tile long: down `(0, -1)`, up `(0, 1)`, left `(-1, 0)` or right `(1, 0)`. Undefined values return the down vector.

*Not compiled.*

```csharp
Vector2 inFront = walker.Feet + walker.Facing.GetDirection();
```

## WayFinder

[Source](../../src/Shvlchck.TopDown/WayFinder.cs) · [AI guide](../man/AI-Guide.md#games-seen-from-above)

Construct `WayFinder(TileMap map, BoxSize box)` for one map and collision box size. Null arguments throw `ArgumentNullException`. An open map or dimension above `LargestBox` throws `ArgumentException`. Nonpositive or nonfinite dimensions can throw `ArgumentOutOfRangeException` from the collision box. Set a goal before asking for routes. The search counts cardinal tile steps from the goal and can choose diagonal shortcuts where there is space. It uses map walls. The game handles other walkers separately.

| Member | Meaning |
| --- | --- |
| `const int NoWay = int.MaxValue` | Sentinel for an unreachable tile. |
| `const float LargestBox = 0.95f` | Maximum width and height, in tiles. |
| `Vector2 GoalFeet { get; }` | Feet position picked near the requested goal. Starts at zero before a goal is set. |
| `void SetGoal(Vector2 center)` | Uses the box center or another point in a free tile as the goal. Recounts routes when the goal changes tile and updates the requested feet position even within the same tile. Nonfinite centers throw `ArgumentException`. |
| `void UpdateAfterMapChange()` | Recounts paths from the existing goal tile after the map changes. Does nothing without a goal. Call `SetGoal` again to recalculate `GoalFeet` itself. |
| `int CountTilesLeft(Vector2 feet)` | Counts tile steps from the tile containing the box center, or returns `NoWay`. The goal tile counts as 0. Throws `InvalidOperationException` before a goal is set. |
| `Vector2? FindNextFeet(Vector2 feet)` | Gives the goal directly when a straight move is free. Otherwise looks ahead for a reachable waypoint or returns `null` if the current tile has no counted route. Throws `InvalidOperationException` before a goal is set. |
| `bool IsStraightWayFree(Vector2 from, Vector2 to)` | Tests box fit at points along a straight path, including its endpoint for nonzero movement. Both coordinates are feet positions. A path that starts where the box does not fit is not free. A zero-length path is free when the box fits there. It samples along the longer axis at intervals of at most 1/16 tile. |
| `Vector2 GetFeetInTile(int column, int row)` | Gives the feet position that centers the box in the tile. Column and row start at 0 at the left and bottom. This calculation does not check the map bounds. |

Use finite feet positions within the game map in the route queries. Choose a free in-bounds goal tile. A blocked goal can be counted as 0 even when the box does not fit there.

[Finding a route around walls](../man/AI-Guide.md#find-the-way-around-walls)

*Not compiled.*

```csharp
WayFinder path = new(map, settings.Box);
path.SetGoal(targetFeet + new Vector2(0f, settings.Box.TilesHigh / 2f));
if (path.FindNextFeet(walker.Feet) is Vector2 next)
{
    walker.StepTo(next);
}
else
{
    walker.Step(Vector2.Zero);
}
```

***

❰ [Back to the API reference](README.md)
