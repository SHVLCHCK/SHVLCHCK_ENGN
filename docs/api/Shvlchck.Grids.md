❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Grids</h1>

</div>

This library finds reachable tiles, checks sight and helps the player point at a tile. It also moves a drawing camera over a rectangular map. It depends on [Shvlchck.Core](../../src/Shvlchck.Core/) and [Shvlchck.Graphics](../../src/Shvlchck.Graphics/).

| Type | What it does |
| --- | --- |
| [GridPlace](#gridplace) | Identifies a tile by its column and row. |
| [GridDirection](#griddirection) | Names the four sides of a tile. |
| [GridArea](#gridarea) | Describes a square of tiles. |
| [GridWays](#gridways) | Finds the least-cost paths from one starting place. |
| [IGridGround](#igridground) | Supplies movement costs and stopping rules. |
| [GridSight](#gridsight) | Marks tiles visible from a square area. |
| [GridLine](#gridline) | Tests the direct line between two tile centers. |
| [IGridCover](#igridcover) | Supplies map bounds and sight blockers. |
| [GridPointer](#gridpointer) | Tracks the tile selected by mouse, keys or gamepad. |
| [GridPointerInput](#gridpointerinput) | Carries pointing input for one game step. |
| [GridPointerSettings](#gridpointersettings) | Sets how pointing repeats with a held direction. |
| [MapCamera](#mapcamera) | Pans over a map and converts screen pixels to world coordinates. |
| [MapCameraInput](#mapcamerainput) | Carries panning and tile-following input. |
| [MapCameraSettings](#mapcamerasettings) | Sets the size of the view, its speed and padding. |
| [MapCameraSpace](#mapcameraspace) | Defines how far the view extends past each map edge. |

Columns count from 0 at the left and rows from 0 at the bottom. The movement search counts horizontal and vertical steps with costs supplied by the game.

## GridPlace

[Source](../../src/Shvlchck.Grids/GridPlace.cs) · [AI guide](../man/AI-Guide.md#games-with-turns-on-a-grid)

Construct `GridPlace(int Column, int Row)` for any coordinate, including outside a map. The parameters are init-only properties and can be deconstructed in that order. The default is `(0, 0)`.

| Method | Meaning |
| --- | --- |
| `GridPlace Next(GridDirection direction)` | One tile in the given direction. An undefined direction throws `ArgumentOutOfRangeException`. |
| `int GetStepsTo(GridPlace other)` | Sum of the absolute column and row differences. Zero for the same tile. Extreme differences can overflow integer arithmetic. |
| `override string ToString()` | Formats the coordinate as column and row separated by a comma, such as `3,5`. |

## GridDirection

[Source](../../src/Shvlchck.Grids/GridDirection.cs) · [AI guide](../man/AI-Guide.md#games-with-turns-on-a-grid)

Use with `GridPlace` and `GridArea`: `Right = 0` increases column, `Left = 1` decreases it, `Up = 2` increases row, and `Down = 3` decreases it.

## GridArea

[Source](../../src/Shvlchck.Grids/GridArea.cs) · [AI guide](../man/AI-Guide.md#games-with-turns-on-a-grid)

Construct `GridArea(GridPlace Place, int Size)` with the lower-left tile and a positive side length in tiles. The two init-only properties can be deconstructed in that order. The constructor stores the values, so supply a positive size before indexing.

| Member | Meaning |
| --- | --- |
| `int TileCount { get; }` | Size squared. |
| `int BesideCount { get; }` | Four times the size, counting tiles sharing an edge. |
| `GridPlace GetTile(int index)` | Tile in row order from the bottom, with index 0 to `TileCount - 1`. |
| `GridPlace GetBeside(int index)` | Adjacent tile with index 0 to `BesideCount - 1`, visiting the right, left, upper and lower sides in that order. |
| `GridPlace GetBeside(GridDirection side, int index)` | Adjacent tile on the given side, with index 0 to `Size - 1` from bottom or left. |
| `GridArea Next(GridDirection direction)` | Same-size area shifted one tile. |
| `GridArea Move(GridDirection direction, int steps)` | Same-size area shifted by the given number of tiles. Negative steps shift in the opposite direction. |
| `bool Contains(GridPlace tile)` | Whether the tile is in the square. |
| `GridDirection? FindSideOf(GridArea other)` | Side where the other area shares an edge, or null for overlap, a corner touch or a gap. |
| `(GridDirection Direction, int Gap)? FindStraightWayTo(GridArea other)` | Direction and number of tiles between the two areas when they line up along one axis without overlapping. Otherwise null. |

Adjacent and shifted coordinates can be outside the map. Undefined directions throw `ArgumentOutOfRangeException`. The index methods expect indices in range, and indexing a zero-size area with `GetTile` or `GetBeside(int)` throws `DivideByZeroException`.

```csharp
GridArea unit = new(new GridPlace(2, 3), Size: 2);
GridPlace firstNeighbor = unit.GetBeside(GridDirection.Right, 0);
```

## GridWays

[Source](../../src/Shvlchck.Grids/GridWays.cs) · [AI guide](../man/AI-Guide.md#games-with-turns-on-a-grid)

Construct `GridWays(int columns, int rows)` with positive map dimensions. Reuse it for maps of the same size. Nonpositive dimensions throw `ArgumentOutOfRangeException`.

| Member | Meaning |
| --- | --- |
| `const int Closed = -1` | Cost value for a tile that cannot be entered. Any negative cost also closes a tile. |
| `ReadOnlySpan<GridPlace> Reached { get; }` | Read-only view of the latest results, in increasing path cost, starting with the start tile. Copy it to keep it across searches. |
| `void Find<TGround>(TGround ground, GridPlace start, int mostSteps)` | Searches for a single-tile mover with maximum total cost `mostSteps`. |
| `void Find<TGround>(TGround ground, GridArea from, int mostSteps)` | Searches for a square mover. Results give the lower-left tile of each reached square. |
| `bool IsReached(GridPlace place)` | Whether the last search reached the given tile. False outside the map or before a search. |
| `int GetSteps(GridPlace place)` | Total cost to reach the supplied tile. The start costs 0. Throws `ArgumentException` for an unreached place. |
| `void CopyWay(GridPlace place, List<GridPlace> way)` | Clears and fills the list with the shortest route, including both ends. Null list throws `ArgumentNullException`. Unreached destinations throw `ArgumentException`. |

Both search overloads require `TGround : IGridGround`. Use 0 or more for `mostSteps`, or `int.MaxValue` for the largest budget. The starting tiles can be closed. A negative budget or size below 1 throws `ArgumentOutOfRangeException`. A start that does not fit inside the map throws `ArgumentException`. For a square mover, advancing uses the highest cost in the destination footprint. Any negative cost in that footprint prevents the move. A tile that ends movement anywhere in the destination footprint prevents further moves from it.

[Reach and routes](../man/AI-Guide.md#find-everything-within-reach)

```csharp
GridWays ways = new(columns, rows);
ways.Find(ground, start, mostSteps: 5);
if (ways.IsReached(target))
{
    ways.CopyWay(target, route);
}
```

## IGridGround

[Source](../../src/Shvlchck.Grids/IGridGround.cs) · [AI guide](../man/AI-Guide.md#games-with-turns-on-a-grid)

Implement it on the game’s map adapter. A struct implementation can avoid boxing in the generic search.

| Method | Meaning |
| --- | --- |
| `int GetSteps(GridPlace tile)` | Entry cost for an in-bounds tile, or `GridWays.Closed` to block it. Use nonnegative costs for enterable tiles. |
| `bool EndsWay(GridPlace tile)` | Whether entering the in-bounds tile ends movement. The starting area can move even when it contains such a tile. |

## GridSight

[Source](../../src/Shvlchck.Grids/GridSight.cs) · [AI guide](../man/AI-Guide.md#games-with-turns-on-a-grid)

Call `static void MarkSeen<TCover>(TCover cover, GridArea from, int distance, int columns, Span<bool> seen)` with `TCover : IGridCover`. It marks every tile of `from`, then extends sight in each direction up to `distance` horizontal or vertical steps in total. A blocker can be seen and stops that line of sight. Existing true entries remain set.

`const int MostDistance = 12` is the largest range. Pass a range from 0 to 12, a positive column count and a buffer with one entry per tile. The index is `row * columns + column`. Distance or column count outside those bounds throws `ArgumentOutOfRangeException`. Invalid source areas throw `ArgumentException`. Only the origin’s first and last corners are checked for map membership. A buffer too short for an accessed index throws `IndexOutOfRangeException`.

[Seeing from tiles](../man/AI-Guide.md#see-from-a-tile)

```csharp
bool[] seen = new bool[columns * rows];
GridSight.MarkSeen(cover, new GridArea(start, 1), 5, columns, seen);
```

## GridLine

[Source](../../src/Shvlchck.Grids/GridLine.cs) · [AI guide](../man/AI-Guide.md#games-with-turns-on-a-grid)

Call `static bool IsClear<TCover>(TCover cover, GridPlace from, GridPlace to)` with `TCover : IGridCover` and in-bounds endpoints. It returns true when the line can pass the intervening tiles. It ignores the endpoints and allows a corner crossing if at least one of the two tiles beside the corner is clear. Reversing the endpoints gives the same result. It assumes the intervening tiles belong to the map.

```csharp
bool canReach = GridLine.IsClear(cover, start, target);
```

## IGridCover

[Source](../../src/Shvlchck.Grids/IGridCover.cs) · [AI guide](../man/AI-Guide.md#games-with-turns-on-a-grid)

Implement `bool Contains(GridPlace tile)` for any coordinate and `bool Hides(GridPlace tile)` for a tile within the map. Return true from `Hides` if sight cannot pass through the tile. `GridSight` can still mark the tile itself visible.

## GridPointer

[Source](../../src/Shvlchck.Grids/GridPointer.cs) · [AI guide](../man/AI-Guide.md#games-with-turns-on-a-grid)

Construct `GridPointer(GridPointerSettings settings, int columns, int rows, GridPlace start)`. The start must be in the map. Null settings throw `ArgumentNullException`. Nonpositive dimensions throw `ArgumentOutOfRangeException`. Invalid settings or an out-of-bounds start throw `ArgumentException`.

| Member | Meaning |
| --- | --- |
| `GridPlace? Tile { get; }` | Selected tile. Initially the start. Null when the mouse leads and has no map tile. |
| `bool IsLedByMouse { get; }` | Whether the mouse currently drives the pointer. Initially false. |
| `void JumpTo(GridPlace tile)` | Points to an in-bounds tile and turns off mouse control. An out-of-bounds tile throws `ArgumentException`. |
| `void Step(in GridPointerInput input, float seconds)` | Call once per step. Directional input takes precedence over mouse input. The mouse position is rounded down to tile indices. Negative or nonfinite seconds throw `ArgumentOutOfRangeException`. |

```csharp
GridPointer pointer = new(settings, columns, rows, start);
pointer.Step(new GridPointerInput { StepsRight = 1 }, stepSeconds);
```

## GridPointerInput

[Source](../../src/Shvlchck.Grids/GridPointerInput.cs) · [AI guide](../man/AI-Guide.md#games-with-turns-on-a-grid)

Create it with an initializer. Direction amounts default to 0, the optional mouse place defaults to null, and mouse use defaults to false.

| Property | Meaning |
| --- | --- |
| `int StepsRight { get; init; }` | Held horizontal direction. Only the sign is used. |
| `int StepsUp { get; init; }` | Held vertical direction. Only the sign is used. |
| `Vector2? MousePlace { get; init; }` | World point in tiles under the pointer, or null. |
| `bool IsMouseUsed { get; init; }` | Indicates mouse input should take over when there is no directional input. |

## GridPointerSettings

[Source](../../src/Shvlchck.Grids/GridPointerSettings.cs) · [AI guide](../man/AI-Guide.md#games-with-turns-on-a-grid)

Read it from game data or initialize its two required float properties. There are no defaults. Both are in seconds and accept 0.02 to 5. `SecondsBeforeRepeat { get; init; }` is the delay after the initial move. `SecondsBetweenRepeats { get; init; }` is the interval after that.

## MapCamera

[Source](../../src/Shvlchck.Grids/MapCamera.cs) · [AI guide](../man/AI-Guide.md#games-with-turns-on-a-grid)

Construct `MapCamera(MapCameraSettings settings, int columns, int rows, Vector2 center)` with the map dimensions and initial world center in tiles. Null settings throw `ArgumentNullException`. Nonpositive dimensions throw `ArgumentOutOfRangeException`. Invalid settings or nonfinite centers throw `ArgumentException`.

| Member | Meaning |
| --- | --- |
| `Vector2 Center { get; }` | World center after the latest step, or the initial center before stepping. |
| `void Step(in MapCameraInput input, float seconds)` | Updates panning and tile following once per game step. Keeps the view within the map and configured margins. Negative or nonfinite time throws `ArgumentOutOfRangeException`. Nonfinite steering throws `ArgumentException`. |
| `Vector2 FindPlace(Vector2 screenPlace, ScreenSize screen)` | Converts a point in pixels from the top left to a point in world tiles, using the current view. Falls back to the camera target when the graphics conversion returns no point. |
| `Camera GetCamera(float blend, ScreenSize screen)` | Returns a drawing camera for the screen size. Use the frame’s blend from 0 (previous step) to 1 (current step). Use the returned camera immediately. Both view lookup methods update the same camera object. |

All three methods need a screen with positive pixel width and height. A zero or negative dimension throws `ArgumentException`.

[Pointing and panning](../man/AI-Guide.md#point-at-a-tile-and-move-the-view)

```csharp
MapCamera camera = new(settings, columns, rows, center);
camera.Step(new MapCameraInput { ScreenSize = screen, Steering = steering }, stepSeconds);
frame.UseCamera(camera.GetCamera(frame.Blend, frame.ScreenSize));
```

## MapCameraInput

[Source](../../src/Shvlchck.Grids/MapCameraInput.cs) · [AI guide](../man/AI-Guide.md#games-with-turns-on-a-grid)

Create it with an initializer for each step. Only `ScreenSize` is required.

| Property | Meaning |
| --- | --- |
| `Vector2 Steering { get; init; }` | Pan direction and strength. Defaults to zero. Combined mouse and steering input is clamped and diagonals are limited to normal speed. |
| `Vector2? Mouse { get; init; }` | Mouse position in pixels from the top left for edge scrolling, or null to disable it in this step. |
| `GridPlace? TileToShow { get; init; }` | Optional tile the view should follow, default null. Manual steering takes precedence. |
| `bool IsTileInMiddle { get; init; }` | Request the tile at the center instead of merely in view. Defaults to false. |
| `required ScreenSize ScreenSize { get; init; }` | Size of the picture in pixels. |

## MapCameraSettings

[Source](../../src/Shvlchck.Grids/MapCameraSettings.cs) · [AI guide](../man/AI-Guide.md#games-with-turns-on-a-grid)

Read it from game data or initialize all required properties. They are init-only and have no defaults. Numeric limits include their endpoints.

| Property | Meaning |
| --- | --- |
| `float ViewHeight` | View height, 3 to 100 tiles. |
| `float MinimumViewWidth` | Minimum width, 3 to 100 tiles. A narrow picture shows extra height as needed. |
| `float TilesPerSecond` | Manual pan speed, 0.1 to 200 tiles per second. |
| `float SecondsToFullSpeed` | Time to reach normal pan speed, 0 to 5 seconds. Zero applies the change immediately. |
| `float TilesPerSecondToTile` | Speed moving toward a requested tile, 0.1 to 1,000 tiles per second. |
| `float MouseEdge` | Edge scrolling zone as a share of the window height, 0 to 0.4. Zero disables it. |
| `float SpaceAroundTile` | Margin to keep around a requested tile, 0 to 20 tiles. |
| `MapCameraSpace SpaceAroundMap` | Padding around the map. |

## MapCameraSpace

[Source](../../src/Shvlchck.Grids/MapCameraSpace.cs) · [AI guide](../man/AI-Guide.md#games-with-turns-on-a-grid)

Read it from game data or initialize it for `MapCameraSettings.SpaceAroundMap`. Its required init-only float properties `Left`, `Right`, `Top` and `Bottom` each accept 0 to 50 tiles of padding on the named side. They have no defaults.

***

❰ [Back to the API reference](README.md)
