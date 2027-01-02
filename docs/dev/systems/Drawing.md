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
| Pictures | `Texture`, `TextureFilter`, `Image`, `PixelRegion`, `PicturePart`, `DrawnPicture`, `PicturePieces`, `PicturePiecesFile`, `PicturePiece`, `TextureCache`, `TextureCacheSettings` |
| Pictures that live | `LivingPictures`, `LivingPicture`, `LivingPicturesFile`, `LivingPictureLook`, `LivingShine`, `LivingEye`, and the parts of a look |
| A painting with depth | `DeepPicture`, `DeepPictureLook`, and the parts of a look |
| Raised things and signs | `Relief`, `RaisedPart`, `ReliefLook`, `ReliefShape`, `ReliefMaterial`, `ReliefPattern`, `LightBand`, `SignSheet`, `SignsFile`, `SignOutline`, `RaisedLetters`, `RaisedLettersFile`, `RaisedLetter`, `RaisedWords` |
| Sprites | `Sprite`, `SpriteFacing`, `SpriteSheet`, `SpriteFigure`, `SoftSpot` |
| 3D shapes | `Mesh`, `MeshData`, `MeshVertex`, `MeshInstance` |
| Cameras | `Camera`, `CameraView`, `FollowCamera`, `FollowCameraSettings`, `LevelCamera`, `LevelCameraSettings`, `CameraWaitingArea`, `CameraLookAhead`, `ViewShake` |
| Backgrounds | `BackgroundLayer`, `ScrollingBackground` |
| Texts | `Text`, `TextAlignment`, `Font` |
| Movements | `SmoothedValue`, `SmoothedTurn`, `SmoothedPose`, `Pose`, `BlendedValue` |

Errors: `SHV2001` to `SHV2009`.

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

**Picture files**

- **PNG and ordinary JPG, both read by our own code.** `Image.Load` looks at the first bytes, not at the name. Everything that names a PNG in a data file takes a JPG too, because `DataShape` has one list of endings that count as pictures.
- **A progressive JPG is an error** that says how to save it again. Nearly every program writes ordinary ones.
- **The library of pictures stays with PNG,** because its pictures are see-through and have exact colors. So IMGEDTR takes only PNG.

**Many large pictures** (`TextureCache`)

- **`Find` gives a picture or null, and remembers that somebody wanted it.** Other threads read the file and make its smaller copies. `Update` then gives the graphics card a few in each step, and frees those that nobody has wanted for the longest time.
- **What was drawn in this or the last step is never freed,** also above the limit for memory.
- **Without a window, `Find` waits.** A screenshot must not depend on how fast the computer is.
- **A picture with its smaller copies goes to the graphics card in one trip.** That takes about 1.6 ms for 1024 by 768 pixels. Four trips took twice as long.

**Pictures that live** (`LivingPictures`)

- **One rectangle with one shader does everything:** the view, the ripples, the light, the small things, the eyes and the shine. So a picture is one command, and the small things cost no particles.
- **The file has looks, and the game says which one a picture gets.** The engine knows no faction and no rarity.
- **The name of a picture decides where its movement begins,** on every computer in the same way.
- **`IsCalm` leaves only the breathing light.**
- **A mode of its own, not a part of `PaintedPlaces`.** A painted place has one light for the whole window and things to click on. A card has a picture of 300 pixels, 30 times at once.

**A painting with depth** (`DeepPicture`)

- **One painting and a second picture that says how near each place is.** Painted layers would look a little better behind near things, but then somebody has to paint what nobody sees. Here one finished painting is enough.
- **The shader looks for the place that shows at each pixel in five steps.** It begins with the nearest, so a tower covers what is behind it. Where no place fits, beside an edge, it takes what is farther away.
- **Clouds and water show the same place at two moments of their way, one fading into the other.** So nobody sees where it begins anew. What does not move itself is never carried along, or a tower would appear in the clouds beside it.
- **`From` and `To` draw only a part of the depth.** So something can stand between the towers and the sky.
- **`PaintedView` is the whole thing with a file,** on the page [Story](Story.md). It is not in this library, because it needs particles.

**Raised things** (`Relief`)

- **One rectangle with one shader, and no picture.** The shader works out how far each point is from the edge of a shape. From that come a sharp line at every size, the slope of the edge, holes, and light that reaches beyond the shape.
- **The light is a place in the world.** So a card that is tilted or a light that follows the mouse moves the bright places, which is what makes metal look like metal. What the metal mirrors is worked out from two soft lamps and a horizon, and not from a picture.
- **Reliefs that follow each other are one command,** also with different looks. 30 cards with about 20 parts each need few commands.
- **The looks are data, and the shapes, materials and patterns are code.** A look has names that any game can use, and no faction.
- **A picture tells its frame about its shine.** `LivingPicture.FindShine` gives the band of light that is just going over it, and a relief with that `Band` shows its continuation.

**Signs and sharp letters**

- **Both are stored as the distance to their edge,** worked out once while loading. So one small picture gives sharp edges at every size, and room for a line around a letter.
- **`Font.Load` stays as it was.** A usual text keeps its exact pixels, and no game looks different.
- **Raised letters are signs with a width,** 256 pixels high, because a name on a title is large. They know no small letters and no pairs: small letters are the same ones, drawn smaller. For more, there are fonts.
- **The outlines of signs are text in a data file,** written like the paths of SVG with six letters. So a person or an AI can write one without a drawing program.

**Pictures that the game draws**

- **A `DrawnPicture` is solid, unless it is asked to be see-through.** Then it has the parts that were drawn and nothing else, with soft edges, so a whole card can be handled as one picture.

**Things that lie in one plane**

- **`Pose.StandUp` turns a lying table into an upright one.** Effects know up as up in the picture, and most are made for that. So a table seen from straight above is drawn standing, and nobody sees the difference.
- **`BeginTogether` gives all that follows one place for sorting.** Within it, the order of drawing counts. That is simpler than small distances between the parts, which show as soon as a card is tilted.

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
- Each living picture is one command for the graphics card. 30 are nothing, and thousands would be too many.
- A relief is always see-through at its edges, so it is sorted with sprites. It throws no shadow, and it gets no light from the lamps of the world.
- Nobody has measured reliefs on a slow graphics card.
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
