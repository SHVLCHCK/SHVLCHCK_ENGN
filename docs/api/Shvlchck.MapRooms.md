❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.MapRooms</h1>

</div>

Builds 3D rooms and models from maps and shapes. It also places things along walls. It uses [Shvlchck.Core](Shvlchck.Core.md), [Shvlchck.Graphics](Shvlchck.Graphics.md), [Shvlchck.TileMaps](Shvlchck.TileMaps.md).

| Type | What it does |
| --- | --- |
| [ModelSurfaceKind](#modelsurfacekind) | What makes some pieces look alike, so that they can be one shape on the graphics card. |
| [ModelSurface](#modelsurface) | A shape made of all pieces that look alike. |
| [ModelBuilder](#modelbuilder) | Makes shapes from models. |
| [PieceShape](#pieceshape) | The kind of a piece of a model. |
| [PieceModel](#piecemodel) | A thing that is made of simple shapes. |
| [ModelPiece](#modelpiece) | A simple shape of a model. |
| [ModelShelf](#modelshelf) | Makes shapes on the graphics card from the models of a `ModelsFile`. |
| [ModelMeshes](#modelmeshes) | The shapes of one or many models on the graphics card. |
| [ModelsFile](#modelsfile) | Things that are made of simple shapes, such as barrels, lanterns and houses: the contents of a file such as `models.json`. |
| [PictureShelf](#pictureshelf) | Keeps the pictures that all rooms share, so that going into a room reads no file and makes only its shapes. |
| [RoomLook](#roomlook) | How the 3D shapes of rooms look. |
| [RoomPictures](#roompictures) | The pictures of a room. |
| [RoomCorners](#roomcorners) | How dark the corners of a room are. |
| [RoomEdges](#roomedges) | The edges of walls. |
| [RoomKind](#roomkind) | What is different at tiles with a certain mark. |
| [RoomPatch](#roompatch) | A patch of other ground, with a round and uneven edge. |
| [RoomHole](#roomhole) | A hole in the ground. |
| [RoomRim](#roomrim) | The rim of a round hole. |
| [RoomMeshes](#roommeshes) | The shapes of a room on the graphics card, with their pictures. |
| [RoomSurface](#roomsurface) | Everything in a room that has the same picture. |
| [RoomShapes](#roomshapes) | Makes the ground, walls, pillars and holes of a room in 3D from a map that is seen from above. |
| [RoomSurfaceCorner](#roomsurfacecorner) | A corner of a shape with a repeating picture. |
| [RoomSurfaceBuilder](#roomsurfacebuilder) | Collects flat shapes and strips with the same repeating picture for one `MeshData`. |
| [WallThingPlace](#wallthingplace) | Where something can be that only makes a room look lived in. |
| [WallThing](#wallthing) | Something that stands or hangs around in a room. |
| [PlacedWallThing](#placedwallthing) | A thing at its place. |
| [WallThings](#wallthings) | Chooses where things stand and hang in a room. |

## ModelSurfaceKind

[Source](../../src/Shvlchck.MapRooms/ModelBuilder.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`readonly record struct ModelSurfaceKind(string? Picture, bool Glows, bool IsLine)`

What makes some pieces look alike, so that they can be one shape on the graphics card. `Picture` — The picture on them, or null for plain colors. `Glows` — Whether they shine by themselves. `IsLine` — Whether they are the dark line around other pieces.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## ModelSurface

[Source](../../src/Shvlchck.MapRooms/ModelBuilder.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`sealed record ModelSurface(ModelSurfaceKind Kind, MeshData Shape)`

A shape made of all pieces that look alike. `Kind` — What makes them look alike. `Shape` — The shape, in its place in the world.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## ModelBuilder

[Source](../../src/Shvlchck.MapRooms/ModelBuilder.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`sealed class ModelBuilder(float usualLine, Color lineColor, float tilesPerPicture)`

Makes shapes from models. Many models can go into the same builder, for example everything that stands in a room, and then need only a few shapes on the graphics card together. The dark line around a piece is the same piece a little larger and inside out. The card never draws the back of a shape, so only what looks out behind the piece is seen. `usualLine` — How wide the dark line around a piece is when its model does not say it. `lineColor` — Its color. `tilesPerPicture` — How many tiles wide and high one picture is.

Pass the arguments shown above.

| Member | What it does |
| --- | --- |
| `void Add(PieceModel model, Vector3 place, float degrees = 0f, float size = 1f)` | Adds a model. `model` — The model. `place` — Where the middle of its lower side is in the world. `degrees` — How far it is turned to the left, seen from above. `size` — How large it is. 1 is as large as in its file. `ArgumentNullException` if `model` is null. |
| `IReadOnlyList<ModelSurface> Build()` | Gives one shape for each kind of surface. **Returns** The shapes. A `ModelShelf` puts them onto the graphics card. |

Given `ModelBuilder builder, PieceModel model`.

```csharp
builder.Add(model, Vector3.Zero);
var surfaces = builder.Build();
```

## PieceShape

[Source](../../src/Shvlchck.MapRooms/ModelPiece.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`enum PieceShape`

The kind of a piece of a model.

Use `PieceShape.Box` or another value below.

| Value | What it does |
| --- | --- |
| `Box = 0` | A box, a beam or a stone. |
| `Ball = 1` | A ball, or an egg when its sides are not equally long. |
| `Roof = 2` | A roof with two sides that slope to the front and the back. |
| `Round = 3` | A pillar, a barrel or a root: round, and thinner at its upper end when it says so. |

## PieceModel

[Source](../../src/Shvlchck.MapRooms/ModelPiece.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`sealed record PieceModel`

A thing that is made of simple shapes. Use it as the type of a property in a data file. A unit of the world is one tile.

Create it with `new PieceModel { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required IReadOnlyList<ModelPiece> Pieces { get; init; }` | Gets its pieces. |
| `float? Line { get; init; }` | Gets how wide the dark line around each piece is, in tiles, or null for the usual line. Leave it out for the usual line, and 0 is none. In a data file, minimum `0`, maximum `0.2`. |

## ModelPiece

[Source](../../src/Shvlchck.MapRooms/ModelPiece.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`sealed record ModelPiece`

A simple shape of a model.

Create it with `new ModelPiece { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required PieceShape Shape { get; init; }` | Gets what it is. |
| `required IReadOnlyList<float> At { get; init; }` | Gets the middle of its lower side: to the right, up, and to the back. |
| `required IReadOnlyList<float> Size { get; init; }` | Gets its width, height and depth. |
| `required Color Color { get; init; }` | Gets its color. |
| `string? Picture { get; init; }` | Gets the picture on it, or null for a plain color. Leave it out for a plain color. |
| `float? TopShare { get; init; }` | Gets how wide its upper end is, as a part of its lower end, or null for as wide. Leave it out for 1. In a data file, minimum `0`, maximum `3`. |
| `IReadOnlyList<float>? Turned { get; init; }` | Gets how it is turned, in degrees, or null for upright. Leave it out for upright. |
| `bool? Glows { get; init; }` | Gets whether it shines by itself. Null means no. Leave it out for a usual piece. |

## ModelShelf

[Source](../../src/Shvlchck.MapRooms/ModelShelf.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`sealed class ModelShelf(ModelsFile file, PictureShelf pictures, GraphicsDevice graphics)`

Makes shapes on the graphics card from the models of a `ModelsFile`. `file` — The models. `pictures` — The pictures. `graphics` — The graphics card.

Pass the arguments shown above.

| Member | What it does |
| --- | --- |
| `PieceModel Get(string name)` | Gives a model. `name` — Its name. `ArgumentException` — Thrown when there is none with this name. The message lists those that there are. **Returns** The model. |
| `ModelBuilder CreateBuilder()` | Creates a builder for many models that never move, such as everything that stands in a room. They are then drawn together. **Returns** The empty builder, for `Create(ModelBuilder)`. |
| `ModelMeshes Create(string name)` | Makes the shapes of one model, whose middle is at the place 0. `name` — Its name. `ArgumentException` — Thrown when there is no such model. **Returns** The shapes. Dispose them when nothing draws them anymore. |
| `ModelMeshes Create(ModelBuilder builder)` | Makes the shapes of everything in a builder. `builder` — The builder. **Returns** The shapes. Dispose them when nothing draws them anymore. `ArgumentNullException` if `builder` is null. |

Given `ModelShelf shelf, string name`.

```csharp
using var meshes = shelf.Create(name);
```

## ModelMeshes

[Source](../../src/Shvlchck.MapRooms/ModelShelf.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`sealed class ModelMeshes : IDisposable`

The shapes of one or many models on the graphics card.

Get it from `ModelShelf.Create`. Dispose it when you finish using it.

| Member | What it does |
| --- | --- |
| `void Dispose()` | Frees the shapes. The pictures stay. |
| `void Draw(Frame frame)` | Draws all of it where it was put into its builder. `frame` — The frame. `ArgumentNullException` if `frame` is null. |
| `void Draw(Frame frame, Vector3 place, Quaternion turn, float height = 1f)` | Draws all of it at a place. `frame` — The frame. `place` — Where it is. `turn` — How it is turned. `height` — How high it is. 1 is as high as in its file. `ArgumentNullException` if `frame` is null. |

## ModelsFile

[Source](../../src/Shvlchck.MapRooms/ModelsFile.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`sealed record ModelsFile`

Things that are made of simple shapes, such as barrels, lanterns and houses: the contents of a file such as `models.json`. A `ModelShelf` makes them.

Load it with `ModelsFile.Load`.

| Member | What it does |
| --- | --- |
| `static DataFormat<ModelsFile> Format { get; }` | Gets the format. Read the file with `Load`, which finds more mistakes. Format version 1. |
| `required Color LineColor { get; init; }` | Gets the color of the dark line around everything. |
| `required float Line { get; init; }` | Gets how wide that line usually is, in tiles. In a data file, minimum `0`, maximum `0.2`. |
| `required float TilesPerPicture { get; init; }` | Gets how many tiles wide and high one picture is. In a data file, minimum `0.1`, maximum `100`. |
| `required IReadOnlyDictionary<string, PieceModel> Models { get; init; }` | Gets the models, by their names. |
| `static ModelsFile Load(GameData data, string fileName)` | Reads the file and finds the mistakes that no schema can find. `data` — The game's data. `fileName` — The file, such as `models.json`. `ShvlchckException` — Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns. **Returns** The models. `ArgumentNullException` if `data` is null. |
| `IEnumerable<string> ListPictures()` | Lists all pictures of the models, for `PictureShelf.Prepare`. **Returns** The names of the pictures, each once. |

## PictureShelf

[Source](../../src/Shvlchck.MapRooms/PictureShelf.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`sealed class PictureShelf(GameData data, GraphicsDevice graphics)`

Keeps the pictures that all rooms share, so that going into a room reads no file and makes only its shapes. Create one for the whole game. `data` — The game's data. `graphics` — The graphics card.

Pass the arguments shown above.

| Member | What it does |
| --- | --- |
| `Texture Get(string fileName)` | Gives a picture. The first time, it is read from its file. `fileName` — The file. `ShvlchckException` — Thrown when the file is missing or is not a picture. **Returns** The picture. It stays on the graphics card, so nobody else frees it. |
| `void Prepare(IEnumerable<string> fileNames)` | Reads pictures before the first room is there, so that no room has to wait for one. `fileNames` — The files, such as from `RoomLook.ListPictures` and `ModelsFile.ListPictures`. `ShvlchckException` — Thrown when a file is missing or is not a picture. `ArgumentNullException` if `fileNames` is null. |

## RoomLook

[Source](../../src/Shvlchck.MapRooms/RoomLook.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`sealed record RoomLook`

How the 3D shapes of rooms look. Use it as the type of a property in a data file. A unit of the world is one tile.

Create it with `new RoomLook { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float WallHeight { get; init; }` | Gets how high walls are, in tiles. In a data file, minimum `0.05`, maximum `20`. |
| `required float FrontWallHeight { get; init; }` | Gets how high the walls between the viewer and the room are, in tiles. In a data file, minimum `0.05`, maximum `20`. |
| `required RoomPictures Pictures { get; init; }` | Gets the pictures of the ground and the walls. |
| `required float TilesPerPicture { get; init; }` | Gets how many tiles wide and high one picture is. In a data file, minimum `0.1`, maximum `100`. |
| `required RoomCorners Corners { get; init; }` | Gets the soft darkness where the ground meets a wall. |
| `required RoomEdges Edges { get; init; }` | Gets the lighter edge around the upper side of walls. |
| `required IReadOnlyDictionary<string, RoomKind> Kinds { get; init; }` | Gets what is different at tiles with a mark, by the name of the mark. |
| `IEnumerable<string> ListPictures()` | Lists all pictures that a room can have, for `PictureShelf.Prepare`. **Returns** The names of the pictures, each once. |

## RoomPictures

[Source](../../src/Shvlchck.MapRooms/RoomLook.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`sealed record RoomPictures`

The pictures of a room.

Create it with `new RoomPictures { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Ground { get; init; }` | Gets the picture of the ground. |
| `required string Sides { get; init; }` | Gets the picture of the sides of walls. |
| `required string Top { get; init; }` | Gets the picture of the upper side of walls. |

## RoomCorners

[Source](../../src/Shvlchck.MapRooms/RoomLook.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`sealed record RoomCorners`

How dark the corners of a room are.

Create it with `new RoomCorners { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float Darkness { get; init; }` | Gets how dark it is where the ground meets a wall, from 0 to 1. In a data file, minimum `0`, maximum `1`. |
| `required float Reach { get; init; }` | Gets how far the darkness reaches, in tiles. In a data file, minimum `0.01`, maximum `1`. |
| `required float DarknessOutside { get; init; }` | Gets how dark the foot of a wall is on the outside of the room, from 0 to 1. In a data file, minimum `0`, maximum `1`. |

## RoomEdges

[Source](../../src/Shvlchck.MapRooms/RoomLook.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`sealed record RoomEdges`

The edges of walls.

Create it with `new RoomEdges { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float Width { get; init; }` | Gets how wide the edges are, in tiles. In a data file, minimum `0`, maximum `0.5`. |
| `required float DarknessInside { get; init; }` | Gets how much darker the rest of the upper side is, from 0 to 1. In a data file, minimum `0`, maximum `1`. |

## RoomKind

[Source](../../src/Shvlchck.MapRooms/RoomLook.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`sealed record RoomKind`

What is different at tiles with a certain mark. Everything that is left out stays as it is.

Use `new RoomKind()`.

| Member | What it does |
| --- | --- |
| `float? Height { get; init; }` | Gets how high the tile is, in tiles, or null for as high as without the mark. In a data file, minimum `0.05`, maximum `20`. |
| `RoomHole? Hole { get; init; }` | Gets the hole that is there, or null. |
| `RoomPatch? Patch { get; init; }` | Gets the other ground, or null. |
| `string? Top { get; init; }` | Gets the picture of the ground or the upper side, or null for the usual one. |
| `string? Sides { get; init; }` | Gets the picture of the sides, or null for the usual one. |

## RoomPatch

[Source](../../src/Shvlchck.MapRooms/RoomLook.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`sealed record RoomPatch`

A patch of other ground, with a round and uneven edge.

Create it with `new RoomPatch { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Picture { get; init; }` | Gets the picture of the patch. |
| `required float Unevenness { get; init; }` | Gets how uneven its edge is. In a data file, minimum `0`, maximum `0.45`. |
| `required float RimWidth { get; init; }` | Gets how wide its rim is, in tiles. In a data file, minimum `0`, maximum `0.4`. |
| `required float RimDarkness { get; init; }` | Gets how dark its rim is, from 0 to 1. In a data file, minimum `0`, maximum `1`. |

## RoomHole

[Source](../../src/Shvlchck.MapRooms/RoomLook.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`sealed record RoomHole`

A hole in the ground.

Create it with `new RoomHole { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float Depth { get; init; }` | Gets how deep the hole is, in tiles. In a data file, minimum `0.05`, maximum `20`. |
| `RoomRim? RoundRim { get; init; }` | Gets the rim of a round hole, or null for a hole with the corners of its tiles. |

## RoomRim

[Source](../../src/Shvlchck.MapRooms/RoomLook.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`sealed record RoomRim`

The rim of a round hole.

Create it with `new RoomRim { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float Width { get; init; }` | Gets how wide the rim is, in tiles. In a data file, minimum `0.01`, maximum `0.45`. |
| `required float Height { get; init; }` | Gets how high its middle is, in tiles. In a data file, minimum `0`, maximum `1`. |
| `required string Picture { get; init; }` | Gets its picture. |

## RoomMeshes

[Source](../../src/Shvlchck.MapRooms/RoomMeshes.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`sealed class RoomMeshes : IDisposable`

The shapes of a room on the graphics card, with their pictures. Make them once when a room begins, draw them in each picture, and dispose them when the next room begins.

Use the constructor below. Dispose it when you finish using it.

| Member | What it does |
| --- | --- |
| `RoomMeshes(IEnumerable<RoomSurface> shapes, PictureShelf pictures, GraphicsDevice graphics, IReadOnlyCollection<string>? keepsMarks = null)` | Puts the shapes of a room onto the graphics card. `shapes` — The shapes, from `RoomShapes.Build`. `pictures` — The pictures. `graphics` — The graphics card. `keepsMarks` — The names of the pictures whose ground keeps footprints and other marks, or null for none. `ArgumentNullException` if `shapes` is null. `ArgumentNullException` if `pictures` is null. `ArgumentNullException` if `graphics` is null. |
| `void Dispose()` | Frees the shapes. The pictures stay, because the next room needs them too. |
| `void Draw(Frame frame, Vector3 moved = default)` | Draws the room. `frame` — The frame. `moved` — How far it is from its place, such as for a wall that moves. Left out, it is at its place. `ArgumentNullException` if `frame` is null. |

Given `TileMap map, RoomLook look, PictureShelf pictures, GraphicsDevice graphics`.

```csharp
var shapes = RoomShapes.Build(map, look);
using var room = new RoomMeshes(shapes, pictures, graphics);
```

## RoomSurface

[Source](../../src/Shvlchck.MapRooms/RoomShapes.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`sealed record RoomSurface(string Picture, MeshData Shape)`

Everything in a room that has the same picture. `Picture` — The name of the picture. `Shape` — The shape, in its place in the world.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## RoomShapes

[Source](../../src/Shvlchck.MapRooms/RoomShapes.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`static class RoomShapes`

Makes the ground, walls, pillars and holes of a room in 3D from a map that is seen from above. What is where is in the map, and how it looks is in a `RoomLook`. It also turns places of the map into places in the world. Column 0 begins at X = 0, and row 0 at Z = 0. Rows go away from the viewer, so the place (x, y) of the map is at (x, 0, -y) in the world. One tile is 1 long. A `RoomMeshes` draws the shapes.

Call the methods on `RoomShapes` directly.

| Member | What it does |
| --- | --- |
| `static IReadOnlyList<RoomSurface> Build(TileMap map, RoomLook look)` | Makes the shapes of a room. `map` — The map, seen from above. The viewer is below its first row. `look` — How it looks. `ArgumentException` — Thrown when the tiles of a round hole are not a rectangle. **Returns** One shape for each picture, sorted by the name of the picture. `ArgumentNullException` if `map` is null. `ArgumentNullException` if `look` is null. |
| `static Vector3 ToWorld(Vector2 place, float height = 0f)` | Puts a place of the map into the world. `place` — The place, in tiles. `height` — How high it is above the ground. **Returns** The place in the world. |
| `static Vector2 ToGround(Vector2 place)` | Turns a place or a direction of the map into one on the ground of the world, as X and Z. `place` — The place or direction, in tiles. **Returns** X and Z in the world. |
| `static Vector2 ToMap(Vector3 direction)` | Turns a direction in the world into one on the map. How far it goes up does not count. `direction` — The direction in the world. **Returns** The direction on the map. |

Given `TileMap map, RoomLook look`.

```csharp
var surfaces = RoomShapes.Build(map, look);
```

## RoomSurfaceCorner

[Source](../../src/Shvlchck.MapRooms/RoomSurfaceBuilder.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`readonly record struct RoomSurfaceCorner(Vector3 Place, Vector2 OnPicture, float Brightness)`

A corner of a shape with a repeating picture. `Place` — Where it is in the world. `OnPicture` — The place on the picture, in tiles to the right and down. `Brightness` — How bright it is, from 0 for black to 1.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

| Member | What it does |
| --- | --- |
| `static RoomSurfaceCorner OnGround(Vector3 place, float brightness)` | Creates a corner on the ground, where the picture is laid out once over the whole world. `place` — Where it is in the world. `brightness` — How bright it is, from 0 for black to 1. **Returns** The corner. |

## RoomSurfaceBuilder

[Source](../../src/Shvlchck.MapRooms/RoomSurfaceBuilder.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`sealed class RoomSurfaceBuilder(float tilesPerPicture)`

Collects flat shapes and strips with the same repeating picture for one `MeshData`. A game needs it only for shapes of its own, because `RoomShapes` makes those of rooms. `tilesPerPicture` — How many tiles wide and high one picture is.

Pass the arguments shown above.

| Member | What it does |
| --- | --- |
| `void AddFlat(ReadOnlySpan<RoomSurfaceCorner> corners)` | Adds a flat shape without dents. Seen from the front, its corners go counterclockwise. `corners` — Three or more corners. |
| `void AddStrip(ReadOnlySpan<RoomSurfaceCorner> first, ReadOnlySpan<RoomSurfaceCorner> second)` | Adds a strip between two lines with as many corners each. The light sees it as one round surface. Seen from the front, the second line is to the left of the first one. `first` — The first line. `second` — The second line, with as many corners. `ArgumentException` — Thrown when the lines do not have the same number of corners. |
| `MeshData Build()` | Makes the shape from everything that was added. **Returns** The shape. |

## WallThingPlace

[Source](../../src/Shvlchck.MapRooms/WallThings.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`enum WallThingPlace`

Where something can be that only makes a room look lived in.

Use `WallThingPlace.BackWall` or another value below.

| Value | What it does |
| --- | --- |
| `BackWall = 0` | On the side of a wall that the viewer sees, with its back to the wall. |
| `WallTop = 1` | On top of a wall, behind which nobody can be. |
| `Pillar = 2` | On the front of a pillar. |

## WallThing

[Source](../../src/Shvlchck.MapRooms/WallThings.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`sealed record WallThing`

Something that stands or hangs around in a room. Use it as the type of a property in a data file.

Create it with `new WallThing { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Model { get; init; }` | Gets the name of its model. |
| `required WallThingPlace At { get; init; }` | Gets where it is. |
| `int? TilesWide { get; init; }` | Gets how many tiles of a wall it needs beside each other, or null for one. Leave it out for one. In a data file, minimum `1`, maximum `8`. |
| `required float Share { get; init; }` | Gets how likely it is at a place where it fits, from 0 to 1. In a data file, minimum `0`, maximum `1`. |

## PlacedWallThing

[Source](../../src/Shvlchck.MapRooms/WallThings.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`readonly record struct PlacedWallThing(WallThing Thing, Vector2 Place, bool IsOnWall, int FirstColumn, int Row)`

A thing at its place. `Thing` — What it is. `Place` — Where the middle of its lower side is on the map. At a wall, it is on the line between the wall and the ground. `IsOnWall` — Whether it stands on top of the wall instead of on the ground. `FirstColumn` — The first tile of the wall that it needs. `Row` — The row of that tile.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## WallThings

[Source](../../src/Shvlchck.MapRooms/WallThings.cs) · [AI guide](../man/AI-Guide.md#a-room-from-a-map)

`static class WallThings`

Chooses where things stand and hang in a room. They are only at walls and on them, so they never block a way.

Call the methods on `WallThings` directly.

| Member | What it does |
| --- | --- |
| `static IReadOnlyList<PlacedWallThing> Place(TileMap map, IReadOnlySet<(int Column, int Row)> pillars, IReadOnlySet<(int Column, int Row)> keepFree, IReadOnlyList<WallThing> things, int seed)` | Places the things of a room. The same number always gives the same places. `map` — The room, with everything that is solid. `pillars` — The tiles that are pillars. Nothing else is placed on them. `keepFree` — The tiles of walls that have to stay empty, such as those beside a door and behind a torch. `things` — What there is. `seed` — A number that chooses the places. **Returns** The things at their places, in an order that is always the same. `ArgumentNullException` if `map` is null. `ArgumentNullException` if `pillars` is null. `ArgumentNullException` if `keepFree` is null. `ArgumentNullException` if `things` is null. |

***

❰ [Back to the API reference](README.md)
