❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Graphics · drawing and resources</h1>

</div>

Use this page for frames, images, sprites, lettering and drawing to a texture. It uses [Shvlchck.Core](Shvlchck.Core.md) and Shvlchck.Platform for window and graphics-card access.

Graphics reference pages: [cameras, meshes and motion](Shvlchck.Graphics.Space.md), [light and visual effects](Shvlchck.Graphics.Lighting.md).

See also [water](Shvlchck.Graphics.Water.md), [weather and sky](Shvlchck.Graphics.Weather.md), [materials and meshes](Shvlchck.Graphics.Materials.md) and [screen effects](Shvlchck.Graphics.Screen.md).

| Type | What it does |
| --- | --- |
| [Frame](#frame) | One picture that a game draws. |
| [GraphicsDevice](#graphicsdevice) | The connection to the graphics card. |
| [Image](#image) | A picture in ordinary memory. |
| [Texture](#texture) | A picture that the graphics card can draw. |
| [TextureFilter](#texturefilter) | How a texture looks when it is drawn larger, smaller or turned. |
| [DrawnPicture](#drawnpicture) | A picture that a game draws itself and then uses like any other, such as a small map, a mirror or a card with a preview. |
| [SpriteSheet](#spritesheet) | A texture with one or more sprites on it, and the scale at which they are drawn. |
| [Sprite](#sprite) | A flat picture. |
| [SpriteFacing](#spritefacing) | Which way a `Sprite` in the world faces. |
| [PixelRegion](#pixelregion) | A rectangle of pixels on a texture, measured from the texture's top left corner. |
| [PicturePart](#picturepart) | A rectangle in a picture, for data files. |
| [Text](#text) | Words to draw, on the screen with `Frame.DrawOnScreen(in Text)` or in the world with `Frame.Draw(in Text)`. |
| [TextAlignment](#textalignment) | Which part of each line of a `Text` is at the text's position. |
| [Font](#font) | Pictures of characters, for drawing a `Text`. |
| [ScreenArea](#screenarea) | A rectangle on the screen, in pixels from the top left corner. |
| [ScrollingBackground](#scrollingbackground) | Draws pictures behind a flat level that move more slowly than it does, so they seem to be far away. |
| [BackgroundLayer](#backgroundlayer) | One picture of a `ScrollingBackground`. |
| [LevelViewSettings](#levelviewsettings) | How much of a map the picture shows, and how it follows the player. |
| [PicturePieces](#picturepieces) | A picture with several pieces on the graphics card, such as a chest that is shut or open, ready to draw by the role of each piece. |
| [PicturePiecesFile](#picturepiecesfile) | Where the pieces are in a picture that has several, or that needs to know where it stands. |
| [PicturePiece](#picturepiece) | One piece of a picture. |
| [SoftSpot](#softspot) | A soft dark spot on the ground below somebody or something. |
| [SpriteFigure](#spritefigure) | The person or animal that a `Sprite` is a part of, for figures whose arms and legs are sprites of their own. |
| [StillCamera](#stillcamera) | A camera in 3D that always looks in the same direction, as a part of a data file. |
| [WorldPlace](#worldplace) | A place or a size in a world in 3D, as a part of a data file. |

## Frame

[Source](../../src/Shvlchck.Graphics/Frame.cs) · [AI guide](../man/AI-Guide.md#draw)

One picture that a game draws. The engine shows it when the game's draw method returns. The engine reuses this object, so do not keep it after the draw method returns. A nearer thing covers a farther one, whatever the order in which they are drawn. Sprites with the same Z cover the ones that were drawn before them. See-through things show what is behind them. What is drawn on the screen covers the whole world.

Use the frame passed to your game’s draw callback or to the callback of `DrawnPicture.Draw`. Its contents and settings are for that draw only. When the engine submits a frame, an unusable lighting setup or a bend above the last effects layer throws `InvalidOperationException`. Keep drawn resources alive until submission.

| Member | Behavior |
| --- | --- |
| `float Blend { get; }` | Gets how far this picture is between the last two simulation steps, from 0 to 1. Draw a moving thing at `previous + ((current - previous) * Blend)`, where the two values are from before and after the last step. Movement then looks smooth on every display. |
| `ScreenSize ScreenSize { get; }` | Gets the size of this picture. It changes when the player resizes the window. |
| `bool HasEffects { get; }` | Gets whether `UseEffects` was called for this picture, so that a `Lamp` can shine in a flat view. `CanShowLamps` also knows about pictures with a perspective camera. |
| `bool IsInSpace { get; }` | Gets whether this picture shows a world with depth, which is one with a perspective camera. Ask after `UseCamera`. |
| `bool CanShowLamps { get; }` | Gets whether a `Lamp` can shine now: after `UseLight` with a perspective camera, and after `UseEffects` with a flat one. Ask after `UseCamera`. |
| `bool HasBrightLight { get; }` | Gets whether `UseBrightLight` was called for this picture, so that something can be brighter than white. |
| `void Clear(Color color)` | Sets the color behind everything else. A frame that is never cleared is black. It does not remove what was already drawn on this frame. `color` — The color of the background. |
| `void UseCamera(Camera camera)` | Chooses what this picture shows. Without this call it is a new `Camera`. One camera counts for the whole picture, also for what was drawn before this call. If a game calls this again, the last camera counts. Changing the camera afterwards has no effect on this picture. `camera` — The camera to look through. `ArgumentNullException` — Thrown when `camera` is null. |
| `void ShakeView(Vector2 offset)` | Moves the finished view a little, for a view that shakes. Use it with a `ViewShake`. It changes only what is seen. The camera stays as it is, so `Camera.ScreenToWorld` still finds the same place below the mouse, and nothing moves on the screen. Pixel art moves by whole pixels of the picture. One offset counts for the whole picture, also for what was drawn before this call. If a game calls this again, the last one counts. `offset` — How far to the right and up the view moves, in units of the world at the target of the camera. `ArgumentException` — Thrown when a part of it is not an ordinary number. |
| `void UseLight(Light light)` | Chooses the light on this picture's meshes and lit sprites. Without this call everything has its own colors. One light counts for the whole picture and all its layers, also for what was drawn before this call. If a game calls this again, the last light counts. Changing the light afterwards has no effect on this picture. It changes no texts and nothing on the screen, and only sprites with `Sprite.IsLit`. `MeshInstance.IsLit` takes a mesh out. With a perspective camera, a `Lamp` adds light around a place. `light` — The light. `ArgumentNullException` — Thrown when `light` is null. |
| `void UseSky(Sky sky)` | Draws a sky behind everything, in place of the color from `Clear`. One sky counts for the whole picture. If a game calls this again, the last sky counts. Changing the sky afterwards has no effect on this picture. It is made for a perspective camera. A flat one looks the same way everywhere, so it shows one color of the sky. `sky` — The sky. `ArgumentNullException` — Thrown when `sky` is null. |
| `void UseHaze(Haze haze)` | Fills the air with a haze, so that things far away get its color. One haze counts for the whole picture and all its layers, also for what was drawn before this call. If a game calls this again, the last haze counts. Changing the haze afterwards has no effect on this picture. It changes meshes, sprites and texts of the world, but not the sky and nothing on the screen. `MeshInstance.HasHaze` takes a mesh out. A flat camera shows no haze, because nothing is far from it. `haze` — The haze. `ArgumentNullException` — Thrown when `haze` is null. |
| `void UseEffects(WorldEffects effects)` | Changes the colors of the world: a light everywhere, `Lamp`s, glow, a mood, dark corners and a flash. One set of effects counts for the whole picture, also for what was drawn before this call. If a game calls this again, the last one counts. Changing the effects afterwards has no effect on this picture. Without this call, the picture is drawn without any extra work. `effects` — The effects. `ArgumentNullException` — Thrown when `effects` is null. |
| `void UseBrightLight(BrightLight brightLight)` | Lets light in this picture be brighter than white, with glare, a sun and eyes that adapt. One bright light counts for the whole picture, also for what was drawn before this call. If a game calls this again, the last one counts. Changing it afterwards has no effect on this picture. It works with everything else, such as `UseEffects` and `UseLight`. A `Glow`, a `MeshInstance.OwnLight`, a `Lamp` and a `Light` can then be brighter than 1. `brightLight` — How a screen shows such light. `ArgumentNullException` — Thrown when `brightLight` is null. |
| `void UseBackgroundBlur(BackgroundBlur blur)` | Blurs the world far away from the camera. It needs a perspective camera, because nothing is far from a flat one. One blur counts for the whole picture, also for what was drawn before this call. If a game calls this again, the last one counts. Changing it afterwards has no effect on this picture. Meshes and the solid parts of sprites have a distance. Something see-through is as blurred as what is behind it. `blur` — The blur. `ArgumentNullException` — Thrown when `blur` is null. |
| `void Draw(in Bend bend)` | Bends the picture at one place, such as above a fire. `bend` — What bends it. `ArgumentException` — Thrown when one of its numbers is not possible. |
| `void Draw(in Painting painting)` | Draws something that the graphics card paints by itself, such as a cloud of smoke or a glow. Call `UseCamera` before, because the camera decides which way it faces. `painting` — What to paint. `ArgumentException` — Thrown when one of its numbers is not possible. |
| `void Draw(in Ribbon ribbon, ReadOnlySpan<RibbonPoint> points)` | Draws a band along a way, such as the light behind something fast. Call `UseCamera` before, because the band shows its broad side to the camera. A way needs at least two places. The frame does not keep the list. `ribbon` — How it looks. `points` — The way, from one end to the other. `ArgumentException` — Thrown when one of the numbers is not possible. |
| `void Draw(in Lamp lamp)` | Lights the world around a place. With a flat camera, the picture also needs `UseEffects`. With a perspective one, it needs `UseLight`. `lamp` — The lamp. `ArgumentException` — Thrown when one of its numbers is not possible. |
| `void Draw(in Sprite sprite)` | Draws a sprite. `sprite` — The sprite to draw. `ArgumentException` — Thrown when the sprite has no sheet, its region is not on the sheet, or one of its numbers is not finite. `ObjectDisposedException` — Thrown when the texture was freed. `InvalidOperationException` — Thrown when the texture belongs to another run of the game. |
| `void Draw(in MeshInstance mesh)` | Draws a mesh. `mesh` — The mesh to draw, with its texture and place in the world. `ArgumentException` — Thrown when the mesh or texture is missing, a scale is below 0, or one of the numbers is not finite. `ObjectDisposedException` — Thrown when the mesh or texture was freed. `InvalidOperationException` — Thrown when the mesh or texture belongs to another run of the game. |
| `void Draw(in Text text)` | Draws a text in the world. It always faces the positive Z direction, like a sprite. `text` — The text to draw. `ArgumentException` — Thrown when the font or content is missing, or one of the numbers is not possible. `ShvlchckException` — Thrown when the font does not have one of the characters. |
| `void DrawOnScreen(in Sprite sprite)` | Draws a sprite on top of the world, at a place on the screen that no camera changes. Positions and sizes are in pixels, from the top left corner of the screen, with Y pointing down. `Core.InputState.MousePosition` and `Camera.WorldToScreen` use the same places. Work with `ScreenSize`, because every player's screen is different. Layers and Z decide what covers what on the screen, but nothing of the world ever covers it. `sprite` — The sprite to draw. `ArgumentException` — Thrown when the sprite has no sheet, its region is not on the sheet, or one of its numbers is not finite. `ObjectDisposedException` — Thrown when the texture was freed. `InvalidOperationException` — Thrown when the texture belongs to another run of the game. |
| `void DrawOnScreen(in Sprite sprite, ScreenArea clip)` | Draws a sprite on the screen, but only the part of it that is inside an area. It is for lists that scroll and pictures in a view with a border. Everything else is as for `DrawOnScreen(in Sprite)`. `sprite` — The sprite to draw. It cannot be turned or mirrored. `clip` — The area in which it can be seen, in pixels. `ArgumentException` — Thrown when the sprite is turned or mirrored, or for the same reasons as without an area. `ObjectDisposedException` — Thrown when the texture was freed. `InvalidOperationException` — Thrown when the texture belongs to another run of the game. |
| `void DrawOnScreen(in Text text)` | Draws a text on top of the world, at a place on the screen that no camera changes. Positions and sizes are in pixels, like those of `DrawOnScreen(in Sprite)`. `text` — The text to draw. `ArgumentException` — Thrown when the font or content is missing, or one of the numbers is not possible. `ShvlchckException` — Thrown when the font does not have one of the characters. |
| `void ZoomView(float factor, Vector3 toward)` | Shows the world a little larger for a moment, such as when something heavy hits. Use it as `ShakeView`. It changes only what is seen, as `ShakeView`. Pixel art stays as it is, because its pixels must have a whole size and would jump to twice as large. One zoom counts for the whole picture. If a game calls this again, the last one counts. `factor` — How much larger. 1 changes nothing, and 1.05 is a lot for a hit. `toward` — The place that stays where it is on the picture. `ArgumentException` — Thrown when the factor is not above 0, or the place is not made of ordinary numbers. |
| `Vector2? FindOnScreen(Vector3 position)` | Finds where a place of the world is on the picture, such as for a word above a figure. Call `UseCamera` before. A view that shakes makes no difference, so that a word stays easy to read. `position` — The place in the world. Returns the place in pixels for `DrawOnScreen(in Sprite)`, or null when it is behind the camera. |
| `float FindPixelsPerUnit(Vector3 position)` | Finds how many pixels one unit of the world is wide on the picture, as far away as a place. Call `UseCamera` before. `position` — The place in the world. Returns the number of pixels. |
| `void UseSurroundings(Surroundings surroundings)` | Lets things with a `Material` mirror what is around them. Without this call, they mirror only the sky. One picture of the surroundings counts for the whole picture. If a game calls this again, the last one counts. The engine takes the picture on the first frame that has something with a material, from everything that the game draws on it. `surroundings` — Where the picture is taken, and when. Passing null for `surroundings` throws `ArgumentNullException`. |
| `void UseWeather(Weather weather)` | Lets rain, hail, snow or ash fall around the camera, and makes the world as wet and as white as the weather says. One weather counts for the whole picture, also for what was drawn before this call. If a game calls this again, the last one counts. Changing it afterwards has no effect on this picture. It needs a perspective camera. A flat one shows it with a `FlatWeather`. Meshes that take the light get wet and white, and so do things with a `Material`, `CopiedMesh`es, `Grass` and `Flag`s. Sprites, glass and things in a `Guise` stay as they are. In a dry world without snow, everything looks as it does without this call. `weather` — The weather. Passing null for `weather` throws `ArgumentNullException`. |
| `void UseGroundMemory(GroundMemory memory)` | Shows what a memory of the ground knows: marks in the ground and the snow, grass that was trodden down, and fog that opens. One memory counts for the whole picture, also for what was drawn before this call. If a game calls this again, the last one counts. The picture shows what the memory knows when it is drawn, which is after the last step. It needs a perspective camera, and a flat one shows none of it. Only a mesh with `MeshInstance.Marks` shows dents. `Grass` and a `GroundFog` need nothing else. `memory` — The memory. Passing null for `memory` throws `ArgumentNullException`. |
| `void UseGroundFog(GroundFog fog)` | Lays fog on the ground of the world. It needs a perspective camera, because nothing is far from a flat one. One fog counts for the whole picture, also for what was drawn before this call. If a game calls this again, the last one counts. Changing it afterwards has no effect on this picture. Water mirrors the world without the fog. Something see-through gets as much fog as what is behind it. `fog` — The fog. Passing null for `fog` throws `ArgumentNullException`. |
| `void UseSunbeams(Sunbeams beams)` | Shows the light in the air where something throws a shadow. It needs a perspective camera and `UseLight`. One set of beams counts for the whole picture, also for what was drawn before this call. If a game calls this again, the last one counts. Changing them afterwards has no effect on this picture. Water mirrors the world without them. `beams` — The beams. Passing null for `beams` throws `ArgumentNullException`. |
| `void UseLooks(PictureLooks looks)` | Changes how the whole finished picture looks, such as on an old TV. If a game calls this again, the last looks count. Changing them afterwards has no effect on this picture. Looks that have no strength cost nothing. `looks` — The looks. `ArgumentException` — Thrown when one of their numbers is not possible. Passing null for `looks` throws `ArgumentNullException`. |
| `void UseChange(Texture before, in ChangeLook look, float share)` | Shows a moment on the way from an old picture to this one. `PictureChanger` does this for a game. If a game calls this again, the last change counts. `before` — The old picture. It covers the whole new one. `look` — What the change looks like. `share` — How far it has come, from 0 for only the old picture to 1 for only this one. `ArgumentException` — Thrown when one of the numbers is not possible. `ObjectDisposedException` — Thrown when the texture was freed. `InvalidOperationException` — Thrown when the texture belongs to another run of the game. Passing null for `before` throws `ArgumentNullException`. |
| `void Draw(in SideWater water)` | Draws water that is seen from the side, with its splashes. It mirrors what is above it, and bends and colors what is in it. `water` — The water. `ArgumentException` — Thrown when it has no line or no look, or when one of its numbers is not possible. `InvalidOperationException` — Thrown when the camera is not flat. |
| `void Draw(in FogBank fog)` | Draws fog in a flat view. `fog` — The fog. `ArgumentException` — Thrown when one of its numbers is not possible. `InvalidOperationException` — Thrown when the camera is not flat. |
| `void Draw(in Slime slime, ReadOnlySpan<SlimeDrop> drops)` | Draws slime in a flat view. `slime` — What it looks like. `drops` — Where it is. Without any drops, nothing is drawn. `ArgumentException` — Thrown when there are too many drops, or when one of the numbers is not possible. `InvalidOperationException` — Thrown when the camera is not flat. |
| `void Draw(in Jelly jelly)` | Draws a sprite that wobbles, in place of the sprite itself. `jelly` — The sprite and how it wobbles. `ArgumentException` — Thrown when it has no wobble or is turned, or for the same reasons as when the sprite is drawn. `InvalidOperationException` — Thrown when the camera is not flat. |
| `void Draw(in Water water)` | Draws the surface of still water or a river, which mirrors the world and shows the ground below it. It needs a perspective camera, because a flat one sees no difference between looking along the water and looking down. `water` — The water. `ArgumentException` — Thrown when the mesh or look is missing, the mesh is not flat and level, or one of the numbers is not possible. `ObjectDisposedException` — Thrown when the mesh was freed. `InvalidOperationException` — Thrown when the mesh belongs to another run of the game. |
| `void Draw(in Sea sea)` | Draws a sea with waves that reaches the horizon. It needs a perspective camera. The camera can go below the water too. `sea` — The sea. `ArgumentException` — Thrown when the waves or the look are missing, or one of the numbers is not possible. |
| `void Draw(in PatternPainting painting)` | Draws a mixed pattern on something flat or on a ball, such as a magic circle or a shield. Call `UseCamera` before, because the camera decides which way it faces. `painting` — What to paint. `ArgumentException` — Thrown when one of its numbers is not possible. |
| `void Draw(in PatternPainting painting, ReadOnlySpan<RibbonPoint> points)` | Draws a mixed pattern on a band, such as a beam. It has a bright middle in the hot color, and the pattern runs along it. Call `UseCamera` before, because the band shows its broad side to the camera. The band has the colors of its points, and `MixedPattern.RingWidth` is how wide its bright middle is. A way needs at least two places. The frame does not keep the list. `painting` — How it looks. Its size, its position and where it was hit make no difference. `points` — The way, from one end to the other. `ArgumentException` — Thrown when one of the numbers is not possible. |
| `void Draw(in Ribbon ribbon, ReadOnlySpan<RibbonEdge> edges)` | Draws a band between two ways, such as the light behind a sword, from its handle to its tip. It is brightest at the outer way and fades toward the inner one. A way needs at least two places. Pixel art in a flat world stays on whole pixels. The frame does not keep the list. `ribbon` — How it looks. `edges` — Both ways, from one end to the other. `ArgumentException` — Thrown when one of the numbers is not possible. |
| `void Draw(in Silhouette silhouette, in Sprite sprite)` | Draws the shape of a sprite in one color, or an edge around it. The sprite itself is not drawn. `silhouette` — The color, and what of the shape to draw. `sprite` — The sprite. Less alpha in its tint makes the shape fainter too. `ArgumentException` — Thrown when one of the numbers is not possible, or for the same reasons as when the sprite is drawn. `ObjectDisposedException` — Thrown when the texture was freed. `InvalidOperationException` — Thrown when the texture belongs to another run of the game. |
| `void Draw(in Silhouette silhouette, in MeshInstance mesh)` | Draws the shape of a mesh in one color, or an edge around it. The mesh itself is not drawn. `silhouette` — The color, and what of the shape to draw. `mesh` — The mesh. Less alpha in its tint makes the shape fainter too. `ArgumentException` — Thrown when one of the numbers is not possible, or for the same reasons as when the mesh is drawn. `ObjectDisposedException` — Thrown when the mesh or texture was freed. `InvalidOperationException` — Thrown when the mesh or texture belongs to another run of the game. |
| `void Draw(in Guise guise, in Sprite sprite)` | Draws a sprite in a guise, such as one that is burning away, in place of the sprite itself. `guise` — What happens to the sprite. `sprite` — The sprite. `ArgumentException` — Thrown when one of the numbers is not possible, or for the same reasons as when the sprite is drawn. `ObjectDisposedException` — Thrown when the texture was freed. `InvalidOperationException` — Thrown when the texture belongs to another run of the game. |
| `void Draw(in Guise guise, in MeshInstance mesh)` | Draws a mesh in a guise, such as one that is burning away, in place of the mesh itself. `guise` — What happens to the mesh. `mesh` — The mesh. It must be closed, such as a box, because one can look into it through its holes. `ArgumentException` — Thrown when one of the numbers is not possible, or for the same reasons as when the mesh is drawn. `ObjectDisposedException` — Thrown when the mesh or texture was freed. `InvalidOperationException` — Thrown when the mesh or texture belongs to another run of the game. |
| `void Draw(in BrokenPiece piece, in Sprite sprite)` | Draws what of a sprite belongs to one piece of a broken figure, where that piece is now. A sprite that has nothing of the piece is left out, so give all sprites of the figure for each piece. `piece` — The piece, and how it has moved. `sprite` — The sprite, as it was before the figure broke. `ArgumentException` — Thrown when one of the numbers is not possible, or for the same reasons as when the sprite is drawn. `ObjectDisposedException` — Thrown when the texture was freed. `InvalidOperationException` — Thrown when the texture belongs to another run of the game. |
| `void Draw(in CopiedMesh mesh)` | Draws a mesh at many places with one command. `mesh` — The mesh, with its texture and its places. `ArgumentException` — Thrown when something is missing or see-through, or when one of the numbers is not possible. `ObjectDisposedException` — Thrown when the mesh, the texture or the copies were freed. `InvalidOperationException` — Thrown when something belongs to another run of the game. |
| `void Draw(in Grass grass, ReadOnlySpan<GrassPush> pushes = default)` | Draws grass. `grass` — The grass. `pushes` — What goes through it, at most `Grass.MostPushes`. The frame does not keep the list. `ArgumentException` — Thrown when something is missing, when there are too many pushes, or when one of the numbers is not possible. `ObjectDisposedException` — Thrown when the field was freed. `InvalidOperationException` — Thrown when the field belongs to another run of the game. |
| `void Draw(in Flag flag)` | Draws a flag. `flag` — The flag. `ArgumentException` — Thrown when the texture is missing, or when one of the numbers is not possible. `ObjectDisposedException` — Thrown when the texture was freed. `InvalidOperationException` — Thrown when the texture belongs to another run of the game. |

*Not compiled.*

```csharp
frame.Clear(Color.Black);
```

## GraphicsDevice

[Source](../../src/Shvlchck.Graphics/GraphicsDevice.cs) · [AI guide](../man/AI-Guide.md#draw)

The connection to the graphics card. A game gets it when it loads, to make its textures and meshes. Textures and meshes stay on the graphics card until the game ends. The engine then frees them. A game can free one earlier with `Texture.Dispose` or `Mesh.Dispose`.

Get it through `GameDevices.Graphics` when the game starts. The engine owns the device and disposes it when the game ends. Dispose the textures and meshes you create with it when you finish using them. Both creation methods throw `ArgumentNullException` for null input and `ObjectDisposedException` after the device is disposed.

| Member | Behavior |
| --- | --- |
| `Texture CreateTexture(Image image, TextureFilter filter = TextureFilter.Smooth, int smallerCopies = 0)` | Copies a picture to the graphics card, so that it can be drawn. A picture that is drawn smaller than it is loses some of its pixels, and others jump in and out while it moves. That is what the smaller copies are for: a picture on something tilted, moving or far away in 3D then stays calm. They need a third more memory. In a picture with several parts, such as a sheet of cards, choose only as many copies as the width and height of a part can be halved without a remainder. With more, the colors of neighbors mix at their edges, which nobody sees when these have the same color. `image` — The picture. Changing it later does not change the texture. `filter` — How the texture looks when it is drawn larger, smaller or turned. `smallerCopies` — How many smaller copies the texture gets for things that are farther away, each half as wide and high as the one before. The graphics card mixes the two that fit best. There are never more than it takes to get to a single pixel. Returns the texture. `ArgumentOutOfRangeException` — Thrown when the number of copies is below 0. `ShvlchckException` — Thrown when the graphics card cannot take the texture, for example because its memory is full. |
| `Mesh CreateMesh(MeshData data)` | Copies a shape to the graphics card, so that it can be drawn. `data` — The shape. Returns the mesh. `ShvlchckException` — Thrown when the graphics card cannot take the mesh, for example because its memory is full. |
| `MeshCopies CreateMeshCopies(ReadOnlySpan<MeshCopy> copies)` | Keeps the places of many copies of a mesh, so that one command draws them all. Draw them with a `CopiedMesh`. `copies` — Where they are and how each one looks, at most `MeshCopies.MostCopies`. The order makes no difference. Returns the copies. They stay on the graphics card until the game ends or their `MeshCopies.Dispose` frees them. `ArgumentException` — Thrown when there are too many, or when one of their numbers is not possible. |
| `GrassField CreateGrassField(MeshData ground, GrassPlan plan)` | Puts grass on the ground. Draw it with a `Grass`. `ground` — The shape of the ground, in units of the world. Grass grows only on sides that face up. `plan` — How much grass grows where. The same plan on the same ground always gives the same blades. Returns the places of the blades. `ArgumentException` — Thrown when one of the numbers is not possible, or when there would be too many blades. `ShvlchckException` — Thrown when the memory of the graphics card is full. Passing null for `ground` or `plan` throws `ArgumentNullException`. |

*Not compiled.*

```csharp
using Texture texture = graphics.CreateTexture(image);
```

| Member | What it does |
| --- | --- |
| `Texture White { get; }` | Gets a texture of one white pixel, for plain squares, boxes and everything else that has only the color of its tint. It belongs to the device, so never dispose it. |

## Image

[Source](../../src/Shvlchck.Graphics/Image.cs) · [AI guide](../man/AI-Guide.md#draw)

A picture in ordinary memory. Make a `Texture` from it to draw it. Each pixel keeps red, green, blue and alpha in 8 bits each. Alpha does not change the other three.

Construct an empty image or use either PNG factory below. Each pixel coordinate is zero-based from the top-left. Each dimension is from 1 through 16,384 pixels. Null game data or a null PNG label throws `ArgumentNullException`. An empty or whitespace-only label throws `ArgumentException`. File writing in `SavePng` can propagate I/O and access errors.

| Member | Behavior |
| --- | --- |
| `const int LargestSize = 16384` | The largest width and height that an image can have, which is also the limit for textures. |
| `Image(int width, int height)` | Creates a fully see-through picture. `width` — The width in pixels, from 1 to `LargestSize`. `height` — The height in pixels, from 1 to `LargestSize`. `ArgumentOutOfRangeException` — Thrown when the width or height is outside its limits. |
| `int Width { get; }` | Gets the width in pixels. |
| `int Height { get; }` | Gets the height in pixels. |
| `static Image Load(GameData data, string fileName)` | Reads a PNG picture from the game's data. `data` — The game's data. `fileName` — The name of the PNG file, such as "art/ball.png". Returns the picture. `ShvlchckException` — Thrown when the file is missing, is damaged, is not a PNG picture, or is larger than `LargestSize`. |
| `static Image FromPng(ReadOnlySpan<byte> png, string fileName)` | Reads a PNG picture that is not in the game's data, such as one that a test compares a screenshot with. Every kind of PNG works. Pictures with 16 bits for each color are reduced to 8. Color profiles and gamma values inside the file are ignored, so save pictures as ordinary sRGB. `png` — The contents of the PNG file. `fileName` — The file's name, which error messages mention. Returns the picture. `ShvlchckException` — Thrown when the contents are damaged, are not a PNG picture, or are larger than `LargestSize`. |
| `byte[] ToPng()` | Turns the picture into the contents of a PNG file. Returns the contents of the PNG file. |
| `void SavePng(string path)` | Saves the picture as a PNG file, replacing the file if it exists. `path` — Where to save it. The folder must exist. |
| `Color GetPixel(int x, int y)` | Gets the color of one pixel. `x` — How many pixels from the left, starting at 0. `y` — How many pixels from the top, starting at 0. Returns the color. `ArgumentOutOfRangeException` — Thrown when the pixel is outside the picture. |
| `void SetPixel(int x, int y, Color color)` | Changes the color of one pixel. `x` — How many pixels from the left, starting at 0. `y` — How many pixels from the top, starting at 0. `color` — The new color, which is rounded to 8 bits for each part. `ArgumentOutOfRangeException` — Thrown when the pixel is outside the picture. |

*Not compiled.*

```csharp
Image image = new(2, 2);
image.SetPixel(0, 0, Color.White);
```

## Texture

[Source](../../src/Shvlchck.Graphics/Texture.cs) · [AI guide](../man/AI-Guide.md#pixel-art)

A picture that the graphics card can draw. Create it with `GraphicsDevice.CreateTexture`. It stays on the graphics card until the game ends or `Dispose` frees it, so create it once and not for every frame.

Get it from `GraphicsDevice.CreateTexture` or `DrawnPicture.Texture`. Dispose a texture you create once nothing drawn still refers to it. For a drawn picture, dispose the owning picture.

| Member | Behavior |
| --- | --- |
| `int Width { get; }` | Gets the width in pixels. |
| `int Height { get; }` | Gets the height in pixels. |
| `TextureFilter Filter { get; }` | Gets how the texture looks when it is drawn larger, smaller or turned. |
| `int SmallerCopies { get; }` | Gets how many smaller copies the texture has for things that are farther away. It is 0 unless the game asked for some. |
| `void Dispose()` | Frees the memory that the texture takes on the graphics card. It cannot be drawn after this. A game needs this only for what it no longer uses while it goes on, such as the last level's pictures. The engine frees the rest when the game ends. Freeing a texture twice is allowed. |

## TextureFilter

[Source](../../src/Shvlchck.Graphics/TextureFilter.cs) · [AI guide](../man/AI-Guide.md#pixel-art)

How a texture looks when it is drawn larger, smaller or turned.

| Member | Behavior |
| --- | --- |
| `Smooth` | Mixes neighboring pixels, which suits painted and rendered art. |
| `Pixelated` | Keeps hard edges between pixels, which suits pixel art. |

## DrawnPicture

[Source](../../src/Shvlchck.Graphics/DrawnPicture.cs) · [AI guide](../man/AI-Guide.md#a-picture-that-the-game-draws-itself)

A picture that a game draws itself and then uses like any other, such as a small map, a mirror or a card with a preview. It has a world with a camera of its own, and everything that a `Frame` can do. It always is solid: what nothing covers has the color of `Frame.Clear`. It keeps what was drawn last until it is drawn again. Drawing it takes about as long as the same thing takes in the window.

Construct it with the game’s graphics device. The dimensions are 1 through 16,384 pixels. Null device or callback arguments throw `ArgumentNullException`. Drawing after disposal throws `ObjectDisposedException`. A callback exception propagates. Use the callback frame only inside that callback.

| Member | Behavior |
| --- | --- |
| `DrawnPicture(GraphicsDevice device, int width, int height, TextureFilter filter = TextureFilter.Smooth)` | Makes a black picture. It stays on the graphics card until the game ends or `Dispose` frees it. `device` — The connection to the graphics card. `width` — The width in pixels, from 1 to `Image.LargestSize`. `height` — The height in pixels, from 1 to `Image.LargestSize`. `filter` — How the picture looks when it is drawn larger, smaller or turned. `ArgumentOutOfRangeException` — Thrown when the width or height is outside its limits. `ShvlchckException` — Thrown when the graphics card cannot take the picture, for example because its memory is full. |
| `Texture Texture { get; }` | Gets the picture. Give it to a `SpriteSheet` or a `MeshInstance`. |
| `void Draw(Action<Frame> draw, float blend = 1f)` | Draws the picture again. Call it while the game draws, and before or after the window's picture was filled. What is drawn on the window in this step shows the new picture. It cannot be used while it is being drawn itself. `draw` — Fills the picture, just like `Game.Draw` fills the one of the window. Keep it in a field, so that it makes no garbage. `blend` — What `Frame.Blend` says: how far the drawn moment is between the last two steps. `InvalidOperationException` — Thrown when the picture is drawn on itself. `ShvlchckException` — Thrown when the graphics card fails. |
| `void Dispose()` | Frees the memory that the picture takes on the graphics card. It cannot be drawn or used after this. |

*Not compiled.*

```csharp
using DrawnPicture picture = new(graphics, 64, 64);
picture.Draw(frame => frame.Clear(Color.Black));
```

## SpriteSheet

[Source](../../src/Shvlchck.Graphics/SpriteSheet.cs) · [AI guide](../man/AI-Guide.md#sprites-that-stand-in-a-3d-world)

A texture with one or more sprites on it, and the scale at which they are drawn.

| Member | Behavior |
| --- | --- |
| `SpriteSheet(Texture texture, float pixelsPerUnit)` | Creates a sheet. `texture` — The texture with the sprites on it. `pixelsPerUnit` — How many pixels of the texture are as wide as one unit of the world. `ArgumentOutOfRangeException` — Thrown when `pixelsPerUnit` is not an ordinary number above 0. |
| `Texture Texture { get; }` | Gets the texture with the sprites on it. |
| `float PixelsPerUnit { get; }` | Gets how many pixels of the texture are as wide as one unit of the world. |

*Not compiled.*

```csharp
SpriteSheet sheet = new(texture, 32f);
```

## Sprite

[Source](../../src/Shvlchck.Graphics/Sprite.cs) · [AI guide](../man/AI-Guide.md#sprites-that-stand-in-a-3d-world)

A flat picture. Draw it in the world with `Frame.Draw(in Sprite)`, or on the screen with `Frame.DrawOnScreen(in Sprite)`. A `Light` changes only sprites with `IsLit`. Others get darker with their `Tint`, or in a picture with `WorldEffects`.

Construct it from a sprite sheet and give it to a frame.

Construct with `Sprite(SpriteSheet Sheet)`.

- `Sheet` — The sheet that the picture comes from.

| Member | Behavior |
| --- | --- |
| `PixelRegion? Region { get; init; }` | Gets the part of the sheet to draw, or null for the whole sheet. |
| `Vector3 Position { get; init; }` | Gets where the center of the sprite is. X points right, Y points up and Z points toward the viewer. On the screen, Y points down and the unit is one pixel, counted from the top left corner. |
| `Vector2? Size { get; init; }` | Gets the width and height, or null to use the pixels and the sheet's scale. On the screen the sheet's scale does not count, so null draws every pixel of the sheet as one pixel. A negative width mirrors the picture left to right, and a negative height top to bottom. |
| `float Rotation { get; init; }` | Gets how far the sprite is turned counterclockwise, in radians. |
| `SpriteFacing Facing { get; init; }` | Gets which way the sprite faces in the world. Without a choice it always faces the positive Z direction. |
| `Color Tint { get; init; } = Color.White` | Gets the color that the picture is multiplied by. White changes nothing, and a lower alpha fades it. |
| `bool IsLit { get; init; }` | Gets whether the light of `Frame.UseLight` changes the sprite, with its shadows and lamps. Without a choice it does not. Turn it on for people and things that stand in a world with depth. A sprite is flat but shows something round, so light from behind still reaches a fifth of it. Without `Frame.UseLight` and on the screen, it makes no difference. |
| `Glow Glow { get; init; }` | Gets how the sprite shines by itself in a dark world. It counts only for pictures with `WorldEffects` and for lit sprites. |
| `int Layer { get; init; }` | Gets the draw layer. A higher layer always covers a lower one, whatever their positions are. |

*Not compiled.*

```csharp
frame.Draw(new Sprite(sheet) { Position = new Vector3(2f, 1f, 0f) });
```

| Member | What it does |
| --- | --- |
| `SpriteFigure? PartOf { get; init; }` | Gets the figure that the sprite is a part of, such as the person whose arm it is, or null for a whole thing. It is only for the world and not for the screen. |
| `static Sprite CreateStanding(SpriteSheet sheet, Vector3 foot, float height, Camera camera, ScreenSize screen, PixelRegion? region = null)` | Creates a lit sprite that stands on the ground like something drawn from the side, such as a chest or a tree. It is as high on the picture as it was drawn, also when the camera looks down at a slant. Draw a `SoftSpot` at the same place first, so that it does not seem to float. Change more with `with`, such as its tint. A person with a picture for each direction is a `PersonLook`, and one whose parts move is a `JointedFigure`. `sheet` — The picture. Its lower edge stands on the ground. `foot` — The point on the ground where it stands. `height` — How high it is, in units of the world. Its width follows from the picture. `camera` — The camera of the frame. `screen` — The size of the picture, such as `Frame.ScreenSize`. `region` — The part of the picture to draw, such as a piece of `PicturePieces`, or null for all of it. `ArgumentException` — Thrown when the screen has no size, or a part of the place is not an ordinary number. **Returns** The sprite. `ArgumentNullException` if `sheet` is null. `ArgumentNullException` if `camera` is null. |

## SpriteFacing

[Source](../../src/Shvlchck.Graphics/SpriteFacing.cs) · [AI guide](../man/AI-Guide.md#sprites-that-stand-in-a-3d-world)

Which way a `Sprite` in the world faces. On the screen it makes no difference. Data files write it as "front", "camera" or "upright".

| Member | Behavior |
| --- | --- |
| `Front = 0` | Always the positive Z direction, wherever the camera is. This is right for a flat game. |
| `Camera = 1` | The camera, so that the whole picture is always visible. This is right for sparks, smoke and labels. |
| `Upright = 2` | The camera, but standing upright: the sprite turns only around the vertical axis. This is right for trees and people on the ground. It throws a shadow. From straight above only its edge is there to see. |

## PixelRegion

[Source](../../src/Shvlchck.Graphics/PixelRegion.cs) · [AI guide](../man/AI-Guide.md#pixel-art)

A rectangle of pixels on a texture, measured from the texture's top left corner.

Construct with `PixelRegion(int X, int Y, int Width, int Height)`.

- `X` — How many pixels are to the left of the rectangle.
- `Y` — How many pixels are above the rectangle.
- `Width` — The width in pixels, which must be at least 1.
- `Height` — The height in pixels, which must be at least 1.

## PicturePart

[Source](../../src/Shvlchck.Graphics/PicturePart.cs) · [AI guide](../man/AI-Guide.md#pixel-art)

A rectangle in a picture, for data files. Use it as the type of a property, and draw it with `Pixels`.

Create it with a `new PicturePart { ... }` initializer and set all required properties.

| Member | Behavior |
| --- | --- |
| `required int X { get; init; }` | Gets how many pixels are to the left of the rectangle. |
| `required int Y { get; init; }` | Gets how many pixels are above the rectangle. |
| `required int Width { get; init; }` | Gets the width in pixels. |
| `required int Height { get; init; }` | Gets the height in pixels. |
| `PixelRegion Pixels { get; }` | Gets the rectangle in the form that `Sprite.Region` takes. |

In data files, `X` and `Y` range from 0 to `Image.LargestSize`. Width and height range from 1 to that same limit.

## Text

[Source](../../src/Shvlchck.Graphics/Text.cs) · [AI guide](../man/AI-Guide.md#buttons-sliders-and-text-fields)

Words to draw, on the screen with `Frame.DrawOnScreen(in Text)` or in the world with `Frame.Draw(in Text)`. All sizes are in pixels on the screen, and in units in the world. A line break in the content, written `\n`, starts a new line.

Construct it with a font, the content and the required line height.

Construct with `Text(Font Font, string Content)`.

- `Font` — The font that has the pictures of the characters.
- `Content` — The words. The font must have all of their characters, which `Font.CanDraw` finds out.

| Member | Behavior |
| --- | --- |
| `Vector3 Position { get; init; }` | Gets where the text is. Y is the top of the first line, and `Alignment` says what X is. |
| `required float LineHeight { get; init; }` | Gets the distance from the top of one line to the top of the next, which must be above 0. It includes the space between the lines, so the letters are smaller. |
| `Color Color { get; init; } = Color.White` | Gets the color. The font's pictures are multiplied by it, and a lower alpha fades the text. |
| `Glow Glow { get; init; }` | Gets how the text shines by itself in a dark world. It counts only for pictures with `WorldEffects`. |
| `TextAlignment Alignment { get; init; }` | Gets which part of each line is at the position. |
| `float? WrapWidth { get; init; }` | Gets how wide a line can be, or null to start new lines only at line breaks. A line that is too long goes on in the next one after a space. A word that does not fit in a line of its own is split. |
| `ScreenArea? Clip { get; init; }` | Gets the part of the screen in which the text can be seen, or null for all of it. Letters are cut off at its sides. It counts only for `Frame.DrawOnScreen(in Text)`. |
| `int Layer { get; init; }` | Gets the draw layer. A higher layer always covers a lower one, whatever their positions are. |
| `Vector2 Measure()` | Finds out how large the text is when it is drawn, with all its lines. Returns the width of the longest line, and the height of all lines together. `ArgumentException` — Thrown when the font or content is missing, or a size is not an ordinary number above 0. `ShvlchckException` — Thrown when the font does not have one of the characters. |
| `IReadOnlyList<string> SplitIntoLines()` | Gives the lines as they are drawn, such as for a text that appears bit by bit without a word that jumps to the next line. Returns the lines from top to bottom, without the line breaks and the spaces where a line was wrapped. There is always at least one. `ArgumentException` — Thrown when the font or content is missing, or a size is not an ordinary number above 0. `ShvlchckException` — Thrown when the font does not have one of the characters. |

*Not compiled.*

```csharp
frame.DrawOnScreen(new Text(font, "Ready") { LineHeight = 20f, Position = new Vector3(16f, 16f, 0f) });
```

## TextAlignment

[Source](../../src/Shvlchck.Graphics/TextAlignment.cs) · [AI guide](../man/AI-Guide.md#buttons-sliders-and-text-fields)

Which part of each line of a `Text` is at the text's position.

| Member | Behavior |
| --- | --- |
| `Left` | The lines start at the position. |
| `Center` | The middle of each line is at the position. |
| `Right` | The lines end at the position. |

## Font

[Source](../../src/Shvlchck.Graphics/Font.cs) · [AI guide](../man/AI-Guide.md#buttons-sliders-and-text-fields)

Pictures of characters, for drawing a `Text`. Most games use a JSON file and a PNG picture in their data folder. The JSON file says where each character is in the picture. Its schema is `schemas/font.schema.json`. One picture serves texts of all sizes. Programs with much small text use a TrueType file instead, and load it once for each size that they need. Its letters are then as sharp as they can be.

Load it once for reuse and dispose it when it is no longer needed. Loading with null graphics allows measurement without a drawable texture. Trying to draw such a font throws `InvalidOperationException`. A null data argument or null content to `CanDraw` throws `ArgumentNullException`.

| Member | Behavior |
| --- | --- |
| `static Font Load(GameData data, string fileName, GraphicsDevice? graphics)` | Reads a font from the game's data. `data` — The game's data. `fileName` — The name of the font's JSON file, such as "fonts/plain.json". `graphics` — The graphics card, or null for a font that can only measure, such as in a test. Returns the font. `ShvlchckException` — Thrown when a file is missing or wrong, or a character is not inside the picture. |
| `static Font LoadTrueType(GameData data, string fileName, int lineHeight, GraphicsDevice? graphics)` | Reads a TrueType font from the game's data, and paints its characters for one size. Draw its texts with exactly this line height, at whole pixels, and they are as sharp as possible. It has the letters of all European languages, as far as the file has them, but no Chinese, Japanese or Korean ones. A character that it does not have is drawn as an empty box and is no mistake, because players can type anything. `data` — The game's data. `fileName` — The name of the font's file, such as "fonts/roboto-regular.ttf". `lineHeight` — The height of a line in pixels, from 4 to 400. The letters are smaller. `graphics` — The graphics card, or null for a font that can only measure, such as in a test. Returns the font. `ArgumentOutOfRangeException` — Thrown when the line height is outside its limits. `ShvlchckException` — Thrown when the file is missing or damaged, or is another kind of font. |
| `void Dispose()` | Frees the picture on the graphics card. The font can no longer draw after this, but still measure. Only a program that changes the size of its fonts needs this. The engine frees all others when the game ends. |
| `float MeasureWidth(ReadOnlySpan<char> content, float lineHeight)` | Finds out how wide a part of a line is, without making a new text for it. `content` — The characters, without line breaks. `lineHeight` — The line height that the text is drawn with. Returns the width. `ShvlchckException` — Thrown when the font does not have one of the characters. |
| `bool CanDraw(string content)` | Finds out whether the font has all the characters of a text. `content` — The text. True when each one has a picture of its own. A TrueType font can draw all others too, as empty boxes. `ArgumentNullException` — Thrown when `content` is null. |

*Not compiled.*

```csharp
using Font font = Font.LoadTrueType(data, "menu.ttf", 24, graphics);
float width = font.MeasureWidth("Ready", 24f);
```

## ScreenArea

[Source](../../src/Shvlchck.Graphics/ScreenArea.cs) · [AI guide](../man/AI-Guide.md#buttons-sliders-and-text-fields)

A rectangle on the screen, in pixels from the top left corner. Y points down.

Construct with `ScreenArea(float Left, float Top, float Width, float Height)`.

- `Left` — Where the left side is.
- `Top` — Where the top is.
- `Width` — The width.
- `Height` — The height.

| Member | Behavior |
| --- | --- |
| `float Right { get; }` | Gets where the right side is. |
| `float Bottom { get; }` | Gets where the bottom is. |
| `Vector2 Center { get; }` | Gets the middle. |
| `bool IsEmpty { get; }` | Gets whether nothing fits into it. |
| `static ScreenArea FromSides(float left, float top, float right, float bottom)` | Creates a rectangle from its sides. `left` — Where the left side is. `top` — Where the top is. `right` — Where the right side is. `bottom` — Where the bottom is. Returns the rectangle. |
| `bool Contains(Vector2 place)` | Says whether a place is inside. `place` — The place, such as that of the mouse. True when it is inside or on the left or top side. |
| `ScreenArea Intersect(ScreenArea other)` | Finds what two rectangles have in common. `other` — The other rectangle. Returns the common part. It is empty when there is none. |
| `ScreenArea Shrink(float distance)` | Makes the rectangle smaller on every side, or larger with a number below 0. `distance` — How far each side moves inward. Returns the new rectangle. It is never smaller than nothing. |

*Not compiled.*

```csharp
ScreenArea clip = new(10f, 10f, 100f, 40f);
bool inside = clip.Contains(new Vector2(20f, 30f));
```

## ScrollingBackground

[Source](../../src/Shvlchck.Graphics/ScrollingBackground.cs) · [AI guide](../man/AI-Guide.md#a-camera-for-a-level)

Draws pictures behind a flat level that move more slowly than it does, so they seem to be far away. Dispose it to free its pictures. Each picture is repeated to the left and the right, but not upward. When the view is at the bottom of the level, the lower side of every picture is at the bottom of the window. The color `Air` is for the space above them.

Construct it with at least one layer and a positive, finite pixel scale. It owns the layer textures. Dispose it when finished. A null graphics device, layer list, frame or camera throws `ArgumentNullException`.

| Member | Behavior |
| --- | --- |
| `ScrollingBackground( IReadOnlyList<BackgroundLayer> layers, float pixelsPerUnit, GraphicsDevice graphics, TextureFilter filter = TextureFilter.Pixelated)` | Copies the pictures to the graphics card. Do this once, such as in `Load`. `layers` — The pictures, from the farthest one to the nearest. `pixelsPerUnit` — How many pixels of the pictures are as wide as one unit of the world. `graphics` — The graphics card. `filter` — How the pictures look when they are drawn larger. Pixel art needs the usual value. `ArgumentException` — Thrown when there are no layers or a speed is outside 0 through 1. |
| `Color Air { get; }` | Gets the color of the farthest picture's upper left corner. Begin the frame with it, and it goes on above the pictures in a high window. |
| `void Draw(Frame frame, Camera camera, int layer)` | Draws all pictures. `frame` — The frame, which has begun. `camera` — The flat camera of the frame, such as that of a `LevelCamera`. `layer` — The `Sprite.Layer` for them. Use one that is lower than those of everything else. `ArgumentNullException` — Thrown when `frame` is null. `ArgumentNullException` — Thrown when `camera` is null. |
| `void Dispose()` | Frees the pictures on the graphics card. |

*Not compiled.*

```csharp
background.Draw(frame, camera, layer: -10);
```

## BackgroundLayer

[Source](../../src/Shvlchck.Graphics/ScrollingBackground.cs) · [AI guide](../man/AI-Guide.md#a-camera-for-a-level)

One picture of a `ScrollingBackground`.

Construct with `BackgroundLayer(Image Picture, float Speed)`.

- `Picture` — The picture. It is repeated from one side of the level to the other, so its two sides must fit together.
- `Speed` — How fast it moves when the view moves, compared to the level. With 0 it stands still, as if it were very far away, and with 1 it moves like the level itself.

## LevelViewSettings

[Source](../../src/Shvlchck.Graphics/LevelViewSettings.cs) · [AI guide](../man/AI-Guide.md#draw)

`sealed record LevelViewSettings`

How much of a map the picture shows, and how it follows the player. It is a part of the data file of a place in a game.

Create it with `new LevelViewSettings { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float TilesWide { get; init; }` | Gets how many tiles the picture is wide at least. In a data file, minimum `5`, maximum `200`. |
| `required float TilesHigh { get; init; }` | Gets how many tiles the picture is high. In a data file, minimum `5`, maximum `200`. |
| `required LevelCameraSettings Camera { get; init; }` | Gets how the view follows the player. |
| `LevelCamera CreateCamera(Vector2 mapSize, Vector2 feet, int stepsPerSecond)` | Makes the camera that follows somebody. `mapSize` — How many tiles the map is wide and high. `feet` — Where the player is at first: the middle of the lower side. `stepsPerSecond` — How many steps make one second, which is `stepsPerSecond` in `game.json`. **Returns** The camera, which already shows the player. |

## PicturePieces

[Source](../../src/Shvlchck.Graphics/PicturePieces.cs) · [AI guide](../man/AI-Guide.md#pictures-from-the-library)

`sealed class PicturePieces : IDisposable`

A picture with several pieces on the graphics card, such as a chest that is shut or open, ready to draw by the role of each piece. Dispose it to free the picture. A map draws such pieces by itself when its `ground.json` names them. This is for everything else.

Load it with `PicturePieces.Load`. Dispose it when you finish using it.

| Member | What it does |
| --- | --- |
| `PicturePiecesFile File { get; }` | Gets what the file says about each piece, such as how many tiles of ground it covers. |
| `SpriteSheet Sheet { get; }` | Gets the picture for `Sprite`. One unit of the world is one tile of a map, or one pixel when it does not belong on a map. |
| `static PicturePieces Load(GameData data, string fileName, GraphicsDevice graphics, TextureFilter filter = TextureFilter.Pixelated)` | Loads the file with the pieces, and copies its picture to the graphics card. Do this once, such as in `Load`. `data` — The game's data. `fileName` — The file with the pieces, such as `pictures/cartoon-chest/cartoon-chest.json`. `graphics` — The graphics card. `filter` — How the picture looks when it is drawn larger. Pixel art needs the usual value, and a cartoon `TextureFilter.Smooth`. `ShvlchckException` — Thrown when a file is missing or has a mistake, or a piece is outside of its picture. **Returns** The pieces. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `graphics` is null. |
| `PixelRegion GetRegion(string? role = null, int column = 0, int row = 0)` | Gives the part of the picture with a piece, for `Sprite.Region`. `role` — The role of the piece, such as `open`. A picture with a single piece needs none. `column` — Which version to take when several stand side by side, from 0. `row` — Which version to take when several stand above each other, from 0. `ShvlchckException` — Thrown when the picture has no such piece. The message lists those it has. `ArgumentOutOfRangeException` — Thrown when the piece has no such version. |
| `void Dispose()` | Frees the picture on the graphics card. |

Given `GameData data, GraphicsDevice graphics, string fileName`.

```csharp
using var pieces = PicturePieces.Load(data, fileName, graphics);
```

## PicturePiecesFile

[Source](../../src/Shvlchck.Graphics/Pieces/PicturePiecesFile.cs) · [AI guide](../man/AI-Guide.md#pictures-from-the-library)

`sealed record PicturePiecesFile`

Where the pieces are in a picture that has several, or that needs to know where it stands. It has the name of the picture. The format is `schemas/picture-pieces.schema.json`. Draw them with `PicturePieces`, or name the file in the `ground.json` of a map.

Create it with `new PicturePiecesFile { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `const string Whole = "whole"` | The role of a piece that is the whole picture. |
| `static DataFormat<PicturePiecesFile> Format { get; }` | Gets the format, for reading the file and making its schema. Format version 1. |
| `required string Picture { get; init; }` | Gets the picture with all pieces. |
| `int? PixelsPerTile { get; init; }` | Gets how many pixels a tile of a map is wide and high, or null when it does not belong on a map. Left out, it does not belong on a map. In a data file, minimum `4`, maximum `256`. |
| `required IReadOnlyDictionary<string, PicturePiece> Pieces { get; init; }` | Gets the pieces by their roles. |
| `PicturePiece GetPiece(string fileName, string? role = null)` | Finds a piece. `fileName` — The name of this file, for the message. `role` — Its role. Without one it is `Whole`, or the only piece there is. `ShvlchckException` — Thrown when the picture has no such piece, or several and no role was given. |
| `string Write(string schema)` | Writes the file. Each piece is on one line, so that a person can read it. `schema` — The path from the file to its schema. |

## PicturePiece

[Source](../../src/Shvlchck.Graphics/Pieces/PicturePiecesFile.cs) · [AI guide](../man/AI-Guide.md#pictures-from-the-library)

`sealed record PicturePiece`

One piece of a picture.

Create it with `new PicturePiece { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required int X { get; init; }` | Gets how far it is from the left side of the picture. In a data file, minimum `0`. |
| `required int Y { get; init; }` | Gets how far it is from the top of the picture. In a data file, minimum `0`. |
| `required int Width { get; init; }` | Gets its width. In a data file, minimum `1`. |
| `required int Height { get; init; }` | Gets its height. In a data file, minimum `1`. |
| `int? Columns { get; init; }` | Gets how many versions stand side by side. Left out, there is one. In a data file, minimum `1`. |
| `int? Rows { get; init; }` | Gets how many versions stand above each other. Left out, there is one. In a data file, minimum `1`. |
| `int? Gap { get; init; }` | Gets how many pixels are between two versions that stand side by side. Left out, there are none. In a data file, minimum `0`. |
| `int? Left { get; init; }` | Gets how far its left side is from the left side of its tile, seen from the side. |
| `int? Top { get; init; }` | Gets how far its upper side is above the lower side of its tile, seen from the side. |
| `int? Below { get; init; }` | Gets how much of it is below its ground, seen from above. In a data file, minimum `0`. |
| `int? TilesWide { get; init; }` | Gets how many tiles it covers from the left to the right, seen from above. In a data file, minimum `1`. |
| `int? TilesDeep { get; init; }` | Gets how many tiles it covers from the front to the back, seen from above. In a data file, minimum `1`. |
| `bool? IsFlat { get; init; }` | Gets whether it lies flat on the ground, seen from above. |

## SoftSpot

[Source](../../src/Shvlchck.Graphics/SoftSpot.cs) · [AI guide](../man/AI-Guide.md#draw)

`sealed class SoftSpot(GraphicsDevice graphics)`

A soft dark spot on the ground below somebody or something. Lamps throw no shadows, so without it a figure would seem to float where only lamps shine. `graphics` — The graphics card, which keeps the shape.

Pass the arguments shown above.

| Member | What it does |
| --- | --- |
| `void Draw(Frame frame, Vector3 feet, Vector2 size, float darkness, Vector3 away)` | Draws the spot. `frame` — The frame. `feet` — Where the figure stands. `size` — How wide the spot is from left to right, and from front to back. `darkness` — How dark its middle is, from 0 to 1. `away` — The direction on the ground that goes away from the viewer. `ArgumentOutOfRangeException` if `darkness` is negative. `ArgumentOutOfRangeException` if `darkness` exceeds `1f`. |
| `void Draw(Frame frame, Vector3 feet, Vector2 size, Color color, Vector3 away)` | Draws the spot in any color, such as for water on the ground. `frame` — The frame. `feet` — The middle of the spot on the ground. `size` — How wide the spot is from left to right, and from front to back. `color` — The color of its middle. It gets clearer to the edge. `away` — The direction on the ground that goes away from the viewer. `ArgumentNullException` if `frame` is null. |

Given `SoftSpot spot, Frame frame, Vector3 feet, Vector3 away`.

```csharp
spot.Draw(frame, feet, new Vector2(1.2f, 0.6f), 0.4f, away);
```

## SpriteFigure

[Source](../../src/Shvlchck.Graphics/SpriteFigure.cs) · [AI guide](../man/AI-Guide.md#draw)

`readonly record struct SpriteFigure(Vector3 StandsAt, float Width)`

The person or animal that a `Sprite` is a part of, for figures whose arms and legs are sprites of their own. Give the same one to all parts. The parts then count as one thing. They cover each other in the order in which the game draws them, and two people who stand close together never mix their arms and legs. Their shadow is that of the whole figure, and no part throws a shadow on another. `StandsAt` — Where the whole figure stands, in the world. This place decides what is in front of what. `Width` — About how wide the whole figure is with everything that it holds, in units of the world.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

| Member | What it does |
| --- | --- |
| `float Stretch { get; init; } = 1f` | Gets how many times as high the picture of each part becomes, after the part was turned. It is for upright figures that a camera sees from above: use `Camera.GetUprightStretch` here, and for how high the parts are above the ground. A larger `Sprite.Size` does the same only for a sprite that is not turned. |

Given `Vector3 feet`.

```csharp
var figure = new SpriteFigure(feet, 1f);
```

## StillCamera

[Source](../../src/Shvlchck.Graphics/StillCamera.cs) · [AI guide](../man/AI-Guide.md#draw)

`sealed record StillCamera`

A camera in 3D that always looks in the same direction, as a part of a data file.

Create it with `new StillCamera { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required WorldPlace From { get; init; }` | Gets where the camera is. |
| `required WorldPlace To { get; init; }` | Gets the place it looks at. |
| `required float DegreesOfView { get; init; }` | Gets how much it sees from top to bottom, in degrees. In a data file, minimum `10`, maximum `120`. |
| `Camera Create(Vector3 moved = default)` | `moved` — How far the camera has moved with what it shows. |

Given `StillCamera settings`.

```csharp
Camera camera = settings.Create();
```

## WorldPlace

[Source](../../src/Shvlchck.Graphics/WorldPlace.cs) · [AI guide](../man/AI-Guide.md#draw)

`sealed record WorldPlace`

A place or a size in a world in 3D, as a part of a data file.

Create it with `new WorldPlace { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float X { get; init; }` | Gets how far it goes to the right. In a data file, minimum `-1000`, maximum `1000`. |
| `required float Y { get; init; }` | Gets how far it goes up. In a data file, minimum `-1000`, maximum `1000`. |
| `required float Z { get; init; }` | Gets how far it goes to the viewer. In a data file, minimum `-1000`, maximum `1000`. |
| `Vector3 ToVector()` | Gives the same place as a vector. **Returns** The vector. |
