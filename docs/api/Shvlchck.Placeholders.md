❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Placeholders</h1>

</div>

Draws stand-ins for unfinished game art. Use blocks, cards and simple worlds while building a game. It uses [Shvlchck.Audio](Shvlchck.Audio.md), [Shvlchck.Cards](Shvlchck.Cards.md), [Shvlchck.CardViews](Shvlchck.CardViews.md), [Shvlchck.Cars](Shvlchck.Cars.md), [Shvlchck.Core](Shvlchck.Core.md), [Shvlchck.Enemies](Shvlchck.Enemies.md), [Shvlchck.Fights](Shvlchck.Fights.md), [Shvlchck.FightViews](Shvlchck.FightViews.md), [Shvlchck.Graphics](Shvlchck.Graphics.md), [Shvlchck.MapRooms](Shvlchck.MapRooms.md), [Shvlchck.Physics](Shvlchck.Physics.md), [Shvlchck.Roads](Shvlchck.Roads.md), [Shvlchck.TileMaps](Shvlchck.TileMaps.md), [Shvlchck.TopDown](Shvlchck.TopDown.md).

| Type | What it does |
| --- | --- |
| [BlockPainter](#blockpainter) | Draws everything on a flat map as blocks and lines, for a game that has no pictures yet. |
| [BlockWorld](#blockworld) | An open world in 3D that is made from a map, with somebody who walks in it. |
| [BlockWorldSettings](#blockworldsettings) | An open world in 3D that is made from a map, and how somebody walks in it. |
| [BlocksLook](#blockslook) | The contents of `placeholder_blocks.json`: the colors and sizes of the blocks and lines everywhere in a game. |
| [CardsLook](#cardslook) | The contents of `placeholder_cards.json`: how the plain cards look, move and sound everywhere in a game. |
| [FightPainter](#fightpainter) | Draws a fight as blocks and lines, seen from above or from the side. |
| [PlaceholderPainters](#placeholderpainters) | Everything that draws stand-ins in a game. |
| [PlainCards](#plaincards) | Shows the cards of a game as blocks with a number, and lets them be heard. |
| [RoadSurface](#roadsurface) | Something that the land around a road can be made of. |
| [RoadWorld](#roadworld) | Makes the land around a road for the physics and the picture, and draws block cars on it. |
| [RoomPainter](#roompainter) | Makes rooms in 3D from maps that are seen from above. |
| [RoomsLook](#roomslook) | The contents of `placeholder_rooms.json`: how all rooms in 3D look. |
| [ShownRoom](#shownroom) | A room in 3D with its light and its camera, and the blocks in it. |
| [WorldBlock](#worldblock) | A block that stands still in a world in 3D. |
| [WorldPainter](#worldpainter) | Draws blocks and balls in open worlds in 3D, and their daylight. |
| [WorldsLook](#worldslook) | The contents of `placeholder_worlds.json`: how the open worlds in 3D look by day. |

## BlockPainter

[Source](../../src/Shvlchck.Placeholders/BlockPainter.cs) · [AI guide](../man/AI-Guide.md#take-places-from-common-ground)

`sealed class BlockPainter`

Draws everything on a flat map as blocks and lines, for a game that has no pictures yet. One tile of a map is one unit of the world. A game that gets pictures draws them in the same places, and its rules stay as they are.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `const int GroundLayer = 2` | Where areas on the ground are drawn, such as warnings. |
| `const int BlockLayer = 4` | Where people are drawn. |
| `const int LineLayer = 6` | Where lines are drawn, above all blocks. |
| `BlockPainter(GameData data, GraphicsDevice graphics)` | Reads how the blocks look, and puts what they need on the graphics card. `data` — The game's data. `graphics` — The graphics card. `ShvlchckException` — Thrown when the file is missing or has a mistake. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `graphics` is null. |
| `BlocksLook Look { get; }` | Gets the colors and sizes. |
| `void DrawMap(Frame frame, TileMap map)` | Draws the ground, the walls, the slopes and the ledges of a map. |
| `void DrawBlock(Frame frame, Vector2 feet, Vector2 size, Color color, Vector2 direction)` | Draws somebody as a block, with a mark on the side to which they face. `frame` — The frame. `feet` — The middle of the lower side, which is where the engine says that somebody is. `size` — The width and height, in tiles. `color` — The color. `direction` — Where they face. Y points up. |
| `void DrawThing(Frame frame, TileMark tile, Color color, float share = 1f, Glow glow = default)` | Fills a tile with something that lies or stands there, such as a chest, a door or a way out. `frame` — The frame. `tile` — The tile. `color` — The color. `share` — How much of the tile it fills, from 0 to 1. `glow` — How it shines by itself at night. Left out, it does not. |
| `void DrawGround(Frame frame, Vector2 corner, Vector2 size, Color color)` | Colors a part of the ground, such as water or a tile to which somebody can go. `frame` — The frame. `corner` — The lower left corner. `size` — The width and height. `color` — The color. |
| `void DrawLine(Frame frame, Vector2 from, Vector2 to, Color color, float timesAsThick = 1f)` | Draws a line from one place to another, such as a sword, an arrow or lightning. `frame` — The frame. `from` — Where it begins, in tiles. `to` — Where it ends. `color` — The color. `timesAsThick` — How many times as thick as usual it is. |
| `void DrawGridLine(Frame frame, Vector2 from, Vector2 to, Color? color = null)` | Draws a thin line below everything that stands on the ground, such as between the tiles of a board. `frame` — The frame. `from` — Where it begins, in tiles. `to` — Where it ends. `color` — The color, or null for that of walls. |
| `void DrawGridLines(Frame frame, int columns, int rows)` | Draws the lines between all tiles, for a game in which every tile counts. `frame` — The frame. `columns` — How many tiles are side by side. `rows` — How many are above each other. |
| `void DrawFrame(Frame frame, Vector2 corner, Vector2 size, Color color)` | Draws the edge of an area, such as the tile that the player points at. `frame` — The frame. `corner` — The lower left corner. `size` — The width and height. `color` — The color. |
| `void DrawTurned(Frame frame, Vector2 middle, Vector2 size, float turn, Color color, int layer)` | Draws a block that can be turned, such as a part of a card. `frame` — The frame. `middle` — The middle of the block. `size` — The width and height, before it is turned. `turn` — How far it is turned, in radians against the clock. `color` — The color. `layer` — What is above what. A higher layer covers a lower one. |
| `void DrawRing(Frame frame, Vector2 middle, float tiles, Color color, float timesAsThick = 0.5f)` | Draws a circle of lines, such as how far somebody reaches. `frame` — The frame. `middle` — The middle of the circle. `tiles` — How far the line is from the middle. `color` — The color. `timesAsThick` — How much thicker the line is than others. |
| `void DrawHealth(Frame frame, Vector2 feet, Vector2 size, float share)` | Draws the health of somebody as a line above their block. `frame` — The frame. `feet` — Their feet. `size` — The width and height of their block. `share` — How much is left, from 0 to 1. |
| `void CoverPicture(Frame frame, Color color, float share)` | Covers the whole picture with a color, such as on the way from one area to another. `frame` — The frame. `color` — The color. `share` — How much it covers, from 0 to 1. |

## BlockWorld

[Source](../../src/Shvlchck.Placeholders/BlockWorld.cs) · [AI guide](../man/AI-Guide.md#take-places-from-common-ground)

`sealed class BlockWorld : IDisposable`

An open world in 3D that is made from a map, with somebody who walks in it. The rules know only the map.

Use the constructor below. Dispose it when you finish using it.

| Member | What it does |
| --- | --- |
| `BlockWorld(PlaceholderPainters painters, BlockWorldSettings settings, TileMapEntry map, string fileName, string modelsFileName)` | `painters` — What draws the blocks. `settings` — The world. `map` — The map. It is the value `map` of the file. `fileName` — The file with the world, for messages about mistakes. `modelsFileName` — The file with the models that stand in it. |
| `TileMap Map { get; }` | Gets the map. |
| `Walker Player { get; }` | Gets the player, who walks on the map. |
| `Vector3 GetPlayerPlace(float blend)` | Gives the middle of the ground below the player. |
| `IReadOnlyList<Vector3> FindPlaces(string mark)` | Gives the middle of the ground of each tile with a mark. |
| `void Step(Vector2 way, bool isSlow = false)` | Lets the player walk, and the camera follow. `way` — Where the player wants to go, such as from `InputState.GetDirection`. Y points up on the map. `isSlow` — Whether the player walks slowly. |
| `void Draw(Frame frame, float blend, GroundMarks marks = GroundMarks.None)` | Draws the world and the player. The game gives the picture its light and its sky. `frame` — The frame. `blend` — How far the picture is between the last two steps. `marks` — Whether the ground shows footprints. |
| `void Dispose()` | Frees the shapes on the graphics card. |

Given `BlockWorld world, Vector2 direction`.

```csharp
world.Step(direction, isSlow: true);
```

## BlockWorldSettings

[Source](../../src/Shvlchck.Placeholders/BlockWorldSettings.cs) · [AI guide](../man/AI-Guide.md#take-places-from-common-ground)

`sealed record BlockWorldSettings`

An open world in 3D that is made from a map, and how somebody walks in it. It is a part of the data file of a place in a game.

Create it with `new BlockWorldSettings { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required WalkSettings Player { get; init; }` | Gets how the player walks. |
| `required float TilesHigh { get; init; }` | Gets how high the block of the player is, in tiles. In a data file, minimum `0.1`, maximum `5`. |
| `required FollowCameraSettings Camera { get; init; }` | Gets the camera, which follows the player. |
| `required Color Ground { get; init; }` | Gets the color of the ground. |
| `required Color Wall { get; init; }` | Gets the color of the walls. |
| `required float WallHeight { get; init; }` | Gets how high the walls are, in tiles. In a data file, minimum `0.1`, maximum `20`. |

## BlocksLook

[Source](../../src/Shvlchck.Placeholders/BlocksLook.cs) · [AI guide](../man/AI-Guide.md#take-places-from-common-ground)

`sealed record BlocksLook`

The contents of `placeholder_blocks.json`: the colors and sizes of the blocks and lines everywhere in a game.

Create it with `new BlocksLook { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `const string FileName = "placeholder_blocks.json"` | The name of the file in the data folder. |
| `static DataFormat<BlocksLook> Format { get; }` | Gets the format, with which a game reads the file. Format version 1. |
| `required Color Outside { get; init; }` | Gets the color around the map. |
| `required Color Floor { get; init; }` | Gets the color of the ground of a map. |
| `required Color Wall { get; init; }` | Gets the color of walls, solid ground and slopes. |
| `required Color Ledge { get; init; }` | Gets the color of ledges, through which somebody can jump from below. |
| `required Color Player { get; init; }` | Gets the color of the player. |
| `required Color Friend { get; init; }` | Gets the color of whoever helps or follows the player. |
| `required Color CalmEnemy { get; init; }` | Gets the color of an enemy that has not noticed the player. |
| `required Color Enemy { get; init; }` | Gets the color of an enemy that is after the player. |
| `required Color Hit { get; init; }` | Gets the color of somebody who was just hit. |
| `required Color Thing { get; init; }` | Gets the color of things to find, and closed chests. |
| `required Color Door { get; init; }` | Gets the color of closed doors. |
| `required Color Weapon { get; init; }` | Gets the color of swords and arrows. |
| `required Color Fire { get; init; }` | Gets the color of fireballs and their explosions. |
| `required Color Lightning { get; init; }` | Gets the color of lightning. |
| `required Color Warning { get; init; }` | Gets the color of the area that an attack is going to hit. |
| `required Color Health { get; init; }` | Gets the color of the health that is left, in the line above a block. |
| `required Color LostHealth { get; init; }` | Gets the color of the health that is gone. |
| `required Color Mark { get; init; }` | Gets the color of the mark on a block that shows where it faces. |
| `required float MarkShare { get; init; }` | Gets how long that mark is, as a share of the smaller side of the block. In a data file, minimum `0.05`, maximum `1`. |
| `required float LineTiles { get; init; }` | Gets how thick lines are, in tiles. In a data file, minimum `0.01`, maximum `1`. |

## CardsLook

[Source](../../src/Shvlchck.Placeholders/CardsLook.cs) · [AI guide](../man/AI-Guide.md#take-places-from-common-ground)

`sealed record CardsLook`

The contents of `placeholder_cards.json`: how the plain cards look, move and sound everywhere in a game.

Create it with `new CardsLook { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `const string FileName = "placeholder_cards.json"` | The name of the file in the data folder. |
| `static DataFormat<CardsLook> Format { get; }` | Gets the format, with which a game reads the file. Format version 1. |
| `required CardSize Size { get; init; }` | Gets how large a card is, in tiles. |
| `required CardMovementSettings Motion { get; init; }` | Gets how the cards move. |
| `required Color Front { get; init; }` | Gets the printed side. |
| `required Color Back { get; init; }` | Gets the other side. |
| `required Color BackMark { get; init; }` | Gets the block in the middle of the other side. |
| `required Color Edge { get; init; }` | Gets the edge of each card. |
| `required Color Place { get; init; }` | Gets the line around the place for a card. |
| `required Color Goal { get; init; }` | Gets the same while the place takes the card that the player carries. |
| `required IReadOnlyDictionary<string, Color> Groups { get; init; }` | Gets the color of each group. A card of another group has the color of the edge. |
| `required IReadOnlyDictionary<string, string> NumberTexts { get; init; }` | Gets what is written on a card in place of its number, such as A for 1. |
| `required float NumberShare { get; init; }` | Gets how high the number is, as a share of the height of the card. In a data file, minimum `0.05`, maximum `1`. |
| `required float CountTiles { get; init; }` | Gets how high the count of the cards in a pile is, in tiles. In a data file, minimum `0.05`, maximum `5`. |
| `required float Margin { get; init; }` | Gets how far beside a place the mouse still finds it, in tiles. In a data file, minimum `0`, maximum `5`. |
| `required string Font { get; init; }` | Gets the font. |
| `required string SetOffSound { get; init; }` | Gets the sound when a card sets off. |
| `required string TurnSound { get; init; }` | Gets the sound when a card is turned over. |

## FightPainter

[Source](../../src/Shvlchck.Placeholders/FightPainter.cs) · [AI guide](../man/AI-Guide.md#take-places-from-common-ground)

`sealed class FightPainter(BlockPainter blocks, float shotLineTiles, bool showsBoxes = false)`

Draws a fight as blocks and lines, seen from above or from the side. It only watches the rules and never changes them.

Pass the arguments shown above.

| Member | What it does |
| --- | --- |
| `Func<Frame, Fighter, float, bool>? DrawPicture { get; init; }` | Gets what draws those who have a real picture already, or null while everybody is a block. It gets the frame, the fighter and how far the picture is between two steps, and says whether it drew the fighter. Everybody else stays a block. |
| `void Draw(Frame frame, TileMap map, Fight fight, Fighter player, EnemyGroup enemies, float blend)` | `frame` — The frame. `map` — The map. `fight` — The fight. `player` — Who the player is in it. `enemies` — Everybody else. `blend` — How far the picture is between the last two steps. |

## PlaceholderPainters

[Source](../../src/Shvlchck.Placeholders/PlaceholderPainters.cs) · [AI guide](../man/AI-Guide.md#take-places-from-common-ground)

`sealed class PlaceholderPainters(GameData data, GraphicsDevice graphics, int stepsPerSecond)`

Everything that draws stand-ins in a game. Make one when the game loads, and give it to whatever draws. It draws people, things and worlds as blocks with plain colors, so that a game can be played before it has pictures. Each painter reads its file when somebody uses it for the first time, so a game without rooms in 3D does not need `placeholder_rooms.json`. `data` — The game's data. `graphics` — The graphics card. `stepsPerSecond` — How many steps make one second, which is `stepsPerSecond` in `game.json`.

Pass the arguments shown above.

| Member | What it does |
| --- | --- |
| `BlockPainter Blocks { get; }` | Gets what draws blocks and lines on flat maps. Its file is `placeholder_blocks.json`. `ShvlchckException` — Thrown at the first use when the file is missing or has a mistake. |
| `RoomPainter Rooms { get; }` | Gets what makes rooms in 3D. Its file is `placeholder_rooms.json`. `ShvlchckException` — Thrown at the first use when the file is missing or has a mistake. |
| `WorldPainter Worlds { get; }` | Gets what draws blocks and balls in open worlds in 3D. Its file is `placeholder_worlds.json`. `ShvlchckException` — Thrown at the first use when the file is missing or has a mistake. |

## PlainCards

[Source](../../src/Shvlchck.Placeholders/PlainCards.cs) · [AI guide](../man/AI-Guide.md#take-places-from-common-ground)

`sealed class PlainCards : IDisposable`

Shows the cards of a game as blocks with a number, and lets them be heard. The engine moves them, and this only draws them where they are. It gets what the player sees and not the table, so it knows no hidden card.

Use the constructor below. Dispose it when you finish using it.

| Member | What it does |
| --- | --- |
| `PlainCards(PlaceholderPainters painters, SoundMixer mixer, CardTable table, IReadOnlyList<CardSpread> spreads, Vector2 viewTiles)` | `painters` — What draws the blocks. `mixer` — What plays the sounds. `table` — The cards. The player is the side 0. `spreads` — How the cards of each place lie. `viewTiles` — How many tiles the picture shows, across and up. The middle of the table is in its middle. |
| `CardsLook Look { get; }` | Gets how the cards look. |
| `CardView View { get; }` | What the player sees. |
| `CardMovement Movement { get; }` | Gets what moves the cards. |
| `bool IsMoving { get; }` | True until the player sees everything that has happened to the cards. |
| `void Play(Action change)` | Does something with the cards. Movements that are still on their way end at once, so nobody waits for them. |
| `void Play(Action change, Action next)` | Does something, and something else once that can be seen, such as to collect all cards and then to deal them. Asked again before that, it only does the rest at once. |
| `void Step()` | Moves the cards by one step, and plays what can be heard. |
| `int? FindPlace(Vector2? mouse, ScreenSize screen)` | Finds the place below the mouse, or null. |
| `int? FindCard(Vector2 mouse, ScreenSize screen, int place)` | Finds the card of a place that is below the mouse, or null when there is none or it is hidden. |
| `void CarryWithMouse(int card, Vector2 mouse, ScreenSize screen)` | Keeps a card at the mouse while the player carries it. `card` — The number of the card. `mouse` — Where the mouse is. `screen` — The size of the picture. |
| `string WriteCards(int place)` | Writes the numbers of the cards of a place as the player sees them, with a question mark for a hidden one. |
| `void Draw(Frame frame, float blend, int? goal, params ReadOnlySpan<int> counted)` | `frame` — The frame. `blend` — How far the picture is between the last two steps. `goal` — The number of the place that takes the carried card, or null. `counted` — The numbers of the piles below which the count of their cards is written. |
| `void Dispose()` | Frees the font. |

Given `PlainCards cards, Action deal`.

```csharp
cards.Play(deal);
```

## RoadSurface

[Source](../../src/Shvlchck.Placeholders/RoadSurface.cs) · [AI guide](../man/AI-Guide.md#take-places-from-common-ground)

`sealed record RoadSurface`

Something that the land around a road can be made of.

Create it with `new RoadSurface { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required Color Color { get; init; }` | Gets its color. |
| `required SurfaceMaterial Feel { get; init; }` | Gets how it feels to a wheel. |

## RoadWorld

[Source](../../src/Shvlchck.Placeholders/RoadWorld.cs) · [AI guide](../man/AI-Guide.md#take-places-from-common-ground)

`sealed class RoadWorld(WorldPainter worlds, IReadOnlyDictionary<string, RoadSurface> surfaces, float darkPieces, CarSettings car, Color wheelColor, Color markColor)`

Makes the land around a road for the physics and the picture, and draws block cars on it. `worlds` — Draws the blocks. `surfaces` — What the land is made of, by the names in the plan of the road. `darkPieces` — How much darker every second piece of the edges and walls is. `car` — The sizes of the cars. `wheelColor` — The color of their wheels. `markColor` — The color of the mark on their front.

Pass the arguments shown above.

| Member | What it does |
| --- | --- |
| `static PhysicsWorld CreateWorld(float gravity, params ReadOnlySpan<Surface> parts)` | Makes the world of the physics with the ground and the walls. `gravity` — How fast things fall. `parts` — What does not move, from `CreateSurface`. |
| `Surface CreateSurface(IEnumerable<LandTriangle> triangles)` | The physics gets the same triangles as the picture, so the wheels stand on what the player sees. |
| `Mesh CreatePicture(Land land)` | Makes the picture of the ground and the walls. |
| `void DrawCar(Frame frame, Car driven, Color color, float blend)` | Draws a car as blocks, with wheels that turn. `frame` — The frame. `driven` — The car. `color` — Its color. `blend` — How far the picture is between the last two steps. |

## RoomPainter

[Source](../../src/Shvlchck.Placeholders/RoomPainter.cs) · [AI guide](../man/AI-Guide.md#take-places-from-common-ground)

`sealed class RoomPainter`

Makes rooms in 3D from maps that are seen from above. It keeps what all rooms need, so there is one for the whole game.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `RoomPainter(GameData data, GraphicsDevice graphics)` | Reads how the rooms look, and puts what they need on the graphics card. `data` — The game's data. `graphics` — The graphics card. `ShvlchckException` — Thrown when the file is missing or has a mistake. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `graphics` is null. |
| `RoomsLook Look { get; }` | Gets how the rooms look. |
| `PictureShelf Pictures { get; }` | The pictures that are on the graphics card already. |
| `Mesh Cube { get; }` | A box whose sides are one tile long. Every block is this box with another size and color. |
| `ShownRoom CreateRoom(TileMap map, Vector2 feet)` | Makes the room of a map. Dispose it when the player leaves it. `map` — The map. `feet` — Where the player begins. |

Given `RoomPainter painter, TileMap map, Vector2 feet`.

```csharp
using var room = painter.CreateRoom(map, feet);
```

## RoomsLook

[Source](../../src/Shvlchck.Placeholders/RoomsLook.cs) · [AI guide](../man/AI-Guide.md#take-places-from-common-ground)

`sealed record RoomsLook`

The contents of `placeholder_rooms.json`: how all rooms in 3D look.

Create it with `new RoomsLook { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `const string FileName = "placeholder_rooms.json"` | The name of the file in the data folder. |
| `static DataFormat<RoomsLook> Format { get; }` | Gets the format, with which a game reads the file. Format version 1. |
| `required RoomLook Room { get; init; }` | Gets the ground, the walls and what stands there. Each kind has the name of a mark. |
| `required FollowCameraSettings Camera { get; init; }` | Gets the camera, which follows the player. |
| `required Color Light { get; init; }` | Gets the light that is everywhere. |
| `required float ShadeStrength { get; init; }` | Gets how strong that light is where it does not shine directly. In a data file, minimum `0`, maximum `5`. |
| `required float LightStrength { get; init; }` | Gets how strong that light is where it shines directly. In a data file, minimum `0`, maximum `5`. |
| `required Color Lamp { get; init; }` | Gets the color of the lamp that the player carries. |
| `required float LampStrength { get; init; }` | Gets how strong the lamp is. In a data file, minimum `0`, maximum `20`. |
| `required float LampTiles { get; init; }` | Gets how far the lamp reaches, in tiles. In a data file, minimum `1`, maximum `50`. |
| `required float LampTilesUp { get; init; }` | Gets how high the lamp is above the feet of the player, in tiles. In a data file, minimum `0`, maximum `10`. |

## ShownRoom

[Source](../../src/Shvlchck.Placeholders/ShownRoom.cs) · [AI guide](../man/AI-Guide.md#take-places-from-common-ground)

`sealed class ShownRoom : IDisposable`

A room in 3D with its light and its camera, and the blocks in it. All places are places on the map.

Get it from `RoomPainter.CreateRoom`. Dispose it when you finish using it.

| Member | What it does |
| --- | --- |
| `Vector3 UpOnScreen { get; }` | Where the upper edge of the picture is in the world, for shadows that lie on the ground. |
| `void Follow(Vector2 feet, float seconds)` | Lets the camera follow the player. Call it in each step. |
| `Camera Begin(Frame frame, Vector2 feet, float blend)` | Begins a picture: the camera, the light and the room itself. **Returns** The camera, for whatever else is drawn. |
| `void DrawBox(Frame frame, Vector2 middle, Vector3 size, Color color, Vector2 direction = default, float tilesUp = 0f, bool glows = false)` | Draws a box that stands on the ground. `frame` — The frame. `middle` — The middle of the ground below it. `size` — How wide, high and deep it is, in tiles. `color` — The color. `direction` — Where its right side points on the map. Left out, it is not turned. `tilesUp` — How high it is above the ground. `glows` — Whether it has its full color in the dark too. |
| `void DrawSomebody(Frame frame, Vector2 middle, Vector3 size, Color color, Color mark, Vector2 direction)` | Draws somebody as a box with a mark on the side to which they face. `frame` — The frame. `middle` — The middle of the ground below them. `size` — How wide, high and deep they are, in tiles. `color` — The color. `mark` — The color of the mark. `direction` — Where they face on the map. |
| `void Dispose()` | Frees the shapes of the room. The pictures stay for the next one. |

## WorldBlock

[Source](../../src/Shvlchck.Placeholders/WorldBlock.cs) · [AI guide](../man/AI-Guide.md#take-places-from-common-ground)

`sealed record WorldBlock`

A block that stands still in a world in 3D.

Create it with `new WorldBlock { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required WorldPlace Middle { get; init; }` | Gets the middle of the block. |
| `required WorldPlace Size { get; init; }` | Gets how wide, high and deep it is. |
| `required Color Color { get; init; }` | Gets its color. |
| `static IEnumerable<(Vector3 First, Vector3 Second, Vector3 Third)> CreateTriangles(Vector3 middle, Vector3 size)` | Gives the triangles of a box, such as for the physics. They are the same ones that the picture has. |

## WorldPainter

[Source](../../src/Shvlchck.Placeholders/WorldPainter.cs) · [AI guide](../man/AI-Guide.md#take-places-from-common-ground)

`sealed class WorldPainter`

Draws blocks and balls in open worlds in 3D, and their daylight. Rooms with walls have a `RoomPainter`.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `WorldPainter(GameData data, GraphicsDevice graphics)` | Reads how the worlds look, and puts what they need on the graphics card. `data` — The game's data. `graphics` — The graphics card. `ShvlchckException` — Thrown when the file is missing or has a mistake. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `graphics` is null. |
| `Mesh Cube { get; }` | A box whose sides are one unit long. Every block is this box with another size and color. |
| `Mesh Ball { get; }` | A ball that is one unit wide. |
| `Texture White { get; }` | A picture without a picture, for shapes that have only a color. |
| `void UseDaylight(Frame frame)` | Gives a picture its sky, its haze and its sun. A game with a sky of its own leaves this out. |
| `void DrawBlock(Frame frame, WorldBlock block)` | Draws a block that stands still. |
| `void DrawBox(Frame frame, Vector3 middle, Vector3 size, Color color, Quaternion? turn = null, bool glows = false)` | Draws a box. `frame` — The frame. `middle` — Its middle. `size` — How wide, high and deep it is. `color` — The color. `turn` — How it is turned, or null for not at all. `glows` — Whether it has its full color in the dark too. |
| `void DrawPart(Frame frame, (Vector3 Middle, Quaternion Turn) whole, Vector3 place, Vector3 size, Color color)` | Draws a box that is a fixed part of something that turns, such as the cabin of a car. `frame` — The frame. `whole` — The middle of the whole thing, and how it is turned. `place` — Where the part is in it. `size` — How wide, high and deep the part is. `color` — The color. |
| `void DrawBall(Frame frame, Vector3 middle, float radius, Color color, Quaternion turn)` | Draws a ball with bright and dark pieces, so that one sees how it rolls. |
| `void DrawSomebody(Frame frame, Vector3 ground, Vector3 size, Color color, Color mark, Vector3 direction)` | Draws somebody as a box with a mark on the side to which they face. `frame` — The frame. `ground` — The middle of the ground below them. `size` — How wide, high and deep they are. `color` — The color. `mark` — The color of the mark. `direction` — Where they face. |
| `Mesh CreateMesh(IEnumerable<(Vector3 First, Vector3 Second, Vector3 Third, Color Color)> triangles)` | Makes a shape of triangles that each have a color, such as the land around a road. |
| `Mesh CreateArea(Vector2 size)` | Makes a flat rectangle, such as the surface of a lake. Its middle is at zero. `size` — How far it goes along X and along Z. |

## WorldsLook

[Source](../../src/Shvlchck.Placeholders/WorldsLook.cs) · [AI guide](../man/AI-Guide.md#take-places-from-common-ground)

`sealed record WorldsLook`

The contents of `placeholder_worlds.json`: how the open worlds in 3D look by day.

Create it with `new WorldsLook { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `const string FileName = "placeholder_worlds.json"` | The name of the file in the data folder. |
| `static DataFormat<WorldsLook> Format { get; }` | Gets the format, with which a game reads the file. Format version 1. |
| `required Color SkyTop { get; init; }` | Gets the color of the sky above. |
| `required Color Horizon { get; init; }` | Gets the color of the sky at the horizon. Far things fade into it. |
| `required Color BelowHorizon { get; init; }` | Gets the color below the horizon, where there is no ground. |
| `required float HazeStart { get; init; }` | Gets where the haze begins. In a data file, minimum `0`, maximum `1000`. |
| `required float HazeHalf { get; init; }` | Gets how far behind its beginning the haze hides half of every color. In a data file, minimum `1`, maximum `10000`. |
| `required WorldPlace SunDirection { get; init; }` | Gets the way that the light of the sun goes. |
| `required float SunStrength { get; init; }` | Gets how strong the sun is. In a data file, minimum `0`, maximum `5`. |
| `required float ShadeStrength { get; init; }` | Gets how strong the light in the shade is. In a data file, minimum `0`, maximum `5`. |
| `required float ShadowDistance { get; init; }` | Gets how far around the player shadows are seen. In a data file, minimum `5`, maximum `500`. |
| `required float BallPattern { get; init; }` | Gets how strongly the dark halves of a ball differ from its bright ones. They show that it rolls. In a data file, minimum `0`, maximum `1`. |

***

❰ [Back to the API reference](README.md)
