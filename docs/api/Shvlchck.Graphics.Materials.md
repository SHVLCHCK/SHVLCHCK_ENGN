❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Graphics.Materials</h1>

</div>

Describe surfaces, marks, patterns and groups of mesh copies. Use these types when drawing objects or breaking them into pieces. These types belong to [Graphics](Shvlchck.Graphics.md), which uses [Core](Shvlchck.Core.md) and [Platform](../../src/Shvlchck.Platform/).

| Type | What it does |
| --- | --- |
| [BreakMaterial](#breakmaterial) | What something is made of, which decides the shape of its pieces when it breaks. |
| [BreakPattern](#breakpattern) | How something flat falls into pieces, such as a sprite. |
| [BrokenMesh](#brokenmesh) | The solid pieces of a mesh that breaks. |
| [BrokenPiece](#brokenpiece) | One piece of a figure that is broken. |
| [CopiedMesh](#copiedmesh) | A mesh that stands at many places at once. |
| [Guise](#guise) | Another way to show a sprite or a mesh: partly gone, as a hologram, as a broken signal, only in the light of a lamp, only where a scanner passes, or as a shimmer. |
| [GuiseForm](#guiseform) | What a `Guise` does to a thing. |
| [GuiseWay](#guiseway) | Which places of a thing go first. |
| [Material](#material) | What a thing is made of, such as metal, glass or wood. |
| [MaterialPattern](#materialpattern) | What covers a `Material`. |
| [MeshCopies](#meshcopies) | The places of many copies of a mesh, such as all trees of a wood. |
| [MeshCopy](#meshcopy) | Where one copy of a mesh is, and how it differs from the others. |
| [MixedPattern](#mixedpattern) | One or two patterns, where they are seen, how they move, and how much of them has grown. |
| [PatternForm](#patternform) | What a `MixedPattern` shows. |
| [PatternGrowth](#patterngrowth) | In which order the places of a `MixedPattern` appear when `MixedPattern.Grown` goes from 0 to 1. |
| [PatternHits](#patternhits) | The places where a `PatternPainting` was hit a moment ago. |
| [PatternMask](#patternmask) | Where a `MixedPattern` is seen. |
| [PatternMix](#patternmix) | How the two patterns of a `MixedPattern` come together. |
| [PatternPainting](#patternpainting) | A `MixedPattern` on something flat, such as a magic circle or a portal, on a ball, such as a shield, or on a band, such as a beam. |
| [RibbonEdge](#ribbonedge) | One place of a `Ribbon` between two ways. |
| [Silhouette](#silhouette) | The shape of a sprite or a mesh in one color, such as for a figure that flashes white when it is hit, or an outline around it. |
| [SilhouettePart](#silhouettepart) | What a `Silhouette` draws. |
| [SilhouettePattern](#silhouettepattern) | A pattern on the shape of a sprite or a mesh, such as frost on a figure that froze. |
| [Surroundings](#surroundings) | A picture of everything around one place, which things with a `Material` mirror. |

## BreakMaterial

[Source](../../src/Shvlchck.Graphics/BreakMaterial.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

What something is made of, which decides the shape of its pieces when it breaks.

| Value | Behavior |
| --- | --- |
| `Glass = 0` | Long, sharp splinters around the place of the hit. |
| `Clay = 1` | A few thick, uneven pieces. |
| `Metal = 2` | A few long plates. |
| `Earth = 3` | Many small crumbs. |

## BreakPattern

[Source](../../src/Shvlchck.Graphics/BreakPattern.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

How something flat falls into pieces, such as a sprite. Each place of it belongs to exactly one piece. Make it once, for example for each figure that can break, and call `Break` when that happens. This makes no garbage. Then draw the figure once for each piece with a `BrokenPiece`. All pieces together, before they move, are exactly the whole figure.

Create with `new BreakPattern()`.

| Member | Behavior |
| --- | --- |
| `const int MostPieces = 32` | The most pieces that something can have. |
| `int Count { get; }` | Gets how many pieces there are, or 0 before the first `Break`. A piece at the edge can be empty. |
| `BreakMaterial Material { get; }` | Gets what it is made of. |
| `Vector2 Hit { get; }` | Gets the place of the hit, seen from the middle of the thing. |
| `Vector2 Size { get; }` | Gets the width and height of the thing. |
| `void Break(BreakMaterial material, Vector2 size, Vector2 hit, float seed, int mostPieces = 24)` | Works out new pieces. The same numbers always give the same ones. `material` — What the thing is made of. `size` — Its width and height, in units of the world. `hit` — Where it was hit, seen from its middle. The pieces of glass are smallest there. `seed` — A number from 0 to 1 that makes these pieces different from others. `mostPieces` — How many pieces there are at most, from 2 to `MostPieces`. `ArgumentException` — Thrown when one of the numbers is not possible. `ArgumentOutOfRangeException` if `mostPieces` is outside 2 to 32. |
| `Vector2 GetCenter(int piece)` | Gives the middle of a piece, seen from the middle of the thing. The piece turns around it. |
| `float GetArea(int piece)` | Gives how large a piece is, in square units of the world. An empty piece has 0. |

## BrokenMesh

[Source](../../src/Shvlchck.Graphics/BrokenMesh.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

The solid pieces of a mesh that breaks. All of them together, before they move, are exactly the whole mesh. Cutting takes some thousandths of a second, so make it while the game loads, for example once for each side from which a brick can be hit. Draw each piece as an ordinary `MeshInstance`: at first at the place of the whole mesh plus `GetCenter`, and then wherever it flies. It turns around its own middle.

 Dispose it when you finish using it.

| Member | Behavior |
| --- | --- |
| `BrokenMesh(GraphicsDevice device, MeshData whole, BreakMaterial material, Vector3 hit, Color insideColor, float seed = 0f, int mostPieces = 18)` | Cuts a mesh into pieces. `device` — The connection to the graphics card. `whole` — The mesh, which must be closed and without dents, such as a box or a ball. `material` — What it is made of. `hit` — Where it was hit, seen from its center. The pieces of glass are smallest there. `insideColor` — The color of the inside, by which the texture is multiplied. `seed` — A number from 0 to 1 that makes these pieces different from others. `mostPieces` — How many pieces there are at most, from 2 to `BreakPattern.MostPieces`. `ArgumentException` — Thrown when one of the numbers is not possible, or the mesh is not closed. `ShvlchckException` — Thrown when the graphics card cannot take the pieces. Passing null for `device` or `whole` throws `ArgumentNullException`. `ArgumentOutOfRangeException` if `mostPieces` is outside 2 to 32. |
| `int Count { get; }` | Gets how many pieces there are. |
| `BreakMaterial Material { get; }` | Gets what it is made of. |
| `Mesh GetMesh(int piece)` | Gives the mesh of a piece, whose center is the middle of the piece. |
| `Vector3 GetCenter(int piece)` | Gives where the middle of a piece is, seen from the center of the whole mesh. |
| `float GetVolume(int piece)` | Gives how large a piece is, in cubic units of the world. |
| `void Dispose()` | Frees the memory that the pieces take on the graphics card. They cannot be drawn after this. |

## BrokenPiece

[Source](../../src/Shvlchck.Graphics/BrokenPiece.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

One piece of a figure that is broken. Draw it with `Frame.Draw(in BrokenPiece, in Sprite)`. Give every sprite of the figure as it was before it broke. The frame moves and turns the part of it that belongs to this piece, and leaves out the rest. For a mesh, there is `BrokenMesh`. `Pattern` — How the figure is broken. `Index` — Which piece it is, from 0 on.

Construct with `BrokenPiece(BreakPattern Pattern, int Index)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `Vector3 Center { get; init; }` | Gets where the middle of the figure was when it broke. |
| `Vector3 Offset { get; init; }` | Gets how far the piece has moved since then. |
| `float Rotation { get; init; }` | Gets how far it has turned around its own middle, in radians and counterclockwise. |
| `float Size { get; init; } = 1f` | Gets how large it is now, as a part of what it was before. 1 is as large, and 0 is gone. |
| `float Looseness { get; init; }` | Gets how much of its sides can be seen, from 0 for a piece that is still in its place to 1. |
| `Color SideColor { get; init; } = new(0.2f, 0.15f, 0.12f)` | Gets the color of the sides. |
| `float SideHeat { get; init; }` | Gets how much the sides give light by itself, from 0 to 1. |
| `PaintingLook Look { get; init; }` | Gets how it is drawn. The outline makes no difference. On a pixelated texture, it has the pixels of that one. |

## CopiedMesh

[Source](../../src/Shvlchck.Graphics/CopiedMesh.cs) · [AI guide](../man/AI-Guide.md#wind-grass-trees-and-flags)

A mesh that stands at many places at once. Draw it with `Frame.Draw(in CopiedMesh)`. Thousands of copies cost the processor about as much as a single mesh. They are always solid, so the mesh and the texture cannot have see-through parts. `Mesh` — The shape. `Texture` — The picture on the shape. `Copies` — Where the copies are, and how each one looks.

Construct with `CopiedMesh(Mesh Mesh, Texture Texture, MeshCopies Copies)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `Sway? Sway { get; init; }` | Gets how the copies bend in the `Wind`, or null for stiff ones. |
| `Wind? Wind { get; init; }` | Gets the wind, or null for none. |
| `float LightFromBehind { get; init; }` | Gets how much light comes through from behind, from 0 for something solid to 1. About 0.4 is right for leaves. |
| `bool IsLit { get; init; } = true` | Gets whether a light changes the copies. Without `Frame.UseLight` it makes no difference. |
| `bool ThrowsShadow { get; init; } = true` | Gets whether they throw a shadow. |
| `int Layer { get; init; }` | Gets the draw layer. A higher layer always covers a lower one, whatever their positions are. |

Example from the AI guide

*Not compiled.*

```csharp
frame.Draw(new CopiedMesh(trunk!, white!, trunks!) { Wind = wind.Wind, Sway = tree });
```

## Guise

[Source](../../src/Shvlchck.Graphics/Guise.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

Another way to show a sprite or a mesh: partly gone, as a hologram, as a broken signal, only in the light of a lamp, only where a scanner passes, or as a shimmer. Draw it with `Frame.Draw(in Guise, in Sprite)` or `Frame.Draw(in Guise, in MeshInstance)` in place of the thing itself. The thing keeps its own light, shadow and haze. All sprites or meshes of one figure get the same guise with the same `Center`. `Form` — What happens to the thing.

Construct with `Guise(GuiseForm Form)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `float Strength { get; init; } = 1f` | Gets how much of the guise is seen, from 0 for the thing as it is to 1. A `GuiseForm.Dissolved` thing does not use it. |
| `float Share { get; init; } = 1f` | Gets how much of a dissolved thing is there, from 0 for nothing to 1 for all of it. For a `GuiseForm.Scanned` one, it is how far the scanner has come. |
| `GuiseWay Way { get; init; }` | Gets which places go first, or where a scanner begins. |
| `MixedPattern Pattern { get; init; } = new(PatternForm.Clouds)` | Gets the pattern in which a thing dissolves. The places where it is weak go first. `MixedPattern.Repeat` is how often it comes in one unit of the world. |
| `float Roughness { get; init; } = 0.3f` | Gets how much the pattern changes the border when a thing goes from a side or a point, from 0 for a smooth border to 1. |
| `Vector3 Side { get; init; } = Vector3.UnitY` | Gets the side that goes first, seen from the center, for `GuiseWay.FromSide`. The length makes no difference. |
| `Vector3? Point { get; init; }` | Gets the place that goes first, for `GuiseWay.FromPoint`, or null for the center. |
| `Vector3? Center { get; init; }` | Gets the middle of the whole figure, or null for that of the sprite or mesh. |
| `float Reach { get; init; } = 0.75f` | Gets how far it is from the middle of the figure to its top, in units of the world. |
| `float EdgeWidth { get; init; } = 0.12f` | Gets how wide the glowing border is, as a part of the way over the whole figure. |
| `Color Color { get; init; } = new(1f, 0.45f, 0.1f)` | Gets the color of the border, or of the light that a hologram is made of. |
| `Color HotColor { get; init; } = new(1f, 0.95f, 0.7f)` | Gets the color where the border is brightest. |
| `float Heat { get; init; } = 1f` | Gets how much the border gives light by itself, from 0 for the light of the world to 1. |
| `float Halo { get; init; }` | Gets how strong the soft light around the border is, from 0 for none to 1. It needs `Frame.UseEffects`. |
| `float Char { get; init; }` | Gets how dark the thing gets before it goes, from 0 to 1 for black as coal. |
| `Lamp? Lamp { get; init; }` | Gets the lamp in whose light the thing is seen, for `GuiseForm.InLight`. It lights nothing. Draw it too for that. |
| `float Seconds { get; init; }` | Gets how much time went by, in seconds. What moves in a guise moves with it. |
| `float Seed { get; init; }` | Gets a number from 0 to 1 that makes this one look different from others. |
| `PaintingLook Look { get; init; }` | Gets how it is drawn. The outline makes no difference. On a pixelated texture, it has the pixels of that one. |

## GuiseForm

[Source](../../src/Shvlchck.Graphics/Guise.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

What a `Guise` does to a thing.

| Value | Behavior |
| --- | --- |
| `Dissolved = 0` | A part of it is gone, with a glowing border. `Guise.Share` says how much is still there. |
| `Hologram = 1` | It is made of light in one color, with lines that move up. |
| `BrokenSignal = 2` | Its rows slip to the sides, its colors come apart, and pieces of it are missing for a moment. |
| `InLight = 3` | It is seen only where `Guise.Lamp` shines. |
| `Scanned = 4` | It is seen only for a short time, where a line of light passes. `Guise.Share` says how far the line has come. |
| `Shimmer = 5` | It cannot be seen, but it bends the picture behind it a little. |

## GuiseWay

[Source](../../src/Shvlchck.Graphics/Guise.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

Which places of a thing go first.

| Value | Behavior |
| --- | --- |
| `ByPattern = 0` | Those where the pattern is weak. |
| `FromSide = 1` | Those on the side of `Guise.Side`. |
| `FromPoint = 2` | Those near `Guise.Point`. |

## Material

[Source](../../src/Shvlchck.Graphics/Material.cs) · [AI guide](../man/AI-Guide.md#metal-glass-wood-and-ground)

What a thing is made of, such as metal, glass or wood. Give it to `MeshInstance.Material`. A new one is a white, dull thing. The sun and the lamps shine on it, and it mirrors the sky, or what is around it with `Frame.UseSurroundings`. Every number can change at any time, and many things can share one material. The frame copies it when it draws a thing.

Create with `new Material()`.

| Member | Behavior |
| --- | --- |
| `Color Color { get; set; } = Color.White` | Gets or sets the color. For metal, it is the color of what the metal mirrors. The alpha makes no difference. The texture and `MeshInstance.Tint` change it too. |
| `float Roughness { get; set; } = 0.6f` | Gets or sets how rough the surface is, from 0 for a mirror to 1 for chalk. Rough things mirror softly. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float Metalness { get; set; }` | Gets or sets how much of it is metal, from 0 to 1. Metal has no color of its own, it only mirrors in its color. Real things are one or the other. What is in between looks like metal under dust. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float Coat { get; set; }` | Gets or sets how much of it has a clear, smooth coat, such as the varnish on wood or the paint of a car, from 0 to 1. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `Color GlowColor { get; set; } = new(1f, 0.45f, 0.1f)` | Gets or sets the color that the thing shines in by itself. With cracks and lava, only the cracks do. |
| `float GlowStrength { get; set; }` | Gets or sets how strongly it shines by itself. 0 is not at all, and 1 has its color even in the dark. More than 1 needs `Frame.UseBrightLight`, which also makes it dazzle. It lights nothing else. Put a `Lamp` beside it for that. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1000. |
| `MaterialPattern Pattern { get; set; }` | Gets or sets what covers it. `ArgumentOutOfRangeException` — Thrown when there is no such pattern. |
| `Color PatternColor { get; set; } = new(0.4f, 0.4f, 0.4f)` | Gets or sets the second color of the pattern. A plain material does not use it. The alpha makes no difference. |
| `float PatternStrength { get; set; } = 1f` | Gets or sets how strongly the colors of the pattern differ, from 0 for not at all to 1. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float PatternSize { get; set; } = 0.1f` | Gets or sets how large the pattern is, in units of the world: a ring of wood, a scratch, a pebble, the height of a row of stones, a plate between cracks, or a bump. It stays that large when the thing is scaled. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `Vector3 PatternOffset { get; set; }` | Gets or sets how far the pattern is moved, in units of the world. Two things then do not look the same. `ArgumentException` — Thrown when a part is not an ordinary number. |
| `bool IsPatternInWorld { get; set; }` | Gets or sets whether the pattern stays in its place in the world. It then goes on from one piece of the ground to the next. Without that, it moves and turns with the thing. |
| `float Bumps { get; set; }` | Gets or sets how deep the bumps of the pattern are. 0 is smooth, and 1 is usual. Light and mirrors see them. The outline of the thing stays as it is, and bumps throw no shadow. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `float Wetness { get; set; }` | Gets or sets how wet it is, from 0 for dry to 1. Wet things are darker and smoother, and water fills their low places. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float Seconds { get; set; }` | Gets or sets how much time went by, in seconds. Only lava moves with it. `ArgumentException` — Thrown when the value is not an ordinary number. |
| `float Clearness { get; set; }` | Gets or sets how clear it is, from 0 for solid to 1 for glass. `Color` is then the color of the light behind it. Anything above 0 needs a perspective camera, throws no shadow, and shows neither its back nor what is inside. Only what is on the picture already can be seen through it, so its layer and distance decide what that is. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float Thickness { get; set; } = 0.1f` | Gets or sets how thick the glass is, in units of the world. A solid ball is as thick as it is wide, and a bottle only as its wall. Light that goes straight through that much glass gets the `Color`. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float Bending { get; set; } = 1f` | Gets or sets how strongly glass bends what is behind it. 0 is not at all, 1 is glass, and 3 is diamond. `ArgumentException` — Thrown when the value is not a number from 0 to 3. |

## MaterialPattern

[Source](../../src/Shvlchck.Graphics/MaterialPattern.cs) · [AI guide](../man/AI-Guide.md#metal-glass-wood-and-ground)

What covers a `Material`. The graphics card works it out from formulas, so it needs no picture and has no seams. Each one goes from `Material.Color` to `Material.PatternColor`. What is smaller than a pixel becomes its average color and makes the surface rougher.

| Value | Behavior |
| --- | --- |
| `Plain` | One color. `Material.Bumps` make it uneven, such as hammered metal or leather. |
| `Wood` | The rings and fibers of a trunk that lies along the X axis of the thing. |
| `Scratches` | Thin scratches in all directions. |
| `Brushed` | Very fine lines along the X axis of the thing, which draw every light out across them. |
| `Stone` | Raw rock with grains and large spots. |
| `Cracks` | Broken plates. The cracks between them have the `Material.GlowColor`. |
| `Gravel` | Pebbles in two sizes with dark gaps. This and the next three are made for the ground. |
| `Grass` | A short lawn, seen as a surface. It has no blades that stand up. |
| `Paving` | Rows of cut stones. The gaps between them have the `Material.PatternColor`. |
| `Soil` | Crumbs of earth with a few small stones. |
| `Lava` | A dark crust that slowly moves on something hot. The cracks have the `Material.GlowColor`. |

## MeshCopies

[Source](../../src/Shvlchck.Graphics/MeshCopies.cs) · [AI guide](../man/AI-Guide.md#wind-grass-trees-and-flags)

The places of many copies of a mesh, such as all trees of a wood. Create them with `GraphicsDevice.CreateMeshCopies`, and draw them all at once with a `CopiedMesh`. Several meshes can stand at the same places, such as the trunks and the leaves of trees. Copies far outside the picture are left out, a group of neighbors at a time.

Create it with `GraphicsDevice.CreateMeshCopies`. Dispose it when you finish using it.

| Member | Behavior |
| --- | --- |
| `const int MostCopies = 1_000_000` | The most copies that one object can have. |
| `int Count { get; }` | Gets how many copies there are. |
| `void Replace(ReadOnlySpan<MeshCopy> newCopies)` | Puts other copies in the place of all of them, for things that move. It makes no garbage once there were as many before. Copies that follow each other in the list are left out together, so neighbors should be close in it. A picture shows only the last ones that it was given. `newCopies` — Any number of copies, also none. This object does not keep the list. `ArgumentException` — Thrown when there are too many, or when one of their numbers is not possible. `ObjectDisposedException` — Thrown when these copies were freed. |
| `void Dispose()` | Frees the memory that the copies take on the graphics card. They cannot be drawn after this. The mesh stays. |

## MeshCopy

[Source](../../src/Shvlchck.Graphics/MeshCopy.cs) · [AI guide](../man/AI-Guide.md#wind-grass-trees-and-flags)

Where one copy of a mesh is, and how it differs from the others. Put many of them into `MeshCopies`. `Position` — Where the center of the mesh is.

Construct with `MeshCopy(Vector3 Position)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `Quaternion Rotation { get; init; } = Quaternion.Identity` | Gets how the copy is turned. |
| `Vector3 Scale { get; init; } = Vector3.One` | Gets how much larger it is in each of its own directions. No part can be below 0. |
| `Color Tint { get; init; } = Color.White` | Gets the color that it is multiplied by. White changes nothing. The alpha makes no difference. |

## MixedPattern

[Source](../../src/Shvlchck.Graphics/MixedPattern.cs) · [AI guide](../man/AI-Guide.md#cast-a-spell)

One or two patterns, where they are seen, how they move, and how much of them has grown. A `PatternPainting` puts them on a flat piece, a ball or a band, and a `Silhouette` on a figure. All of them can be mixed with each other. None has a seam on a ball. `Form` — The first pattern.

Construct with `MixedPattern(PatternForm Form)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `PatternForm Second { get; init; }` | Gets the second pattern. |
| `PatternMix Mix { get; init; }` | Gets how the two come together. |
| `PatternMask Mask { get; init; }` | Gets where they are seen. A figure and a band do not use it. |
| `float Repeat { get; init; } = 3f` | Gets how often the pattern comes again between the middle and the edge, or how many points, rays or arms it has. On a figure, it is how often it comes in one unit of the world, and on a band how often in the length of half its width. |
| `float SecondRepeat { get; init; } = 3f` | Gets the same for the second one. |
| `Vector2 Flow { get; init; }` | Gets how fast the pattern moves to the right and up, in halves of its size each second. The second one moves the other way, and slower. |
| `float Spin { get; init; }` | Gets how fast the pattern turns, in radians each second and counterclockwise. The second one turns the other way, and slower. |
| `float Stretch { get; init; }` | Gets how much the pattern gets larger and smaller again and again, from 0 to 1. |
| `float Wobble { get; init; }` | Gets how much the pattern swings like something under water, from 0 to 1. |
| `float Grown { get; init; } = 1f` | Gets how much of it is there, from 0 for nothing to 1 for all of it. While it grows or goes, its border shines. |
| `PatternGrowth Growth { get; init; }` | Gets which places come first when it grows. |
| `float Fill { get; init; }` | Gets how much of the color is also seen between the lines of the pattern, from 0 to 1. |
| `float RingWidth { get; init; } = 0.3f` | Gets how wide the ring of `PatternMask.Ring` is, or the bright middle of a band, as a part of the way to the edge. |

## PatternForm

[Source](../../src/Shvlchck.Graphics/PatternForm.cs) · [AI guide](../man/AI-Guide.md#cast-a-spell)

What a `MixedPattern` shows. The graphics card works it out with a formula, so it is sharp at any size. MixedPatterns.hlsli has the formulas and uses the same numbers. docs/dev/DEVELOPMENT.md says how to add one.

| Value | Behavior |
| --- | --- |
| `None = 0` | Nothing. As a second pattern, it leaves the first one as it is. |
| `Clouds = 1` | Soft lumps, such as mist or smoke. |
| `Flames = 2` | Tongues of fire that rise. |
| `Waves = 3` | Bright lines that swing and cross, like light on the ground of a pool. |
| `Swirl = 4` | Mist that is drawn around the middle. |
| `Sparks = 5` | Thin branches of electricity that never stand still. |
| `Frost = 6` | Feathers of ice, as on a cold window. |
| `Cracks = 7` | Ragged cracks between uneven pieces. |
| `Crystals = 8` | Flat pieces that each catch the light in their own way, like cut glass. |
| `Honeycomb = 9` | Fields with six sides. |
| `Scales = 10` | Round scales that cover each other in rows, like those of a dragon. |
| `Net = 11` | Straight lines that cross. |
| `Bubbles = 12` | Round bubbles of different sizes. |
| `Stars = 13` | Small stars that twinkle, each at its own time. |
| `Crosses = 14` | Plus signs of different sizes, such as for healing. |
| `Arrows = 15` | Arrows that point up, such as for getting stronger. Turned around, they point down. |
| `Runes = 16` | Rows of signs that are made of a few straight strokes and belong to no real writing. |
| `RuneRing = 17` | The same signs around the middle, between two thin circles. |
| `Seal = 18` | A star of long straight lines between two circles. `MixedPattern.Repeat` is the number of its points. |
| `Rings = 19` | Rings that lie in each other. |
| `Rays = 20` | Rays from the middle, of different lengths. `MixedPattern.Repeat` is their number. |
| `Spiral = 21` | Arms that wind around the middle. `MixedPattern.Repeat` is their number. |
| `Strands = 22` | Threads that wind around each other from left to right. |
| `Pulses = 23` | Bright pushes that run from left to right. |
| `Drips = 24` | Something thick that runs down in drops. |
| `Gleam = 25` | A bright slanted band, such as the shine that runs over a card. |
| `Falls = 26` | Long strands that hang down, such as falling water. Let it flow down for a waterfall. |

## PatternGrowth

[Source](../../src/Shvlchck.Graphics/PatternForm.cs) · [AI guide](../man/AI-Guide.md#cast-a-spell)

In which order the places of a `MixedPattern` appear when `MixedPattern.Grown` goes from 0 to 1.

| Value | Behavior |
| --- | --- |
| `Spots = 0` | In uneven spots, as if it burned away or froze over. |
| `Outward = 1` | From the middle to the edge. On a ball, it is from the top to the bottom. |
| `Upward = 2` | From the bottom to the top. |
| `Pieces = 3` | One piece after the other, such as the fields of a honeycomb. |
| `Around = 4` | Around the middle, as if somebody drew it, from the top on. |

## PatternHits

[Source](../../src/Shvlchck.Graphics/PatternHits.cs) · [AI guide](../man/AI-Guide.md#cast-a-spell)

The places where a `PatternPainting` was hit a moment ago. A ripple spreads from each of them. It keeps up to `Most` of them. It is a value, so a copy has hits of its own.

Start with `new PatternHits()` and call `Add` for each hit.

| Member | Behavior |
| --- | --- |
| `const int Most = 8` | The most hits at once. One more takes the place of the oldest. |
| `void Add(Vector3 direction, float age, bool isOnBall)` | Adds a hit. `direction` — Where it is, seen from the middle. On a ball, only its direction counts. On something flat, X and Y go from -1 to 1, from the left and the bottom to the right and the top. `age` — How much of the time of the ripple is over, from 0 to 1. `isOnBall` — Whether it is on a ball. |

## PatternMask

[Source](../../src/Shvlchck.Graphics/PatternForm.cs) · [AI guide](../man/AI-Guide.md#cast-a-spell)

Where a `MixedPattern` is seen.

| Value | Behavior |
| --- | --- |
| `Disk = 0` | In a circle with a soft edge. On a ball, it is all of it. |
| `Whole = 1` | On the whole rectangle or ball. |
| `Ring = 2` | In a ring. On a ball, it is a belt around its middle. |
| `Edge = 3` | Mostly at the edge, as on a bubble. |
| `FadesUp = 4` | Solid at the bottom, and gone at the top. |
| `Crystal = 5` | In the shape of a pointed crystal that stands upright. |
| `Gap = 6` | In a ragged gap that is pointed at its top and its bottom, as if something was torn. |

## PatternMix

[Source](../../src/Shvlchck.Graphics/PatternForm.cs) · [AI guide](../man/AI-Guide.md#cast-a-spell)

How the two patterns of a `MixedPattern` come together.

| Value | Behavior |
| --- | --- |
| `Both = 0` | Only where both are. |
| `Either = 1` | Wherever one of them is. |
| `Without = 2` | The first one, except where the second one is. |
| `Bends = 3` | The second one is not seen, but it bends the first one. |

## PatternPainting

[Source](../../src/Shvlchck.Graphics/PatternPainting.cs) · [AI guide](../man/AI-Guide.md#cast-a-spell)

A `MixedPattern` on something flat, such as a magic circle or a portal, on a ball, such as a shield, or on a band, such as a beam. Draw it with `Frame.Draw(in PatternPainting)` or `Frame.Draw(in PatternPainting, ReadOnlySpan<RibbonPoint>)`. It hides nothing, and solid things in front of it hide it. It does not take the light of the world. `Pattern` — What it shows. `Size` — How wide and high it is, in units of the world. A ball is as large as its width. A band does not use it.

Construct with `PatternPainting(MixedPattern Pattern, Vector2 Size)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `Vector3 Position { get; init; }` | Gets where its center is. |
| `float Rotation { get; init; }` | Gets how far it is turned, in radians and counterclockwise. A ball turns around its upright axis. The pixels of pixel art stay straight. |
| `SpriteFacing Facing { get; init; } = SpriteFacing.Camera` | Gets which way it faces. |
| `bool LiesOnGround { get; init; }` | Gets whether it lies on the ground, where its top points away from the positive Z direction. It then faces nothing. |
| `Vector3? WallDirection { get; init; }` | Gets which way it looks when it stands like a wall or hangs on one, or null for something that is not a wall. With a flat camera, a wall is seen at a slant, because it would only be a line otherwise. |
| `bool IsBall { get; init; }` | Gets whether it covers a ball. One sees its front and, weaker, its back. |
| `Color Color { get; init; } = Color.White` | Gets the color. Its alpha is how much of it is seen. |
| `Color HotColor { get; init; } = Color.White` | Gets the color where the pattern is brightest. |
| `float Heat { get; init; } = 1f` | Gets how much it gives light by itself, from 0 to 1. |
| `float Brightness { get; init; } = 1f` | Gets how bright its own light is. More than 1 counts only in a picture with `BrightLight`. |
| `float Halo { get; init; }` | Gets how strong the soft light around it is, from 0 for none to 1. It needs `WorldEffects` or `BrightLight`. |
| `float LightCover { get; init; } = 0.5f` | Gets how much light covers what is behind it, from 0 for not at all, as real light, to 1 for fully. |
| `float Seconds { get; init; }` | Gets how much time went by, in seconds. The pattern moves with it. |
| `float Seed { get; init; }` | Gets a number from 0 to 1 that makes this one look different from others. |
| `float GroundGlow { get; init; }` | Gets how far from the ground and other solid things its edge glows, in units of the world, or 0 for no such glow. With a flat camera, it also needs `GroundHeight`. |
| `float? GroundHeight { get; init; }` | Gets how high the ground is, or null when there is none. Below it, nothing is painted. Only a flat camera needs it. |
| `float Softness { get; init; }` | Gets how far something solid must be behind it so that it is seen fully, in units of the world. So it fades where it meets the ground. 0 lets the ground cut it off. It needs a perspective camera. |
| `PatternHits Hits { get; init; }` | Gets where it was hit. |
| `PaintingLook Look { get; init; }` | Gets how it is drawn. The outline makes no difference. |
| `int Layer { get; init; }` | Gets the draw layer. |
| `Vector3 FindHitPlace(Vector3 place, bool isFlatWorld)` | Gives a place near the painting as `PatternHits.Add` wants it. `place` — The place in the world, or in the picture for a flat camera. For a ball, it can be inside or outside. `isFlatWorld` — Whether the camera is a flat one. The place is then on the front of a ball. |

## RibbonEdge

[Source](../../src/Shvlchck.Graphics/Ribbon.cs) · [AI guide](../man/AI-Guide.md#make-a-hit-feel-strong)

One place of a `Ribbon` between two ways. `Inner` — Where the inner way is, such as the handle of a sword. `Outer` — Where the outer way is, such as its tip. `Color` — The color. Its alpha is how much of the band is seen.

Construct with `RibbonEdge(Vector3 Inner, Vector3 Outer, Color Color)`. The arguments are init-only properties and deconstruct in that order.

## Silhouette

[Source](../../src/Shvlchck.Graphics/Silhouette.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

The shape of a sprite or a mesh in one color, such as for a figure that flashes white when it is hit, or an outline around it. Draw it with `Frame.Draw(in Silhouette, in Sprite)` or `Frame.Draw(in Silhouette, in MeshInstance)`, beside the thing itself. It shines by itself, so it has the same color at night, and no haze changes it. `Color` — The color. Less alpha lets more of what is behind it through.

Construct with `Silhouette(Color Color)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `SilhouettePart Part { get; init; }` | Gets what of the shape is drawn. |
| `float Width { get; init; } = 0.05f` | Gets how wide an edge is, in units of the world. It is never thinner than a pixel of the picture, and in pixel art always whole pixels of the art. The inside does not use it. |
| `float HiddenFrom { get; init; } = 0.5f` | Gets how far in front of it something solid must be to hide it, in units of the world. Choose about half the size of the figure, or its own arm would hide it. Only `SilhouettePart.HiddenEdge` and `SilhouettePart.HiddenInside` use it. |
| `SilhouettePattern? Pattern { get; init; }` | Gets a pattern on the shape, or null for one plain color. An edge does not have one. |

## SilhouettePart

[Source](../../src/Shvlchck.Graphics/Silhouette.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

What a `Silhouette` draws.

| Value | Behavior |
| --- | --- |
| `Inside` | All of the shape. Draw it after the thing itself, which it covers. |
| `Edge` | A line around the shape. For a figure of several sprites, draw the lines of all of them before the sprites. A mesh must be closed, such as a box, and where one mesh is in front of another, there is a line between them. |
| `HiddenInside` | All of the shape where something solid is in front of it. With `HiddenEdge`, it shows a figure behind a wall. Draw the edges of all parts of a figure first, and then their insides. |
| `HiddenEdge` | A line around the shape where something solid is in front of it. Only meshes and the depth between them hide something. |

## SilhouettePattern

[Source](../../src/Shvlchck.Graphics/SilhouettePattern.cs) · [AI guide](../man/AI-Guide.md#cast-a-spell)

A pattern on the shape of a sprite or a mesh, such as frost on a figure that froze. It sticks to the figure when that moves. `MixedPattern.Repeat` is how often it comes in one unit of the world. The mask makes no difference. `Pattern` — What it shows. `MixedPattern.Fill` is how much of the color is between its lines.

Construct with `SilhouettePattern(MixedPattern Pattern)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `Color HotColor { get; init; } = Color.White` | Gets the color where the pattern is brightest. |
| `float Heat { get; init; } = 1f` | Gets how much it gives light by itself, from 0 for the light of the world to 1. In a world with depth, all of the shape gets the same light, without shadows. |
| `float Seconds { get; init; }` | Gets how much time went by, in seconds. The pattern moves with it. |
| `float Seed { get; init; }` | Gets a number from 0 to 1 that makes this one look different from others. |
| `Vector3? Center { get; init; }` | Gets the middle of the whole figure, or null for that of the sprite or mesh. Give all sprites of a figure the same, so that the pattern goes on from one to the next and grows over all of them together. |
| `float Reach { get; init; } = 0.75f` | Gets how far it is from the middle of the figure to its top, in units of the world. The pattern grows over this way. |
| `PaintingLook Look { get; init; }` | Gets how it is drawn. The outline makes no difference. On a pixelated texture, the pattern has the pixels of that one. |

## Surroundings

[Source](../../src/Shvlchck.Graphics/Surroundings.cs) · [AI guide](../man/AI-Guide.md#metal-glass-wood-and-ground)

A picture of everything around one place, which things with a `Material` mirror. Give it to `Frame.UseSurroundings`. The engine takes it from what the game draws on the first picture with it, and again when the game calls `TakeAgain`. Between that, it costs nothing. So it does not show what moved since. Water, glass, what is on the screen, and what bends the picture are not in it. A thing that has the place inside it is not either. Keep one for the whole game, and give it another `Place` in the next room.

Create with `new Surroundings()`.

| Member | Behavior |
| --- | --- |
| `Vector3 Place { get; set; }` | Gets or sets where the picture is taken, such as the middle of the room or a place above the street. A new place counts when the picture is taken again. `ArgumentException` — Thrown when a part is not an ordinary number. |
| `Vector3? RoomFrom { get; }` | Gets the lowest corner of the room, or null when what is around is far away. |
| `Vector3? RoomTo { get; }` | Gets the highest corner of the room, or null when what is around is far away. |
| `int Size { get; set; } = 256` | Gets or sets how wide and high each of the six sides of the picture is, in pixels. It must be 32, 64, 128, 256, 512 or 1024. More is sharper, and each step up takes four times as much memory and time. With 256, it takes 8 megabytes on the graphics card. A new size counts when the picture is taken again. `ArgumentOutOfRangeException` — Thrown when it is another number. |
| `bool IsSpread { get; set; }` | Gets or sets whether taking the picture is spread over seven pictures of the game, so that none of them takes much longer. Until it is done, things mirror the one from before, or the sky. Without that, all of it happens at once, which is right while a room loads. |
| `void SetRoom(Vector3 from, Vector3 to)` | Says where the walls, the floor and the ceiling are. What is mirrored then is in the right place everywhere in the room, and not only at `Place`. For a floor in the open, a wide and high room whose bottom is the floor is good. `from` — The corner with the lowest X, Y and Z. `to` — The corner with the highest X, Y and Z. `ArgumentException` — Thrown when a part is not an ordinary number, or the room is not wide, high or deep. |
| `void RemoveRoom()` | Forgets the room, so that what is mirrored counts as far away. |
| `void TakeAgain()` | Takes the picture again when the next picture of the game is drawn, such as after a door has opened. |

***

❰ [Back to the API reference](README.md)
