❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Graphics.Weather</h1>

</div>

Set the time of day, move clouds and apply wind or precipitation. Keep the simulation in step with the game and pass its state to the frame when drawing. These types belong to [Graphics](Shvlchck.Graphics.md), which uses [Core](Shvlchck.Core.md) and [Platform](../../src/Shvlchck.Platform/).

| Type | What it does |
| --- | --- |
| [FallingKind](#fallingkind) | What falls from the sky in a `Weather`. |
| [Flag](#flag) | A flag on a pole. |
| [FlatWeather](#flatweather) | Lets a `Weather` be seen in a flat view: rain, hail, snow, ash and fog in several depths, which land on what a game names. |
| [FogBank](#fogbank) | Fog in a flat view, such as over the ground of a level. |
| [Grass](#grass) | Grass on a piece of ground, blade by blade. |
| [GrassField](#grassfield) | The places of all blades of a meadow. |
| [GrassLook](#grasslook) | What `Grass` looks like. |
| [GrassPlan](#grassplan) | Says how to put blades of grass on the ground. |
| [GrassPush](#grasspush) | Something that goes through `Grass` and pushes the blades aside, such as a ball or a foot. |
| [GroundFog](#groundfog) | Fog that lies on the ground and in hollows, and gets thinner with the height. |
| [GroundMark](#groundmark) | What a `GroundMemory` knows about one place. |
| [GroundMarks](#groundmarks) | Whether a mesh shows the marks of a `GroundMemory`. |
| [GroundMemory](#groundmemory) | Remembers what went over the ground around a place: footprints, wheel tracks, grass that was trodden down, and fog that somebody walked through. |
| [GroundPress](#groundpress) | A shape that something presses into the ground. |
| [SkyClouds](#skyclouds) | Clouds that are painted on a `Sky` and move with `Sky.Seconds` or a `Wind`. |
| [SkyFlash](#skyflash) | Lightning that lights the clouds of a `Sky` from inside for a moment. |
| [SkyMoon](#skymoon) | A moon that is painted on a `Sky`, with its dark spots and its phase. |
| [SkyNorthernLights](#skynorthernlights) | Curtains of light that wave slowly over a night `Sky`. |
| [SkyRainbow](#skyrainbow) | A rainbow on a `Sky`. |
| [SkyShootingStars](#skyshootingstars) | Shooting stars that cross a `Sky` now and then. |
| [SkyStars](#skystars) | Stars on a `Sky`, always the same ones. |
| [SkySun](#skysun) | A sun that is painted on a `Sky`, with a glow around it. |
| [Sunbeams](#sunbeams) | Beams of light in the air, which are seen where something throws a shadow, such as below trees or behind a window. |
| [Sway](#sway) | How far something bends in the wind that stands on the ground, such as a tree. |
| [TimeOfDay](#timeofday) | Gives the sky, the light, the haze and the mood for each time of a day, without a jump anywhere. |
| [Weather](#weather) | Rain, hail, snow or ash that falls around the camera, and how wet and how white the world is. |
| [Wind](#wind) | One wind for a whole world, with gusts that travel over the land. |

## FallingKind

[Source](../../src/Shvlchck.Graphics/FallingKind.cs) · [AI guide](../man/AI-Guide.md#rain-snow-and-thunderstorms)

What falls from the sky in a `Weather`.

| Value | Behavior |
| --- | --- |
| `Rain` | Fast streaks that splash where they land. They make the world wet. |
| `Hail` | Small balls of ice that bounce once. They leave a little white on the ground. |
| `Snow` | Slow flakes that sway. They make the world white. |
| `Ash` | Dark flakes that turn while they fall. Some of them glow with `Weather.Glow`, and they cover the ground as snow does. |

## Flag

[Source](../../src/Shvlchck.Graphics/Flag.cs) · [AI guide](../man/AI-Guide.md#wind-grass-trees-and-flags)

A flag on a pole. It hangs down without wind, and waves faster and flatter in a strong one. Draw it with `Frame.Draw(in Flag)`. A formula gives its shape, and nothing is simulated. So it hits nothing, does not wrap around its pole, and turns with the wind at once. The cloth never gets longer. It has no pole of its own. `Texture` — The picture on it. Its left side is at the pole. It is always solid. `Position` — Where the upper corner at the pole is. `Size` — How long it is away from the pole, and then how high, in units.

Construct with `Flag(Texture Texture, Vector3 Position, Vector2 Size)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `Wind? Wind { get; init; }` | Gets the wind, or null for none. The one at the `Position` counts, so a gust lifts the flag when it arrives. |
| `float Weight { get; init; } = 1f` | Gets how heavy the cloth is. 1 is ordinary, and 2 needs twice as fast a wind to rise. |
| `Color Tint { get; init; } = Color.White` | Gets the color that it is multiplied by. White changes nothing. The alpha makes no difference. |
| `float LightFromBehind { get; init; } = 0.35f` | Gets how much light comes through from behind, from 0 for thick cloth to 1. |
| `bool IsLit { get; init; } = true` | Gets whether a light changes it. Without `Frame.UseLight` it makes no difference. |
| `bool ThrowsShadow { get; init; } = true` | Gets whether it throws a shadow. |
| `int Layer { get; init; }` | Gets the draw layer. A higher layer always covers a lower one, whatever their positions are. |

Example from the AI guide

*Not compiled.*

```csharp
frame.Draw(new Flag(white!, new Vector3(-2f, 3f, 0f), new Vector2(1.5f, 1f)) { Wind = wind.Wind });
```

## FlatWeather

[Source](../../src/Shvlchck.Graphics/FlatWeather.cs) · [AI guide](../man/AI-Guide.md#water-weather-slime-and-jelly-in-2d)

Lets a `Weather` be seen in a flat view: rain, hail, snow, ash and fog in several depths, which land on what a game names. Call `Step` once in every step, right after `Weather.Step`, and `Draw` in every picture. What is far away moves less with the camera, and what is near moves more. Runs with the same steps are always the same. `weather` — What falls, how much, in which wind, and how white the world is.

Construct with `FlatWeather(Weather weather)`. A null weather object throws `ArgumentNullException`.

| Member | Behavior |
| --- | --- |
| `const int MostDrops = 3200` | The most drops or flakes at once, in all depths together. |
| `const int MostLedges = 512` | The most ledges that one weather can know. Give only those near the camera when a level has more. |
| `Weather Weather { get; }` | Gets the weather. |
| `PaintingLook Look { get; set; }` | Gets or sets how everything is drawn: smoothly, with hard edges, or in the pixels of the art. With hard edges, there are fewer and larger drops and flakes, as somebody would draw them. `ArgumentException` — Thrown when one of its numbers is not possible. |
| `float PicturesPerSecond { get; set; }` | Gets or sets how many pictures it shows in one second, or 0 to move all the time. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `int FarLayer { get; set; } = -1` | Gets or sets the draw layer of what is far away. |
| `int Layer { get; set; } = 1` | Gets or sets the draw layer of what falls where the game is, and of the snow on ledges. |
| `int NearLayer { get; set; } = 2` | Gets or sets the draw layer of what falls near the viewer. |
| `float Fog { get; set; }` | Gets or sets how much fog there is, from 0 for none to 1. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `Color FogColor { get; set; } = new(0.8f, 0.85f, 0.9f)` | Gets or sets the color of the fog. |
| `float? FogGround { get; set; }` | Gets or sets where the fog lies, along Y, or null for fog in all of the view. `ArgumentException` — Thrown when the value is not an ordinary number. |
| `float FogHeight { get; set; } = 2.5f` | Gets or sets how high the fog reaches above `FogGround`. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float FogLumpSize { get; set; } = 3f` | Gets or sets how large the lumps of the fog are. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float SnowDepth { get; set; } = 0.25f` | Gets or sets how high snow lies on ledges when the world is as white as it can be, in units of the world. 0 lets none lie. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `ReadOnlySpan<Ledge> OpenLedges { get; }` | Gets the parts of the ledges on which snow can lie, because no other ledge is above them. |
| `long LandedCount { get; }` | Gets how many drops or flakes have landed on ledges and water so far. |
| `Vector2? LastLanding { get; }` | Gets where the last drop or flake landed, or null before the first one. |
| `void SetLedges(ReadOnlySpan<Ledge> newLedges)` | Says what is ground. It replaces the ledges from before. `newLedges` — The ledges. They also keep what is below them dry. `ArgumentException` — Thrown when there are more than `MostLedges`, or when one is not possible. |
| `void AddWater(WaterLine line)` | Lets drops land on water, where they make small waves. `line` — The surface of the water. Passing null for `line` throws `ArgumentNullException`. |
| `void ClearWaters()` | Forgets all water, such as when a new level begins. |
| `void ContinueFrom(FlatWeather other)` | Begins where another weather is: what falls and the fog stay where they are. The ledges and waters of this one stay its own. `other` — The other weather. Passing null for `other` throws `ArgumentNullException`. |
| `void Step(float stepSeconds, Vector2 viewCenter, Vector2 viewSize)` | Lets time go by. Call it once in every step, after `Weather.Step`. `stepSeconds` — The length of the step. `viewCenter` — Where the camera looks. `viewSize` — How wide and high the view is, in units of the world. `ArgumentException` — Thrown when a number is not possible. |
| `void Draw(Frame frame)` | Draws all of it. The picture needs a flat camera, so call `Frame.UseCamera` before. `frame` — The picture. `InvalidOperationException` — Thrown when the camera of the picture is not flat. Passing null for `frame` throws `ArgumentNullException`. |

## FogBank

[Source](../../src/Shvlchck.Graphics/FogBank.cs) · [AI guide](../man/AI-Guide.md#water-weather-slime-and-jelly-in-2d)

Fog in a flat view, such as over the ground of a level. Draw several of them behind each other with `Frame.Draw(in FogBank)`. It covers what is behind it. `FlatWeather` moves such banks with the wind and the camera. `Area` — Where it is, in units of the world: left, bottom, right and top. `Color` — Its color.

Construct with `FogBank(Vector4 Area, Color Color)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `float Amount { get; init; } = 0.6f` | Gets how much it hides where it is thickest, from 0 to 1. |
| `float LumpSize { get; init; } = 3f` | Gets how large its lumps are, in units of the world. |
| `float Lumps { get; init; } = 0.8f` | Gets how much the fog has holes and lumps, from 0 for an even veil to 1. |
| `float SoftTop { get; init; } = 0.8f` | Gets which part of its height it needs to end softly at the top, from 0 for none to 1 for all of it. |
| `Vector2 Carried { get; init; }` | Gets how far the wind has carried it, in units of the world. |
| `float Seconds { get; init; }` | Gets how much time went by, in seconds. The lumps change with it. |
| `float Seed { get; init; }` | Gets a number from 0 to 1 that makes this one look different from others. |
| `PaintingLook Look { get; init; }` | Gets how it is drawn. The outline makes no difference. |
| `float Depth { get; init; }` | Gets how near it is, as the Z of a `Sprite`. |
| `int Layer { get; init; }` | Gets the draw layer. |

## Grass

[Source](../../src/Shvlchck.Graphics/Grass.cs) · [AI guide](../man/AI-Guide.md#wind-grass-trees-and-flags)

Grass on a piece of ground, blade by blade. Draw it with `Frame.Draw(in Grass, ReadOnlySpan<GrassPush>)`. It draws no ground. Give yours the `GrassLook.GroundColor`, so that nobody sees where the grass ends. It is always solid, takes the light, the shadows and the haze, and mirrors in water. `Field` — Where the blades stand. `Look` — What they look like.

Construct with `Grass(GrassField Field, GrassLook Look)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `const int MostPushes = 8` | The most things that can push the grass aside at once. |
| `Wind? Wind { get; init; }` | Gets the wind that bends it, or null for none. |
| `bool ThrowsShadow { get; init; }` | Gets whether the blades throw a shadow on each other and on the ground. It costs about as much again as the grass itself. |
| `int Layer { get; init; }` | Gets the draw layer. A higher layer always covers a lower one, whatever their positions are. |

Example from the AI guide

*Not compiled.*

```csharp
frame.Draw(new Grass(lawn!, grass.Look) { Wind = wind!.Wind }, pushes);
```

## GrassField

[Source](../../src/Shvlchck.Graphics/GrassField.cs) · [AI guide](../man/AI-Guide.md#wind-grass-trees-and-flags)

The places of all blades of a meadow. Create it with `GraphicsDevice.CreateGrassField`, and draw it with a `Grass`. It stays on the graphics card until the game ends or `Dispose` frees it. Each blade takes 20 bytes there.

Create it with `GraphicsDevice.CreateGrassField`. Dispose it when you finish using it.

| Member | Behavior |
| --- | --- |
| `const int MostBlades = 2_000_000` | The most blades that one field can have. |
| `int BladeCount { get; }` | Gets how many blades there are. |
| `void Dispose()` | Frees the memory that the field takes on the graphics card. It cannot be drawn after this. |

Example from the AI guide

*Not compiled.*

```csharp
lawn = devices.Graphics.CreateGrassField(land, new GrassPlan { BladesPerUnit = 80f });
```

## GrassLook

[Source](../../src/Shvlchck.Graphics/GrassLook.cs) · [AI guide](../man/AI-Guide.md#wind-grass-trees-and-flags)

What `Grass` looks like. Every number can change while it is seen, and the blades stay where they are. Lengths are in units. The usual numbers are for a meadow in meters.

Create with `new GrassLook()`.

| Member | Behavior |
| --- | --- |
| `Color RootColor { get; set; } = new(0.18f, 0.28f, 0.09f)` | Gets or sets the color of the blades at the ground, where little light arrives. The alpha makes no difference. |
| `Color TipColor { get; set; } = new(0.46f, 0.6f, 0.2f)` | Gets or sets the color of the blades at their tips. The alpha makes no difference. |
| `Color DryColor { get; set; } = new(0.76f, 0.68f, 0.38f)` | Gets or sets the color of dry blades at their tips. The alpha makes no difference. |
| `float Dryness { get; set; } = 0.12f` | Gets or sets how many of the blades are dry, from 0 for none to 1 for all. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float Amount { get; set; } = 1f` | Gets or sets how much of the grass there is, from 0 for none to 1 for every blade of the field. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float Height { get; set; } = 0.45f` | Gets or sets how long the longest blades are. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float HeightDifference { get; set; } = 0.5f` | Gets or sets how much shorter others are, from 0 for all the same to 1 for some that hardly come out of the ground. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float Width { get; set; } = 0.022f` | Gets or sets how wide a blade is at the ground. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float Softness { get; set; } = 0.7f` | Gets or sets how far the wind bends it, from 0 for stiff to 1 for soft. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float Lean { get; set; } = 0.4f` | Gets or sets how far blades lean to all sides without wind, from 0 for upright to 1 for hanging down. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float Shine { get; set; } = 0.5f` | Gets or sets how much brighter blades get when the wind bends them, from 0 to 1. It is what makes gusts visible from far away. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float FullDistance { get; set; } = 10f` | Gets or sets up to which distance from the viewer all blades are drawn. Beyond it there are fewer, and they are wider. It decides most about how much the grass costs. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float Reach { get; set; } = 90f` | Gets or sets the distance from the viewer at which the last blades have sunk into the ground. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `Color GroundColor { get; }` | Gets the average color of the grass from above. Give it to the ground, for example as the `MeshInstance.Tint` of a white mesh. |

## GrassPlan

[Source](../../src/Shvlchck.Graphics/GrassPlan.cs) · [AI guide](../man/AI-Guide.md#wind-grass-trees-and-flags)

Says how to put blades of grass on the ground. Use it with `GraphicsDevice.CreateGrassField`.

Use `new GrassPlan { … }` and set the properties you need.

| Member | Behavior |
| --- | --- |
| `float BladesPerUnit { get; init; } = 200f` | Gets how many blades there are on each square unit of the ground. In meters, 100 is thin and 400 thick. |
| `int Seed { get; init; } = 1` | Gets the number that chooses all chances. The same number always gives the same meadow. |
| `float SteepestDegrees { get; init; } = 50f` | Gets the steepest ground on which grass grows, in degrees. 0 is level, and 90 a wall. |
| `Func<Vector3, float>? FindAmount { get; init; }` | Gets what says how much grass grows at a place, from 0 for none to 1 for all of it. Null is grass everywhere. It is for ways, rocks and bare places. It is asked once for each blade while the field is made. |

## GrassPush

[Source](../../src/Shvlchck.Graphics/GrassPush.cs) · [AI guide](../man/AI-Guide.md#wind-grass-trees-and-flags)

Something that goes through `Grass` and pushes the blades aside, such as a ball or a foot. `Position` — Where its middle is. When it is higher above the ground than the grass, it pushes nothing. `Radius` — How large it is, in units.

Construct with `GrassPush(Vector3 Position, float Radius)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `float Strength { get; init; } = 1f` | Gets how far the blades bend, from 0 for not at all to 1 for flat on the ground. Less than 1 is for where something was a moment ago, so that the blades come up again behind it. |

## GroundFog

[Source](../../src/Shvlchck.Graphics/GroundFog.cs) · [AI guide](../man/AI-Guide.md#sun-moon-clouds-and-the-time-of-day)

Fog that lies on the ground and in hollows, and gets thinner with the height. Use it with `Frame.UseGroundFog`. It is different from a `Haze`, which is equally dense everywhere. A picture can have both. The fog is laid over the finished world, so it also covers sprites and water, but something see-through gets as much of it as what is behind it.

Create with `new GroundFog()`.

| Member | Behavior |
| --- | --- |
| `Color? Color { get; set; }` | Gets or sets the color, or null for that of the horizon of the `Sky`. The alpha makes no difference. |
| `float Top { get; set; }` | Gets or sets up to which height it is fully dense, as a Y of the world. A valley below it is full of fog. `ArgumentException` — Thrown when the value is not an ordinary number. |
| `float FadeHeight { get; set; } = 1f` | Gets or sets how far above `Top` it is half as dense. At twice as far, a quarter is left. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float HalfDistance { get; set; } = 12f` | Gets or sets on which way through the dense fog half of a color is gone, in units of the world. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float Strength { get; set; } = 1f` | Gets or sets how much of a color the fog takes at most, from 0 for none to 1. Lower it to let the fog go away slowly. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float Lumps { get; set; } = 0.5f` | Gets or sets how uneven it is, from 0 for the same everywhere to 1 for banks with clear air between them. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float LumpSize { get; set; } = 9f` | Gets or sets how wide such a bank is, in units of the world. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `Vector2 Offset { get; set; }` | Gets or sets how far the fog has moved along X and Z. Add a little in each step for a slow wind. `ArgumentException` — Thrown when a part is not an ordinary number. |

## GroundMark

[Source](../../src/Shvlchck.Graphics/GroundMark.cs) · [AI guide](../man/AI-Guide.md#footprints-tracks-and-fog-that-parts)

What a `GroundMemory` knows about one place. `Depth` — How far the ground is pressed down there, in units of the world. `Rise` — How far it was pushed up there, because something was pressed down beside it. `Trodden` — Where the grass lies to, as X and Z. The length is 0 for grass that stands and 1 for grass that lies flat. `Stirred` — How open the fog is there, from 0 for not at all to 1.

Construct with `GroundMark(float Depth, float Rise, Vector2 Trodden, float Stirred)`. The arguments are init-only properties and deconstruct in that order.

## GroundMarks

[Source](../../src/Shvlchck.Graphics/GroundMarks.cs) · [AI guide](../man/AI-Guide.md#footprints-tracks-and-fog-that-parts)

Whether a mesh shows the marks of a `GroundMemory`. Only the ground should, and not what stands on it.

| Value | Behavior |
| --- | --- |
| `None` | It shows none. |
| `InSnow` | Only the snow on it shows them. This is for hard ground, such as a street. |
| `InGround` | The ground itself shows them, and the snow on it too. This is for sand, mud and soil. |

## GroundMemory

[Source](../../src/Shvlchck.Graphics/GroundMemory.cs) · [AI guide](../man/AI-Guide.md#footprints-tracks-and-fog-that-parts)

Remembers what went over the ground around a place: footprints, wheel tracks, grass that was trodden down, and fog that somebody walked through. Use it with `Frame.UseGroundMemory`. It covers a square seen from above, which goes along when the game calls `Follow`. The cells are fixed to the world, so no mark moves or gets softer then. What leaves the square is forgotten. Call `Press` when something steps or rolls on the ground, `Stir` when somebody goes through fog, and `Step` once in each step of the game. The same calls always give the same marks, and nothing here makes garbage. A memory in which nothing changes costs no time. Marks are only seen. The ground itself keeps its shape, so nothing can stumble over a mark or lie lower in one.

| Member | Behavior |
| --- | --- |
| `const int MostCells = 1024` | The most cells along one side. |
| `GroundMemory(float reach = 10f, float cellSize = 0.025f)` | `reach` — How far the marks reach to each side of the place that the memory follows, in units of the world. `cellSize` — How large a cell is. A footprint needs cells of at most a tenth of its length. Smaller ones cost more memory and time. `ArgumentOutOfRangeException` — Thrown when a number is not above 0. `ArgumentException` — Thrown when the square would have more than `MostCells` cells along one side. |
| `float Reach { get; }` | Gets how far the marks reach to each side of `Center`. They fade away over the last part of it. |
| `float CellSize { get; }` | Gets how large a cell is. |
| `Vector2 Center { get; }` | Gets the X and Z of the place around which it remembers. |
| `float MostDepth { get; set; } = 0.12f` | Gets or sets how deep something can be pressed down at most, such as how deep the snow is, in units of the world. Pressing the same place again makes it no deeper than the deepest press, and never deeper than this. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float Edge { get; set; } = 0.35f` | Gets or sets how high the ground rises beside a mark, as a part of its depth, from 0 for not at all to 1. Fresh snow has about 0.2, dry sand 0.4 and mud 0.6. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float? SecondsToFill { get; set; }` | Gets or sets after how many seconds a mark in the ground is full again, or null for never. It fills evenly. Pressing it again begins a new time. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float? SecondsToRise { get; set; } = 20f` | Gets or sets after how many seconds trodden grass stands again, or null for never. It lies still at first, and then gets up slowly. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float SecondsToClose { get; set; } = 6f` | Gets or sets after how many seconds fog is closed again. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `bool IsEmpty { get; }` | Gets whether it remembers nothing at all. |
| `void Follow(Vector2 place)` | Remembers around another place from now on, mostly where the player is. Marks that are too far away from it are forgotten. `place` — The X and Z of the place in the world. `ArgumentException` — Thrown when a part is not an ordinary number. |
| `void Press(in GroundPress press)` | Presses a shape into the ground and lays the grass there down. What is outside of the square is left out. `press` — The shape, such as `GroundPress.Foot` or `GroundPress.Wheel`. `ArgumentException` — Thrown when one of the numbers is not possible. |
| `void Stir(Vector2 place, Vector2 velocity, float radius)` | Pushes the air above the ground aside, so that fog opens there and swirls. Call it in every step while somebody goes. `place` — The X and Z of where they are. `velocity` — How fast they go along X and Z, in units for each second. `radius` — How wide the fog opens to each side. For somebody who walks, 0.8 is usual. `ArgumentException` — Thrown when one of the numbers is not possible. |
| `void Step(float stepSeconds)` | Lets marks fill up, grass get up and fog close. Call it once in every step. `stepSeconds` — The length of the step. With 0, everything stays as it is. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number from 0 up. |
| `void Clear()` | Forgets everything at once. |
| `GroundMark Find(Vector2 place)` | Says what is remembered at a place, for a game that wants to know whether somebody went there. `place` — The X and Z of the place in the world. Returns what is there. Outside of the square, nothing is. |

Example from the AI guide

*Not compiled.*

```csharp
memory = new GroundMemory(reach: 10f, cellSize: 0.025f);
```

## GroundPress

[Source](../../src/Shvlchck.Graphics/GroundPress.cs) · [AI guide](../man/AI-Guide.md#footprints-tracks-and-fog-that-parts)

A shape that something presses into the ground. Give it to `GroundMemory.Press`. Create it with `Foot`, `Wheel` or `Round`.

Use a factory below to set the shape, then use `with` to adjust `Depth` or `Flattens`.

| Member | Behavior |
| --- | --- |
| `float Depth { get; init; } = 0.05f` | Gets how deep it is pressed in, in units of the world. 0 leaves the ground as it is and only lays the grass down. |
| `float Flattens { get; init; } = 1f` | Gets how flat it lays the grass, from 0 for not at all to 1. |
| `static GroundPress Foot(Vector2 place, Vector2 direction, float length, bool isLeft)` | The print of a shoe or a paw that is longer than wide. `place` — The X and Z of its middle. `direction` — Where the toes point to. Its length makes no difference. `length` — How long it is. A shoe of a grown person has 0.3. `isLeft` — Whether it is the left one. |
| `static GroundPress Wheel(Vector2 from, Vector2 to, float width, float rolled = 0f)` | The track of a wheel along a straight way. Many short ones make a bend. `from` — The X and Z where the way begins, which is where the last one ended. `to` — The X and Z where the way ends. `width` — How wide the wheel is. `rolled` — How far the wheel had rolled in all when it was at the first place. The bars of its tread go on evenly with it. |
| `static GroundPress Round(Vector2 from, Vector2 to, float radius)` | The trace of something round, such as a ball that rolls, or of a body that goes through grass. `from` — The X and Z where the way begins. For something that only lies there, both places are the same. `to` — The X and Z where the way ends. `radius` — How wide the trace is to each side. |

## SkyClouds

[Source](../../src/Shvlchck.Graphics/SkyClouds.cs) · [AI guide](../man/AI-Guide.md#sun-moon-clouds-and-the-time-of-day)

Clouds that are painted on a `Sky` and move with `Sky.Seconds` or a `Wind`. Use them with `Sky.Clouds`. They are flat pictures very far away, so nobody can fly through them, and they throw no shadows. Their side toward the `Sky.Sun` is brighter, or toward the `Sky.Moon` when there is no sun above the horizon.

Create with `new SkyClouds()`.

| Member | Behavior |
| --- | --- |
| `float Cover { get; set; } = 0.45f` | Gets or sets how much of the sky they cover, from 0 for a clear one to 1 for one without a gap. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float Size { get; set; } = 1f` | Gets or sets how large they are. 1 is the usual size, and 2 twice as wide. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float Softness { get; set; } = 0.2f` | Gets or sets how soft they are, from 0 for heaps with a clear edge to 1 for thin veils. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float Thickness { get; set; } = 0.6f` | Gets or sets how thick they are, from 0 for clouds that one sees through to 1 for heavy ones with a dark middle. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `Color Color { get; set; } = Color.White` | Gets or sets the color of the side that has light. The alpha makes no difference. |
| `Color ShadeColor { get; set; } = new(0.68f, 0.73f, 0.8f)` | Gets or sets the color of the side without light. The alpha makes no difference. |
| `float Speed { get; set; } = 1f` | Gets or sets how fast they move. 1 is a light wind, and 0 lets them stand still. Change it only together with a new sky, because the clouds would jump. For a wind that changes, change how fast `Sky.Seconds` goes. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `Wind? Wind { get; set; }` | Gets or sets the wind that carries them, or null for clouds that move with `Sky.Seconds` toward `WindDegrees`. A wind of 4 units each second is as fast as the clouds are without one. They follow the wind when it changes, and never jump. |
| `float WindDegrees { get; set; }` | Gets or sets where they move to without a `Wind`, in degrees. 0 is to the right (+X), and 90 away from the viewer (-Z). `ArgumentException` — Thrown when the value is not an ordinary number. |

## SkyFlash

[Source](../../src/Shvlchck.Graphics/SkyFlash.cs) · [AI guide](../man/AI-Guide.md#sun-moon-clouds-and-the-time-of-day)

Lightning that lights the clouds of a `Sky` from inside for a moment. Use it with `Sky.Flash`. A game says in each step how strong it is. Nobody should see more than three flashes in a second, because more can harm people. A sky without `Sky.Clouds` shows none.

Create with `new SkyFlash()`.

| Member | Behavior |
| --- | --- |
| `Vector3 Toward { get; set; } = Vector3.Normalize(new Vector3(0f, 0.4f, -1f))` | Gets or sets the way from the viewer to its middle. The length makes no difference. `ArgumentException` — Thrown when the way has no length, or when a part of it is not an ordinary number. |
| `Color Color { get; set; } = new(0.78f, 0.84f, 1f)` | Gets or sets its color. The alpha makes no difference. |
| `float Strength { get; set; }` | Gets or sets how bright it is now. 0 is none, and 1 makes the nearest clouds almost white. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `float Degrees { get; set; } = 28f` | Gets or sets how wide its light reaches, in degrees from its middle to where about a third is left. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |

## SkyMoon

[Source](../../src/Shvlchck.Graphics/SkyMoon.cs) · [AI guide](../man/AI-Guide.md#sun-moon-clouds-and-the-time-of-day)

A moon that is painted on a `Sky`, with its dark spots and its phase. Use it with `Sky.Moon`. It lights nothing by itself. Give the same `Direction` to a `Light`, or let a `TimeOfDay` do both.

Create with `new SkyMoon()`.

| Member | Behavior |
| --- | --- |
| `Vector3 Direction { get; set; } = Vector3.Normalize(new Vector3(-0.5f, -0.6f, 0.8f))` | Gets or sets the way that its light travels, as `Light.Direction` does. The length makes no difference. `ArgumentException` — Thrown when the value is not a direction, such as when all its parts are 0. |
| `Color Color { get; set; } = new(0.95f, 0.94f, 0.88f)` | Gets or sets its color. The alpha makes no difference. |
| `float Brightness { get; set; } = 1f` | Gets or sets how bright it is. 1 is white, and 0 hides it. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `float Degrees { get; set; } = 3f` | Gets or sets how wide it is, in degrees. The real one has half a degree, which looks small on a screen. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float Phase { get; set; } = 0.5f` | Gets or sets its phase, from 0 for a new moon over 0.5 for a full one to 1 for the next new moon. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |

## SkyNorthernLights

[Source](../../src/Shvlchck.Graphics/SkyNorthernLights.cs) · [AI guide](../man/AI-Guide.md#sun-moon-clouds-and-the-time-of-day)

Curtains of light that wave slowly over a night `Sky`. Use them with `Sky.NorthernLights`. They move with `Sky.Seconds`, and light nothing.

Create with `new SkyNorthernLights()`.

| Member | Behavior |
| --- | --- |
| `float Strength { get; set; } = 1f` | Gets or sets how bright they are. 0 hides them. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `Color LowColor { get; set; } = new(0.25f, 1f, 0.55f)` | Gets or sets the color of their lower edge, where they are brightest. The alpha makes no difference. |
| `Color HighColor { get; set; } = new(0.6f, 0.3f, 1f)` | Gets or sets the color high up, where they fade. The alpha makes no difference. |
| `float TowardDegrees { get; set; } = 90f` | Gets or sets in which direction most of them are, in degrees. 0 is to the right (+X), and 90 away from the viewer (-Z). `ArgumentException` — Thrown when the value is not an ordinary number. |

## SkyRainbow

[Source](../../src/Shvlchck.Graphics/SkyRainbow.cs) · [AI guide](../man/AI-Guide.md#sun-moon-clouds-and-the-time-of-day)

A rainbow on a `Sky`. Use it with `Sky.Rainbow`. It always stands opposite the `Sky.Sun`, as a real one does, so the sky needs a sun. The lower the sun is, the more of the bow is seen. With the sun higher than 42 degrees, there is nothing of it above the horizon.

Create with `new SkyRainbow()`.

| Member | Behavior |
| --- | --- |
| `float Strength { get; set; } = 0.6f` | Gets or sets how strong its colors are, from 0 for none to 1. A second, weaker bow stands around a strong one. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |

## SkyShootingStars

[Source](../../src/Shvlchck.Graphics/SkyShootingStars.cs) · [AI guide](../man/AI-Guide.md#sun-moon-clouds-and-the-time-of-day)

Shooting stars that cross a `Sky` now and then. Use them with `Sky.ShootingStars`. When and where they come follows from `Sky.Seconds` and `Seed`, so it is the same in each run.

Create with `new SkyShootingStars()`.

| Member | Behavior |
| --- | --- |
| `const float MostPerMinute = 120f` | The most that can come in one minute. |
| `float PerMinute { get; set; } = 12f` | Gets or sets about how many come in one minute. `ArgumentException` — Thrown when the value is not from 0 to `MostPerMinute`. |
| `float Brightness { get; set; } = 1f` | Gets or sets how bright they are. 1 is as bright as the brightest stars. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `int Seed { get; set; } = 1` | Gets or sets the number for chance. The same one gives the same shooting stars. |

## SkyStars

[Source](../../src/Shvlchck.Graphics/SkyStars.cs) · [AI guide](../man/AI-Guide.md#sun-moon-clouds-and-the-time-of-day)

Stars on a `Sky`, always the same ones. Use them with `Sky.Stars`. They are never smaller than a pixel, so that they do not flicker when the camera turns.

Create with `new SkyStars()`.

| Member | Behavior |
| --- | --- |
| `float Brightness { get; set; } = 1f` | Gets or sets how bright they are. 0 hides them, and 1 is a clear night. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `float Amount { get; set; } = 0.6f` | Gets or sets how many there are, from 0 for none to 1 for a sky far from any town. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float Twinkle { get; set; } = 0.4f` | Gets or sets how much they twinkle, from 0 for not at all to 1. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float MilkyWay { get; set; } = 0.4f` | Gets or sets how bright the band of the Milky Way is, from 0 for none to 1. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `Quaternion Rotation { get; set; } = Quaternion.Identity` | Gets or sets how all of them are turned together. `TimeOfDay` turns them around the same axis as the sun. `ArgumentException` — Thrown when the value is no rotation. |

## SkySun

[Source](../../src/Shvlchck.Graphics/SkySun.cs) · [AI guide](../man/AI-Guide.md#sun-moon-clouds-and-the-time-of-day)

A sun that is painted on a `Sky`, with a glow around it. Use it with `Sky.Sun`. It lights nothing by itself. Give the same `Direction` to a `Light`, or let a `TimeOfDay` do both. Clouds and the rainbow of the same sky follow from where it is. Below the horizon, only its glow is seen.

Create with `new SkySun()`.

| Member | Behavior |
| --- | --- |
| `Vector3 Direction { get; set; } = Vector3.Normalize(new Vector3(0.4f, -1f, -0.5f))` | Gets or sets the way that its light travels, as `Light.Direction` does. The length makes no difference. `ArgumentException` — Thrown when the value is not a direction, such as when all its parts are 0. |
| `Color Color { get; set; } = new(1f, 0.95f, 0.85f)` | Gets or sets its color and that of its glow. The alpha makes no difference. |
| `float Brightness { get; set; } = 20f` | Gets or sets how many times brighter than white it is. Only a picture with `Frame.UseBrightLight` can show more than 1. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `float Degrees { get; set; } = 2f` | Gets or sets how wide it is, in degrees. The real one has half a degree, which looks small on a screen. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float Glow { get; set; } = 1f` | Gets or sets how strong the glow around it is. 0 is none, and 1 is that of a clear day. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |

## Sunbeams

[Source](../../src/Shvlchck.Graphics/Sunbeams.cs) · [AI guide](../man/AI-Guide.md#sun-moon-clouds-and-the-time-of-day)

Beams of light in the air, which are seen where something throws a shadow, such as below trees or behind a window. Use them with `Frame.UseSunbeams`. They come from the `Light` of the picture, so they have its color and its strength, and they need its shadows. A light without shadows, or nothing that throws one, only makes the air a little brighter. Lamps have no beams.

Create with `new Sunbeams()`.

| Member | Behavior |
| --- | --- |
| `float Strength { get; set; } = 0.5f` | Gets or sets how bright they are. 0 is none. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `float Reach { get; set; } = 40f` | Gets or sets how far from the camera they are seen, in units of the world. A small number makes them finer. Shadows end at `Light.ShadowDistance`. Beyond that there is only even light. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float TowardLight { get; set; } = 0.6f` | Gets or sets how much brighter they are when one looks toward the light, from 0 for the same from all sides to 1. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float Dust { get; set; }` | Gets or sets how uneven the air is, from 0 for clean air to 1 for clouds of dust that hang in the light. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float Seconds { get; set; }` | Gets or sets for how many seconds the dust has moved. Add the length of a step in each step. `ArgumentException` — Thrown when the value is not an ordinary number. |

## Sway

[Source](../../src/Shvlchck.Graphics/Sway.cs) · [AI guide](../man/AI-Guide.md#wind-grass-trees-and-flags)

How far something bends in the wind that stands on the ground, such as a tree. Use it with `CopiedMesh.Sway`. It bends like a rod: hardly at all near the ground, and more the higher up. A trunk and its leaves are two meshes with the same root. Give both the same height and bend, so that they stay together, and only the leaves a `Flutter`. `Height` — How high it is above its root, in units. A copy that is larger is also higher. `Bend` — How far its top leans in a strong wind, in degrees. About 6 is right for a thick tree, 15 for a thin one and 25 for a bush.

Construct with `Sway(float Height, float Bend)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `const float MostBend = 80f` | The most that something can lean, in degrees. |
| `float Flutter { get; init; }` | Gets how far leaves tremble, in units. 0 is right for wood. |

## TimeOfDay

[Source](../../src/Shvlchck.Graphics/TimeOfDay.cs) · [AI guide](../man/AI-Guide.md#sun-moon-clouds-and-the-time-of-day)

Gives the sky, the light, the haze and the mood for each time of a day, without a jump anywhere. Set `Hours`, let it run with `SecondsPerDay`, or follow a clock with `SetClock`. Call `Step` once in each step and `Use` when drawing. The sun rises at 6 and sets at 18. At night a full moon stands opposite it and takes over the light, always while there is none, so that nobody sees the shadows change their side. To change something by hand, call `Update` instead of `Use`, change `Sky`, `Light` or `Haze`, and give them to the frame. `Update` sets only colors, directions and strengths of what is there. So the parts of the sky can be replaced or taken away, and clouds, northern lights, shooting stars and a rainbow can be added.

Create with `new TimeOfDay()`.

| Member | Behavior |
| --- | --- |
| `float Hours { get; set; } = 12f` | Gets or sets the time in hours, from 0 to less than 24. Another number goes on with the next or the last day, so 25 is 1. Setting it jumps there at once. `Step` is for a slow change. `ArgumentException` — Thrown when the value is not an ordinary number. |
| `float SecondsPerDay { get; set; }` | Gets or sets how many seconds a whole day takes. 0 stops the time. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `float NoonDegrees { get; set; } = 55f` | Gets or sets how high the sun is at noon, in degrees above the horizon. It is lower in winter and far from the equator. `ArgumentException` — Thrown when the value is not from 1 to 90. |
| `float SunriseDegrees { get; set; } = 330f` | Gets or sets where the sun rises, in degrees. 0 is to the right (+X), and 90 away from the viewer (-Z). It sets on the other side. Somebody who looks at the sun at noon saw it rise on the left and will see it set on the right, as in the north of our world. So at noon it stands at 90 degrees less: with 180, that is in front of a viewer who looks along -Z. `ArgumentException` — Thrown when the value is not an ordinary number. |
| `float SunStrength { get; set; } = 0.85f` | Gets or sets how strong the light of the sun is at noon, as `Light.Strength`. With bright light, about 1.7 looks real. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `float MoonStrength { get; set; } = 0.28f` | Gets or sets how strong the light of the moon is at midnight. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `float AmbientStrength { get; set; } = 0.42f` | Gets or sets how strong the light from everywhere is at noon, as `Light.AmbientStrength`. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `float StarBrightness { get; set; } = 1f` | Gets or sets how bright the stars are at night, when the sky has some. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `float SunGlow { get; set; } = 1f` | Gets or sets how strong the glow around the sun is. 1 fits a clear day, and more is a sky with much dust. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `float Seconds { get; set; }` | Gets or sets how many seconds went by in all steps, which moves the clouds and the stars. Set it only after a saved game. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `Sky Sky { get; } = new() { Sun = new SkySun(), Moon = new SkyMoon(), Stars = new SkyStars() }` | Gets the sky of the last `Update`. It begins with a sun, a moon and stars, and without clouds. |
| `Light Light { get; } = new()` | Gets the light of the last `Update`, from the sun or the moon. |
| `Haze Haze { get; } = new() { StartDistance = 30f, HalfDistance = 400f, MostHaze = 0.9f }` | Gets the haze. Its color follows the horizon by itself. How dense it is, is up to the game. |
| `ColorMood Mood { get; } = ColorMood.None` | Gets the mood of the last `Update`, for `WorldEffects.Mood`. A night is colder and has weaker colors. |
| `float SunHeightDegrees { get; }` | Gets how high the sun is at the time in `Hours`, in degrees. Below 0 it is under the horizon. It does not wait for a picture, so the rules of a game can use it, such as for lanterns that are lit at night. |
| `void Step(float stepSeconds)` | Lets the time go on by one step. This also moves the clouds and everything else on the sky, when a day has no length too. `stepSeconds` — How long the step is, in seconds. `ArgumentOutOfRangeException` — Thrown when the time is not an ordinary number of at least 0. |
| `void SetClock(TimeOnly time)` | Goes to the time of a clock, such as `TimeOnly.FromDateTime(DateTime.Now)`. Call it in each step for a world in which it is as late as for the player. Leave `SecondsPerDay` at 0 then. `time` — The time. |
| `void Use(Frame frame)` | Works out the sky, the light and the mood, and gives the sky, the light and the haze to a frame. `frame` — The frame. Passing null for `frame` throws `ArgumentNullException`. |
| `void Update(float blend = 1f)` | Works out the sky, the light and the mood for the time. `blend` — How far the picture is between the last two steps, as `Frame.Blend`. 1 is the last step. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |

## Weather

[Source](../../src/Shvlchck.Graphics/Weather.cs) · [AI guide](../man/AI-Guide.md#rain-snow-and-thunderstorms)

Rain, hail, snow or ash that falls around the camera, and how wet and how white the world is. Use it with `Frame.UseWeather`. Call `Step` once in each step of the game. What falls costs the processor almost nothing, because the graphics card works out where each drop is. Nothing falls straight below a roof, and what is there stays dry. The world gets wet and white slowly, and dries and melts slowly. A game can also set `Wetness` and `SnowCover` itself, and those two numbers are all that it has to save. The same steps always give the same weather, and nothing here makes garbage.

Create with `new Weather()`.

| Member | Behavior |
| --- | --- |
| `FallingKind Kind { get; set; }` | Gets or sets what falls. Change it only while the `Amount` is 0, because everything in the air changes at once. `ArgumentOutOfRangeException` — Thrown when there is no such kind. |
| `float Amount { get; set; }` | Gets or sets how much falls, from 0 for nothing to 1 for a downpour or a blizzard. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `Wind? Wind { get; set; }` | Gets or sets the wind that carries what falls, or null for none. |
| `float Size { get; set; } = 1f` | Gets or sets how large the drops or flakes are. 1 is the usual size of their kind. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float FallSpeed { get; set; } = 1f` | Gets or sets how fast they fall. 1 is the usual speed of their kind. Streaks of rain get longer with it. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float Sway { get; set; } = 1f` | Gets or sets how far flakes sway to the sides. 1 is the usual way of their kind, and rain and hail never sway. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `Color? Color { get; set; }` | Gets or sets the color of what falls, or null for the usual one of its kind. A lower alpha makes it fainter. |
| `float Glow { get; set; }` | Gets or sets how many flakes of ash glow, from 0 for none to 1 for about every third. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float Reach { get; set; } = 22f` | Gets or sets how far around the camera one sees single drops, in units. A `Haze` can stand for those farther away. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `int Seed { get; set; }` | Gets or sets a number that chooses where each drop is. The same number always gives the same places. |
| `int Layer { get; set; }` | Gets or sets the draw layer of what falls. |
| `float Wetness { get; set; }` | Gets or sets how wet everything is that has no roof, from 0 for dry to 1 for soaked. `Step` changes it slowly. Wet things are darker and smoother. Above about a half, puddles begin to fill the low places of flat ground. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float SnowCover { get; set; }` | Gets or sets how much snow or ash lies on everything that has no roof, from 0 for none to 1. `Step` changes it slowly. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float MostWetness { get; set; } = 1f` | Gets or sets how wet rain and melting snow can make the world, from 0 to 1. What is wetter already dries down to it. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float MostCover { get; set; } = 1f` | Gets or sets how much of the world snow, hail and ash can cover, from 0 to 1. Hail never covers more than 0.4. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `Color SnowColor { get; set; } = new(0.88f, 0.9f, 0.94f)` | Gets or sets the color of what lies there. Ash needs a gray. The alpha makes no difference. |
| `float Puddles { get; set; } = 0.4f` | Gets or sets how much of flat ground lies so low that puddles fill it, from 0 for none to 1 for almost all. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `PuddleArea? MirrorArea { get; set; }` | Gets or sets the one flat area whose puddles mirror the world itself, or null for none. All other puddles mirror the sky, or the picture from `Frame.UseSurroundings`. It draws the world a second time while the area is wet. On a picture that shows the mirror of a `Water`, only that one is drawn. `ArgumentException` — Thrown when the area has no size, or when one of its numbers is not an ordinary one. |
| `float SecondsToWet { get; set; } = 30f` | Gets or sets how long the heaviest rain takes to soak a dry world. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float SecondsToDry { get; set; } = 120f` | Gets or sets how long a soaked world takes to dry. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float SecondsToCover { get; set; } = 60f` | Gets or sets how long the heaviest snow or ash takes to cover everything. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float SecondsToMelt { get; set; } = 180f` | Gets or sets how long a white world takes to melt. A very large number keeps it white, as in a cold winter. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float RoofReach { get; set; } = 40f` | Gets or sets how far around the camera's target the engine knows the roofs, in units. Farther away, nothing is below one. A larger number makes the edges of what is dry less exact. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `void FindRoofs()` | Looks for the roofs again on the next picture. The engine does that by itself on the first one and when the camera has gone far. Call it when a game has moved, built or removed something that covers the ground. |
| `void ContinueFrom(Weather other)` | Begins where another weather is: the world is as wet and as white, and everything in the air stays where it is. A game can let one weather become another with it. `other` — The other weather. Passing null for `other` throws `ArgumentNullException`. |
| `void Step(float stepSeconds)` | Goes on by one step of the game: everything falls a little, and the world gets wetter, drier or whiter. `stepSeconds` — How long the step is. `ArgumentOutOfRangeException` — Thrown when the time is not an ordinary number of at least 0. |
| `float FindWetnessInTheEnd()` | Gives how wet the world is when it has rained like now for a long time. 0 is dry. Returns the wetness, from 0 to `MostWetness`. |
| `float FindCoverInTheEnd()` | Gives how much of the world is covered when it has fallen like now for a long time. 0 is nothing. Returns the share, from 0 to `MostCover`. |

## Wind

[Source](../../src/Shvlchck.Graphics/Wind.cs) · [AI guide](../man/AI-Guide.md#wind-grass-trees-and-flags)

One wind for a whole world, with gusts that travel over the land. Give it to everything that moves in it, such as `Grass`, `CopiedMesh`, `Flag`, `Water` and `SkyClouds`. Call `Step` once in each step of the game. The graphics card works out the same wind as `FindSpeed`, so what flies in a game can follow the gusts that are seen in the grass. The wind blows level and is the same at every height. Changing it never makes anything jump, apart from `GustSize`. The same steps always give the same wind, and nothing here makes garbage.

Create with `new Wind()`.

| Member | Behavior |
| --- | --- |
| `float Speed { get; set; } = 4f` | Gets or sets how fast it blows on average, in units for each second. In meters, 3 is a light breeze, 8 fresh and 20 a storm. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `float Degrees { get; set; }` | Gets or sets where it blows to, in degrees. 0 is to the right (+X), and 90 away from the viewer (-Z). `ArgumentException` — Thrown when the value is not an ordinary number. |
| `float Gusts { get; set; } = 0.5f` | Gets or sets how uneven it is, from 0 for the same wind everywhere to 1 for calm places and gusts of almost twice the speed. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float GustSize { get; set; } = 14f` | Gets or sets about how far it is from one gust to the next, in units. Change it only when nobody looks, because the gusts jump. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `Vector3 AverageVelocity { get; }` | Gets how fast and where it blows on average. Y is always 0. |
| `void Step(float stepSeconds)` | Goes on by one step of the game. The gusts travel as far as the wind blows on average in this time. `stepSeconds` — How long the step is. `ArgumentOutOfRangeException` — Thrown when the time is not an ordinary number of at least 0. |
| `float FindSpeed(Vector3 place, float secondsFromNow = 0f)` | Says how fast the wind blows at a place, in units for each second. The graphics card gets the same answer. `place` — Where. The height makes no difference. `secondsFromNow` — How much later it is, when the wind goes on as it is now. 0 is now. `ArgumentException` — Thrown when one of the numbers is not an ordinary number. |
| `Vector3 FindVelocity(Vector3 place, float secondsFromNow = 0f)` | Says how fast and where the wind blows at a place. Y is always 0. `place` — Where. The height makes no difference. `secondsFromNow` — How much later it is, when the wind goes on as it is now. 0 is now. `ArgumentException` — Thrown when one of the numbers is not an ordinary number. |

Example from the AI guide

*Not compiled.*

```csharp
BallPosition += wind.Wind.FindVelocity(BallPosition) * (0.2f * time.StepSeconds);
```

***

❰ [Back to the API reference](README.md)
