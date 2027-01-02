❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Graphics · cameras, meshes and motion</h1>

</div>

These types place the view, draw solid shapes and smooth changes across fixed steps. It uses [Shvlchck.Core](Shvlchck.Core.md) and Shvlchck.Platform for window and graphics-card access.

Graphics reference pages: [drawing and resources](Shvlchck.Graphics.md), [light and visual effects](Shvlchck.Graphics.Lighting.md).

| Type | What it does |
| --- | --- |
| [Camera](#camera) | Decides which part of the world a frame shows. |
| [CameraView](#cameraview) | How a camera turns the world into a picture. |
| [FollowCamera](#followcamera) | Looks at something from above and follows it smoothly. |
| [FollowCameraSettings](#followcamerasettings) | How a `FollowCamera` looks at something and follows it. |
| [LevelCamera](#levelcamera) | Follows a character through a flat level that is larger than the picture, and never shows what is beside the level. |
| [LevelCameraSettings](#levelcamerasettings) | How a `LevelCamera` follows a character. |
| [CameraWaitingArea](#camerawaitingarea) | The area in which a character can move while the view of a `LevelCamera` waits. |
| [CameraLookAhead](#cameralookahead) | How far the view of a `LevelCamera` goes ahead of a character. |
| [Mesh](#mesh) | A 3D shape that the graphics card can draw. |
| [MeshData](#meshdata) | The shape of a mesh in ordinary memory. |
| [MeshVertex](#meshvertex) | One corner of the triangles in a mesh. |
| [MeshInstance](#meshinstance) | A mesh at one place in the world. |
| [Pose](#pose) | Where a thing is in the world, how it is turned and how large it is. |
| [SmoothedPose](#smoothedpose) | A thing that goes to a goal softly, with its place, its turn and its size together. |
| [SmoothedTurn](#smoothedturn) | A rotation that goes to a goal softly, on the shorter way. |
| [SmoothedValue](#smoothedvalue) | A number that goes to a goal softly: it speeds up, slows down, and never swings past a goal that stands still. |
| [BlendedValue](#blendedvalue) | A number that follows its goal softly, like a `SmoothedValue`, and also knows where it was before the last step. |

## Camera

[Source](../../src/Shvlchck.Graphics/Camera.cs) · [AI guide](../man/AI-Guide.md#a-camera-that-follows)

Decides which part of the world a frame shows. Use it with `Frame.UseCamera`. The camera looks at `Target`, along the negative Z direction unless it is turned. Switching the view keeps everything at the target the same size.

Construct a camera with `new Camera()`, or get a view from a camera controller. Use a screen with positive pixel dimensions in every projection, sizing or distance method. An empty screen throws `ArgumentException`.

| Member | Behavior |
| --- | --- |
| `CameraView View { get; set; }` | Gets or sets whether far things look smaller. A new camera is flat. `ArgumentOutOfRangeException` — Thrown when the value is not one of the views. |
| `Vector3 Target { get; set; }` | Gets or sets the point in the middle of the picture. `ArgumentException` — Thrown when a part of the position is not an ordinary number. |
| `float ViewHeight { get; set; }` | Gets or sets how much of the world fits between the bottom and the top of the picture at the target. The width follows from the shape of the window. Set `MinimumViewWidth` too when a certain width must always be visible. A flat view shows things up to 100 times this far in front of the target and behind it. A perspective view has no limit in the distance. In a game that is drawn as pixel art, a flat view shows as much as fits with a whole enlargement. That is at least nine tenths of this height, and often more. `GetViewSize` gives the real size. `ArgumentOutOfRangeException` — Thrown when the height is not an ordinary number above 0. Defaults to `10f`. |
| `float? MinimumViewWidth { get; set; }` | Gets or sets the width of the world at the target that is always visible, or null for no such width. In a window that is too narrow for it, the camera shows more height than `ViewHeight`. Set both to the size of a field, and the whole field is visible in a window of any shape. With pixel art, leave a margin around the field, because up to a tenth of the width can be cut off. `ArgumentOutOfRangeException` — Thrown when the width is not an ordinary number above 0. |
| `Quaternion Rotation { get; set; }` | Gets or sets how the camera is turned around its target. `ArgumentException` — Thrown when the value is not a rotation, such as when all its parts are 0. Defaults to `Quaternion.Identity`. |
| `float FieldOfView { get; set; }` | Gets or sets the angle between the bottom and the top of a perspective view, in radians. A larger angle makes depth look stronger. The camera moves closer to the target to make up for it. `ArgumentOutOfRangeException` — Thrown when the angle is not above 0 and below pi. Defaults to `MathF.PI / 4f`. |
| `void LookFrom(Vector3 position, Vector3 target)` | Puts a camera with a perspective view somewhere, and lets it look at a point. It sets `Target`, `ViewHeight` and `Rotation` for that. Set `FieldOfView` before it. Leave `MinimumViewWidth` at null, because it moves the camera back in a narrow window. A flat view is not anywhere, so it only looks in the same direction. `position` — Where the camera is. `target` — The point in the middle of the picture. `ArgumentException` — Thrown when the positions are less than 0.000001 units apart or a component is nonfinite. A derived view height that is zero or nonfinite can throw `ArgumentOutOfRangeException`. |
| `Vector2? WorldToScreen(Vector3 position, ScreenSize screen)` | Finds where a point of the world is on the screen. `position` — The point in the world. `screen` — The size of the picture, such as `Frame.ScreenSize`. Returns the distance in pixels from the top left corner of the picture, or null when the point is behind the camera. The result can be outside the picture. |
| `Vector3? ScreenToWorld(Vector2 position, ScreenSize screen, float z = 0f)` | Finds which point of the world is at a place on the screen, such as under the mouse. Many points are behind each other on the screen, so the result is the one with the given Z. `position` — The distance in pixels from the top left corner of the picture. `screen` — The size of the picture, such as `Frame.ScreenSize`. `z` — The Z of the point to find. A sprite has the same Z everywhere. Returns the point, or null when nothing with that Z is at that place on the screen. |
| `Vector3? ScreenToGround(Vector2 position, ScreenSize screen, float height = 0f)` | Finds which point of level ground is at a place on the screen, such as the place on a table or a floor below the mouse. It is for a camera that looks down on the ground. `ScreenToWorld` is for a flat game, in which everything has one Z. Something that is carried above a table stays below the mouse when `height` is its own height. `position` — The distance in pixels from the top left corner of the picture. `screen` — The size of the picture, such as `Frame.ScreenSize`. `height` — The Y of the ground. Returns the point, or null when the ground is not at that place on the screen, such as above the horizon. |
| `Vector2 GetViewSize(ScreenSize screen)` | Finds how much of the world fits on the picture at the target, for example to draw only what is visible. It depends on the shape of the window. For pixel art it also depends on the size, because only whole enlargements are possible. `screen` — The size of the picture, such as `Frame.ScreenSize`. Returns the width and height in units of the world, measured along the picture when the camera is turned. |
| `float GetDistance(Vector3 position, ScreenSize screen)` | Finds how far away a point of the world is, straight along the view and not along a slanted line. It is the distance that a `BackgroundBlur` needs, such as that of the player. `position` — The point in the world. `screen` — The size of the picture, such as `Frame.ScreenSize`. Returns the distance in units of the world. It is below 0 behind a perspective camera. A flat one measures from its target. |

*Not compiled.*

```csharp
Camera camera = new() { ViewHeight = 12f };
frame.UseCamera(camera);
```

| Member | What it does |
| --- | --- |
| `float GetUprightStretch(Vector3 position, ScreenSize screen)` | Finds how much taller an `SpriteFacing.Upright` sprite must be to have its right shape on the picture. Seen from above at a slant, everything upright looks shorter, but a drawn person should not. Multiply the height of the sprite by it, and lift the sprite by half of the new height. It is a little different everywhere on the picture of a perspective view, so ask for the place where the sprite stands. The shadow gets longer by the same share. `position` — The point in the world where the sprite stands. `screen` — The size of the picture, such as `Frame.ScreenSize`. `ArgumentException` — Thrown when the screen has no size, or a part of the position is not an ordinary number. **Returns** 1 for a camera that looks straight ahead, about 1.4 for one that looks down by 45 degrees, and never more than 4, because nothing can make up for a view from straight above. |
| `static Camera CreateForMap(float columns, float rows, float tilesAround)` | Makes a camera that stands still and shows a whole map, such as a board. One tile is one unit of the world. `columns` — How many tiles the map is wide. `rows` — How many tiles it is high. `tilesAround` — How much room there is below the map and above it, in tiles. `ArgumentOutOfRangeException` — Thrown when the map has no size. **Returns** The camera. |

## CameraView

[Source](../../src/Shvlchck.Graphics/CameraView.cs) · [AI guide](../man/AI-Guide.md#a-camera-that-follows)

How a camera turns the world into a picture.

| Member | Behavior |
| --- | --- |
| `Flat` | Things keep their size however far away they are, which suits 2D games. |
| `Perspective` | Things look smaller when they are farther away, as they do in real life. |

## FollowCamera

[Source](../../src/Shvlchck.Graphics/FollowCamera.cs) · [AI guide](../man/AI-Guide.md#a-camera-that-follows)

Looks at something from above and follows it smoothly. Call `Follow` in each step, and `GetCamera` when drawing. `UpOnScreen` and `RightOnScreen` turn what the player presses into a direction on the ground, so that up is always up on the screen.

Construct it with non-null settings. Use finite angles and target positions, a positive distance, and nonnegative delays. Set the field of view above 0 and below 180 degrees. Call `Follow` during updates and use the returned camera immediately for drawing. The controller reuses it.

| Member | Behavior |
| --- | --- |
| `FollowCamera(FollowCameraSettings settings, Vector3 target)` | Creates a camera that already looks at its target. `settings` — How the camera looks and follows. `target` — What it looks at in the beginning. `ArgumentNullException` — Thrown when `settings` is null. |
| `Vector3 UpOnScreen { get; }` | Gets the direction on the ground that goes straight up on the screen. Its length is 1. |
| `Vector3 RightOnScreen { get; }` | Gets the direction on the ground that goes straight to the right on the screen. Its length is 1. |
| `Vector3 Target { get; }` | Gets the point in the middle of the picture. |
| `void Follow(Vector3 place, float stepSeconds)` | Moves the camera a part of the way to where something is now. Call it once in each step. `place` — Where it is. `stepSeconds` — How much time has passed. |
| `void JumpTo(Vector3 place)` | Looks at a place right away, without moving there. `place` — What to look at. |
| `Camera GetCamera(float blend)` | Gets the camera for drawing. `blend` — How far the drawn moment is between the last two steps, from `Frame.Blend`. Returns the camera. It is the same one each time, so do not keep it for later. |

*Not compiled.*

```csharp
frame.UseCamera(follow.GetCamera(frame.Blend));
```

## FollowCameraSettings

[Source](../../src/Shvlchck.Graphics/FollowCameraSettings.cs) · [AI guide](../man/AI-Guide.md#a-camera-that-follows)

How a `FollowCamera` looks at something and follows it. It can be a data file, or a part of one.

Create it with a `new FollowCameraSettings { ... }` initializer and set all required properties.

| Member | Behavior |
| --- | --- |
| `required float DegreesAround { get; init; }` | Yaw in degrees. At 0 the camera looks toward negative Z. The data-file range is −180 through 180. |
| `required float DegreesDown { get; init; }` | Gets how steeply the camera looks down, in degrees. 90 looks straight down. The data-file range is 1 through 90. |
| `required float Distance { get; init; }` | Gets how far away from its target the camera is. The data-file range is 0.1 through 1,000. |
| `required float DegreesOfView { get; init; }` | Gets the angle between the bottom and the top of the picture, in degrees. The data-file range is 1 through 170. |
| `required float SecondsBehind { get; init; }` | Gets how slowly the camera follows. In this many seconds it makes up about two thirds of the way. 0 stays exactly on the target. The data-file range is 0 through 60. |
| `required float SecondsBehindInHeight { get; init; }` | Gets the same as `SecondsBehind`, for the way up and down. The data-file range is 0 through 60. |

## LevelCamera

[Source](../../src/Shvlchck.Graphics/LevelCamera.cs) · [AI guide](../man/AI-Guide.md#a-camera-for-a-level)

Follows a character through a flat level that is larger than the picture, and never shows what is beside the level. Call `Follow` in each step, after the character has moved, and `GetCamera` when drawing. The lower left corner of the level is at 0, 0 in the world, and Y points up. The view waits while the character makes small moves or jumps, looks ahead to the side that the character runs to, and goes to ground at another height softly. For a 3D game that looks from above, use `FollowCamera`.

Construct it with a flat view, non-null settings, positive level dimensions and a positive step rate. The waiting area, look-ahead and delay values must be finite and nonnegative. Update the camera after moving the player.

| Member | Behavior |
| --- | --- |
| `LevelCamera(LevelCameraSettings settings, Camera view, Vector2 levelSize, Vector2 feet, int stepsPerSecond)` | Creates a camera that already shows the character. `settings` — How the camera follows. `view` — A flat camera with the `Camera.ViewHeight` and `Camera.MinimumViewWidth` that the game needs. The level camera points it at the right place from now on. `levelSize` — The width and height of the level, such as the columns and rows of its tile map. `feet` — Where the character is at first: the middle of its lower side. `stepsPerSecond` — How many steps make one second, which is `stepsPerSecond` in `game.json`. `ArgumentException` — Thrown when a value makes no sense. The message says what to do. |
| `Vector2 Center { get; }` | Gets the middle of the view after the last step. |
| `void Follow(Vector2 feet, ScreenSize screen, bool isOnGround = true)` | Follows the character for one step. Call it once in each step, after the character has moved. `feet` — Where the character is: the middle of its lower side. `screen` — The size of the picture, such as `input.ScreenSize`. `isOnGround` — Whether the character stands on something. In the air the view keeps its height, so that a jump does not shake it. In a game that is seen from above, leave it at true. |
| `void JumpTo(Vector2 feet)` | Shows the character at once, such as after it started again somewhere else. `feet` — Where the character is: the middle of its lower side. |
| `Camera GetCamera(float blend, ScreenSize screen)` | Gets the camera for drawing. `blend` — How far the drawn moment is between the last two steps, from `Frame.Blend`. `screen` — The size of the picture, from `Frame.ScreenSize`. Returns the camera. It is the same one each time, so do not keep it for later. |

*Not compiled.*

```csharp
frame.UseCamera(camera.GetCamera(frame.Blend, frame.ScreenSize));
```

## LevelCameraSettings

[Source](../../src/Shvlchck.Graphics/LevelCameraSettings.cs) · [AI guide](../man/AI-Guide.md#a-camera-for-a-level)

How a `LevelCamera` follows a character. It can be a data file, or a part of one. All distances are in units of the world. In a level that is a tile map, one unit is one tile.

Create it with a `new LevelCameraSettings { ... }` initializer and set all required properties.

| Member | Behavior |
| --- | --- |
| `required float EdgeSpace { get; init; }` | Minimum space between the feet and the view edges, in world units. The level edges can take precedence. The data-file range is 0 through 20. |
| `required CameraWaitingArea WaitingArea { get; init; }` | Gets the area around the character in which it can move while the view waits. |
| `required CameraLookAhead LookAhead { get; init; }` | Gets how far the view goes ahead of a character that moves to one side. |
| `required float HeightAboveFeet { get; init; }` | Gets how far the middle of the picture is above the character's feet. The data-file range is −20 through 20. |
| `required float SecondsBehind { get; init; }` | Gets how far the view stays behind a character that runs, in seconds. More is softer. With 0 it is never behind. The data-file range is 0 through 5. |
| `required float SecondsBehindInHeight { get; init; }` | Gets the same as `SecondsBehind`, for going up and down. The data-file range is 0 through 5. |

## CameraWaitingArea

[Source](../../src/Shvlchck.Graphics/LevelCameraSettings.cs) · [AI guide](../man/AI-Guide.md#a-camera-for-a-level)

The area in which a character can move while the view of a `LevelCamera` waits.

Create it with a `new CameraWaitingArea { ... }` initializer and set all required properties.

| Member | Behavior |
| --- | --- |
| `required float Up { get; init; }` | How far the feet can rise before the view follows, in world units. The data-file range is 0 through 20. |
| `required float Width { get; init; }` | Gets how wide it is. The data-file range is 0 through 20. |
| `required float Down { get; init; }` | Gets how far the feet can fall below the last ground before the view follows. The data-file range is 0 through 20. |

## CameraLookAhead

[Source](../../src/Shvlchck.Graphics/LevelCameraSettings.cs) · [AI guide](../man/AI-Guide.md#a-camera-for-a-level)

How far the view of a `LevelCamera` goes ahead of a character.

Create it with a `new CameraLookAhead { ... }` initializer and set all required properties.

| Member | Behavior |
| --- | --- |
| `required float Distance { get; init; }` | Gets how far it goes to the side that the character moves to. The data-file range is 0 through 20. |
| `required float SecondsBehind { get; init; }` | Gets how slowly the view goes ahead, in seconds. After about three times as long it is there. The data-file range is 0 through 5. |

## Mesh

[Source](../../src/Shvlchck.Graphics/Mesh.cs) · [AI guide](../man/AI-Guide.md#light-and-shadows)

A 3D shape that the graphics card can draw. Create it with `GraphicsDevice.CreateMesh`. It stays on the graphics card until the game ends or `Dispose` frees it, so create it once and not for every frame.

Get it from `GraphicsDevice.CreateMesh`. Dispose it when you no longer draw it. A disposed mesh or a mesh from another graphics device cannot be drawn.

| Member | Behavior |
| --- | --- |
| `void Dispose()` | Frees the memory that the mesh takes on the graphics card. It cannot be drawn after this. A game needs this only for what it no longer uses while it goes on, such as the last level's ground. The engine frees the rest when the game ends. Freeing a mesh twice is allowed. |

## MeshData

[Source](../../src/Shvlchck.Graphics/MeshData.cs) · [AI guide](../man/AI-Guide.md#light-and-shadows)

The shape of a mesh in ordinary memory. Make a `Mesh` from it to draw it.

| Member | Behavior |
| --- | --- |
| `MeshData(ReadOnlySpan<MeshVertex> vertices, ReadOnlySpan<int> indices)` | Creates a shape from triangles. `vertices` — The corners. Triangles can share them. `indices` — Three numbers for each triangle, which say which vertices are its corners. Seen from the front they run counterclockwise. The back of a triangle is not drawn. `ArgumentException` — Thrown when there are no triangles, a triangle is not complete, a triangle uses a vertex that does not exist, a vertex has a number that is not finite, or a vertex has a normal that points nowhere. |
| `ReadOnlySpan<MeshVertex> Vertices { get; }` | Gets the corners. |
| `ReadOnlySpan<int> Indices { get; }` | Gets three numbers for each triangle, which say which vertices are its corners. |
| `static MeshData CreateBox(Vector3 size)` | Creates a white box around the center, with the whole texture on every side. Each side has its own four vertices, so sides can have different colors. The sides come in this order: front (positive Z), back, right (positive X), left, top (positive Y), bottom. `size` — The width (X), height (Y) and depth (Z). Returns the box. `ArgumentOutOfRangeException` — Thrown when a part of `size` is not an ordinary number above 0. |
| `static MeshData CreateBall(float radius, int sides = 32)` | Creates a white ball around the center, with the texture wrapped around it once, like a map around a globe. The top edge of the texture is at the top of the ball (positive Y) and its bottom edge at the bottom, so both are squeezed into a point. The middle of the texture is at the front (positive Z). The left and right edges meet at the back. `radius` — The distance from the center to the surface. `sides` — How many flat pieces go around the ball, from 4 to 256. It has half as many from top to bottom. More pieces look rounder. Returns the ball. `ArgumentOutOfRangeException` — Thrown when `radius` is not an ordinary number above 0, or `sides` is outside its range. |

*Not compiled.*

```csharp
MeshData cube = MeshData.CreateBox(Vector3.One);
```

## MeshVertex

[Source](../../src/Shvlchck.Graphics/MeshVertex.cs) · [AI guide](../man/AI-Guide.md#light-and-shadows)

One corner of the triangles in a mesh.

Construct with `MeshVertex(Vector3 Position, Vector2 TextureCoordinates, Color Color)`.

- `Position` — Where the corner is, compared with the center of the mesh.
- `TextureCoordinates` — The point of the texture that belongs here. (0, 0) is the texture's top left and (1, 1) is its bottom right. The texture repeats outside that range.
- `Color` — The color that the texture is multiplied by. White changes nothing.

| Member | Behavior |
| --- | --- |
| `Vector3? Normal { get; init; }` | Gets which way the surface faces here, or null to work it out from the triangles. Only a light uses it. Without it, triangles that share a vertex look like one round surface there. Give each side of a shape its own vertices for a sharp edge between them. The length makes no difference. |

## MeshInstance

[Source](../../src/Shvlchck.Graphics/MeshInstance.cs) · [AI guide](../man/AI-Guide.md#light-and-shadows)

A mesh at one place in the world. Draw it with `Frame.Draw(in MeshInstance)`.

Construct it from a mesh and texture. Use it while both resources are alive.

Construct with `MeshInstance(Mesh Mesh, Texture Texture)`.

- `Mesh` — The shape.
- `Texture` — The picture on the shape.

| Member | Behavior |
| --- | --- |
| `Vector3 Position { get; init; }` | Gets where the center of the mesh is. X points right, Y points up and Z points toward the viewer. |
| `Quaternion Rotation { get; init; } = Quaternion.Identity` | Gets how the mesh is turned. |
| `Vector3 Scale { get; init; } = Vector3.One` | Gets how much larger the mesh is in each of its own directions. No part can be below 0. |
| `Color Tint { get; init; } = Color.White` | Gets the color that the mesh is multiplied by. White changes nothing, and a lower alpha fades it. |
| `bool IsLit { get; init; } = true` | Gets whether a light changes the mesh. Without `Frame.UseLight` it makes no difference. Turn it off for something that glows. The mesh then has its own colors, throws no shadow and shows none. |
| `bool HasHaze { get; init; } = true` | Gets whether a haze changes the mesh. Without `Frame.UseHaze` it makes no difference. Turn it off for what belongs to the sky, such as clouds. |
| `float OwnLight { get; init; }` | Gets how much light the mesh gives off by itself, in a picture with `Frame.UseBrightLight`. 0 is none. With 1, it has the color of its texture even in the dark. Glowing metal has about 5, and more than that looks white. It does not light other things. |
| `int Layer { get; init; }` | Gets the draw layer. A higher layer always covers a lower one, whatever their positions are. |
| `MeshInstance(Mesh mesh, Material material)` | Creates a mesh that has only the color of its material, without a texture. `mesh` — The shape. `material` — What it is made of. `ArgumentNullException` — Thrown when one of the two is missing. |
| `Material? Material { get; init; }` | Gets what the mesh is made of, or null for a dull thing with the colors of its texture. A `Silhouette` and a `Guise` show only the texture. A mesh without a material is drawn exactly as before there were any. |
| `GroundMarks Marks { get; init; }` | Gets whether it is ground that shows the marks of a `GroundMemory`. Without `Frame.UseGroundMemory` it makes no difference. Marks lie only on what faces up and takes the light. They change neither the shape of the mesh nor its outline. Glass and things that are flat in 2D show none. |

*Not compiled.*

```csharp
frame.Draw(new MeshInstance(mesh, texture) { Position = Vector3.UnitY });
```

| Member | What it does |
| --- | --- |
| `bool IsBelowOthers { get; init; }` | Gets whether it is drawn before all other see-through things of its layer, for a shadow or a sign that lies on the ground below everybody. Those that say so cover each other in the order in which they were drawn. What is solid still hides them. |

## Pose

[Source](../../src/Shvlchck.Graphics/Pose.cs) · [AI guide](../man/AI-Guide.md#a-value-that-follows-a-goal)

Where a thing is in the world, how it is turned and how large it is. It never changes: every method gives a new one. A `default` pose has no rotation and no size, so give it all three values.

Construct with `Pose(Vector3 Position, Quaternion Rotation, float Scale)`.

- `Position` — The middle of the thing.
- `Rotation` — How it is turned. `Quaternion.Identity` is not turned.
- `Scale` — How large it is, compared with its usual size. 1 is the usual size.

| Member | Behavior |
| --- | --- |
| `Pose TurnOver()` | Gives the same place with the other side up, for a thing that lies flat, such as a card or a coin. Returns the pose after half a turn around the thing's own Z axis. |
| `Vector3 FindPlace(Vector3 offset)` | Finds a place on the thing, wherever it is and however it is turned. `offset` — The way from the middle, for a thing that is not turned and has its usual size. Returns the place in the world. |
| `Pose LeanBack(Vector3 velocity, float degreesOfOne, float mostDegrees)` | Tilts a flat thing as if the air held it back while it moves: the side that goes first comes up. `velocity` — How fast it moves, in units each second, such as `SmoothedPose.Velocity`. Up and down does not count. `degreesOfOne` — How far it tilts at a speed of 1. `mostDegrees` — How far it tilts at most. Returns the tilted pose at the same place. |
| `static Pose Blend(in Pose from, in Pose to, float amount)` | Finds a pose between two others. `from` — The pose at 0. `to` — The pose at 1. `amount` — How far it is on the way, from 0 to 1. Returns the pose between them. It turns the shorter way. |

*Not compiled.*

```csharp
Pose pose = new(Vector3.Zero, Quaternion.Identity, 1f);
Vector3 anchor = pose.FindPlace(Vector3.UnitY);
```

## SmoothedPose

[Source](../../src/Shvlchck.Graphics/SmoothedPose.cs) · [AI guide](../man/AI-Guide.md#a-value-that-follows-a-goal)

A thing that goes to a goal softly, with its place, its turn and its size together. It is for a `Pose` what `SmoothedValue` is for a number. Call `StepTo` in every step and say where the thing should be. The goal may be another one each time, so it can turn around on the way without a jerk. Draw it at `GetBetween`. It makes no garbage.

| Member | Behavior |
| --- | --- |
| `SmoothedPose(in Pose start, float secondsBehind, int stepsPerSecond)` | Makes a thing that stands still. `start` — Where the thing is at first. `secondsBehind` — How far it stays behind a goal that moves evenly, in seconds. With 0 it is always at the goal. A goal that stands still is almost reached after about three times as long. `stepsPerSecond` — How many steps make one second, as in the `game.json` of the game. `ArgumentOutOfRangeException` — Thrown when the time is below 0, or when there is not even one step. `ArgumentException` — Thrown when the start is not a complete pose, such as one without a rotation. |
| `float SecondsBehind { get; set; }` | Gets or sets how far the thing stays behind a goal that moves evenly, in seconds. It can change on the way, such as for a thing that is let go. The thing keeps its speed then. `ArgumentOutOfRangeException` — Thrown when the time is below 0. |
| `Pose Value { get; }` | Gets where the thing is after the last step. |
| `Vector3 Velocity { get; }` | Gets how fast it moves, in units each second. |
| `bool IsWaiting { get; }` | Gets whether the thing still waits where it is, although it has a goal. |
| `bool IsAtGoal { get; } = true` | Gets whether the thing is at the goal of the last step, or so close that nobody could see the rest of the way. |
| `void Wait(float seconds)` | Lets the thing stay where it is for a while, such as until others have begun to move. `seconds` — How long. When `SecondsBehind` is 0, it does not wait. `ArgumentOutOfRangeException` — Thrown when the time is below 0. |
| `void StepTo(in Pose goal, float hop = 0f)` | Goes one step nearer to a goal, or waits. `goal` — Where the thing should be, which can be another place in every step. `hop` — How much higher than the goal it flies for each unit that it is still away along the ground, so that it goes there in an arc. Up is Y. 0 is a straight way. `ArgumentException` — Thrown when the goal is not a complete pose, or the hop is not an ordinary number. |
| `void JumpTo(in Pose pose)` | Puts the thing somewhere at once, where it stands still. `pose` — The new place. `ArgumentException` — Thrown when it is not a complete pose. |
| `bool IsNear(in Pose goal, float distance)` | Says whether the thing is close to a place, such as to let something happen a little before it arrives. `goal` — The place. `distance` — How far away still counts, in units. The scale may be off by the same number, and the turn by a little less than 90 degrees at 0.3 and by 16 degrees at 0.01. True when place, turn and size are all that close. |
| `Pose GetBetween(float blend)` | Finds where to draw the thing, for a picture between the last two steps. `blend` — How far the picture is between the two, from 0 to 1. It is `Frame.Blend`. Returns the pose at that moment. |

*Not compiled.*

```csharp
SmoothedPose motion = new(start, 0.2f, 60);
motion.StepTo(goal);
```

## SmoothedTurn

[Source](../../src/Shvlchck.Graphics/SmoothedTurn.cs) · [AI guide](../man/AI-Guide.md#a-value-that-follows-a-goal)

A rotation that goes to a goal softly, on the shorter way. It is for a turn what `SmoothedValue` is for a number. Call `StepTo` in every step. The goal may be another one each time. The four numbers of the rotation go to the goal one by one, and are then made into a rotation again. For the short times that things in a game need to turn, nobody can see the difference to a turn with an even speed. It makes no garbage.

| Member | Behavior |
| --- | --- |
| `SmoothedTurn(Quaternion start, float secondsBehind, int stepsPerSecond)` | Makes a rotation that stands still. `start` — How the thing is turned at first. `secondsBehind` — How far it stays behind a goal that turns evenly, in seconds. With 0 it is always at the goal. `stepsPerSecond` — How many steps make one second, as in the `game.json` of the game. `ArgumentOutOfRangeException` — Thrown when the time is below 0, or when there is not even one step. `ArgumentException` — Thrown when the start is not a rotation. |
| `float SecondsBehind { get; set; }` | Gets or sets how far it stays behind a goal that turns evenly, in seconds. It can change on the way. `ArgumentOutOfRangeException` — Thrown when the time is below 0. |
| `Quaternion Value { get; }` | Gets how the thing is turned after the last step. |
| `void StepTo(Quaternion goal)` | Goes one step nearer to a goal. `goal` — The goal, which can be another one in every step. `ArgumentException` — Thrown when the goal is not a rotation. |
| `void JumpTo(Quaternion rotation)` | Turns the thing at once. It then stands still. `rotation` — How it is turned. `ArgumentException` — Thrown when it is not a rotation. |

*Not compiled.*

```csharp
SmoothedTurn turn = new(Quaternion.Identity, 0.2f, 60);
turn.StepTo(Quaternion.CreateFromAxisAngle(Vector3.UnitY, 1f));
```

## SmoothedValue

[Source](../../src/Shvlchck.Graphics/SmoothedValue.cs) · [AI guide](../man/AI-Guide.md#a-value-that-follows-a-goal)

A number that goes to a goal softly: it speeds up, slows down, and never swings past a goal that stands still. Call `StepTo` in every step. The goal may be another one each time: the value then turns around softly, because it keeps its speed. It moves like a weight on a spring with exactly as much friction as it needs to not swing. The movement between two steps is calculated and not guessed, so any number of steps per second gives the same movement. It makes no garbage.

| Member | Behavior |
| --- | --- |
| `SmoothedValue(float secondsBehind, int stepsPerSecond)` | Makes a value that stands still at 0. Use `JumpTo` to let it begin somewhere else. `secondsBehind` — How far the value stays behind a goal that moves evenly, in seconds. With 0 it is always at the goal. A goal that stands still is almost reached after about three times as long. `stepsPerSecond` — How many steps make one second, as in the `game.json` of the game. `ArgumentOutOfRangeException` — Thrown when the time is below 0, or when there is not even one step. |
| `float SecondsBehind { get; set; }` | Gets or sets how far the value stays behind a goal that moves evenly, in seconds. It can change on the way, such as for a thing that hurries. The value keeps its speed then. `ArgumentOutOfRangeException` — Thrown when the time is below 0. Defaults to zero. |
| `float Value { get; }` | Gets the number after the last step. |
| `float Speed { get; }` | Gets how fast the number changes, in units each second. It is 0 for a value that is always at its goal. |
| `void StepTo(float goal)` | Goes one step nearer to a goal. `goal` — The goal, which can be another one in every step. `ArgumentException` — Thrown when the goal is not an ordinary number. |
| `void JumpTo(float value)` | Puts the value somewhere at once, where it stands still. `value` — The new number. `ArgumentException` — Thrown when it is not an ordinary number. |

*Not compiled.*

```csharp
SmoothedValue position = new(0.2f, 60);
position.StepTo(4f);
```

## BlendedValue

[Source](../../src/Shvlchck.Graphics/BlendedValue.cs) · [AI guide](../man/AI-Guide.md#a-value-that-follows-a-goal)

A number that follows its goal softly, like a `SmoothedValue`, and also knows where it was before the last step. So a picture that is drawn between two steps can show it without trembling. Call `StepTo` in every step, and `Get` with `frame.Blend` while drawing. It makes no garbage.

Construct with `BlendedValue(float secondsBehind, int stepsPerSecond)`.

- `secondsBehind` — How far it stays behind a goal that moves evenly, in seconds. With 0 it is always at the goal.
- `stepsPerSecond` — How many steps make one second, as in the `game.json` of the game.

| Member | Behavior |
| --- | --- |
| `float Value { get; }` | Gets the number after the last step. |
| `float Speed { get; }` | Gets how fast the number changes, in units each second. |
| `void StepTo(float goal)` | Goes one step nearer to a goal. `goal` — The goal, which can be another one in every step. `ArgumentException` — Thrown when the goal is not an ordinary number. |
| `void JumpTo(float number)` | Puts the number somewhere at once, where it stands still. `number` — The new number. `ArgumentException` — Thrown when it is not an ordinary number. |
| `void MoveTo(float goal, bool isAtOnce)` | Goes one step nearer to a goal, or is there at once. `goal` — The goal. `isAtOnce` — True to be there at once, such as after the game jumped to another place. `ArgumentException` — Thrown when the goal is not an ordinary number. |
| `float Get(float blend)` | Gets the number for a picture between two steps. `blend` — How far the picture is from the step before to the last one, from 0 to 1. While drawing it is `frame.Blend`. Returns the number at that moment. |

*Not compiled.*

```csharp
float value = position.Get(frame.Blend);
```
