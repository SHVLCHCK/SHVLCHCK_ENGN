❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Roadsides</h1>

</div>

Places signs, rows and groups of things beside roads. It can also make solid parts for collisions. It uses [Shvlchck.Core](Shvlchck.Core.md), [Shvlchck.Roads](Shvlchck.Roads.md).

| Type | What it does |
| --- | --- |
| [CornerSigns](#cornersigns) | Signs on the outer side of sharp corners, for data files. |
| [RoadsidePlan](#roadsideplan) | What stands beside a road, for data files. |
| [RoadsidePlanner](#roadsideplanner) | Finds a place beside a road for everything in a plan. |
| [RowSide](#rowside) | Where a `ThingRow` stands, in the direction of driving. |
| [SingleThing](#singlething) | One thing at a chosen place, for data files. |
| [SolidPart](#solidpart) | An upright post in the middle of a thing, for data files. |
| [StandingThing](#standingthing) | A thing that has its place beside the road, for the picture and the physics. |
| [ThingGroup](#thinggroup) | Things at random places beside the road, for data files. |
| [ThingKind](#thingkind) | The size of a kind of thing beside the road, for data files. |
| [ThingRow](#thingrow) | Things along the road, all equally far apart, for data files. |

## CornerSigns

[Source](../../src/Shvlchck.Roadsides/CornerSigns.cs) · [AI guide](../man/AI-Guide.md#things-beside-the-road)

`sealed record CornerSigns`

Signs on the outer side of sharp corners, for data files. They face the drivers who come toward them.

Create it with `new CornerSigns { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Kind { get; init; }` | Gets the name of the kind. |
| `required float MostRadius { get; init; }` | Gets the largest radius of a corner that gets signs. In a data file, minimum `1`, maximum `5000`. |
| `required int Count { get; init; }` | Gets how many signs each of these corners has. In a data file, minimum `1`, maximum `20`. |
| `required float Gap { get; init; }` | Gets how far it is from one sign to the next. In a data file, minimum `1`, maximum `100`. |
| `required float Distance { get; init; }` | Gets how far the signs are from the edge of the road. In a data file, minimum `0`, maximum `100`. |

## RoadsidePlan

[Source](../../src/Shvlchck.Roadsides/RoadsidePlan.cs) · [AI guide](../man/AI-Guide.md#things-beside-the-road)

`sealed record RoadsidePlan`

What stands beside a road, for data files. It has names for kinds of things, and the game decides how each kind looks. It is a part of a file of your game, like `RoadPlan`, and has no file of its own.

Create it with `new RoadsidePlan { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required int Seed { get; init; }` | Gets the number from which the random places come. In a data file, minimum `0`, maximum `1000000`. |
| `required float LeastSolidGap { get; init; }` | Gets how far things that stop a car stay away from the road. In a data file, minimum `0`, maximum `100`. |
| `required IReadOnlyDictionary<string, ThingKind> Kinds { get; init; }` | Gets the kinds of things, by their names. |
| `CornerSigns? CornerSigns { get; init; }` | Gets the signs in sharp corners, or null when there are none. Left out, there are none. |
| `IReadOnlyList<ThingRow>? Rows { get; init; }` | Gets the rows along the road. |
| `IReadOnlyList<ThingGroup>? Groups { get; init; }` | Gets the groups at random places. |
| `IReadOnlyList<SingleThing>? Things { get; init; }` | Gets the things at chosen places. |

## RoadsidePlanner

[Source](../../src/Shvlchck.Roadsides/RoadsidePlanner.cs) · [AI guide](../man/AI-Guide.md#things-beside-the-road)

`static class RoadsidePlanner`

Finds a place beside a road for everything in a plan. Nothing stands on the road, in a wall, in a building or in something else, and nothing hides the next part of the road from a driver. What has no room is left out. Only a single thing, whose place somebody chose, is a mistake then.

Call the methods on `RoadsidePlanner` directly.

| Member | What it does |
| --- | --- |
| `static IReadOnlyList<string> FindMistakes(RoadsidePlan plan, RoadPlan road, IReadOnlyCollection<string> surfaceNames)` | Finds the mistakes in a plan, such as a kind that does not exist. `plan` — The plan. `road` — The plan of the road. `surfaceNames` — The names of the surfaces that the game has. `ArgumentException` — Thrown when a number is outside of its range. **Returns** A sentence or two for each mistake, which say what to change. The list is empty when there is none. `ArgumentNullException` if `plan` is null. `ArgumentNullException` if `road` is null. `ArgumentNullException` if `surfaceNames` is null. |
| `static IReadOnlyList<StandingThing> Place(RoadsidePlan plan, RoadPlan road, Land land)` | Places everything. The same plan on the same road always gives exactly the same things. `plan` — The plan. `road` — The plan of the road. `land` — The land that was built from it. `ArgumentException` — Thrown when a number is outside of its range. `ShvlchckException` — Thrown when the plan has mistakes, or a single thing cannot stand where the plan wants it. The message names all of them. **Returns** The things: first the single ones, then the signs in corners, the rows and the groups. `ArgumentNullException` if `plan` is null. `ArgumentNullException` if `road` is null. `ArgumentNullException` if `land` is null. |
| `static IReadOnlyList<LandTriangle> CreateSolidParts(RoadsidePlan plan, IReadOnlyList<StandingThing> things)` | Makes the posts that stop a car, for the physics. Give them to it like the walls of the land. `plan` — The plan. `things` — The things that `Place` found. **Returns** The triangles of an upright post for each thing whose kind has a solid part. The list can be empty. `ArgumentNullException` if `plan` is null. `ArgumentNullException` if `things` is null. |

Given `RoadsidePlan plan, RoadPlan road, Land land`.

```csharp
var things = RoadsidePlanner.Place(plan, road, land);
var solids = RoadsidePlanner.CreateSolidParts(plan, things);
```

## RowSide

[Source](../../src/Shvlchck.Roadsides/RowSide.cs) · [AI guide](../man/AI-Guide.md#things-beside-the-road)

`enum RowSide`

Where a `ThingRow` stands, in the direction of driving.

Use `RowSide.Left` or another value below.

| Value | What it does |
| --- | --- |
| `Left = 0` | To the left of the road. |
| `Right = 1` | To the right of the road. |
| `Both = 2` | On both sides. |

## SingleThing

[Source](../../src/Shvlchck.Roadsides/SingleThing.cs) · [AI guide](../man/AI-Guide.md#things-beside-the-road)

`sealed record SingleThing`

One thing at a chosen place, for data files.

Create it with `new SingleThing { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Kind { get; init; }` | Gets the name of its kind. |
| `required float X { get; init; }` | Gets its place to the right. In a data file, minimum `-5000`, maximum `5000`. |
| `required float Z { get; init; }` | Gets its place to the near side. In a data file, minimum `-5000`, maximum `5000`. |
| `float? Degrees { get; init; }` | Gets how far it is turned to the left, seen from above, or null when its front is on the near side. Left out, its front is on the near side. In a data file, minimum `-360`, maximum `360`. |

## SolidPart

[Source](../../src/Shvlchck.Roadsides/SolidPart.cs) · [AI guide](../man/AI-Guide.md#things-beside-the-road)

`sealed record SolidPart`

An upright post in the middle of a thing, for data files. It stops a car, such as the trunk of a tree.

Create it with `new SolidPart { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float Width { get; init; }` | Gets how wide the post is. In a data file, minimum `0.05`, maximum `200`. |
| `required string Surface { get; init; }` | Gets the name of the surface that a car touches. |

## StandingThing

[Source](../../src/Shvlchck.Roadsides/StandingThing.cs) · [AI guide](../man/AI-Guide.md#things-beside-the-road)

`readonly record struct StandingThing`

A thing that has its place beside the road, for the picture and the physics.

Create it with `new StandingThing { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Kind { get; init; }` | Gets the name of its kind. |
| `required Vector3 Foot { get; init; }` | Gets where it stands on the ground. |
| `required Quaternion Rotation { get; init; }` | Gets how it is turned. Without a turn, its front is on the near side, toward positive Z. |
| `required float Size { get; init; }` | Gets how large it is, where 1 is the size that its kind has in the plan. |
| `required float Width { get; init; }` | Gets how wide it is, in meters. |
| `required float Height { get; init; }` | Gets how high it is, in meters. |
| `required float Depth { get; init; }` | Gets how deep it is from its front to its back, in meters. |
| `bool IsForLeftCorner { get; init; }` | Gets whether it is a sign of a corner that goes to the left. An arrow on it then has to point there. |

## ThingGroup

[Source](../../src/Shvlchck.Roadsides/ThingGroup.cs) · [AI guide](../man/AI-Guide.md#things-beside-the-road)

`sealed record ThingGroup`

Things at random places beside the road, for data files.

Create it with `new ThingGroup { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required IReadOnlyList<string> Kinds { get; init; }` | Gets the names of the kinds. Each thing is one of them by chance. |
| `required int Count { get; init; }` | Gets how many things to try. One that would hide the road or stand in something else is left out. In a data file, minimum `1`, maximum `20000`. |
| `required float Nearest { get; init; }` | Gets how near the road they begin. In a data file, minimum `0`, maximum `1000`. |
| `required float Farthest { get; init; }` | Gets how far from the road they end. In a data file, minimum `0`, maximum `1000`. |
| `int? Together { get; init; }` | Gets how many of them stand together, or null when each one stands alone. Left out, each one stands alone. In a data file, minimum `1`, maximum `200`. |
| `float? Spread { get; init; }` | Gets how far those that stand together are from their middle at most. In a data file, minimum `0`, maximum `300`. |

## ThingKind

[Source](../../src/Shvlchck.Roadsides/ThingKind.cs) · [AI guide](../man/AI-Guide.md#things-beside-the-road)

`sealed record ThingKind`

The size of a kind of thing beside the road, for data files. How it looks is up to the game.

Create it with `new ThingKind { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float Width { get; init; }` | Gets how wide it is, from one side to the other. In a data file, minimum `0.01`, maximum `200`. |
| `required float Height { get; init; }` | Gets how high it is. In a data file, minimum `0.01`, maximum `500`. |
| `float? Depth { get; init; }` | Gets how deep it is, or null when it is as deep as it is wide. Left out, it is as deep as it is wide. In a data file, minimum `0.01`, maximum `200`. |
| `float? SizeVariation { get; init; }` | Gets how different the sizes are, or null when all have the same size. Left out, all have the same size. In a data file, minimum `0`, maximum `0.9`. |
| `SolidPart? Solid { get; init; }` | Gets the part that stops a car, or null for a thing through which a car can drive. Left out, a car drives through it. |

## ThingRow

[Source](../../src/Shvlchck.Roadsides/ThingRow.cs) · [AI guide](../man/AI-Guide.md#things-beside-the-road)

`sealed record ThingRow`

Things along the road, all equally far apart, for data files.

Create it with `new ThingRow { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required IReadOnlyList<string> Kinds { get; init; }` | Gets the names of the kinds, which take turns. |
| `required RowSide Side { get; init; }` | Gets the side of the road. |
| `string? From { get; init; }` | Gets the name of the point of the road where the row begins, or null for a row along the whole road. Left out, the row goes along the whole road. |
| `string? To { get; init; }` | Gets the name of the point of the road where the row ends. |
| `required float Gap { get; init; }` | Gets how far it is from one thing to the next. In a data file, minimum `1`, maximum `1000`. |
| `required float Distance { get; init; }` | Gets how far the middle of each thing is from the edge of the road. In a data file, minimum `0`, maximum `300`. |

***

❰ [Back to the API reference](README.md)
