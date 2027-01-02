❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Roads</h1>

</div>

This library builds a closed road, surrounding ground, walls, buildings and a boundary fence from a plan. It also supplies positions and gates along the road. It depends on [Shvlchck.Core](../../src/Shvlchck.Core/) for game data and diagnostics.

| Type | What it does |
| --- | --- |
| [RoadBuilder](#roadbuilder) | Checks a road plan and builds the road and its land. |
| [RoadPlan](#roadplan) | Describes the points and features of a closed road. |
| [RoadBuildSettings](#roadbuildsettings) | Sets dimensions, limits and surfaces for building the land. |
| [RoadPoint](#roadpoint) | Sets a road point’s position, width and curve radius. |
| [RoadStretch](#roadstretch) | Changes the road surface or adds walls between named points. |
| [GroundHill](#groundhill) | Adds a hill or hollow to the nearby ground. |
| [OutlineCorner](#outlinecorner) | Sets a corner of a building footprint. |
| [RoadBuilding](#roadbuilding) | Describes a building before the land is built. |
| [Land](#land) | Holds the finished road and surrounding geometry. |
| [RoadLine](#roadline) | Finds places, directions and distances along the center line. |
| [RoadStrip](#roadstrip) | Provides the row-by-row shape and surface of the road and its edges. |
| [RoadPlace](#roadplace) | Describes one place on the road center line. |
| [RoadPosition](#roadposition) | Reports a position relative to the road. |
| [RoadGate](#roadgate) | Detects crossing an invisible gate in the driving direction. |
| [LandTriangle](#landtriangle) | Describes one triangle of the built geometry. |
| [StandingBuilding](#standingbuilding) | Describes the finished building and its footprint. |

Road coordinates and distances are in meters. X increases right, Y increases up and Z increases toward the near side. Distances along the road are measured across the horizontal plane, ignoring the climb. The plan and settings records have init-only properties. Required properties have no defaults. Optional ones default to `null`. Numeric ranges below include their endpoints.

## RoadBuilder

[Source](../../src/Shvlchck.Roads/RoadBuilder.cs) · [AI guide](../man/AI-Guide.md#a-road-from-a-few-points)

Use this static class to check a plan and build its geometry. The game decides how the surface names look and feel.

| Method | Meaning |
| --- | --- |
| `static IReadOnlyList<string> FindMistakes(RoadPlan plan, RoadBuildSettings settings, IReadOnlyCollection<string> surfaceNames)` | Checks plan geometry, named points and stretches, buildings and the surface names used by the plan. Returns readable diagnostics, or an empty list. Give the names defined by the game. Wall and fence surface names from build settings are used as supplied. |
| `static Land Build(RoadPlan plan, RoadBuildSettings settings)` | Builds a road and its land. Checks the plan geometry without validating that surface names belong to the game. Throws `ShvlchckException` with code `SHV13001` for rejected geometry, including a hole detected in the built ground. |

Both methods throw `ArgumentNullException` for null required arguments and `ArgumentException` for out-of-range numeric settings or plan coordinates, including `NaN`. `FindMistakes` can stop checking dependent geometry after earlier errors.

*Not compiled.*

```csharp
IReadOnlyList<string> mistakes = RoadBuilder.FindMistakes(plan, settings, surfaceNames);
if (mistakes.Count == 0)
{
    Land land = RoadBuilder.Build(plan, settings);
    useLand(land);
}
```

## RoadPlan

[Source](../../src/Shvlchck.Roads/RoadPlan.cs) · [AI guide](../man/AI-Guide.md#a-road-from-a-few-points)

Describes the points and features of a closed road. Read it from game data or use an object initializer.

| Property | Meaning |
| --- | --- |
| `string Surface` | What the road is made of, where no stretch says something else. It is the name of a surface. |
| `string EdgeSurface` | What the two edges beside the road are made of. It is the name of a surface. |
| `string GroundSurface` | What the ground beside the road is made of. It is the name of a surface. |
| `IReadOnlyList<RoadPoint> Points` | At least three points in driving order. The road closes from the last point to the first. |
| `IReadOnlyList<RoadStretch>? Stretches` | Optional surface changes and walls. Where surface changes overlap, the last matching stretch with a surface wins. |
| `IReadOnlyList<GroundHill>? Hills` | Hills and hollows beside the road. The ground is as high as the road close to it, and rises to a hill from there. |
| `IReadOnlyList<RoadBuilding>? Buildings` | The buildings. They must not stand on the road or its edges. |

## RoadBuildSettings

[Source](../../src/Shvlchck.Roads/RoadBuildSettings.cs) · [AI guide](../man/AI-Guide.md#a-road-from-a-few-points)

Sets dimensions, limits and surfaces for building the land. Read it from game data or use an object initializer.

| Property | Meaning |
| --- | --- |
| `float PieceLength` | Requested length in meters of one road piece. The builder adjusts it to fit a whole number of pieces. Range 1 to 10. |
| `float EdgeWidth` | How wide the edge on each side of the road is. Range 0.2 to 20. |
| `float LeastInnerRadius` | The smallest radius that the inside of a corner may have, beside its edge. Anything tighter is a mistake. Range 2 to 100. |
| `float LeastGap` | How much ground there must be between two parts of the road. It must fit two walls. Range 4 to 100. |
| `float SteepestSlope` | Largest allowed rise per meter traveled horizontally. Range 0.01 to 1. |
| `float WallHeight` | How high the walls beside the road are. Range 0.1 to 100. |
| `float WallThickness` | How thick these walls and the fence are. Range 0.1 to 1. |
| `string WallSurface` | What these walls are made of. It is the name of a surface. |
| `float WallDepth` | How far walls and buildings reach into the ground, so that no gap shows below them on a slope. Range 0.5 to 100. |
| `float FieldSize` | How wide the fields are that the ground beside the road is made of. Range 4 to 30. |
| `float LandMargin` | How far the land goes on around the outermost parts of the road. Range 20 to 1000. |
| `float HillDistance` | How far from the road's edge a hill has its full height. Closer to the road, the ground comes down to it. Range 1 to 1000. |
| `float FenceHeight` | How high the fence around the land is. Range 0.1 to 100. |
| `string FenceSurface` | What the fence is made of. It is the name of a surface. |

## RoadPoint

[Source](../../src/Shvlchck.Roads/RoadPoint.cs) · [AI guide](../man/AI-Guide.md#a-road-from-a-few-points)

Sets a road point’s position, width and curve radius. Read it from game data or use an object initializer.

| Property | Meaning |
| --- | --- |
| `string? Name` | Optional unique name within the plan. Stretches and starting locations can refer to it. |
| `float X` | Position to the right in meters. Range −5000 to 5000. |
| `float Z` | Position toward the near side in meters. Range −5000 to 5000. |
| `float Height` | How high the road is here. Between two points it rises or falls smoothly. Range −500 to 500. |
| `float Width` | How wide the road is here, without its edges. Between two points it changes smoothly. Range 3 to 60. |
| `float? Radius` | Corner radius in meters. Null lets the corner use half the distance to the nearer neighbor to set the curve. Range 1 to 5000. |

## RoadStretch

[Source](../../src/Shvlchck.Roads/RoadStretch.cs) · [AI guide](../man/AI-Guide.md#a-road-from-a-few-points)

Changes the road surface or adds walls between named points. Read it from game data or use an object initializer.

| Property | Meaning |
| --- | --- |
| `string From` | The name of the point where it begins, in the direction of driving. |
| `string To` | The name of the point where it ends. |
| `string? Surface` | Optional surface change. Null leaves any earlier stretch’s surface change in force. |
| `bool? LeftWall` | True adds a wall on the left. Null or false adds none and leaves any wall from an earlier stretch in place. |
| `bool? RightWall` | True adds a wall on the right. Null or false adds none and leaves any wall from an earlier stretch in place. |

## GroundHill

[Source](../../src/Shvlchck.Roads/GroundHill.cs) · [AI guide](../man/AI-Guide.md#a-road-from-a-few-points)

Adds a hill or hollow to the nearby ground. Read it from game data or use an object initializer.

| Property | Meaning |
| --- | --- |
| `float X` | Its middle to the right. Range −5000 to 5000. |
| `float Z` | Its middle to the near side. Range −5000 to 5000. |
| `float Radius` | How far it reaches. Range 1 to 5000. |
| `float Height` | How much higher the ground is in its middle. Below 0, it is a hollow. Range −200 to 200. |

## OutlineCorner

[Source](../../src/Shvlchck.Roads/OutlineCorner.cs) · [AI guide](../man/AI-Guide.md#a-road-from-a-few-points)

Sets a corner of a building footprint. Read it from game data or use an object initializer.

| Property | Meaning |
| --- | --- |
| `float X` | Its place to the right. Range −5000 to 5000. |
| `float Z` | Its place to the near side. Range −5000 to 5000. |

## RoadBuilding

[Source](../../src/Shvlchck.Roads/RoadBuilding.cs) · [AI guide](../man/AI-Guide.md#a-road-from-a-few-points)

Describes a building before the land is built. Read it from game data or use an object initializer.

| Property | Meaning |
| --- | --- |
| `float Height` | Roof height in meters above the highest sampled ground along the footprint edges. Range 0.5 to 500. |
| `string Surface` | What it is made of. It is the name of a surface. |
| `IReadOnlyList<OutlineCorner> Outline` | At least three distinct corners after preparation. The last corner joins the first. The outline must form a non-crossing footprint off the road and its edges. |

## Land

[Source](../../src/Shvlchck.Roads/Land.cs) · [AI guide](../man/AI-Guide.md#a-road-from-a-few-points)

Get this geometry from `RoadBuilder.Build`. Its collections are ready to turn into drawing or collision geometry.

| Property | Meaning |
| --- | --- |
| `RoadLine Line { get; }` | Road center line. |
| `RoadStrip Strip { get; }` | Rows that describe the road and edges. |
| `IReadOnlyList<LandTriangle> Fields { get; }` | Ground beside the road. |
| `IReadOnlyList<LandTriangle> RoadWalls { get; init; }` | Wall triangles beside the road. The builder supplies this required property. |
| `IReadOnlyList<StandingBuilding> Buildings { get; init; }` | Buildings in the plan order. The builder supplies this required property. |
| `IReadOnlyList<LandTriangle> Fence { get; init; }` | Fence triangles around the land. The builder supplies this required property. |
| `IReadOnlyList<Vector3> Outline { get; }` | Outer boundary, counterclockwise from above. |
| `IReadOnlyList<LandTriangle> Ground { get; }` | Road, edges and fields as triangles. |
| `IReadOnlyList<LandTriangle> Walls { get; }` | Road walls, building triangles and fence together. |
| `float LowestHeight { get; }` | Lowest Y coordinate among ground triangle vertices. |

`float GetDistanceOf(string pointName)` returns the named point’s distance at the center of its curve. Names are case-sensitive. Unknown names throw `ArgumentException`. Pass a non-null named point. A null argument can match the first unnamed point in the current implementation.

`string GetSurfaceAt(float distance)` returns the surface at that distance in the driving direction, wrapping around the lap. The last matching stretch with a surface wins. The stretch includes its start and excludes its end.

*Not compiled.*

```csharp
Land land = RoadBuilder.Build(plan, settings);
float start = land.GetDistanceOf("start");
RoadPlace startPlace = land.Line.GetPlace(start);
```

## RoadLine

[Source](../../src/Shvlchck.Roads/RoadLine.cs) · [AI guide](../man/AI-Guide.md#a-road-from-a-few-points)

Get the closed center line from `Land.Line`. Use finite distances and positions.

| Member | Meaning |
| --- | --- |
| `float Length { get; }` | Length of one lap. |
| `float PieceLength { get; }` | Actual spacing between the sampled places. |
| `IReadOnlyList<RoadPlace> Places { get; }` | Evenly spaced samples around one lap. |
| `IReadOnlyList<float> PointDistances { get; }` | Road distance at each plan point’s curve midpoint, in plan order. |
| `float Wrap(float distance)` | Puts the supplied distance in the interval from 0 inclusive to `Length` exclusive. Negative distances wrap backward. A nonfinite input produces 0. |
| `float GetWayAhead(float from, float to)` | Returns the forward distance from `from` to `to`, with the same wrapping. Identical distances produce 0. |
| `RoadPlace GetPlace(float distance)` | Returns the center point, horizontal heading and width at the wrapped distance. |
| `Quaternion GetRotation(float distance)` | Returns a rotation that points ahead and follows the local slope. It estimates slope from heights one meter before and after the distance. |
| `RoadPosition FindNearest(Vector3 position)` | Estimates the nearest center point in the horizontal plane, then returns it with signed sideways offset. Ignores the input height. |

*Not compiled.*

```csharp
RoadPosition where = line.FindNearest(position);
float ahead = line.GetWayAhead(where.Place.Distance, finishDistance);
```

## RoadStrip

[Source](../../src/Shvlchck.Roads/RoadStrip.cs) · [AI guide](../man/AI-Guide.md#a-road-from-a-few-points)

Get the strip from `Land.Strip`. Each row has four corners. Adjacent rows form one piece of road with two edges.

| Member | Meaning |
| --- | --- |
| `float EdgeWidth { get; }` | Width of each edge. |
| `int RowCount { get; }` | Number of rows in one lap. |
| `string GetSurface(int row)` | Returns the driving surface sampled halfway from `row` to the next row. The lookup wraps around the lap. |
| `Vector3 GetCorner(int row, int column)` | Returns the world corner. Columns 0 and 3 are the outer borders. Columns 1 and 2 are the left and right sides of the driveable surface. Nonnegative row indices wrap by `RowCount`. An invalid column or a negative row remainder throws `IndexOutOfRangeException`. |

*Not compiled.*

```csharp
Vector3 leftEdge = strip.GetCorner(0, 1);
Vector3 rightEdge = strip.GetCorner(0, 2);
```

## RoadPlace

[Source](../../src/Shvlchck.Roads/RoadPlace.cs) · [AI guide](../man/AI-Guide.md#a-road-from-a-few-points)

Get it from `RoadLine.GetPlace`, or construct `RoadPlace(float Distance, Vector3 Center, Vector3 Forward, float HalfWidth)`. The constructor arguments become init-only properties and the generated `Deconstruct` returns them in that order. `Distance` is the distance along the lap. `Center` is the world center point. `Forward` is a horizontal unit direction. `HalfWidth` is the distance to either side of the driving surface, excluding the edges. The constructor stores the supplied values.

`Vector3 ToRight { get; }` rotates the horizontal forward direction right by 90 degrees. It has unit length for a horizontal unit `Forward`.

## RoadPosition

[Source](../../src/Shvlchck.Roads/RoadPosition.cs) · [AI guide](../man/AI-Guide.md#a-road-from-a-few-points)

Get it from `RoadLine.FindNearest`. `RoadPosition(RoadPlace Place, float ToRight)` stores a center-line place and signed sideways offset. The properties are init-only and can be deconstructed in constructor order. A negative offset is left of the center. `bool IsOnRoad { get; }` is true when the offset’s absolute value is no greater than `Place.HalfWidth`. This test uses no height check.

## RoadGate

[Source](../../src/Shvlchck.Roads/RoadGate.cs) · [AI guide](../man/AI-Guide.md#a-road-from-a-few-points)

Construct `RoadGate(RoadPlace Place, float Reach)` or use `CreateEvenly`. Its two init-only properties give the position and the distance it reaches on either side of the center. The generated `Deconstruct` outputs those values.

`static IReadOnlyList<RoadGate> CreateEvenly(RoadLine line, float firstDistance, int count, float reachBeside)` returns `count` gates evenly spaced around the road in driving order. The first is at `firstDistance` and each reach is the local half-width plus `reachBeside`. Give a nonnegative extra reach to extend beyond the driving surface. Null line throws `ArgumentNullException`. Count below 1 throws `ArgumentOutOfRangeException`.

`bool IsCrossed(Vector3 before, Vector3 after, out float share)` tests movement from the point before a step to the point after it. The segment must start behind the plane and cross forward to or beyond it within the lateral reach and within 20 meters above or below the center. On a crossing, `share` is the fraction of the step from 0 to 1. It is 0 if the segment failed the forward plane test, and can be nonzero when the plane was crossed outside the gate.

*Not compiled.*

```csharp
RoadGate gate = new(line.GetPlace(startDistance), reach);
bool crossed = gate.IsCrossed(before, after, out float share);
```

## LandTriangle

[Source](../../src/Shvlchck.Roads/LandTriangle.cs) · [AI guide](../man/AI-Guide.md#a-road-from-a-few-points)

Read these values from the geometry on `Land` or construct `LandTriangle(Vector3 First, Vector3 Second, Vector3 Third, string Surface, bool IsDark)`. The vertices run counterclockwise as seen from the front. `Surface` names the material in the game. `IsDark` flags a dark band on generated edges or walls. The arguments become init-only properties and the generated `Deconstruct` returns them in constructor order.

## StandingBuilding

[Source](../../src/Shvlchck.Roads/StandingBuilding.cs) · [AI guide](../man/AI-Guide.md#a-road-from-a-few-points)

Read this type from `Land.Buildings`. It describes the built footprint, walls and roof.

| Member | Meaning |
| --- | --- |
| `string Surface { get; }` | Surface name for the building. |
| `IReadOnlyList<Vector2> Corners { get; }` | Footprint vertices counterclockwise from above. Their X and Y values are world X and Z. |
| `float Bottom { get; }` | Height where the walls start below the sampled ground. |
| `float Ground { get; }` | Highest sampled ground height along the footprint. |
| `float Top { get; }` | Flat roof height. |
| `IReadOnlyList<LandTriangle> Triangles { get; }` | Wall and roof geometry. |
| `bool Contains(Vector2 place)` | Whether a world X/Z point is inside or on the footprint from above. Pass world Z as the input Y component. |

***

❰ [Back to the API reference](README.md)
