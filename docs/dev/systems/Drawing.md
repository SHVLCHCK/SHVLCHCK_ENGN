❰ [Back to the engine design](../Engine-Design.md)

<div align="center">

  <img src="../../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Drawing</h1>

</div>

Drawing puts sprites, 3D models and texts into one picture. A flat game and a 3D game use the same types. This page has the basis. Light, sky, water and weather are on [Light and weather](Light-and-Weather.md).

## Libraries

| Library | What it does | Uses |
|---|---|---|
| `Shvlchck.Graphics` | Everything that is drawn. Every game has it | `Core`, `Platform` |

## Public names

| Group | Names |
|---|---|
| The picture | `Frame`, `GraphicsDevice`, `ScreenArea` |
| Pictures | `Texture`, `TextureFilter`, `Image`, `PixelRegion`, `PicturePart`, `DrawnPicture`, `PicturePieces`, `PicturePiecesFile`, `PicturePiece` |
| Sprites | `Sprite`, `SpriteFacing`, `SpriteSheet`, `SpriteFigure`, `SoftSpot` |
| 3D shapes | `Mesh`, `MeshData`, `MeshVertex`, `MeshInstance` |
| Cameras | `Camera`, `CameraView`, `FollowCamera`, `FollowCameraSettings`, `LevelCamera`, `LevelCameraSettings`, `CameraWaitingArea`, `CameraLookAhead`, `ViewShake` |
| Backgrounds | `BackgroundLayer`, `ScrollingBackground` |
| Texts | `Text`, `TextAlignment`, `Font` |
| Movements | `SmoothedValue`, `SmoothedTurn`, `SmoothedPose`, `Pose`, `BlendedValue` |

Errors: `SHV2001` to `SHV2006`.

## Decisions that hold

**One world**

- **X points right, Y up and Z toward the viewer.** Sprites are flat shapes in this world. A flat game never has to think about Z.
- **The screen is separate.** It begins at the top left with Y down, in pixels, for texts and menus. `Frame.DrawOnScreen` draws there, over the world.
- **One camera type,** flat or with perspective. `ViewHeight` says how much is visible from bottom to top. `MinimumViewWidth` is a width that is always visible.
- **One depth buffer.** In each layer, solid models come first, then sprites and see-through models from back to front. All sprites count as see-through.
- **A higher layer always covers a lower one.** For shadows, layers make no difference.
- **Colors are mixed in the values that image files store.**

**The graphics card**

- **Everything goes through SDL3's GPU interface:** Direct3D 12 on Windows, Metal on a Mac.
- **Shaders are written once in HLSL and converted ahead of time.** The `shaders` command does it, and the converted files are in the repository. A test finds one that was not converted again.
- **Drawing without a window uses the same code** and writes into an image.
- **Sprites with the same picture that follow each other are one command.** Use few sheets.
- **Freed pictures and shapes are noticed.** Drawing one is an error that says what to do, also without a graphics card.

**Smooth edges** (`"smoothEdges": true` in `game.json`)

- Four samples for each pixel of the world. Texts on the screen are drawn after that, so they stay sharp.
- A card that cannot do it gives the warning `SHV2006`, and the game goes on.

**Pixel art** (`"pixelArt": { "pixelsPerUnit": 32 }` in `game.json`)

- **The world is drawn at the size of the window, and everything moves on whole pixels of the window.** There is no small picture that is enlarged. So movement is smoother, and light, 3D shapes and texts work as always.
- **Other windows show more of the world, and there are no bars.** The art is enlarged by the largest whole number that fits. Up to a tenth of the wished view may be missing, because a title bar makes a window a little lower.
- **It works with a flat camera that is not turned.** Turned sprites have edges as fine as the window.

**Texts**

- **A font is a picture and a JSON file.** One size serves all, and gets softer when it is much larger.
- **A missing character is an error that names it.** `Font.CanDraw` asks first.
- **`Font.LoadTrueType` is for tools only.**

**Movements** that follow a goal are on the page [Cards](Cards.md), which used them first.

**People made of several sprites** stay together with `SpriteFigure`: nobody else gets between their parts, and they throw one shadow.

## What is still weak

- Model files, such as glTF, cannot be read. Shapes come from code or from data files.
- Two see-through things that pass through each other can look wrong.
- Texts have no outline and no colored words, letters do not move closer in pairs, and right-to-left languages are missing.
- Four cameras follow something, in three libraries: in 3D, in a level from the side, over a map that the player moves, and behind a car. Their methods have the same names. They stay apart: each follows in its own way, and only one line of arithmetic is the same.
- The Metal shaders were converted, but nobody has seen them draw. No weak graphics card was tried.

## Read next

- [Draw](../../man/AI-Guide.md#draw), [A camera that follows](../../man/AI-Guide.md#a-camera-that-follows) and [Pixel art](../../man/AI-Guide.md#pixel-art) in the guide
- [The rules for the engine's code](../../../.github/agents/SHVLCHCK-Development.agent.md), and [how to change a shader](../DEVELOPMENT.md#change-a-shader)

**History:** steps 3, 6, 15, 18b, 19, 27, 28, 33, 60c, 64, 67, in [the old design document](../Engine-Design.md#the-history-of-the-steps).

***

❰ [Back to the engine design](../Engine-Design.md)
