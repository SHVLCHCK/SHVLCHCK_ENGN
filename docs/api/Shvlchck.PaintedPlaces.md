❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.PaintedPlaces</h1>

</div>

Shows painted places in a story. The game steps the scene and draws it between updates. It uses [Shvlchck.Core](Shvlchck.Core.md), [Shvlchck.Graphics](Shvlchck.Graphics.md), [Shvlchck.Particles](Shvlchck.Particles.md).

| Type | What it does |
| --- | --- |
| [PaintedPlaceSet](#paintedplaceset) | The painted places of a game, from a file in its data. |
| [PlacePainter](#placepainter) | Draws a painted place: its layers, which move against each other a little, its things with their lamps, and what flies through its air. |
| [PlaceShow](#placeshow) | Shows a painted place as it is now: its light, its things, its air, and where the view is. |

## PaintedPlaceSet

[Source](../../src/Shvlchck.PaintedPlaces/PaintedPlaceSet.cs) · [AI guide](../man/AI-Guide.md#painted-places)

`sealed class PaintedPlaceSet`

The painted places of a game, from a file in its data. `PlaceShow` goes from one to the next, and `PlacePainter` draws them. The format of the file is `schemas/painted-places.schema.json`. It never changes while the game runs.

Load it with `PaintedPlaceSet.Load`.

| Member | What it does |
| --- | --- |
| `IReadOnlyList<string> Names { get; }` | Gets the names of all places, in the order of the file. |
| `static PaintedPlaceSet Load(GameData data, string fileName)` | Reads the places, and finds what does not fit together. It also looks at every picture, so that a missing one is found now. `data` — The game's data. `fileName` — The file, such as `places.json`. `ShvlchckException` — Thrown when the file or a picture is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how to correct them. **Returns** The places. `ArgumentNullException` if `data` is null. |
| `string FindShown(string name, IReadOnlySet<string> facts)` | Finds the place that shows for a name, because some places look different once something happened. `name` — The name of a place. `facts` — The facts that are set, such as those of a story. `ArgumentException` — Thrown when there is no such place. The message lists those that there are. **Returns** The name of the first place in `instead` whose facts are all set, or the same name. Give it to `PlaceShow.GoTo`. `ArgumentNullException` if `facts` is null. |

Given `GameData data, string fileName, int stepsPerSecond`.

```csharp
var places = PaintedPlaceSet.Load(data, fileName);
var show = new PlaceShow(places, stepsPerSecond);
```

## PlacePainter

[Source](../../src/Shvlchck.PaintedPlaces/PlacePainter.cs) · [AI guide](../man/AI-Guide.md#painted-places)

`sealed class PlacePainter : IDisposable`

Draws a painted place: its layers, which move against each other a little, its things with their lamps, and what flies through its air. Dispose it to free its pictures. It sets the camera, the shaking and the effects of light of the frame, so a game does not set others for the same frame.

Use the constructor below. Dispose it when you finish using it.

| Member | What it does |
| --- | --- |
| `const int PeopleLayer = PlaceLayers.People` | The `Sprite.Layer` for people and everything else that a game draws in a place. This and the nine after it are between what is behind them and what is in front. |
| `PlacePainter(PaintedPlaceSet places, GraphicsDevice graphics, TextureFilter filter = TextureFilter.Pixelated)` | Copies all pictures to the graphics card. Do this once, such as in `Load`. `places` — The places. `graphics` — The graphics card. `filter` — How the pictures look when they are drawn larger. Pixel art needs the usual value. `ArgumentNullException` if `places` is null. `ArgumentNullException` if `graphics` is null. |
| `void Draw(Frame frame, PlaceShow show, float blend)` | Draws the place. Then draw the people with the layer `PeopleLayer`, where `PlaceShow.FindFeet` says. `frame` — The frame, which has begun. `show` — What the place looks like now. Before its first place, nothing is drawn. `blend` — How far the picture is between the last two steps, such as `Frame.Blend`. `ArgumentException` — Thrown when the show has the places of another file. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `show` is null. |
| `void Dispose()` | Frees the pictures on the graphics card. |

Given `PlacePainter painter, Frame frame, PlaceShow show, float blend`.

```csharp
painter.Draw(frame, show, blend);
```

## PlaceShow

[Source](../../src/Shvlchck.PaintedPlaces/PlaceShow.cs) · [AI guide](../man/AI-Guide.md#painted-places)

`sealed class PlaceShow`

Shows a painted place as it is now: its light, its things, its air, and where the view is. It goes softly from one place to the next. Call `GoTo` when the game goes somewhere, and `Step` once in each step. `PlacePainter` draws it. It needs no window and uses no random numbers of the game, and a step makes no garbage.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `PlaceShow(PaintedPlaceSet places, int stepsPerSecond)` | Gets ready to show places. Nothing shows until the first `GoTo`. `places` — The places. `stepsPerSecond` — How many steps make one second, as in the `game.json` of the game. `ArgumentNullException` if `places` is null. `ArgumentOutOfRangeException` if `stepsPerSecond` is zero or negative. |
| `string? Name { get; }` | Gets the name of the place that can be seen, or null before the first one. While it gets dark, it is still the old one. |
| `string? Goal { get; }` | Gets the name of the place to which the last `GoTo` leads, or null before the first one. |
| `bool IsChangingPicture { get; }` | Gets whether it gets dark or bright now, because another picture comes. |
| `bool IsCalm { get; set; }` | Gets or sets whether the player wants calm movements. Then lamps burn steadily, the view stands still, and less flies through the air. |
| `bool IsDimmed { get; set; }` | Gets or sets whether the place is darker than usual, such as while somebody tells a secret. Lamps and what shines stay bright. |
| `IEnumerable<string> Things { get; }` | Gets the names of the things that are in the place now. Those that fade away are not among them. |
| `void GoTo(string name, bool isAtOnce = false)` | Goes to a place. When it has the same picture, only the light, the things and the height of the view change, and they do so softly. Otherwise it gets dark first, and `Name` changes in the darkest moment. `name` — The name of the place. `isAtOnce` — True to be there at once, such as after loading a saved game. The first place is always there at once. `ArgumentException` — Thrown when there is no such place. The message lists those that there are. |
| `void Step(float aside = 0f)` | Goes on by one step. `aside` — Where the view should look, such as at whoever speaks: from -1 for the left edge to 1 for the right one. `ArgumentException` — Thrown when `aside` is not from -1 to 1. |
| `void Shake(float strength, float seconds)` | Lets the view shake, such as when something heavy falls. It does nothing for players who want calm movements. `strength` — How far the view moves at most, in pixels of the pictures. `seconds` — After how long it is calm again. |
| `void AddBurst(ParticleBurst burst, Vector2 corner, Vector2 size)` | Lets pieces fly in front of the people, such as those of a jar that breaks. `burst` — The pieces. `corner` — The lower left corner of the area where they begin, from the middle of the lower edge of the view. `size` — The width and height of the area. `ArgumentNullException` if `burst` is null. |
| `Vector2 FindFeet(float x, float blend)` | Finds where somebody stands in the picture who always stands on the lower edge of the window. Draw them there with the layer `PlacePainter.PeopleLayer`, after the place. Then the same light falls on them, and they move a little with the view. `x` — Where they are, in pixels from the middle of the view. `blend` — How far the picture is between the last two steps, such as `Frame.Blend`. **Returns** The place of their feet in the world. One unit is one pixel of the pictures. |
| `string? FindThing(Vector2? mouse, ScreenSize screen)` | Finds the thing below the mouse. When several are there, it is the one in front. `mouse` — Where the mouse is, such as `InputState.MousePosition`. `screen` — The size of the window, such as `InputState.ScreenSize`. **Returns** The name of the thing, or null when there is none, or while another picture comes. |
| `string? FindThingNear(float x, float reach, Predicate<string>? isWanted = null)` | Finds the thing that is nearest to somebody, for a game in which people walk to things or that is played without a mouse. Only the distance to the side counts. `x` — Where they are, the same as for `FindFeet`. `reach` — How far the edge of a thing may be from there, in pixels. `isWanted` — Says for a name whether the thing counts, such as false for the moon. Left out, all of them do. **Returns** The name of the thing, or null when there is none, or while another picture comes. |

Given `PlaceShow show`.

```csharp
show.Step();
```

***

❰ [Back to the API reference](README.md)
