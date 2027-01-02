❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.MapViews</h1>

</div>

Draws maps from above or from the side. It orders figures and scenery so that one can pass behind another. It uses [Shvlchck.Animation](Shvlchck.Animation.md), [Shvlchck.Core](Shvlchck.Core.md), [Shvlchck.Graphics](Shvlchck.Graphics.md), [Shvlchck.TileMaps](Shvlchck.TileMaps.md).

| Type | What it does |
| --- | --- |
| [FarPicture](#farpicture) | A picture far behind a map that is seen from the side, for data files. |
| [MapFigureAnimations](#mapfigureanimations) | The animations of one kind of figure on a map that is seen from above, drawn from 16 sides. |
| [MapFigureLook](#mapfigurelook) | How one kind of figure looks on a map that is seen from above, for data files. |
| [MapFigureMotion](#mapfiguremotion) | Knows which picture of one figure shows on a map that is seen from above. |
| [MapFigurePicture](#mapfigurepicture) | The pictures of one kind of figure on the graphics card, with the shadow on the ground. |
| [MapGround](#mapground) | Draws the ground, the walls and the things of a map that is seen from above. |
| [MapGroundFile](#mapgroundfile) | The contents of a `ground.json`: where the pictures of the ground, the walls and the things of a map are that is seen from above. |
| [MapPiece](#mappiece) | A thing that has a file with its pieces, such as one from the library, for data files. |
| [MapFence](#mapfence) | How a fence looks at its corners and ends, and where it goes up and down, for data files. |
| [PatternPlace](#patternplace) | The upper left corner of a pattern in a picture, for data files. |
| [MapThing](#mapthing) | A thing that stands or lies on the ground, for data files. |
| [MapLayers](#maplayers) | The draw layers of a map with tiles, from the farthest to the nearest. |
| [StandingKind](#standingkind) | What stands on the ground of a map that is seen from above. |
| [Standing](#standing) | Something that stands on the ground. |
| [MapOrder](#maporder) | Sorts what stands on the ground from the back to the front. |
| [MapPerson](#mapperson) | Somebody who stands on the map. |
| [MapPeople](#mappeople) | Draws the people who stand on a map and talk. |
| [SidePose](#sidepose) | What somebody who is seen from the side can do in a picture. |
| [SideFigureLook](#sidefigurelook) | How one kind of figure looks. |
| [SideFigurePicture](#sidefigurepicture) | The pictures of one kind of figure on the graphics card. |
| [SideFigureMotion](#sidefiguremotion) | Knows which picture of one figure shows. |
| [SideGround](#sideground) | Draws the ground and the things of a map that is seen from the side. |
| [SideGroundFile](#sidegroundfile) | The contents of a `ground.json`: where the pictures of the ground and the things of a map are that is seen from the side. |
| [SideMapPiece](#sidemappiece) | A thing that has a file with its pieces, such as one from the library, for data files. |
| [SideShape](#sideshape) | The pieces for one shape of a tile, for data files. |
| [SidePart](#sidepart) | A part of the picture, and where it belongs on a tile, for data files. |
| [TilesInView](#tilesinview) | Finds the tiles that a picture shows. |
| [WalkingPicture](#walkingpicture) | Draws one person who stands and walks on a map that is seen from above, with their shadow. |

## FarPicture

[Source](../../src/Shvlchck.MapViews/FarPicture.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`sealed record FarPicture`

A picture far behind a map that is seen from the side, for data files.

Create it with `new FarPicture { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Picture { get; init; }` | Gets the name of the picture. |
| `required float Speed { get; init; }` | Gets how fast it moves compared to the map. In a data file, minimum `0`, maximum `1`. |
| `static ScrollingBackground LoadAll(GameData data, IEnumerable<FarPicture> pictures, float pixelsPerTile, GraphicsDevice graphics)` | Loads all pictures behind a map. Draw them on `MapLayers.FarPictures`. `data` — The game's data. `pictures` — The pictures, from the farthest to the nearest. `pixelsPerTile` — How many of their pixels are on one tile. `graphics` — The graphics card. `ShvlchckException` — Thrown when a picture is missing or damaged. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `pictures` is null. `ArgumentNullException` if `graphics` is null. |

## MapFigureAnimations

[Source](../../src/Shvlchck.MapViews/MapFigureAnimations.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`sealed class MapFigureAnimations`

The animations of one kind of figure on a map that is seen from above, drawn from 16 sides. Their names are a movement and a side, such as `walk-down`, or `walk-down-1` for one of 16 steps from there to the right. A movement can also have only the four main sides.

Load it with `MapFigureAnimations.Load`.

| Member | What it does |
| --- | --- |
| `const int SideCount = 16` | From how many sides a figure is drawn. 0 is down, 4 right, 8 up and 12 left. |
| `IReadOnlyList<AnimationSheet> Sheets { get; }` | Gets the sheets with the animations, in the order of the files. |
| `static MapFigureAnimations Load(GameData data, IReadOnlyList<string> files, params IReadOnlyList<string> neededMovements)` | Loads the animations. `data` — The game's data. `files` — The files with the animations. `neededMovements` — The movements that the game plays, such as `walk`. `ShvlchckException` — Thrown when one of them is missing. **Returns** The animations. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `files` is null. `ArgumentNullException` if `neededMovements` is null. |
| `(int Sheet, string Name) Find(string movement, int side)` | Finds the sheet and the name of a movement from a side. `movement` — One of the movements that were asked for in the beginning. `side` — The side, from 0 to 15. |
| `static float FindSide(Vector2 way)` | Gives the side for a way over the ground, from 0 to 16, where 16 is down again. `way` — The way. Y points up, and its length does not matter. |

## MapFigureLook

[Source](../../src/Shvlchck.MapViews/MapFigureLook.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`sealed record MapFigureLook`

How one kind of figure looks on a map that is seen from above, for data files.

Create it with `new MapFigureLook { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required IReadOnlyList<string> Animations { get; init; }` | Gets the files with its animations. |
| `required float ShadowTilesWide { get; init; }` | Gets how wide its shadow is. In a data file, minimum `0.1`, maximum `20`. |
| `required float ShadowTilesDown { get; init; }` | Gets how far the middle of the shadow is below the middle of its feet. In a data file, minimum `-5`, maximum `5`. |
| `IReadOnlyDictionary<string, IReadOnlyList<string>>? Moves { get; init; }` | Gets the movements for each part of its moves, or null when it has the usual ones. Leave it out for those who only warn, attack, rest and are dazed. |
| `IReadOnlyList<string>? WithoutShadow { get; init; }` | Gets the movements without a shadow, or null. Leave it out when all have one. |

## MapFigureMotion

[Source](../../src/Shvlchck.MapViews/MapFigureMotion.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`sealed class MapFigureMotion`

Knows which picture of one figure shows on a map that is seen from above. It only follows what the figure does, so no animation can delay the rules or the controls.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `MapFigureMotion(MapFigureAnimations animations, string movement, int stepsPerSecond)` | Creates the motion of one figure, which looks down at first. `animations` — The animations of its kind. `movement` — What it does at first. `stepsPerSecond` — How many steps make one second. `ArgumentNullException` if `animations` is null. `ArgumentOutOfRangeException` if `stepsPerSecond` is zero or negative. |
| `int Sheet { get; }` | Gets which of the sheets has the picture that shows. |
| `string Movement { get; }` | Gets what the figure does. |
| `int GetCell(float blend)` | Gives the place of the picture in the sheet. `blend` — How far the picture is between the last two steps. |
| `void Restart(string firstMovement, Vector2 look)` | Begins anew, for somebody else who looks to another side. `firstMovement` — What it does at first. `look` — Where it looks. Y points up. |
| `void Step(string nextMovement, Vector2 look, float way, float? progress = null)` | Follows one step. `nextMovement` — What the figure does. `look` — Where it looks. Zero is where it looked before. `way` — How far it went over the ground, in tiles. `progress` — How much of the movement is over, or null for one that goes on at its own speed. |

Given `MapFigureMotion motion, string movement, Vector2 facing, float distance`.

```csharp
motion.Step(movement, facing, distance);
```

## MapFigurePicture

[Source](../../src/Shvlchck.MapViews/MapFigurePicture.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`sealed class MapFigurePicture : IDisposable`

The pictures of one kind of figure on the graphics card, with the shadow on the ground. Dispose it to free them.

Use the constructor below. Dispose it when you finish using it.

| Member | What it does |
| --- | --- |
| `MapFigurePicture(MapFigureAnimations animations, MapFigureLook look, GraphicsDevice graphics)` | Puts the pictures on the graphics card. `animations` — The animations. `look` — How it looks. `graphics` — The graphics card. `ArgumentNullException` if `animations` is null. `ArgumentNullException` if `look` is null. `ArgumentNullException` if `graphics` is null. |
| `void Draw(Frame frame, MapFigureMotion motion, Vector2 ground, float blend, bool isWhite = false, float opacity = 1f)` | Draws a figure with its shadow. `frame` — The frame. `motion` — Which picture shows. `ground` — The point on the ground between the feet, in tiles. `blend` — How far the picture is between the last two steps. `isWhite` — Whether it shows in white, because it was just hit. `opacity` — How much it covers what is behind it, from 0 to 1. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `motion` is null. |
| `void Dispose()` | Frees the pictures. |

Given `MapFigurePicture picture, Frame frame, MapFigureMotion motion, Vector2 feet, float blend`.

```csharp
picture.Draw(frame, motion, feet, blend);
```

## MapGround

[Source](../../src/Shvlchck.MapViews/MapGround.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`sealed class MapGround : IDisposable`

Draws the ground, the walls and the things of a map that is seen from above. Dispose it to free its pictures. A solid tile without a mark is a wall. The patterns are several tiles large, so that the eye does not find the tiles, and where one of them ends, each quarter of a tile gets the pattern for its edges. It looks at the map anew each time, so a wall can go away while the game runs. Marks that the file does not have are not drawn, so a game can draw those things itself. A fence gets the piece that fits its neighbors.

Load it with `MapGround.Load`. Dispose it when you finish using it.

| Member | What it does |
| --- | --- |
| `static MapGround Load(GameData data, string fileName, TileMap map, GraphicsDevice graphics)` | Loads the pictures for a map. `data` — The game's data. `fileName` — The file that says where the pictures are, such as `ground/ground.json`. `map` — The map. `graphics` — The graphics card. `ShvlchckException` — Thrown when the file or one of its pictures is missing or has a mistake. **Returns** The ground. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `map` is null. `ArgumentNullException` if `graphics` is null. |
| `int MostTilesAround { get; }` | Gets how many tiles around its own tile a thing can reach. |
| `void Draw(Frame frame, TileRange visible, MapOrder order)` | Draws the ground, and puts the walls and things that stand there into the order. `frame` — The frame. It already uses the camera. `visible` — The tiles that the picture shows, from `TilesInView`. It draws as many more as the things need. `order` — The order. Clear it before, and sort it after everybody else was added. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `order` is null. |
| `void SetMark(int column, int row, string? mark)` | Changes the mark of a tile, such as for a fence that somebody builds while the game runs. The next picture shows it, and the neighbors of a fence get the pieces that fit then. Only the picture changes, and the marks of the map stay as they were read. A solid tile without a mark is a wall, so a game that builds something solid also uses `TileMap.SetShape`. `column` — The column of the tile. `row` — The row of the tile. `mark` — The new mark, such as `fence`, or null for none. `ArgumentOutOfRangeException` — Thrown when the tile is outside of the map. |
| `void DrawThing(Frame frame, string thing, int column, int row)` | Draws one of the things of the file at a tile, such as a chest that the game keeps itself and that can be open or closed. `frame` — The frame. `thing` — Its name in the file. `column` — The column of the tile. `row` — The row of the tile. `ShvlchckException` — Thrown when the file does not have it. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `thing` is null. |
| `bool DrawStanding(Frame frame, Standing standing)` | Draws a wall or a thing from the order. `frame` — The frame. `standing` — What stands at a place of the order. **Returns** False for a figure, which the game has to draw itself. `ArgumentNullException` if `frame` is null. |
| `void Dispose()` | Frees the pictures. |

Given `GameData data, string fileName, TileMap map, GraphicsDevice graphics`.

```csharp
using var ground = MapGround.Load(data, fileName, map, graphics);
```

## MapGroundFile

[Source](../../src/Shvlchck.MapViews/MapGroundFile.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`sealed record MapGroundFile`

The contents of a `ground.json`: where the pictures of the ground, the walls and the things of a map are that is seen from above. The format is `schemas/map-ground.schema.json`. The ground is either a picture of the library, in `GroundPieces`, or a picture of the game, with a number for each place in it.

Create it with `new MapGroundFile { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `static DataFormat<MapGroundFile> Format { get; }` | Gets the format, for reading the file and making its schema. Format version 1. |
| `string? GroundPieces { get; init; }` | Gets the file with the pieces of a ground from the library. The marks of its other grounds are their names in it. |
| `IReadOnlyDictionary<string, MapPiece>? Pieces { get; init; }` | Gets the things from the library, by their marks of the map. Left out, there are none. |
| `string? GroundPicture { get; init; }` | Gets the picture with the grounds and the walls. |
| `string? ThingPicture { get; init; }` | Gets the picture with the things. Left out, each of them names its own. |
| `required int PixelsPerTile { get; init; }` | Gets how many pixels a tile is wide and high. In a data file, minimum `2`, maximum `256`. |
| `bool? IsSmooth { get; init; }` | Gets whether the pictures are drawn smooth, as cartoons need it. Left out, every pixel stays sharp, as pixel art needs it. |
| `int? GroundTiles { get; init; }` | Gets after how many tiles the pattern of the usual ground repeats. In a data file, minimum `1`, maximum `64`. |
| `int? PatternTiles { get; init; }` | Gets after how many tiles the other patterns repeat. In a data file, minimum `1`, maximum `64`. |
| `PatternPlace? Ground { get; init; }` | Gets where the usual ground is. |
| `PatternPlace? WallTop { get; init; }` | Gets where the upper side of the walls is. |
| `PatternPlace? WallFront { get; init; }` | Gets where the front of the walls is. |
| `IReadOnlyDictionary<string, PatternPlace>? LaidGrounds { get; init; }` | Gets the other grounds, by their marks of the map. Left out, there are none. |
| `IReadOnlyDictionary<string, MapThing>? Things { get; init; }` | Gets the things, by their marks of the map. Left out, there are none. |
| `IReadOnlyDictionary<string, MapFence>? Fences { get; init; }` | Gets the things that join each other in rows, by their marks of the map. Left out, there are none. |

## MapPiece

[Source](../../src/Shvlchck.MapViews/MapGroundFile.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`sealed record MapPiece`

A thing that has a file with its pieces, such as one from the library, for data files.

Create it with `new MapPiece { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string File { get; init; }` | Gets the file with the pieces of its picture. |
| `string? Piece { get; init; }` | Gets the role of the piece. Left out, it is the whole picture. |
| `string? FromSide { get; init; }` | Gets the role of the piece that is drawn instead where a fence goes up and down through it. Left out, it always looks the same. |
| `IReadOnlyList<string>? Joins { get; init; }` | Gets the marks that it joins besides its own. With them it is a fence. |

## MapFence

[Source](../../src/Shvlchck.MapViews/MapGroundFile.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`sealed record MapFence`

How a fence looks at its corners and ends, and where it goes up and down, for data files.

Create it with `new MapFence { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required IReadOnlyList<string> Joins { get; init; }` | Gets the marks that it joins besides its own. |
| `required IReadOnlyDictionary<string, string> Pieces { get; init; }` | Gets the thing to draw for each set of joined sides. |

## PatternPlace

[Source](../../src/Shvlchck.MapViews/MapGroundFile.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`sealed record PatternPlace`

The upper left corner of a pattern in a picture, for data files.

Create it with `new PatternPlace { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required int X { get; init; }` | Gets the pixels from the left edge. In a data file, minimum `0`. |
| `required int Y { get; init; }` | Gets the pixels from the upper edge. In a data file, minimum `0`. |
| `int? Gap { get; init; }` | Gets the pixels between two patterns that are beside each other. Left out, there are none. In a data file, minimum `0`. |

## MapThing

[Source](../../src/Shvlchck.MapViews/MapGroundFile.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`sealed record MapThing`

A thing that stands or lies on the ground, for data files.

Create it with `new MapThing { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required PicturePart Part { get; init; }` | Gets where it is in the picture. |
| `required int Below { get; init; }` | Gets how many pixels of it are below its tile. In a data file, minimum `0`. |
| `int? TilesWide { get; init; }` | Gets how many tiles of ground it covers from the left to the right. Left out, it is 1. In a data file, minimum `1`. |
| `required bool IsFlat { get; init; }` | Gets whether it lies flat on the ground. |
| `string? Picture { get; init; }` | Gets the picture that it is in. Left out, it is the picture with the things. |
| `string? FromSide { get; init; }` | Gets the thing that is drawn instead where a fence goes up and down through it. Left out, it always looks the same. |

## MapLayers

[Source](../../src/Shvlchck.MapViews/MapLayers.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`static class MapLayers`

The draw layers of a map with tiles, from the farthest to the nearest. There is room between them, so that a game can put something of its own in between, such as an effect at `MapLayers.Standing + 1`.

Call the methods on `MapLayers` directly.

| Member | What it does |
| --- | --- |
| `const int FarPictures = -40` | Pictures far behind a map that is seen from the side. |
| `const int SideGround = -30` | The ground of a map that is seen from the side. |
| `const int SideEdges = -20` | The edges of that ground, such as grass that hangs over it. |
| `const int SideThings = -10` | Plants and other things on that ground that only look nice. |
| `const int Ground = 0` | The ground of a map that is seen from above. Everything that lies flat on it is one layer higher. |
| `const int Warnings = 10` | What an attack will hit, and other signs on the ground, below everybody. |
| `const int Shadows = 20` | All shadows, below everybody. A shadow in front of somebody else's feet would look wrong, and the graphics card draws many of the same picture faster. |
| `const int Standing = 30` | Everything that stands on the ground. Seen from above, `MapOrder` decides what is in front of what. |
| `const int Flying = 40` | Shots and signs above somebody's head, which are always seen, also behind a tree. |

## StandingKind

[Source](../../src/Shvlchck.MapViews/MapOrder.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`enum StandingKind`

What stands on the ground of a map that is seen from above.

Use `StandingKind.Wall` or another value below.

| Value | What it does |
| --- | --- |
| `Wall = 0` | A tile of a wall, which `MapGround` draws. |
| `Thing = 1` | A tree or another thing of the map, which `MapGround` draws. |
| `Figure = 2` | Somebody or something that the game draws. The game gives them their numbers. |

## Standing

[Source](../../src/Shvlchck.MapViews/MapOrder.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`readonly record struct Standing(StandingKind Kind, int Number)`

Something that stands on the ground. `Kind` — What it is. `Number` — Which one of its kind. For walls and things it is the number of the tile.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## MapOrder

[Source](../../src/Shvlchck.MapViews/MapOrder.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`sealed class MapOrder`

Sorts what stands on the ground from the back to the front. The view is slanted, so whoever stands lower on the picture covers those behind them. It keeps its list from one picture to the next, so it makes no garbage once the list was full.

Use `new MapOrder()`.

| Member | What it does |
| --- | --- |
| `int Count { get; }` | Gets how many there are. |
| `Standing this[int index] { get; }` | Gets what is drawn at a place of the order. 0 is the farthest one. `index` — The place in the order. |
| `void Clear()` | Forgets everything, before the next picture. |
| `void AddFigure(int number, float frontEdge)` | Adds somebody or something that the game draws. `number` — A number by which the game knows it again. Each one needs its own. `frontEdge` — Where the lower edge of the ground is on which it stands, in tiles, such as the height of the feet. |
| `void Sort()` | Sorts everything. Call it after the last one was added. |

Given `MapOrder order, MapGround ground, Frame frame, Camera view, Vector2 feet`.

```csharp
order.Clear();
ground.Draw(frame, TilesInView.Find(view, frame.ScreenSize), order);
order.AddFigure(0, feet.Y);
order.Sort();
```

## MapPerson

[Source](../../src/Shvlchck.MapViews/MapPeople.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`sealed record MapPerson(string Name, TileMark Tile)`

Somebody who stands on the map. `Name` — The name, by which the looks are found. `Tile` — The tile on which the person stands.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## MapPeople

[Source](../../src/Shvlchck.MapViews/MapPeople.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`sealed class MapPeople : IDisposable`

Draws the people who stand on a map and talk. Whoever speaks turns to the one who listens. Dispose it to free the pictures.

Use the constructor below. Dispose it when you finish using it.

| Member | What it does |
| --- | --- |
| `MapPeople(GameData data, IReadOnlyList<MapPerson> who, IReadOnlyDictionary<string, MapFigureLook> looks, string lookFile, GraphicsDevice graphics, int stepsPerSecond, float feetAboveTile = 0f)` | Loads the pictures of everybody. `data` — The game's data. `who` — Everybody who stands there. Their numbers in the order are their places in this list. `looks` — How each one looks, by name. Each needs an animation with the name `stand`. `lookFile` — The file of the looks, for the message when one is missing. `graphics` — The graphics card. `stepsPerSecond` — How many steps the game makes in a second. `feetAboveTile` — How far the feet are above the lower edge of the tile, in tiles. With half the height of the hero's box, all feet stand on the same line. `ShvlchckException` — Thrown when somebody has no look, or a picture is missing. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `who` is null. `ArgumentNullException` if `looks` is null. `ArgumentNullException` if `graphics` is null. |
| `int Count { get; }` | Gets how many there are. |
| `void Step(string? speaker, Vector2 listener)` | Follows a step of the game. `speaker` — The name of whoever is speaking, or null. `listener` — Where the one who listens stands. |
| `void AddTo(MapOrder order)` | Puts everybody into the order, with the numbers from 0 on. `order` — The order. `ArgumentNullException` if `order` is null. |
| `void Draw(Frame frame, int number, float blend)` | Draws one of them. `frame` — The frame. `number` — The number from the order. `blend` — How far the time is between two steps, which is `Frame.Blend`. |
| `void Dispose()` | Frees the pictures. |

Given `MapPeople people, Vector2 listener`.

```csharp
people.Step(null, listener);
```

## SidePose

[Source](../../src/Shvlchck.MapViews/SideFigureMotion.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`enum SidePose`

What somebody who is seen from the side can do in a picture.

Use `SidePose.Stand` or another value below.

| Value | What it does |
| --- | --- |
| `Stand = 0` | It stands. |
| `Walk = 1` | It walks. |
| `Run = 2` | It runs. |
| `Turn = 3` | It turns around. |
| `Crouch = 4` | It gets ready to jump. |
| `Rise = 5` | It rises in the air. |
| `Fall = 6` | It falls. |
| `Land = 7` | It has just landed. |
| `Fly = 8` | It flies. |
| `Warn = 9` | It warns of an attack. |
| `Attack = 10` | It attacks. |
| `Rest = 11` | It rests after an attack. |
| `Dazed = 12` | It is dazed. |
| `Beaten = 13` | It is beaten. |

## SideFigureLook

[Source](../../src/Shvlchck.MapViews/SideFigureMotion.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`sealed record SideFigureLook`

How one kind of figure looks.

Create it with `new SideFigureLook { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Animations { get; init; }` | Gets the file with its animations. |
| `required IReadOnlyDictionary<string, string> Poses { get; init; }` | Gets the name of the animation for each pose. |
| `float? TilesUp { get; init; }` | Gets how far its pictures are moved up, in tiles. Leave it out for not at all. In a data file, minimum `-5`, maximum `5`. |

## SideFigurePicture

[Source](../../src/Shvlchck.MapViews/SideFigureMotion.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`sealed class SideFigurePicture : IDisposable`

The pictures of one kind of figure on the graphics card. Dispose it to free them.

Use the constructor below. Dispose it when you finish using it.

| Member | What it does |
| --- | --- |
| `SideFigurePicture(GameData data, SideFigureLook look, GraphicsDevice graphics)` | Loads the pictures. `data` — The game's data. `look` — How the figure looks. `graphics` — The graphics card. `ShvlchckException` — Thrown when an animation is missing or a name is no pose. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `look` is null. `ArgumentNullException` if `graphics` is null. |
| `string? GetName(SidePose pose)` | Gives the name of the animation of a pose, or null when it has none. `pose` — The pose. |
| `void Draw(Frame frame, SideFigureMotion figure, Vector2 feet, float blend, bool facesRight = true, float opacity = 1f)` | Draws a figure. `frame` — The frame. `figure` — The figure, which knows its picture. `feet` — Where its feet are, in tiles. `blend` — How far the time is between two steps, which is `Frame.Blend`. `facesRight` — Whether it looks to the right. `opacity` — How solid it is, from 0 to 1. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `figure` is null. |
| `void Dispose()` | Frees the pictures. |

Given `SideFigurePicture picture, Frame frame, SideFigureMotion motion, Vector2 feet, float blend`.

```csharp
picture.Draw(frame, motion, feet, blend);
```

## SideFigureMotion

[Source](../../src/Shvlchck.MapViews/SideFigureMotion.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`sealed class SideFigureMotion(SideFigurePicture pictures, int stepsPerSecond)`

Knows which picture of one figure shows. It only follows what the figure does. `pictures` — The pictures of its kind. `stepsPerSecond` — How many steps the game makes in a second.

Pass the arguments shown above.

| Member | What it does |
| --- | --- |
| `void Step(SidePose pose, float way, float? progress = null)` | Follows one step. `pose` — What the figure does. `way` — How far it went, in tiles. `progress` — How much of it is over, or null for something that goes on at its own speed. |

Given `SideFigureMotion motion, SidePose pose, float distance`.

```csharp
motion.Step(pose, distance);
```

## SideGround

[Source](../../src/Shvlchck.MapViews/SideGround.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`sealed class SideGround : IDisposable`

Draws the ground and the things of a map that is seen from the side. Dispose it to free its pictures.

Load it with `SideGround.Load`. Dispose it when you finish using it.

| Member | What it does |
| --- | --- |
| `static SideGround Load(GameData data, string fileName, TileMap map, GraphicsDevice graphics)` | Loads the pictures for a map. `data` — The game's data. `fileName` — The file that says where the pieces are, such as `side/ground.json`. `map` — The map. `graphics` — The graphics card. `ShvlchckException` — Thrown when the file has a mistake, or a shape of the map has no pieces. **Returns** The ground. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `map` is null. `ArgumentNullException` if `graphics` is null. |
| `void Draw(Frame frame, TileRange visible)` | Draws the ground and the things. `frame` — The frame. It already uses the camera. `visible` — The tiles that the picture shows, from `TilesInView`. It draws a few more around them. `ArgumentNullException` if `frame` is null. |
| `void Dispose()` | Frees the pictures. |

Given `SideGround ground, Frame frame, Camera view`.

```csharp
ground.Draw(frame, TilesInView.Find(view, frame.ScreenSize));
```

## SideGroundFile

[Source](../../src/Shvlchck.MapViews/SideGroundFile.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`sealed record SideGroundFile`

The contents of a `ground.json`: where the pictures of the ground and the things of a map are that is seen from the side. The format is `schemas/side-ground.schema.json`. The ground is either a picture of the library, in `GroundPieces`, or a picture of the game, with the numbers for each piece in it.

Create it with `new SideGroundFile { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `static DataFormat<SideGroundFile> Format { get; }` | Gets the format, for reading the file and making its schema. Format version 1. |
| `string? GroundPieces { get; init; }` | Gets the file with the pieces of a ground from the library. |
| `IReadOnlyDictionary<string, SideMapPiece>? Pieces { get; init; }` | Gets the things from the library, by their marks of the map. Left out, there are none. |
| `string? Picture { get; init; }` | Gets the picture with the pieces that have numbers here. Left out, all pictures are from the library. |
| `required int PixelsPerTile { get; init; }` | Gets how many pixels a tile is wide and high. In a data file, minimum `4`, maximum `256`. |
| `IReadOnlyDictionary<string, SideShape>? Shapes { get; init; }` | Gets the pieces for each shape of a tile. |
| `SidePart? Left { get; init; }` | Gets the wall at the left side of the ground. |
| `SidePart? Right { get; init; }` | Gets the wall at the right side. |
| `SidePart? TopLeftEnd { get; init; }` | Gets what hangs over the edge at the left side. |
| `SidePart? TopRightEnd { get; init; }` | Gets what hangs over the edge at the right side. |
| `IReadOnlyDictionary<string, SidePart>? Things { get; init; }` | Gets the things that only look nice, by their marks of the map. Left out, there are none. |

## SideMapPiece

[Source](../../src/Shvlchck.MapViews/SideGroundFile.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`sealed record SideMapPiece`

A thing that has a file with its pieces, such as one from the library, for data files.

Create it with `new SideMapPiece { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string File { get; init; }` | Gets the file with the pieces of its picture. |
| `string? Piece { get; init; }` | Gets the role of the piece. Left out, it is the whole picture. |

## SideShape

[Source](../../src/Shvlchck.MapViews/SideGroundFile.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`sealed record SideShape`

The pieces for one shape of a tile, for data files.

Create it with `new SideShape { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required SidePart Body { get; init; }` | Gets the whole tile. |
| `SidePart? Top { get; init; }` | Gets what grows on top, or null for nothing. Leave it out for none. |

## SidePart

[Source](../../src/Shvlchck.MapViews/SideGroundFile.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`sealed record SidePart`

A part of the picture, and where it belongs on a tile, for data files. All numbers are pixels.

Create it with `new SidePart { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required int X { get; init; }` | Gets how far it is from the left side of the picture. In a data file, minimum `0`. |
| `required int Y { get; init; }` | Gets how far it is from the top of the picture. In a data file, minimum `0`. |
| `required int Width { get; init; }` | Gets the width of one version. In a data file, minimum `1`. |
| `required int Height { get; init; }` | Gets the height of one version. In a data file, minimum `1`. |
| `required int Left { get; init; }` | Gets how far its left side is to the right of the left side of the tile. |
| `required int Top { get; init; }` | Gets how far its upper side is above the lower side of the tile. |
| `required int Columns { get; init; }` | Gets how many versions stand side by side in the picture. In a data file, minimum `1`. |
| `required int Rows { get; init; }` | Gets how many versions stand above each other in the picture. In a data file, minimum `1`. |

## TilesInView

[Source](../../src/Shvlchck.MapViews/TilesInView.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`static class TilesInView`

Finds the tiles that a picture shows.

Call the methods on `TilesInView` directly.

| Member | What it does |
| --- | --- |
| `static TileRange Find(Camera view, Core.ScreenSize screen)` | Finds the tiles that a camera shows which looks straight at the map. `view` — The camera. `screen` — The size of the screen, such as `Frame.ScreenSize`. **Returns** All tiles of which at least a part can be seen. Some of them can be outside of the map. `ArgumentNullException` if `view` is null. |

## WalkingPicture

[Source](../../src/Shvlchck.MapViews/WalkingPicture.cs) · [AI guide](../man/AI-Guide.md#draw-a-map-seen-from-above)

`sealed class WalkingPicture : IDisposable`

Draws one person who stands and walks on a map that is seen from above, with their shadow. Many people of the library of pictures have both movements. Dispose it to free the pictures.

Use the constructor below. Dispose it when you finish using it.

| Member | What it does |
| --- | --- |
| `const string Stand = "stand"` | The name of the movement of somebody who stands still. |
| `const string Walk = "walk"` | The name of the movement of somebody who walks. |
| `WalkingPicture(GameData data, MapFigureLook look, GraphicsDevice graphics, int stepsPerSecond)` | Loads the pictures. The person looks down at first. `data` — The game's data. `look` — The files with the movements, and the size of the shadow. `graphics` — The graphics card. `stepsPerSecond` — How many steps make one second. `ShvlchckException` — Thrown when a file is missing, or has no movement `stand` or `walk`. `ArgumentNullException` if `look` is null. |
| `string Movement { get; }` | Gets what the person does now: `Stand` or `Walk`. |
| `void Step(Vector2 facing, float tiles)` | Follows one step of the game. `facing` — Where the person looks. Zero is where they looked before. `tiles` — How far they went in this step. Who goes nowhere stands. |
| `void Draw(Frame frame, Vector2 feet, float blend)` | Draws the person. `frame` — The frame. `feet` — The point on the ground between the feet, in tiles. `blend` — How far the picture is between the last two steps. |
| `void Dispose()` | Frees the pictures. |

Given `WalkingPicture picture, Vector2 facing, float tiles`.

```csharp
picture.Step(facing, tiles);
```

***

❰ [Back to the API reference](README.md)
