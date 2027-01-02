❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Graphics.Water</h1>

</div>

Draw water from the side or in a 3D world. Query the same surface for splashes and floating bodies. These types belong to [Graphics](Shvlchck.Graphics.md), which uses [Core](Shvlchck.Core.md) and [Platform](../../src/Shvlchck.Platform/).

| Type | What it does |
| --- | --- |
| [Jelly](#jelly) | A sprite that wobbles like jelly. |
| [JellyWobble](#jellywobble) | How something soft wobbles when it lands, is pushed or is hit. |
| [Ledge](#ledge) | A piece of level ground in a flat view, on which rain splashes and snow lies. |
| [PuddleArea](#puddlearea) | A flat and level piece of ground whose puddles mirror the world itself, for `Weather.MirrorArea`. |
| [River](#river) | A river that follows a line of points. |
| [RiverPlace](#riverplace) | A place in the middle of a `River`, such as to build its banks. |
| [RiverPoint](#riverpoint) | One of the points that a `River` goes through, from its beginning to its end. |
| [RiverRock](#riverrock) | A rock in a `River`. |
| [Sea](#sea) | A sea with waves that reaches the horizon on all sides. |
| [SeaWave](#seawave) | One of the waves that a sea is made of. |
| [SeaWaves](#seawaves) | The waves of a sea. |
| [SideWater](#sidewater) | Water in a flat view: seen from the side, such as a pond or a stream, or from slightly above. |
| [SideWaterLook](#sidewaterlook) | What a `SideWater` looks like. |
| [Slime](#slime) | Slime in a flat view: drops that flow into each other and apart again, with one edge around all of them. |
| [SlimeDrop](#slimedrop) | One drop of a `Slime`. |
| [Water](#water) | The surface of a lake, a puddle or a river. |
| [WaterLine](#waterline) | The surface of water that is seen from the side. |
| [WaterLook](#waterlook) | What water looks like. |
| [WaterPoint](#waterpoint) | What the surface of water is like at one place and moment, such as for something that floats there. |
| [WaterRings](#waterrings) | Rings that run over water, cross each other and come back from the shore. |

## Jelly

[Source](../../src/Shvlchck.Graphics/Jelly.cs) · [AI guide](../man/AI-Guide.md#water-weather-slime-and-jelly-in-2d)

A sprite that wobbles like jelly. Its foot stays where it is. Draw it with `Frame.Draw(in Jelly)` in place of the sprite. At rest, it looks exactly like the sprite. The pixels of a sprite whose texture is `TextureFilter.Pixelated` stay whole while it wobbles, and all of them stay in the rows of the sprite. The sprite cannot be turned. `Sprite` — The sprite. `Wobble` — How it moves.

Construct with `Jelly(Sprite Sprite, JellyWobble Wobble)`. The arguments are init-only properties and deconstruct in that order.

## JellyWobble

[Source](../../src/Shvlchck.Graphics/JellyWobble.cs) · [AI guide](../man/AI-Guide.md#water-weather-slime-and-jelly-in-2d)

How something soft wobbles when it lands, is pushed or is hit. Draw it with a `Jelly`. Call `Step` once in every step. It comes to rest by itself, and never gets flatter or longer than it can. It changes only the picture: how large the thing is in the game stays the same. Runs with the same steps are always the same.

Create with `new JellyWobble()`.

| Member | Behavior |
| --- | --- |
| `float SwingsPerSecond { get; set; } = 2.6f` | Gets or sets how often it swings in one second. `ArgumentOutOfRangeException` — Thrown when the value is not from 0.2 to 12. |
| `float HalfSeconds { get; set; } = 0.35f` | Gets or sets after how many seconds it swings only half as far. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float Softness { get; set; } = 1f` | Gets or sets how soft it is. 0 never moves, 1 is jelly, and more swings farther. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `float PicturesPerSecond { get; set; }` | Gets or sets how many pictures it shows in one second, or 0 to move all the time. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `float Stretch { get; }` | Gets how much higher it is than at rest, as a part of its height. Below 0, it is flatter and wider. |
| `float Lean { get; }` | Gets how far its top leans to the right, as a part of its height. |
| `float Bend { get; }` | Gets how far its middle bends to the right, as a part of its height. |
| `bool IsAtRest { get; }` | Gets whether it does not move now. |
| `void Land(float fallSpeed)` | Lets it land, so that it gets flat and wide and swings back. `fallSpeed` — How fast it fell, in units of the world in one second. `ArgumentOutOfRangeException` — Thrown when the speed is not an ordinary number of at least 0. |
| `void Jump(float jumpSpeed)` | Lets it jump, so that it gets long and thin. `jumpSpeed` — How fast it goes up, in units of the world in one second. `ArgumentOutOfRangeException` — Thrown when the speed is not an ordinary number of at least 0. |
| `void Push(float pushSpeed)` | Pushes it to a side, so that its top swings. `pushSpeed` — How fast, in units of the world in one second. Above 0, it goes to the right. `ArgumentException` — Thrown when the speed is not an ordinary number. |
| `void Hit(Vector2 hitVelocity)` | Lets something hit it in its middle, so that it bends there and shakes all over. `hitVelocity` — How fast the hit comes, to the right and up, in units of the world in one second. `ArgumentException` — Thrown when a part of the speed is not an ordinary number. |
| `void Step(float stepSeconds)` | Lets time go by. Call it once in every step. `stepSeconds` — The length of the step. `ArgumentOutOfRangeException` — Thrown when the time is not an ordinary number of at least 0. |
| `void Calm()` | Stops it at once. |
| `void ContinueFrom(JellyWobble other)` | Begins where another wobble is, such as when jelly turns to something harder while it wobbles. `other` — The other wobble. Passing null for `other` throws `ArgumentNullException`. |

## Ledge

[Source](../../src/Shvlchck.Graphics/Ledge.cs) · [AI guide](../man/AI-Guide.md#water-weather-slime-and-jelly-in-2d)

A piece of level ground in a flat view, on which rain splashes and snow lies. Give it to `FlatWeather.SetLedges`. `Left` — Where it begins, along X. `Right` — Where it ends. `Height` — How high its top is.

Construct with `Ledge(float Left, float Right, float Height)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `float Thickness { get; init; }` | Gets how far down it is solid, in units of the world. 0 is a thin board. Nothing falls in the ground. |
| `static IReadOnlyList<Ledge> FindInTiles(int columns, int rows, Func<int, int, bool> isSolid, float left = 0f, float bottom = 0f, float tileSize = 1f)` | Finds the tops of all solid tiles. Tiles beside each other become one ledge. `columns` — How many tiles the level has from left to right. `rows` — How many it has from its lowest row to its highest. `isSolid` — Says for a column and a row whether the tile there is solid. Row 0 is the lowest. `left` — Where the first column begins, along X. `bottom` — How high the lowest row begins. `tileSize` — How wide and high a tile is. Returns the ledges, from the lowest row to the highest. `ArgumentException` — Thrown when a number is below 0 or not an ordinary one. Passing null for `isSolid` throws `ArgumentNullException`. |

## PuddleArea

[Source](../../src/Shvlchck.Graphics/PuddleArea.cs) · [AI guide](../man/AI-Guide.md#water-that-mirrors-the-world)

A flat and level piece of ground whose puddles mirror the world itself, for `Weather.MirrorArea`. `From` — Its smallest X and Z. `To` — Its largest X and Z. `Height` — Its Y, which has to be the same everywhere.

Construct with `PuddleArea(Vector2 From, Vector2 To, float Height)`. The arguments are init-only properties and deconstruct in that order.

## River

[Source](../../src/Shvlchck.Graphics/River.cs) · [AI guide](../man/AI-Guide.md#waves-rivers-and-things-that-float)

A river that follows a line of points. It says where the water is and how it flows, and makes the mesh to draw it. The water is faster in the middle and in narrow places, and goes around rocks. Draw it with a `Water` that has the mesh from `CreateSurface` and this river as its `Water.River`. It does not make the banks or the painted water of a waterfall. Only `Speed` can change after a river is made.

| Member | Behavior |
| --- | --- |
| `River(ReadOnlySpan<RiverPoint> points, ReadOnlySpan<RiverRock> rocks = default)` | `points` — At least two points. The river is a smooth line through them. `rocks` — The rocks in it. `ArgumentException` — Thrown when there are too few points, when one of the numbers is not possible, or when the water would have to flow upward. |
| `float Length { get; }` | Gets how long the river is, along its middle. |
| `float Speed { get; set; } = 1f` | Gets or sets how fast the water is where the river has its usual width, in units each second. A quiet river has about 0.5 and rapids 3, when a unit is a meter. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `MeshData CreateSurface(float cellSize = 0.25f)` | Makes the mesh of the surface, with how the water flows in it. `cellSize` — How wide its triangles are at most. Rocks need some that are smaller than they are. Returns the shape. Its places are places in the world, so draw it without a `Water.Position`. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. `ArgumentException` — Thrown when the mesh would have millions of corners. |
| `WaterPoint? FindPoint(Vector2 place)` | Finds how high the water is at a place, which way it leans, and how fast it flows there. `place` — The X and Z of the place in the world. Returns the water, or null when the place is not in the river. Inside of a rock there is water, but it stands still. |
| `bool IsWater(Vector2 place)` | Whether there is water at an X and Z, and no rock. `place` — The X and Z of the place in the world. |
| `RiverPlace GetPlace(float distance)` | Gives a place in the middle of the river, such as to build its banks. `distance` — How far it is from the beginning, from 0 to `Length`. At a waterfall, it is the place above it. Returns the place. `ArgumentOutOfRangeException` — Thrown when the value is outside of the river. |

## RiverPlace

[Source](../../src/Shvlchck.Graphics/RiverPoint.cs) · [AI guide](../man/AI-Guide.md#waves-rivers-and-things-that-float)

A place in the middle of a `River`, such as to build its banks. `Position` — Where it is. The Y is the height of the water. `Direction` — The X and Z of the way of the river there. It has a length of 1. `Width` — How wide the river is there.

Construct with `RiverPlace(Vector3 Position, Vector2 Direction, float Width)`. The arguments are init-only properties and deconstruct in that order.

## RiverPoint

[Source](../../src/Shvlchck.Graphics/RiverPoint.cs) · [AI guide](../man/AI-Guide.md#waves-rivers-and-things-that-float)

One of the points that a `River` goes through, from its beginning to its end. `Position` — Where the middle of the river is. The Y is the height of the water. `Width` — How wide the river is here. The water is faster where it is narrow.

Construct with `RiverPoint(Vector3 Position, float Width)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `float Fall { get; init; }` | Gets how far the water falls here, straight down. It goes on that much lower. Without a waterfall, this is 0. |

## RiverRock

[Source](../../src/Shvlchck.Graphics/RiverPoint.cs) · [AI guide](../man/AI-Guide.md#waves-rivers-and-things-that-float)

A rock in a `River`. The water goes around it and leaves foam behind it. The game draws the rock itself. `Place` — The X and Z of its middle. `Radius` — How wide it is at the height of the water, from its middle to its edge.

Construct with `RiverRock(Vector2 Place, float Radius)`. The arguments are init-only properties and deconstruct in that order.

## Sea

[Source](../../src/Shvlchck.Graphics/Sea.cs) · [AI guide](../man/AI-Guide.md#waves-rivers-and-things-that-float)

A sea with waves that reaches the horizon on all sides. Draw it with `Frame.Draw(in Sea)`. It mirrors the sky, the sun and the light of lamps, but no things. Large waves would tear their pictures to pieces anyway. What is below the water is seen through it, and it covers what is behind a wave. It needs a perspective camera. `Waves` — The waves. `SeaWaves.FindPoint` says how high the water is. `Look` — What the water looks like. Its ripples are on the waves.

Construct with `Sea(SeaWaves Waves, WaterLook Look)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `float Height { get; init; }` | Gets the Y of the sea when it is calm. Waves reach as far above it as below it. |
| `float Seconds { get; init; }` | Gets how much time went by, in seconds. The waves and ripples move with it. |
| `WaterRings? Rings { get; init; }` | Gets the rings on the water, or null for none. |
| `Wind? Wind { get; init; }` | Gets the wind, or null when the `Look` alone decides. The ripples run with it, and its gusts take the place of the `WaterLook.Gusts`. They are as strong as the look says in a wind of 8 units each second, and the water is flat without wind. Turn the wind slowly, because ripples that are far from the middle of the world move sideways then. The large waves stay as they are. |
| `int Layer { get; init; }` | Gets the draw layer. The water shows what is on its layer and on those below. |

## SeaWave

[Source](../../src/Shvlchck.Graphics/SeaWave.cs) · [AI guide](../man/AI-Guide.md#waves-rivers-and-things-that-float)

One of the waves that a sea is made of. Give several to `SeaWaves`. `Length` — How far it is from one crest to the next, in units of the world. Long waves run faster than short ones. `Height` — How far it is from its lowest place up to its crest. It can be at most a seventh of the length. `Degrees` — Where it runs to, seen from above. 0 is right, 90 away from the viewer, 180 left and 270 toward the viewer. `Steepness` — How sharp its crest is. 0 is as round as its valley, and at 1 it would be an edge. All waves of a sea together can have at most `SeaWaves.MostSteepness`, because the water would go through itself otherwise.

Construct with `SeaWave(float Length, float Height, float Degrees, float Steepness)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `float Start { get; init; }` | Gets where the wave is at the beginning, as a part of its length from 0 to 1. |

## SeaWaves

[Source](../../src/Shvlchck.Graphics/SeaWaves.cs) · [AI guide](../man/AI-Guide.md#waves-rivers-and-things-that-float)

The waves of a sea. They say how high the water is at each place and moment, and `Sea` draws the same. Water in a wave goes around in circles, so crests are sharper than valleys. The numbers never change, and nothing here makes garbage.

| Member | Behavior |
| --- | --- |
| `const int MostWaves = 16` | The most waves that a sea can have. |
| `const float MostSteepness = 0.95f` | The most steepness that all waves can have together. With 1, a crest could be an edge, and beyond that the water would go through itself. |
| `const float HighestForLength = 1f / 7f` | The highest that a wave can be, as a part of its length. Real waves break before that. |
| `SeaWaves(ReadOnlySpan<SeaWave> waves)` | `waves` — One to `MostWaves` waves. Lengths that do not go into each other never repeat. `ArgumentException` — Thrown when there are none or too many, when one of their numbers is not possible, when a wave is too high for its length, or when they are too steep together. |
| `IReadOnlyList<SeaWave> Waves { get; }` | Gets the waves. |
| `float Highest { get; }` | Gets how far above a calm sea the water can ever reach. It can be as far below it. |
| `static SeaWaves CreateWind(float length, float height, float steepness = 0.6f, float degrees = 0f, float spreadDegrees = 60f)` | Makes the waves that wind makes: some long ones that come in groups, and shorter ones between them that run aside. `length` — How long the largest waves are, in units of the world. Waves on a real sea have 20 to 100 meters. `height` — How far it is from the lowest to the highest place of large waves. A few are higher. It can be at most a seventh of the length. `steepness` — How sharp the crests are, from 0 for round ones to 1 for a storm. `degrees` — Where the wind blows to, seen from above. 0 is right, 90 away from the viewer, 180 left and 270 toward the viewer. `spreadDegrees` — How far apart the ways of the waves are. 0 is a row of waves, and 90 a sea with waves from many sides. Returns the waves. The same numbers always give the same waves. `ArgumentException` — Thrown when one of the numbers is not possible. |
| `WaterPoint FindPoint(Vector2 place, float seconds)` | Finds how high the water is at a place, which way it leans, and how it moves. `place` — The X and Z of the place in the world. `seconds` — How much time went by, as `Sea.Seconds` says it. Returns the water there. Its height counts from the calm sea. |

## SideWater

[Source](../../src/Shvlchck.Graphics/SideWater.cs) · [AI guide](../man/AI-Guide.md#water-weather-slime-and-jelly-in-2d)

Water in a flat view: seen from the side, such as a pond or a stream, or from slightly above. It mirrors what is above it, bends and colors what is in it, and covers the whole picture when the camera is below its surface. Draw it with `Frame.Draw(in SideWater)`. It changes everything on its draw layer and on those below, so draw what stands in front of it on a layer above. It needs a flat camera, so call `Frame.UseCamera` before. `Line` — The surface, with its waves and splashes. `Look` — What the water looks like.

Construct with `SideWater(WaterLine Line, SideWaterLook Look)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `float Bottom { get; init; } = -1000f` | Gets how far down the water goes, in units of the world. |
| `int Layer { get; init; }` | Gets the draw layer. It is drawn after everything else on its layer. |

## SideWaterLook

[Source](../../src/Shvlchck.Graphics/SideWater.cs) · [AI guide](../man/AI-Guide.md#water-weather-slime-and-jelly-in-2d)

What a `SideWater` looks like. The usual values are a clear pond.

Use `new SideWaterLook { … }` and set the properties you need.

| Member | Behavior |
| --- | --- |
| `Color DeepColor { get; init; } = new(0.07f, 0.27f, 0.36f)` | Gets the color of deep water. |
| `Color LineColor { get; init; } = new(0.72f, 0.92f, 0.96f)` | Gets the color of the thin line at the surface, and of the light that comes from above. |
| `Color FoamColor { get; init; } = new(0.94f, 0.98f, 1f)` | Gets the color of foam. |
| `float ClearDistance { get; init; } = 2.5f` | Gets how deep one sees until half of the colors are gone, in units of the world. |
| `float Tint { get; init; } = 0.3f` | Gets how much of the color of the water is there right below its surface, from 0 to 1. |
| `float LineWidth { get; init; } = 0.06f` | Gets how wide the line at the surface is, in units of the world. 0 is none. |
| `float Mirror { get; init; } = 0.55f` | Gets how much of the world above the water mirrors, from 0 to 1. |
| `float MirrorReach { get; init; } = 2f` | Gets how far down the mirror picture goes until it is gone, in units of the world. Below `SurfaceDepth`, it only begins to go. |
| `float SurfaceDepth { get; init; }` | Gets how high the part of the picture is that shows the surface from above, in units of the world. 0 is a view straight from the side. With more, one looks down on the water a little, and only below that part begins what is under it. |
| `float RippleStrength { get; init; } = 0.25f` | Gets how much ripples bend the mirror picture, from 0 to 1. |
| `float RippleSize { get; init; } = 0.8f` | Gets how large ripples are, in units of the world. |
| `float RippleSpeed { get; init; } = 1f` | Gets how fast ripples change. 1 is a light wind. |
| `float FlowSpeed { get; init; }` | Gets how fast the water flows to the right, in units of the world in one second. Below 0, it flows to the left. |
| `float Bending { get; init; } = 0.3f` | Gets how much everything in the water bends slowly, from 0 to 1. |
| `float Beams { get; init; }` | Gets how strong the beams of light from above are, from 0 to 1. |
| `float LightPatterns { get; init; }` | Gets how strong the moving net of light in the water is, from 0 to 1. |
| `float Foam { get; init; } = 0.6f` | Gets how much foam a splash and a fast stream make, from 0 to 1. |
| `PaintingLook Look { get; init; }` | Gets how it is drawn: smoothly, with hard edges and few colors, or in the pixels of the art. The outline makes no difference. |

## Slime

[Source](../../src/Shvlchck.Graphics/Slime.cs) · [AI guide](../man/AI-Guide.md#water-weather-slime-and-jelly-in-2d)

Slime in a flat view: drops that flow into each other and apart again, with one edge around all of them. Draw it with `Frame.Draw(in Slime, ReadOnlySpan<SlimeDrop>)`. The game says in every picture where the drops are. `EffectSlime` of Shvlchck.Effects moves them. `Color` — Its color. Its alpha says how much it hides what is behind it.

Construct with `Slime(Color Color)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `const int MostDrops = 48` | The most drops that one slime can have. |
| `Color EdgeColor { get; init; } = new(0.05f, 0.2f, 0.06f)` | Gets the color of its edge. |
| `Color ShineColor { get; init; } = new(0.92f, 1f, 0.85f)` | Gets the color where light hits it, and where it is hot. |
| `float EdgeWidth { get; init; } = 0.06f` | Gets how wide its edge is, in units of the world. 0 is none. |
| `float Shine { get; init; } = 0.8f` | Gets how strong the light on it is, from 0 for dull to 1 for wet. |
| `float Heat { get; init; }` | Gets how much of it is hot and gives light by itself, from 0 to 1. Slime of lava has a dark crust with hot places between it. |
| `float Brightness { get; init; } = 1f` | Gets how bright its own light is. More than 1 counts only in a picture with `BrightLight`. |
| `float Halo { get; init; }` | Gets how strong the soft light around its hot places is, from 0 to 1. It needs `WorldEffects` or `BrightLight`. |
| `float? GroundHeight { get; init; }` | Gets how high the ground is on which it lies, or null for none. Nothing of it is seen below. |
| `float? CeilingHeight { get; init; }` | Gets how high the ceiling is from which it hangs, or null for none. Nothing of it is seen above. |
| `float Seconds { get; init; }` | Gets how much time went by, in seconds. Its hot places move with it. |
| `PaintingLook Look { get; init; }` | Gets how it is drawn. The outline makes no difference, because it has `EdgeWidth`. |
| `float Depth { get; init; }` | Gets how near it is, as the Z of a `Sprite`. |
| `int Layer { get; init; }` | Gets the draw layer. |

## SlimeDrop

[Source](../../src/Shvlchck.Graphics/Slime.cs) · [AI guide](../man/AI-Guide.md#water-weather-slime-and-jelly-in-2d)

One drop of a `Slime`. Two drops flow together when they are closer than about three times their radius. `Place` — Its middle, in units of the world. `Radius` — How large it is when it is alone.

Construct with `SlimeDrop(Vector2 Place, float Radius)`. The arguments are init-only properties and deconstruct in that order.

## Water

[Source](../../src/Shvlchck.Graphics/Water.cs) · [AI guide](../man/AI-Guide.md#water-that-mirrors-the-world)

The surface of a lake, a puddle or a river. Draw it with `Frame.Draw(in Water)`. For waves, see `Sea`. It mirrors the world and shows the ground below it. The world is drawn a second time for the mirror, but only once for all waters at the same height. When there are others at another height, they mirror only the sky. It needs a perspective camera. `Mesh` — The outline of the water. All of its corners must have the same Y, but not when it has a `River`. Its colors make no difference. `Look` — What the water looks like.

Construct with `Water(Mesh Mesh, WaterLook Look)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `Vector3 Position { get; init; }` | Gets where the center of the mesh is. X points right, Y points up and Z points toward the viewer. |
| `float Seconds { get; init; }` | Gets how much time went by, in seconds. The ripples move with it. |
| `WaterRings? Rings { get; init; }` | Gets the rings on the water, or null for none. |
| `River? River { get; init; }` | Gets the river whose `River.CreateSurface` made the mesh, or null for still water. The ripples and foam flow along it. |
| `Wind? Wind { get; init; }` | Gets the wind, or null when the `Look` alone decides. The ripples run with it, and its gusts take the place of the `WaterLook.Gusts`. They are as strong as the look says in a wind of 8 units each second, and the water is flat without wind. Turn the wind slowly, because ripples that are far from the middle of the world move sideways then. |
| `int Layer { get; init; }` | Gets the draw layer. The water shows what is on its layer and on those below. |

## WaterLine

[Source](../../src/Shvlchck.Graphics/WaterLine.cs) · [AI guide](../man/AI-Guide.md#water-weather-slime-and-jelly-in-2d)

The surface of water that is seen from the side. It moves like a row of springs: a jump makes a splash and waves that run away. Call `Step` once in every step, and draw it with a `SideWater`. Waves bounce off both ends and come to rest. Runs with the same steps are always the same. Several pictures can show the same line.

| Member | Behavior |
| --- | --- |
| `const int MostSprings = 8192` | The most springs that one line can have. |
| `const int MostDrops = 160` | The most drops of splashes that can fly at once. After that, no more are thrown. |
| `WaterLine(float left, float right, float height, float spacing = 0.125f)` | Makes a line at rest. `left` — Where the water begins, in units of the world. `right` — Where it ends. `height` — How high its surface is at rest. `spacing` — How far it is from one spring to the next. In pixel art with 16 pixels in a unit, 0.125 is two of them. `ArgumentException` — Thrown when a number is not an ordinary one, when the water has no width, or when it would need more than `MostSprings` springs. |
| `float Left { get; }` | Gets where the water begins. |
| `float Right { get; }` | Gets where the water ends. |
| `float Spacing { get; }` | Gets how far it is from one spring to the next. |
| `float Height { get; set; }` | Gets or sets how high the surface is at rest. A game can let water rise with it. `ArgumentException` — Thrown when the value is not an ordinary number. |
| `float RunSpeed { get; set; } = 5f` | Gets or sets how fast waves run, in units of the world in one second. `ArgumentOutOfRangeException` — Thrown when the value is not from 0.1 to 40. |
| `float HalfSeconds { get; set; } = 0.9f` | Gets or sets after how many seconds a wave is half as high. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float HighestWave { get; set; } = 0.9f` | Gets or sets how high above its rest a push can lift the water at most, in units of the world. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float WaveHeight { get; set; }` | Gets or sets how high the waves are that always run over the water, from their lowest point to their highest. 0 is still water. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `float WaveLength { get; set; } = 5f` | Gets or sets how far it is from one of those waves to the next. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float WaveSpeed { get; set; } = 1.6f` | Gets or sets how fast those waves run to the right, in units of the world in one second. Below 0, they run to the left. `ArgumentException` — Thrown when the value is not an ordinary number. |
| `float Gravity { get; set; } = 25f` | Gets or sets how fast things fall in the game, in units of the world for each second and second. The drops of a splash fall as fast. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float SplashHeight { get; set; } = 1f` | Gets or sets how high a splash goes, as a part of how high the fall was. 1 is as high, and 0 throws no drops. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `float HighestSplash { get; set; } = 6f` | Gets or sets how high a splash goes at most, in units of the world. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float PicturesPerSecond { get; set; }` | Gets or sets how many pictures the water shows in one second, or 0 to move all the time. The waves themselves stay the same. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `bool IsAtRest { get; }` | Gets whether no push moves the water any more and no drop flies. |
| `int DropCount { get; }` | Gets how many drops of splashes fly now. |
| `void Step(float stepSeconds)` | Lets time go by. Call it once in every step. `stepSeconds` — The length of the step. `ArgumentOutOfRangeException` — Thrown when the time is not an ordinary number of at least 0. |
| `void Splash(float place, float width, float fallSpeed)` | Lets something fall into the water: it makes waves, and throws drops as high as it fell. `place` — Where it falls in, along X. `width` — How wide it is. `fallSpeed` — How fast it falls, in units of the world in one second. Beside the water, nothing happens. Something that comes out of the water can splash too. `ArgumentException` — Thrown when a number is not an ordinary one, or below 0 where that is not possible. |
| `void Push(float place, float width, float speed)` | Pushes the water up or down at one place, such as where somebody wades or a stone comes up. It throws no drops. `place` — The middle of the push, along X. `width` — How wide it is. `speed` — How fast the water begins to move, in units of the world in one second. Above 0, it goes up. `ArgumentException` — Thrown when a number is not an ordinary one, or the width is not above 0. |
| `float FindHeight(float place)` | Finds how high the water is at a place now, with all of its waves. Beside the water, it is as high as at its end. `place` — The place, along X. Returns the height in the world. `ArgumentException` — Thrown when the place is not an ordinary number. |
| `void Calm()` | Makes the water still at once, without waves from pushes and without drops. |
| `void ContinueFrom(WaterLine other)` | Begins where another water is: with its waves, its foam and its drops. The look of a pond can change with it without a jump. `other` — The other water. It must have the same ends and springs. `ArgumentException` — Thrown when the other water has other ends or another number of springs. Passing null for `other` throws `ArgumentNullException`. |

## WaterLook

[Source](../../src/Shvlchck.Graphics/WaterLook.cs) · [AI guide](../man/AI-Guide.md#water-that-mirrors-the-world)

What water looks like. Give it to `Water`. A new one is a clear lake on a day with little wind. Every number can change at any time. The frame copies them when it draws the water.

Create with `new WaterLook()`.

| Member | Behavior |
| --- | --- |
| `Color DeepColor { get; set; } = new(0.03f, 0.2f, 0.24f)` | Gets or sets the color of water that is so deep that nobody sees its ground. The alpha makes no difference. It also says which light the water takes away first. In blue and green water, red goes first, and in brown water blue does. |
| `float ClearDistance { get; set; } = 1.5f` | Gets or sets the way through the water on which half of the light gets lost, in units of the world. A clear lake has 2 or more, and a muddy pond 0.1. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float Mirror { get; set; } = 1f` | Gets or sets how strongly the water mirrors, from 0 for not at all to 1 as real water does. With 0, the world is not drawn a second time for the mirror. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float MirrorSize { get; set; } = 0.5f` | Gets or sets how wide and high the picture in the mirror is, as a part of the whole picture, from 0.1 to 1. With 0.5 it has a quarter of the pixels, which ripples hide. Very calm water needs more. When several waters share a mirror, the first one that is drawn decides. `ArgumentException` — Thrown when the value is not a number from 0.1 to 1. |
| `float RippleStrength { get; set; } = 0.3f` | Gets or sets how steep the ripples are, from 0 for water like glass to 1 for a windy day. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float RippleSize { get; set; } = 1.2f` | Gets or sets how long the largest ripples are, in units of the world. There are smaller ones on them. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float RippleSpeed { get; set; } = 0.7f` | Gets or sets how fast the ripples run. 1 is as fast as real ones in a world where a unit is a meter, and 0 stops them. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `float Gusts { get; set; } = 0.6f` | Gets or sets how much the wind comes in gusts, from 0 for the same ripples everywhere to 1 for places that are quite smooth. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float GustSize { get; set; } = 9f` | Gets or sets how wide a gust is, in units of the world. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float Bending { get; set; } = 1f` | Gets or sets how much ripples and rings bend what is seen through the water, from 0 for not at all to 1 as real water does. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float Glitter { get; set; } = 1f` | Gets or sets how strongly the sun and the lamps glitter on the water. 0 is not at all, and 1 as on real water. Without `Frame.UseBrightLight`, nothing gets brighter than white. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `float ShoreDepth { get; set; } = 0.08f` | Gets or sets how deep the water is where its edge has faded in, in units of the world. 0 gives the shore a hard line. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `float LightPatterns { get; set; }` | Gets or sets how strong the net of light is that the sun makes on the ground through the ripples and rings. 0 is none, and 1 as in a real pool. It gets weaker with the depth and is not in the shade. With 0, still water costs nothing more. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float Foam { get; set; } = 1f` | Gets or sets how much foam a sea and a river have. 0 is none, and 1 is usual. Still water has none. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `Color FoamColor { get; set; } = new(0.95f, 0.97f, 0.98f)` | Gets or sets the color of foam. The alpha makes no difference. |
| `Color CrestColor { get; set; } = new(0.1f, 0.5f, 0.45f)` | Gets or sets the color of the light that comes through the crests of a sea. Black is none. The alpha makes no difference. |

## WaterPoint

[Source](../../src/Shvlchck.Graphics/WaterPoint.cs) · [AI guide](../man/AI-Guide.md#waves-rivers-and-things-that-float)

What the surface of water is like at one place and moment, such as for something that floats there. `Height` — The Y of the surface. `Slope` — How much it rises along X and along Z. 0 is level, and 1 rises one unit on each unit. `Velocity` — How fast the water itself moves, in units each second.

Construct with `WaterPoint(float Height, Vector2 Slope, Vector3 Velocity)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `Vector3 Normal { get; }` | Gets which way the surface faces. It has a length of 1. |

## WaterRings

[Source](../../src/Shvlchck.Graphics/WaterRings.cs) · [AI guide](../man/AI-Guide.md#water-that-mirrors-the-world)

Rings that run over water, cross each other and come back from the shore. Give them to `Water.Rings`. They are waves on a grid of heights that lies flat in the world. Call `Step` in every step of the game and `Touch` when something hits the water. They are the same in each run and make no garbage. Calm water costs nothing.

| Member | Behavior |
| --- | --- |
| `const int MostCells = 512` | The most cells along one side. |
| `WaterRings(Vector2 corner, Vector2 size, float cellSize, Func<Vector2, bool> isWater)` | `corner` — The corner of the grid with the smallest X and Z, as X and Z of the world. `size` — How far the grid reaches along X and along Z, in units of the world. `cellSize` — How large a cell is. Rings are smooth when they are at least six cells wide. `isWater` — Says for the X and Z of a place whether there is water. Rings come back from everything else. It is asked once for each cell. `ArgumentOutOfRangeException` — Thrown when a size is not above 0. `ArgumentException` — Thrown when the grid would have more than `MostCells` cells along one side. Passing null for `isWater` throws `ArgumentNullException`. |
| `float Speed { get; set; } = 1.5f` | Gets or sets how fast the rings run, in units of the world for each second. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float HalfSeconds { get; set; } = 1.2f` | Gets or sets after how many seconds rings are half as high. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `bool IsCalm { get; } = true` | Gets whether there are no rings. |
| `void Touch(Vector2 place, float radius, float depth)` | Lets something hit the water, which starts a ring. Where there is no water, nothing happens. Something that swims makes a wake when it touches the water a little in every step. The number of touches makes no difference to how long a step takes, but a wide one takes longer than a small one. `place` — The X and Z of the place in the world. `radius` — How wide the thing is, from its middle to its edge. `depth` — How far it pushes the water down in its middle, in units of the world. Below 0, it lifts the water. `ArgumentException` — Thrown when one of the numbers is not possible. |
| `void Step(float stepSeconds)` | Moves the rings on. Call it once in every step. `stepSeconds` — The length of the step. A shorter one is slow motion, and with 0 they stand still. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number from 0 up. |
| `void Clear()` | Makes the water calm at once. |
| `float GetHeight(Vector2 place)` | Gets how high the rings lift the water at a place, in units of the world, for something that swims. `place` — The X and Z of the place in the world. Returns the height above the calm water. It is 0 where there is no water. |

***

❰ [Back to the API reference](README.md)
