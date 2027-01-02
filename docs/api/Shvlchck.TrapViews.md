❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.TrapViews</h1>

</div>

Draws holes, breakable walls, moving walls and bells. The game passes the state of each trap to its picture. It uses [Shvlchck.Core](Shvlchck.Core.md), [Shvlchck.Effects](Shvlchck.Effects.md), [Shvlchck.Graphics](Shvlchck.Graphics.md), [Shvlchck.MapRooms](Shvlchck.MapRooms.md), [Shvlchck.TileMaps](Shvlchck.TileMaps.md), [Shvlchck.Traps](Shvlchck.Traps.md).

| Type | What it does |
| --- | --- |
| [DugHoleLook](#dugholelook) | How dug holes look. |
| [DugHolesPicture](#dugholespicture) | Draws dug holes in a 3D world: a ring of soil around a dark middle. |
| [PushingWallLook](#pushingwalllook) | How walls look that push everybody along. |
| [PushingWallsPicture](#pushingwallspicture) | Draws the walls that come out of the sides of a room. |
| [SoftWallLook](#softwalllook) | How walls look that break. |
| [SoftWallsPicture](#softwallspicture) | Draws the walls that break. |
| [StruckBellLook](#struckbelllook) | How a bell looks that dazes somebody. |
| [StruckBellPicture](#struckbellpicture) | Draws a bell that hangs on a long rope and swings when it is struck. |

## DugHoleLook

[Source](../../src/Shvlchck.TrapViews/DugHoleLook.cs) · [AI guide](../man/AI-Guide.md#holes-soft-walls-and-other-traps)

`sealed record DugHoleLook`

How dug holes look. Use it as the type of a property in a data file.

Create it with `new DugHoleLook { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Rim { get; init; }` | Gets the picture of the soil around a hole. |
| `required float RimWidth { get; init; }` | Gets how wide that soil is, in tiles. In a data file, minimum `0.01`, maximum `1`. |
| `required float RimHeight { get; init; }` | Gets how high that soil is, in tiles. In a data file, minimum `0`, maximum `1`. |
| `required Color Inside { get; init; }` | Gets the color inside at the edge. |
| `required float SecondsToOpen { get; init; }` | Gets how many seconds a hole takes to open or to close. In a data file, minimum `0.01`, maximum `5`. |

## DugHolesPicture

[Source](../../src/Shvlchck.TrapViews/DugHolesPicture.cs) · [AI guide](../man/AI-Guide.md#holes-soft-walls-and-other-traps)

`sealed class DugHolesPicture`

Draws dug holes in a 3D world: a ring of soil around a dark middle. They open and close softly.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `DugHolesPicture(DugHoleLook look, float reach, GameData data, GraphicsDevice graphics)` | Makes the shape of a hole. `look` — How they look. `reach` — How far a hole reaches from its middle, in tiles. `data` — The game's data. `graphics` — The graphics card. |
| `void Clear()` | Forgets all holes, because another room begins. |
| `void Step(ReadOnlySpan<DugHole> holes, float stepSeconds)` | Lets new holes open and old ones close. `holes` — The holes that are there, from `DugHoles.All`. `stepSeconds` — How long the step is. |
| `void Draw(Frame frame, float blend)` | Draws all holes. Call it after the ground. `frame` — The frame. `blend` — How far the picture is between the last two steps, which is `Frame.Blend`. `ArgumentNullException` if `frame` is null. |

Given `DugHolesPicture picture, DugHoles holes, float stepSeconds`.

```csharp
picture.Step(holes.All, stepSeconds);
```

## PushingWallLook

[Source](../../src/Shvlchck.TrapViews/PushingWallLook.cs) · [AI guide](../man/AI-Guide.md#holes-soft-walls-and-other-traps)

`sealed record PushingWallLook`

How walls look that push everybody along. Use it as the type of a property in a data file.

Create it with `new PushingWallLook { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float Height { get; init; }` | Gets how high the walls are, in tiles. In a data file, minimum `0.1`, maximum `20`. |
| `required string Sides { get; init; }` | Gets the picture of their sides. |
| `required string Top { get; init; }` | Gets the picture of their upper side. |
| `required Color Arrows { get; init; }` | Gets the color of the arrows on the ground. |
| `required float ArrowsApart { get; init; }` | Gets how far apart the arrows are, in tiles. In a data file, minimum `0.2`, maximum `10`. |
| `required float ArrowSize { get; init; }` | Gets how large an arrow is, in tiles. In a data file, minimum `0.05`, maximum `5`. |

## PushingWallsPicture

[Source](../../src/Shvlchck.TrapViews/PushingWallsPicture.cs) · [AI guide](../man/AI-Guide.md#holes-soft-walls-and-other-traps)

`sealed class PushingWallsPicture`

Draws the walls that come out of the sides of a room. Each is a row of slabs, one tile wide, and those that are still behind the wall of the room are not drawn. Arrows on the ground show where a wall comes, and fill up from the wall while it trembles.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `PushingWallsPicture(PushingWallLook look, PushingWallSettings settings, RoomLook roomLook, int rows, PictureShelf shelf, GraphicsDevice graphics)` | Makes the slabs. `look` — How the walls look. `settings` — How they move. `roomLook` — How all rooms look, because the slabs are made in the same way. `rows` — How many rows of ground the room has. `shelf` — The pictures. `graphics` — The graphics card. |
| `void DrawGround(Frame frame, PushingWalls walls, float blend)` | Draws the arrows. Call it before everybody who stands on the ground. `frame` — The frame. `walls` — The walls. `blend` — How far the picture is between the last two steps, which is `Frame.Blend`. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `walls` is null. |
| `void Draw(Frame frame, PushingWalls walls, float blend)` | Draws the walls. `frame` — The frame. `walls` — The walls. `blend` — How far the picture is between the last two steps, which is `Frame.Blend`. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `walls` is null. |

Given `PushingWallsPicture picture, Frame frame, PushingWalls walls, float blend`.

```csharp
picture.Draw(frame, walls, blend);
```

## SoftWallLook

[Source](../../src/Shvlchck.TrapViews/SoftWallLook.cs) · [AI guide](../man/AI-Guide.md#holes-soft-walls-and-other-traps)

`sealed record SoftWallLook`

How walls look that break. Use it as the type of a property in a data file.

Create it with `new SoftWallLook { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Picture { get; init; }` | Gets the picture of the walls. |
| `required float Height { get; init; }` | Gets how high they are, in tiles. In a data file, minimum `0.05`, maximum `20`. |
| `required Color Inside { get; init; }` | Gets the color of the inside of their pieces. |
| `required int Pieces { get; init; }` | Gets into how many pieces each tile breaks. In a data file, minimum `2`, maximum `40`. |

## SoftWallsPicture

[Source](../../src/Shvlchck.TrapViews/SoftWallsPicture.cs) · [AI guide](../man/AI-Guide.md#holes-soft-walls-and-other-traps)

`sealed class SoftWallsPicture`

Draws the walls that break. Each tile is a block of its own, which falls into solid pieces of earth. Breaking a block takes about 30 milliseconds, so the pieces are made once, before the first room, and every room uses them again.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `SoftWallsPicture(int mostInARoom, SoftWallLook look, PictureShelf shelf, GraphicsDevice graphics)` | Makes the blocks and their pieces. `mostInARoom` — How many tiles that break the room with the most of them has. `look` — How they look. `shelf` — The pictures. `graphics` — The graphics card. |
| `void Enter(IEnumerable<TileMark> walls)` | Puts whole blocks where the walls of another room are. `walls` — The tiles, from `SoftWalls.Tiles`. `ArgumentException` — Thrown when there are more than were prepared. |
| `Vector3 GetPlace(int tile)` | Gives the middle of a block in the world. `tile` — The number of its tile. **Returns** The middle. |
| `FigureLook Hit(int tile)` | Lets a block tremble, and prepares it for an effect that breaks it. `tile` — The number of its tile. **Returns** What an effect can change. |
| `void Step(float stepSeconds)` | Lets the trembling go on. `stepSeconds` — How long the step is. |
| `void Draw(Frame frame, SoftWalls walls, float? glowsAt)` | Draws all blocks. `frame` — The frame. `walls` — Which of them are still there. `glowsAt` — The time in the room while they glow, or null while they do not. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `walls` is null. |

Given `SoftWallsPicture picture, SoftWalls walls`.

```csharp
picture.Enter(walls.Tiles);
```

## StruckBellLook

[Source](../../src/Shvlchck.TrapViews/StruckBellLook.cs) · [AI guide](../man/AI-Guide.md#holes-soft-walls-and-other-traps)

`sealed record StruckBellLook`

How a bell looks that dazes somebody. Use it as the type of a property in a data file.

Create it with `new StruckBellLook { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Picture { get; init; }` | Gets the picture of the bell with its rope. |
| `required float Height { get; init; }` | Gets how high the picture is, in tiles. In a data file, minimum `0.1`, maximum `20`. |
| `required float TilesUp { get; init; }` | Gets how high above the ground it ends, in tiles. In a data file, minimum `0`, maximum `10`. |
| `required float SwingDegrees { get; init; }` | Gets how far it swings to each side, in degrees. In a data file, minimum `0`, maximum `80`. |
| `required Color Ring { get; init; }` | Gets the color of the ring on the ground. |
| `required Color RingReady { get; init; }` | Gets the color of the ring while a blow would daze somebody. |
| `required float RingWidth { get; init; }` | Gets how wide the line of the ring is, in tiles. In a data file, minimum `0.005`, maximum `1`. |

## StruckBellPicture

[Source](../../src/Shvlchck.TrapViews/StruckBellPicture.cs) · [AI guide](../man/AI-Guide.md#holes-soft-walls-and-other-traps)

`sealed class StruckBellPicture(StruckBellLook look, StruckBellSettings settings, PictureShelf shelf, GraphicsDevice graphics)`

Draws a bell that hangs on a long rope and swings when it is struck. A ring on the ground shows how near somebody has to be. It closes while the bell cannot daze anybody yet, and glows when it would. `look` — How it looks. `settings` — How it works. `shelf` — The pictures. `graphics` — The graphics card.

Pass the arguments shown above.

| Member | What it does |
| --- | --- |
| `void DrawGround(Frame frame, StruckBell bell, bool wouldDaze)` | Draws the ring. Call it before everybody who stands on the ground. `frame` — The frame. `bell` — The bell. `wouldDaze` — Whether a blow on it would daze somebody now. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `bell` is null. |
| `void Draw(Frame frame, StruckBell bell, Vector2 hero, Vector3 away, Camera camera)` | Draws the bell. `frame` — The frame. `bell` — The bell. `hero` — Where the hero stands, in tiles. The bell must not hide them. `away` — The direction on the ground that goes away from the viewer, which is `FollowCamera.UpOnScreen`. `camera` — The camera at the drawn moment. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `bell` is null. |

Given `StruckBellPicture picture, Frame frame, StruckBell bell, Vector2 hero, Vector3 away, Camera camera`.

```csharp
picture.Draw(frame, bell, hero, away, camera);
```

***

❰ [Back to the API reference](README.md)
