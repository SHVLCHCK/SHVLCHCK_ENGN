❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.TileMaps</h1>

</div>

This library loads levels as grids of tiles and moves collision boxes through them. It supports solid ground, slopes, ledges and named tiles, and helps choose drawing patterns where surfaces meet. It depends on [Shvlchck.Core](../../src/Shvlchck.Core/).

| Type | What it does |
| --- | --- |
| [TileMap](#tilemap) | Stores and changes the collision shapes and marks of a level. |
| [TileBox](#tilebox) | Moves a rectangular collision shape through a map. |
| [MovingLedge](#movingledge) | Provides a platform that supports boxes from above. |
| [TileShape](#tileshape) | Names each collision shape. |
| [TileShapeExtensions](#tileshapeextensions) | Finds the height of a shape within its tile. |
| [TileMapEntry](#tilemapentry) | Holds the text drawing and legend of a map. |
| [TileEntry](#tileentry) | Defines the shape and mark of one legend character. |
| [TileMark](#tilemark) | Names a tile, such as a starting place. |
| [MarkedTiles](#markedtiles) | Tests whether a tile has one of the requested marks. |
| [TileRange](#tilerange) | Describes a rectangular range of tiles. |
| [GroundLayout](#groundlayout) | Chooses edge patterns for ground and walls. |
| [IGroundTiles](#igroundtiles) | Supplies ground and wall information to the layout. |
| [TileQuarter](#tilequarter) | Identifies one corner of a tile for drawing. |
| [QuarterCase](#quartercase) | Names the pattern for one quarter of a tile. |
| [BoxSize](#boxsize) | The size of the box that somebody has on a map, for data files. |

One tile is one world unit square. Columns increase to the right, rows increase upward, and the map starts at the lower left.

## TileMap

[Source](../../src/Shvlchck.TileMaps/TileMap.cs) · [AI guide](../man/AI-Guide.md#a-level-from-text)

Create it with `TileMap(TileShape[,] shapes, IReadOnlyList<TileMark>? marks = null)` or load it from game data. The constructor copies `shapes`, indexed by column then row, and keeps the supplied marks list or an empty list. It throws `ArgumentNullException` for null shapes and `ArgumentException` for an empty grid or a mark outside it.

| Member | Meaning |
| --- | --- |
| `int Columns { get; }`, `int Rows { get; }` | Dimensions in tiles. |
| `IReadOnlyList<TileMark> Marks { get; }` | Marks in reading order for a loaded map, or in supplied order for a constructed map. |
| `bool IsSolidAboveAndBelow { get; set; }` | Whether tiles above and below the map are solid. Defaults to false. Columns outside the map are always solid, including above and below. |
| `TileMap Copy()` | Copies collision shapes and the boundary setting. The copy shares the marks list. |
| `TileShape GetShape(int column, int row)` | Shape of the tile, applying boundary behavior outside the map. |
| `void SetShape(int column, int row, TileShape shape)` | Replaces an in-bounds shape. Throws `ArgumentOutOfRangeException` outside the map. Check for an overlapping box after adding ground. |
| `bool Contains(int column, int row)` | True for indices from 0 up to but excluding the respective dimensions. |

`static TileMap Load(GameData data, string fileName, TileMapEntry entry, string path = "map")` builds and returns the already-read `entry`. Pass the original file name and dot-separated property path for diagnostics. Null data, file name or entry throws `ArgumentNullException`. Invalid map data throws `ShvlchckException` with code `SHV8001`. Data reads can propagate their own errors.

*Not compiled.*

```csharp
TileMap map = TileMap.Load(data, fileName, entry);
map.IsSolidAboveAndBelow = true;
```

| Member | What it does |
| --- | --- |
| `Vector2 Size { get; }` | Gets how many tiles the map is wide and high, such as for a camera. |
| `IEnumerable<TileMark> FindMarks(string name)` | Finds every tile that has a name, in the order of `Marks`. `name` — The name. **Returns** The marks, or nothing when no tile has the name. `ArgumentNullException` if `name` is null. |
| `TileMark FindTile(string name, string fileName)` | Gives the first tile with a name, which the map must have, such as the one where the player begins. `name` — The name. `fileName` — The file with the map, for the message when the tile is missing. `ShvlchckException` — Thrown when no tile has the name. **Returns** The tile. |
| `string? FindMark(Vector2 place)` | Says which name the tile at a place has, such as to find out what the player stands on. `place` — The place, in tiles from the lower left corner of the map. It can be outside the map. **Returns** The name, or null when the tile has none. |
| `static TileMap LoadFromAbove(GameData data, string fileName, TileMapEntry entry, string path = "map")` | Makes the map of a game that is seen from above. It is solid on all four sides, so nobody leaves it. `data` — The game's data. `fileName` — The file with the map, such as `levels/meadow.json`. `entry` — The map in the contents of the file, which `data.Read` returned. `path` — The name that `entry` has in the file, as in `Load`. `ShvlchckException` — Thrown when the map has mistakes, as in `Load`. **Returns** The map. |
| `TileMap Mirror()` | Makes the same map with left and right exchanged, so that one drawing gives two levels. The marks go along. **Returns** The mirrored map. |
| `Vector2 MirrorPlace(Vector2 place)` | Finds where a place of this map is in the mirrored one. `place` — The place, in tiles. **Returns** The place in the map from `Mirror()`. |
| `void ThrowIfLargerThan(int mostTiles, string fileName)` | Checks that a map is small enough for the rules of a game, such as for rules that keep a bit for each tile in one number. `mostTiles` — How many tiles the map may have. `fileName` — The file with the map, for the message. `ShvlchckException` — Thrown when the map has more tiles. |
| `bool IsLineFree(Vector2 from, Vector2 to)` | Says whether no solid tile is on the straight line between two places, such as for seeing somebody or for hitting them. Slopes and ledges are not in the way. Between two solid tiles that touch only with their corners, nothing gets through. `from` — The one place, in tiles from the lower left corner of the map. `to` — The other place. **Returns** Whether the line is free. `ArgumentException` if `from` has a nonfinite value. `ArgumentException` if `to` has a nonfinite value. |

## TileBox

[Source](../../src/Shvlchck.TileMaps/TileBox.cs) · [AI guide](../man/AI-Guide.md#a-level-from-text)

Construct `TileBox(TileMap map, float width, float height, Vector2 bottomCenter, IReadOnlyList<MovingLedge>? movingLedges = null)`. Give dimensions in tiles and the midpoint of its lower edge. Pass a shared ledge list if it can ride ledges. Null map throws `ArgumentNullException`, nonfinite placement throws `ArgumentException`, and nonpositive or nonfinite dimensions throw `ArgumentOutOfRangeException`. Construction accepts overlapping ground. Check `IsFree` or test with `Fits`.

| Member | Meaning |
| --- | --- |
| `const float SmallestMove` | 1/512 tile, the movement increment. Smaller distances accumulate across movement calls on the same axis. |
| `Vector2 BottomCenter { get; }` | Position of the lower midpoint, in tiles. |
| `bool IsOnGround { get; }` | Whether a surface holds the box. |
| `bool IsOnlyOnLedge { get; }` | Whether it stands on a ledge without solid ground immediately below. |
| `bool IsFree { get; }` | Whether it fits without overlapping blocking terrain. |
| `static bool Fits(TileMap map, float width, float height, Vector2 bottomCenter)` | Tests fit for a new box without moving ledges. Same argument errors as construction. |
| `void PlaceAt(Vector2 bottomCenter)` | Teleports the box and clears pending fractions and drop-through state. Nonfinite placement throws `ArgumentException`. |
| `bool MoveSideways(float distance, bool staysOnGround)` | Moves right for positive distance, left for negative. Climbs slopes as needed. With `staysOnGround` it can also follow slopes downward. False means it was blocked. Nonfinite distance throws `ArgumentException`. |
| `bool MoveUp(float distance, float cornerNudge = 0f, int nudgeDirection = 0)` | Moves upward. A positive nudge permits a small sideways move past a corner. Use −1 for left, 1 for right, 0 for either. False means blocked. Negative or nonfinite distance or nudge throws `ArgumentOutOfRangeException`. |
| `bool MoveDown(float distance)` | Moves down until reaching ground or a ledge. False means blocked. Negative or nonfinite distance throws `ArgumentOutOfRangeException`. |
| `bool TryDropThroughLedge()` | If held only by a ledge, starts dropping and returns true. Otherwise returns false. |
| `void RideMovingLedge()` | Call after moving ledges, for a box that was grounded. Carries it along the ledge as far as the terrain permits. |
| `void LiftOntoMovingLedge()` | Call after moving the box unless it rose on its own. A ledge that rose through its bottom can lift it. |
| `bool HasGroundAhead(int direction, float distance)` | Tests map ground in the given direction, with horizontal and vertical reach in tiles. Moving ledges are excluded. Throws `ArgumentOutOfRangeException` for a direction other than −1 or 1 or a negative or nonfinite distance. |

*Not compiled.*

```csharp
TileBox box = new(map, 0.8f, 1f, feet);
box.MoveSideways(distance, staysOnGround: box.IsOnGround);
```

## MovingLedge

[Source](../../src/Shvlchck.TileMaps/MovingLedge.cs) · [AI guide](../man/AI-Guide.md#a-level-from-text)

Construct `MovingLedge(Vector2 upperLeft, float width)` with the upper-left corner and width in tiles. Width must be positive and finite or it throws `ArgumentOutOfRangeException`. Nonfinite positions throw `ArgumentException`. Positions and width round to the nearest 1/512 tile.

| Member | Meaning |
| --- | --- |
| `Vector2 UpperLeft { get; }` | Current upper-left position. |
| `Vector2 PreviousUpperLeft { get; }` | Position before the last move. Initially the current position. |
| `float Width { get; }` | Rounded width in tiles. |
| `void MoveTo(Vector2 upperLeft)` | Records the previous position and moves to the new position. Nonfinite positions throw `ArgumentException`. Call once per game step even when stationary, before the boxes move. |

*Not compiled.*

```csharp
MovingLedge ledge = new(start, width: 2f);
TileBox box = new(map, 0.8f, 1f, feet, [ledge]);
ledge.MoveTo(next);
box.RideMovingLedge();
```

## TileShape

[Source](../../src/Shvlchck.TileMaps/TileShape.cs) · [AI guide](../man/AI-Guide.md#a-level-from-text)

Use this enum in `TileMap` or `TileEntry`. Slopes are named for the direction in which they rise.

| Value | Meaning |
| --- | --- |
| `Empty = 0` | No ground. |
| `Solid = 1` | Fills the tile. |
| `Ledge = 2` | Supports objects coming from above. |
| `SteepUpRight = 3` | Rises from bottom left to top right. |
| `SteepUpLeft = 4` | Rises from bottom right to top left. |
| `GentleUpRightLow = 5` | Rises from the bottom left to halfway up the right side. |
| `GentleUpRightHigh = 6` | Rises from halfway up the left side to the top right. |
| `GentleUpLeftLow = 7` | Rises from the bottom right to halfway up the left side. |
| `GentleUpLeftHigh = 8` | Rises from halfway up the right side to the top left. |

## TileShapeExtensions

[Source](../../src/Shvlchck.TileMaps/TileShapeExtensions.cs) · [AI guide](../man/AI-Guide.md#a-level-from-text)

Call `static float GetGroundHeight(this TileShape shape, float fromLeft)` on a shape. Pass 0 at the left and 1 at the right. The result is in tiles from 0 at the bottom to 1 at the top. Empty returns 0. Solid and ledge return 1. Out-of-range positions including `NaN` and undefined shapes throw `ArgumentOutOfRangeException`.

*Not compiled.*

```csharp
float height = map.GetShape(column, row).GetGroundHeight(0.5f);
```

## TileMapEntry

[Source](../../src/Shvlchck.TileMaps/TileMapEntry.cs) · [AI guide](../man/AI-Guide.md#a-level-from-text)

Read it as a property of a level file or initialize it with both required properties. The drawing uses one tile per character, in rows from top to bottom. The reader expects equal row widths. The drawing must be 1 to 1,000 columns wide and 1 to 1,000 rows high.

| Property | Meaning |
| --- | --- |
| `IReadOnlyDictionary<string, TileEntry> Legend { get; init; }` | Defines a tile for each character. Use one printable ASCII character per key, excluding space, double quote and backslash. |
| `IReadOnlyList<string> Rows { get; init; }` | Drawing in top-down reading order. |

## TileEntry

[Source](../../src/Shvlchck.TileMaps/TileMapEntry.cs) · [AI guide](../man/AI-Guide.md#a-level-from-text)

Read it as a legend value in game data or construct it with an initializer. Its required `TileShape Shape { get; init; }` sets the collision shape. Its optional `string? Mark { get; init; }` defaults to null. Use lowercase letters and digits with single hyphens between groups for a mark in data.

## TileMark

[Source](../../src/Shvlchck.TileMaps/TileMark.cs) · [AI guide](../man/AI-Guide.md#a-level-from-text)

Get it from `TileMap.Marks` or construct `TileMark(string Name, int Column, int Row, FilePlace Place = default)`. The init-only properties carry the game-defined name, zero-based tile indices and optional source location. `Vector2 BottomCenter { get; }` returns `(Column + 0.5, Row)` in tiles. `Deconstruct` outputs the four constructor values in order.

| Member | What it does |
| --- | --- |
| `Vector2 Center { get; }` | Gets the middle of the tile in the world, where something lies on a map that is seen from above. |

## MarkedTiles

[Source](../../src/Shvlchck.TileMaps/MarkedTiles.cs) · [AI guide](../man/AI-Guide.md#a-level-from-text)

Construct `MarkedTiles(TileMap map, params IReadOnlyCollection<string> marks)` to build a lookup from the map marks. Null map or collection throws `ArgumentNullException`. Omit names for an empty lookup. `bool Contains(int column, int row)` returns false for unmarked or out-of-bounds tiles.

*Not compiled.*

```csharp
MarkedTiles exits = new(map, "exit");
bool isExit = exits.Contains(column, row);
```

## TileRange

[Source](../../src/Shvlchck.TileMaps/TileRange.cs) · [AI guide](../man/AI-Guide.md#a-level-from-text)

Construct `TileRange(int FirstColumn, int LastColumn, int FirstRow, int LastRow)` or use `Find`. The four init-only bounds are inclusive and can be outside a map. `Deconstruct` outputs them in constructor order.

| Method | Meaning |
| --- | --- |
| `static TileRange Find(Vector2 lowerLeft, Vector2 upperRight)` | Converts a world rectangle in tiles into bounds. The lower bound rounds down and the upper bound rounds up, then subtracts one. Nonfinite corners throw `ArgumentException`. |
| `bool Contains(Vector2 place)` | Tests a position in tiles. The outer top and right edges are excluded. |
| `TileRange Grow(int tiles)` | Expands each side by this amount. Negative amounts shrink it and can produce an empty range. |

## GroundLayout

[Source](../../src/Shvlchck.TileMaps/GroundLayout.cs) · [AI guide](../man/AI-Guide.md#a-level-from-text)

Construct `GroundLayout(IGroundTiles tiles)` with the game’s current ground and wall lookups. Null throws `ArgumentNullException`. It queries the provider again on each call.

| Method | Meaning |
| --- | --- |
| `string? GetGround(int column, int row)` | Ground name or null for default ground or an out-of-bounds tile. |
| `bool IsWall(int column, int row)` | Passes through to the provider, even for out-of-bounds coordinates. |
| `QuarterCase FindCaseOfGround(string ground, int column, int row, TileQuarter quarter)` | Chooses a pattern using matching terrain or a wall in neighboring tiles. At map boundaries it checks the closest in-bounds ground for matching terrain. |
| `QuarterCase FindCaseOfWall(int column, int row, TileQuarter quarter)` | Chooses a pattern using the provider’s wall answers for the neighbors. |

*Not compiled.*

```csharp
GroundLayout layout = new(tiles);
QuarterCase pattern = layout.FindCaseOfGround("grass", column, row, TileQuarter.All[0]);
```

## IGroundTiles

[Source](../../src/Shvlchck.TileMaps/IGroundTiles.cs) · [AI guide](../man/AI-Guide.md#a-level-from-text)

Implement it in the game. `int Columns { get; }` and `int Rows { get; }` must each be at least 1. `string? GetGround(int column, int row)` receives in-bounds indices and returns the ground name or null for default. `bool IsWall(int column, int row)` returns whether a wall appears there and must handle any indices, including outside the map.

## TileQuarter

[Source](../../src/Shvlchck.TileMaps/TileQuarter.cs) · [AI guide](../man/AI-Guide.md#a-level-from-text)

Construct `TileQuarter(bool IsRight, bool IsUpper)`. The two booleans are init-only properties and can be deconstructed in that order. The default is lower left.

| Member | Meaning |
| --- | --- |
| `static IReadOnlyList<TileQuarter> All { get; }` | Lower left, lower right, upper left, upper right. |
| `int Side { get; }` | Neighbor’s column offset, −1 for left or 1 for right. |
| `int End { get; }` | Neighbor’s row offset, −1 for lower or 1 for upper. |
| `static QuarterCase FindCase(bool goesOnAtSide, bool goesOnAtEnd, bool goesOnAtCorner)` | Chooses the pattern from whether the material continues into the side, end and diagonal neighbors. |

## QuarterCase

[Source](../../src/Shvlchck.TileMaps/QuarterCase.cs) · [AI guide](../man/AI-Guide.md#a-level-from-text)

Get it from `GroundLayout` or `TileQuarter.FindCase`.

| Value | Meaning |
| --- | --- |
| `Inside = 0` | Continues into all three neighbors. |
| `LevelEdge = 1` | Continues sideways and ends above or below. |
| `UprightEdge = 2` | Continues above or below and ends sideways. |
| `OuterCorner = 3` | Ends on both adjacent sides. |
| `InnerCorner = 4` | Continues into both adjacent neighbors but ends at the diagonal. |

## BoxSize

[Source](../../src/Shvlchck.TileMaps/BoxSize.cs) · [AI guide](../man/AI-Guide.md#run-and-jump)

`sealed record BoxSize`

The size of the box that somebody has on a map, for data files. The picture can be larger.

Create it with `new BoxSize { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float TilesWide { get; init; }` | Gets how wide it is, in tiles. In a data file, minimum `0.1`, maximum `20`. |
| `required float TilesHigh { get; init; }` | Gets how far it goes from its lower to its upper side on the picture, in tiles. In a data file, minimum `0.1`, maximum `20`. |

***

❰ [Back to the API reference](README.md)
