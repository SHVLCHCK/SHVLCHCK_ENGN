❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Traps</h1>

</div>

Runs traps such as holes, closing walls and bells. The game decides when to dig, push or strike. It uses [Shvlchck.Core](Shvlchck.Core.md), [Shvlchck.Enemies](Shvlchck.Enemies.md), [Shvlchck.Fights](Shvlchck.Fights.md), [Shvlchck.TileMaps](Shvlchck.TileMaps.md).

| Type | What it does |
| --- | --- |
| [DugHole](#dughole) | One hole that somebody dug. |
| [DugHoleSettings](#dugholesettings) | How dug holes work. |
| [DugHoles](#dugholes) | The holes that somebody digs during a fight. |
| [PushingWallSettings](#pushingwallsettings) | How walls move that push everybody along. |
| [PushingWallPhase](#pushingwallphase) | What a pushing wall does. |
| [PushingWall](#pushingwall) | One wall of `PushingWalls`, which comes out of a side of the room. |
| [PushingWalls](#pushingwalls) | Two walls that come out of the left and the right side of a room and go back again. |
| [SoftWallHit](#softwallhit) | What a blow did to a soft wall. |
| [SoftWalls](#softwalls) | Solid tiles of a map that break when they are hit often enough. |
| [StruckBellSettings](#struckbellsettings) | How a bell works that dazes somebody. |
| [StruckBell](#struckbell) | A bell that dazes somebody who is near when it is struck, such as a boss. |

## DugHole

[Source](../../src/Shvlchck.Traps/DugHole.cs) · [AI guide](../man/AI-Guide.md#holes-soft-walls-and-other-traps)

`sealed class DugHole`

One hole that somebody dug.

Get it from `DugHoles.Dig`.

| Member | What it does |
| --- | --- |
| `int Number { get; }` | Gets its number. No other hole has the same, and a new one has the highest. |
| `Vector2 Place { get; }` | Gets its middle, in tiles. |
| `float Age { get; }` | Gets how long it has been there, in seconds. |
| `int HeldCount { get; }` | Gets how many are in it. |

## DugHoleSettings

[Source](../../src/Shvlchck.Traps/DugHoleSettings.cs) · [AI guide](../man/AI-Guide.md#holes-soft-walls-and-other-traps)

`sealed record DugHoleSettings`

How dug holes work. Use it as the type of a property in a data file.

Create it with `new DugHoleSettings { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Begins { get; init; }` | Gets the move that begins when somebody falls into a hole. |
| `required float TilesInFront { get; init; }` | Gets how far in front of whoever digs it the middle of a hole is, in tiles. In a data file, minimum `0`, maximum `10`. |
| `required float TilesWide { get; init; }` | Gets how wide a hole is, in tiles. In a data file, minimum `0.1`, maximum `10`. |
| `required int MostAtOnce { get; init; }` | Gets how many holes there can be. In a data file, minimum `1`, maximum `100`. |
| `required int MostHeld { get; init; }` | Gets how many a hole can hold. In a data file, minimum `1`, maximum `100`. |
| `required float Seconds { get; init; }` | Gets after how many seconds an empty hole closes. In a data file, minimum `0.1`, maximum `3600`. |

## DugHoles

[Source](../../src/Shvlchck.Traps/DugHoles.cs) · [AI guide](../man/AI-Guide.md#holes-soft-walls-and-other-traps)

`sealed class DugHoles(DugHoleSettings settings, TileMap map, int stepsPerSecond)`

The holes that somebody digs during a fight. An enemy who runs into one is held for a moment. Whoever dug it knows where it is and walks around it without a thought, so it does nothing to the hero. An enemy falls in only when the move `DugHoleSettings.Begins` is in its `EnemySettings.GameBegins`. `settings` — How they work. `map` — The walls. A hole needs level ground. `stepsPerSecond` — How many steps the game makes in a second.

Pass the arguments shown above.

| Member | What it does |
| --- | --- |
| `ReadOnlySpan<DugHole> All { get; }` | Gets all holes, from the oldest to the newest. |
| `float Reach { get; }` | Gets how far a hole reaches from its middle, in tiles. |
| `DugHole? Dig(Fighter digger)` | Digs a hole in front of somebody, if there is room. `digger` — Who digs. **Returns** The hole, or null when there is a wall. |
| `void Step(ReadOnlySpan<Enemy> enemies)` | Holds whoever ran into a hole, and closes the holes whose time is over. Call it after `Fight.BeginStep`. `enemies` — Everybody who can fall in. |
| `void CloseOutside(float left, float right)` | Closes every hole that reaches out of the part of the room between two walls. `left` — Where the wall at the left ends, in tiles. `right` — Where the wall at the right begins. |

Given `DugHoles holes, Fighter digger`.

```csharp
var hole = holes.Dig(digger);
```

## PushingWallSettings

[Source](../../src/Shvlchck.Traps/PushingWalls.cs) · [AI guide](../man/AI-Guide.md#holes-soft-walls-and-other-traps)

`sealed record PushingWallSettings`

How walls move that push everybody along. Use it as the type of a property in a data file.

Create it with `new PushingWallSettings { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float WarnSeconds { get; init; }` | Gets how long a wall trembles before it comes, in seconds. In a data file, minimum `0.4`, maximum `10`. |
| `required int Tiles { get; init; }` | Gets how far it comes into the room, in tiles. In a data file, minimum `1`, maximum `20`. |
| `required float TilesPerSecond { get; init; }` | Gets how fast it comes. In a data file, minimum `0.1`, maximum `10`. |
| `required float StaysSeconds { get; init; }` | Gets how long it stays there, in seconds. In a data file, minimum `0`, maximum `60`. |
| `required float TilesPerSecondBack { get; init; }` | Gets how fast it goes back. In a data file, minimum `0.1`, maximum `10`. |

## PushingWallPhase

[Source](../../src/Shvlchck.Traps/PushingWalls.cs) · [AI guide](../man/AI-Guide.md#holes-soft-walls-and-other-traps)

`enum PushingWallPhase`

What a pushing wall does.

Use `PushingWallPhase.Rests` or another value below.

| Value | What it does |
| --- | --- |
| `Rests = 0` | It is a part of the wall behind it. |
| `Warns = 1` | It trembles, and does not move yet. |
| `Comes = 2` | It comes into the room and pushes everybody along. |
| `Stays = 3` | It stays where it is. |
| `GoesBack = 4` | It goes back into the wall behind it. |

## PushingWall

[Source](../../src/Shvlchck.Traps/PushingWalls.cs) · [AI guide](../man/AI-Guide.md#holes-soft-walls-and-other-traps)

`sealed class PushingWall`

One wall of `PushingWalls`, which comes out of a side of the room.

Get it from `PushingWalls.Left`.

| Member | What it does |
| --- | --- |
| `bool IsLeft { get; }` | Gets whether it comes from the left. |
| `PushingWallPhase Phase { get; }` | Gets what it does now. |
| `float Front { get; }` | Gets how far it is in the room, in tiles. |
| `float PreviousFront { get; }` | Gets how far it was in the room before the last step, for smooth drawing. |
| `float Seconds { get; }` | Gets how long it has done what it does now, in seconds. |

## PushingWalls

[Source](../../src/Shvlchck.Traps/PushingWalls.cs) · [AI guide](../man/AI-Guide.md#holes-soft-walls-and-other-traps)

`sealed class PushingWalls`

Two walls that come out of the left and the right side of a room and go back again. They reach from the front to the back of the room. A wall moves smoothly, but the map has only whole tiles, so a column is closed only when the wall covers all of it. Until then the wall pushes everybody out of it, so nobody is ever inside a wall.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `PushingWalls(PushingWallSettings settings, TileMap map, int stepsPerSecond)` | Prepares the walls. Both are still at rest. `settings` — How they move. `map` — The room. Its first and last column are walls, and `FindMistake` says whether the rest is right. `stepsPerSecond` — How many steps the game makes in a second. |
| `PushingWall Left { get; }` | Gets the wall at the left. |
| `PushingWall Right { get; }` | Gets the wall at the right. |
| `float LeftEdge { get; }` | Gets where the left wall ends, counted from the left side of the map in tiles. |
| `float RightEdge { get; }` | Gets where the right wall begins. |
| `static string? FindMistake(TileMap map, int tiles)` | Finds what in a room would be in the way of the walls, or somebody's way between a wall and something else. `map` — The room. `tiles` — How far the walls come. **Returns** The mistake, or null. `ArgumentNullException` if `map` is null. |
| `bool Begin(PushingWall wall)` | Lets a wall come, unless it is not back yet. `wall` — One of the two. **Returns** Whether it comes. `ArgumentNullException` if `wall` is null. |
| `void GoBack()` | Lets both walls go back for good. |
| `void Step()` | Moves the walls by one step. Then push everybody with `FindPush`, and call `Settle`. |
| `float FindPush(float place, float halfWidth)` | Says how far a wall pushes somebody to the side, or 0 when no wall reaches them. `place` — The middle of the body, from left to right. `halfWidth` — Half as wide as the body. **Returns** The way to the right, in tiles. It is negative for a way to the left. |
| `bool Settle(bool hasRoom)` | Closes the columns that the walls cover, and opens those that they left. `hasRoom` — Whether everybody could be pushed away. If not, the walls wait. **Returns** Whether the map is another one now. |
| `bool IsLineFree(Vector2 from, Vector2 to)` | Says whether nothing is between two places: no tile of the map, and none of the walls. `from` — The first place, in tiles. `to` — The second place. **Returns** Whether it is free. |

Given `PushingWalls walls`.

```csharp
walls.Begin(walls.Left);
```

## SoftWallHit

[Source](../../src/Shvlchck.Traps/SoftWalls.cs) · [AI guide](../man/AI-Guide.md#holes-soft-walls-and-other-traps)

`readonly record struct SoftWallHit(int Tile, Vector2 From, bool IsBroken)`

What a blow did to a soft wall. `Tile` — The number of the tile, in the order of `SoftWalls.Tiles`. `From` — Where the blow came from, in tiles. `IsBroken` — Whether the way is open now.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## SoftWalls

[Source](../../src/Shvlchck.Traps/SoftWalls.cs) · [AI guide](../man/AI-Guide.md#holes-soft-walls-and-other-traps)

`sealed class SoftWalls`

Solid tiles of a map that break when they are hit often enough.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `SoftWalls(TileMap map, string mark, int healthOfEach)` | Finds the tiles. `map` — The map, which changes when a wall breaks. `mark` — The mark of the tiles that can break. `healthOfEach` — How much damage each tile takes until it breaks. |
| `IReadOnlyList<TileMark> Tiles { get; }` | Gets all tiles that can break, also those that are broken already. |
| `ReadOnlySpan<SoftWallHit> Hits { get; }` | Gets what the blows of this step did. |
| `int BrokenCount { get; }` | Gets how many tiles are broken. |
| `bool IsBroken(int tile)` | Says whether the way through a tile is open. `tile` — The number of the tile, in the order of `Tiles`. **Returns** Whether it is broken. |
| `void BeginStep()` | Forgets what the last blow did. Call it at the beginning of each step. |
| `bool Strike(in HitArea area, int damage)` | Lets a blow count for every wall in its area. `area` — The area of the blow, which is a circle or a slice. `damage` — How strong it is. **Returns** Whether a way is open now that was closed before. |

Given `SoftWalls walls, HitArea area`.

```csharp
walls.BeginStep();
walls.Strike(area, 1);
```

## StruckBellSettings

[Source](../../src/Shvlchck.Traps/StruckBell.cs) · [AI guide](../man/AI-Guide.md#holes-soft-walls-and-other-traps)

`sealed record StruckBellSettings`

How a bell works that dazes somebody. Use it as the type of a property in a data file.

Create it with `new StruckBellSettings { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float NearTiles { get; init; }` | Gets how near somebody has to be, in tiles from the bell to their middle. In a data file, minimum `0.5`, maximum `20`. |
| `required float TilesWide { get; init; }` | Gets how wide the bell is, in tiles. In a data file, minimum `0.1`, maximum `4`. |
| `required float SecondsBetween { get; init; }` | Gets how long the bell cannot daze anybody after it did, in seconds. In a data file, minimum `0`, maximum `120`. |
| `required string Begins { get; init; }` | Gets the move that begins when somebody is dazed. |

## StruckBell

[Source](../../src/Shvlchck.Traps/StruckBell.cs) · [AI guide](../man/AI-Guide.md#holes-soft-walls-and-other-traps)

`sealed class StruckBell(Vector2 place, StruckBellSettings settings, int stepsPerSecond)`

A bell that dazes somebody who is near when it is struck, such as a boss. It hangs high enough to walk under it. `place` — Its place on the ground. `settings` — How it works. `stepsPerSecond` — How many steps the game makes in a second.

Pass the arguments shown above.

| Member | What it does |
| --- | --- |
| `Vector2 Place { get; } = place` | Gets its place on the ground, in tiles. |
| `float SecondsSinceStruck { get; } = float.PositiveInfinity` | Gets how long ago it was struck, in seconds, or infinite when that never happened. |
| `float SecondsUntilReady { get; }` | Gets how many seconds it takes until it can daze somebody again. |
| `bool IsReady { get; }` | Gets whether it can daze somebody now. |
| `bool WasStruck { get; }` | Gets whether it was struck in this step. |
| `bool HasDazed { get; }` | Gets whether that dazed somebody. |
| `float ReadyShare { get; }` | Gets how much of the pause is over, from 0 to 1. |
| `void Step()` | Lets time go on. Call it at the beginning of each step. |
| `bool IsNear(Fighter fighter)` | Says whether somebody is near enough to be dazed. `fighter` — Who it is. **Returns** Whether they are. `ArgumentNullException` if `fighter` is null. |
| `void Strike(in HitArea area, Fighter? target)` | Lets a blow count when it reaches the bell. `area` — The area of the blow, which is a circle or a slice. `target` — Whom the bell dazes when he is near, or null when there is nobody. |

Given `StruckBell bell, HitArea area, Fighter target`.

```csharp
bell.Strike(area, target);
```

***

❰ [Back to the API reference](README.md)
