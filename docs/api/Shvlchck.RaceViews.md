❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.RaceViews</h1>

</div>

Draws a track map, start line, speed dial and race messages. A game chooses which parts to show. It uses [Shvlchck.Cars](Shvlchck.Cars.md), [Shvlchck.Core](Shvlchck.Core.md), [Shvlchck.Courses](Shvlchck.Courses.md), [Shvlchck.Graphics](Shvlchck.Graphics.md), [Shvlchck.Physics](Shvlchck.Physics.md), [Shvlchck.Races](Shvlchck.Races.md), [Shvlchck.Roads](Shvlchck.Roads.md).

| Type | What it does |
| --- | --- |
| [RaceSigns](#racesigns) | The words of a race for its player: the place, the lap and the time at the upper right, and in the middle the countdown, the time of a lap, and a warning for the wrong way or a checkpoint that was left out. |
| [RaceSignsLook](#racesignslook) | How the `RaceSigns` look and what they say, for data files. |
| [SpeedDial](#speeddial) | A round dial for the speed at the lower right of the window: a needle, marks, and the speed and the gear as text. |
| [SpeedDialLook](#speeddiallook) | How a `SpeedDial` looks, for data files. |
| [StartLine](#startline) | Makes the start line of a track: two rows of bright and dark fields across the road, for the picture of the world. |
| [TrackMap](#trackmap) | A small map of the track at the lower left of the window, with a dot for each car. |
| [TrackMapLook](#trackmaplook) | How a `TrackMap` looks, for data files. |

## RaceSigns

[Source](../../src/Shvlchck.RaceViews/RaceSigns.cs) · [AI guide](../man/AI-Guide.md#show-a-race)

`sealed class RaceSigns`

The words of a race for its player: the place, the lap and the time at the upper right, and in the middle the countdown, the time of a lap, and a warning for the wrong way or a checkpoint that was left out. The font stays yours.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `RaceSigns(RaceSignsLook look, Font font)` | Creates the words. `look` — How they look and what they say. `font` — The font. `ArgumentException` — Thrown when a number is outside of its range. `ArgumentNullException` if `look` is null. `ArgumentNullException` if `font` is null. |
| `int Layer { get; init; } = -1` | Gets the draw layer on the screen. The menus of the engine are on layer 0 and above. |
| `static string? GetMessage(RaceSignsLook look, Race race)` | Finds what the middle of the window says now, such as for a report or a test. `look` — What the signs say. `race` — The race. **Returns** The text, or null when there is nothing to say. `ArgumentNullException` if `look` is null. `ArgumentNullException` if `race` is null. |
| `static IReadOnlyList<string> GetLines(RaceSignsLook look, Race race)` | Finds the lines with the place, the lap and the time, such as for a report or a test. `look` — What the signs say. `race` — The race. **Returns** The lines from the top to the bottom. `ArgumentNullException` if `look` is null. `ArgumentNullException` if `race` is null. |
| `void Draw(Frame frame, Race race)` | Draws the words. `frame` — The frame. `race` — The race. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `race` is null. |

Given `RaceSigns signs, Frame frame, Race race`.

```csharp
signs.Draw(frame, race);
```

## RaceSignsLook

[Source](../../src/Shvlchck.RaceViews/RaceSignsLook.cs) · [AI guide](../man/AI-Guide.md#show-a-race)

`sealed record RaceSignsLook`

How the `RaceSigns` look and what they say, for data files. The sizes are for a window of 1280 by 720, and grow with it.

Create it with `new RaceSignsLook { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string PlaceText { get; init; }` | Gets the line with the place. |
| `required string LapText { get; init; }` | Gets the line with the lap. |
| `required string TimeText { get; init; }` | Gets the line with the time of the lap. |
| `required string StartText { get; init; }` | Gets what appears at the start. |
| `required string LapDoneText { get; init; }` | Gets what appears after a lap. |
| `required string WrongWayText { get; init; }` | Gets what appears while the player drives the wrong way. |
| `required string MissedText { get; init; }` | Gets what appears after the player left out a checkpoint. |
| `required float MessageSeconds { get; init; }` | Gets how long the word at the start and the time of a lap stay. In a data file, minimum `0`, maximum `60`. |
| `required float Margin { get; init; }` | Gets how far the lines are from the edges of the window. In a data file, minimum `0`, maximum `1000`. |
| `required float LineHeight { get; init; }` | Gets the height of the lines. In a data file, minimum `1`, maximum `1000`. |
| `required float MessageHeight { get; init; }` | Gets the height of the messages. In a data file, minimum `1`, maximum `1000`. |
| `required float CountdownHeight { get; init; }` | Gets the height of the countdown. In a data file, minimum `1`, maximum `1000`. |
| `required float MessageTop { get; init; }` | Gets the top of the messages and the countdown. In a data file, minimum `0`, maximum `720`. |
| `required Color Text { get; init; }` | Gets the color of the texts. |
| `required Color Message { get; init; }` | Gets the color of the countdown and the messages. |
| `required Color Shadow { get; init; }` | Gets the color of the shadow behind each text. |

## SpeedDial

[Source](../../src/Shvlchck.RaceViews/SpeedDial.cs) · [AI guide](../man/AI-Guide.md#show-a-race)

`sealed class SpeedDial : IDisposable`

A round dial for the speed at the lower right of the window: a needle, marks, and the speed and the gear as text. It is made in the exact size of the window, so it is never blurred. Dispose it to free its pictures. The font stays yours. It only gets numbers, so it can also show the speed of a boat or of somebody who falls.

Use the constructor below. Dispose it when you finish using it.

| Member | What it does |
| --- | --- |
| `SpeedDial(SpeedDialLook look, Font font, GraphicsDevice graphics)` | Creates the dial. `look` — How it looks. `font` — The font for its texts. `graphics` — The graphics card. `ArgumentException` — Thrown when a number is outside of its range, or there are far too many marks. `ArgumentNullException` if `look` is null. `ArgumentNullException` if `font` is null. `ArgumentNullException` if `graphics` is null. |
| `int Layer { get; init; } = -1` | Gets the draw layer on the screen. The menus of the engine are on layer 0 and above. |
| `void Draw(Frame frame, float speed, int gear)` | Draws the dial. `frame` — The frame. `speed` — The speed in meters per second. Backward, below 0, counts like forward. `gear` — The gear, where 0 is backward, as `Car.Gear` gives it. `ArgumentNullException` if `frame` is null. |
| `void Dispose()` | Frees the pictures. |

Given `SpeedDial dial, Frame frame, float speed, int gear`.

```csharp
dial.Draw(frame, speed, gear);
```

## SpeedDialLook

[Source](../../src/Shvlchck.RaceViews/SpeedDialLook.cs) · [AI guide](../man/AI-Guide.md#show-a-race)

`sealed record SpeedDialLook`

How a `SpeedDial` looks, for data files. The sizes are for a window of 1280 by 720, and grow with it.

Create it with `new SpeedDialLook { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float Radius { get; init; }` | Gets the radius. In a data file, minimum `10`, maximum `1000`. |
| `required float Margin { get; init; }` | Gets how far it is from the right and the lower edge of the window. In a data file, minimum `0`, maximum `1000`. |
| `required float SpeedPerMeter { get; init; }` | Gets how much the number shows for one meter per second. In a data file, minimum `0.001`, maximum `1000`. |
| `required string Unit { get; init; }` | Gets the text below the number. |
| `required string GearText { get; init; }` | Gets the text for the gear. |
| `required string ReverseText { get; init; }` | Gets the text for driving backward. |
| `required float MostSpeed { get; init; }` | Gets the number at the last mark. In a data file, minimum `1`, maximum `100000`. |
| `required float MarkStep { get; init; }` | Gets the step from one long mark to the next. In a data file, minimum `1`, maximum `100000`. |
| `required float HighSpeed { get; init; }` | Gets the number from which the marks have the other color. In a data file, minimum `0`, maximum `100000`. |
| `required float NumberHeight { get; init; }` | Gets the height of the number. In a data file, minimum `1`, maximum `1000`. |
| `required float SmallHeight { get; init; }` | Gets the height of the unit and the gear. In a data file, minimum `1`, maximum `1000`. |
| `required Color Face { get; init; }` | Gets the color of the disc. |
| `required Color Marks { get; init; }` | Gets the color of the marks. |
| `required Color HighMarks { get; init; }` | Gets the color of the marks for a high speed. |
| `required Color Needle { get; init; }` | Gets the color of the needle. |
| `required Color Text { get; init; }` | Gets the color of the texts. |

## StartLine

[Source](../../src/Shvlchck.RaceViews/StartLine.cs) · [AI guide](../man/AI-Guide.md#show-a-race)

`static class StartLine`

Makes the start line of a track: two rows of bright and dark fields across the road, for the picture of the world.

Call the methods on `StartLine` directly.

| Member | What it does |
| --- | --- |
| `static MeshData CreateMesh(RaceTrack track, Color bright, Color dark)` | Makes the shape. It follows the slope of the road, and its fields are as long as they are wide. `track` — The track. `bright` — The color of every second field. `dark` — The color of the others. `ArgumentNullException` if `track` is null. |

## TrackMap

[Source](../../src/Shvlchck.RaceViews/TrackMap.cs) · [AI guide](../man/AI-Guide.md#show-a-race)

`sealed class TrackMap : IDisposable`

A small map of the track at the lower left of the window, with a dot for each car. It is made in the exact size of the window, so it is never blurred. Dispose it to free its pictures. In each frame, call `Draw` once, and then `DrawRacers`. Without a race, call `DrawDot` for everything that moves on the road, and the player last.

Use the constructor below. Dispose it when you finish using it.

| Member | What it does |
| --- | --- |
| `TrackMap(RaceTrack track, TrackMapLook look, GraphicsDevice graphics)` | Creates the map of a track. `track` — The track. `look` — How it looks. `graphics` — The graphics card. `ArgumentException` — Thrown when a size is outside of its range. `ArgumentNullException` if `track` is null. `ArgumentNullException` if `look` is null. `ArgumentNullException` if `graphics` is null. |
| `int Layer { get; init; } = -1` | Gets the draw layer on the screen. The menus of the engine are on layer 0 and above. |
| `void Draw(Frame frame)` | Draws the road and the start line. `frame` — The frame. `ArgumentNullException` if `frame` is null. |
| `void DrawDot(Frame frame, Vector3 position, Color color, bool isPlayer = false)` | Draws a dot for a car or something else on the road. Later dots cover earlier ones. `frame` — The frame. `position` — Where it is in the world. `color` — The color of the dot. `isPlayer` — Whether it is the player, whose dot is larger and has a ring. `ArgumentNullException` if `frame` is null. |
| `void DrawRacers(Frame frame, Race race, Func<Racer, Color> getColor)` | Draws a dot for everybody in a race. The player comes last, on top of the others. `frame` — The frame. `race` — The race. `getColor` — Gives the color of somebody's dot. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `race` is null. `ArgumentNullException` if `getColor` is null. |
| `void Dispose()` | Frees the pictures. |

Given `TrackMap map, Frame frame`.

```csharp
map.Draw(frame);
```

## TrackMapLook

[Source](../../src/Shvlchck.RaceViews/TrackMapLook.cs) · [AI guide](../man/AI-Guide.md#show-a-race)

`sealed record TrackMapLook`

How a `TrackMap` looks, for data files. The sizes are for a window of 1280 by 720, and grow with it.

Create it with `new TrackMapLook { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float Size { get; init; }` | Gets the length of the longer side. In a data file, minimum `20`, maximum `2000`. |
| `required float Margin { get; init; }` | Gets how far it is from the left and the lower edge of the window. In a data file, minimum `0`, maximum `1000`. |
| `required float RoadWidth { get; init; }` | Gets how wide the road is on the map. In a data file, minimum `1`, maximum `100`. |
| `required float EdgeWidth { get; init; }` | Gets how wide the edge around the road is. In a data file, minimum `0`, maximum `100`. |
| `required float DotSize { get; init; }` | Gets the size of the dots for the cars. In a data file, minimum `1`, maximum `100`. |
| `required float PlayerDotSize { get; init; }` | Gets the size of the player's dot, together with its ring. In a data file, minimum `1`, maximum `100`. |
| `required Color Road { get; init; }` | Gets the color of the road. |
| `required Color Edge { get; init; }` | Gets the color of the edge around the road. |
| `required Color StartLine { get; init; }` | Gets the color of the start line. |
| `required Color PlayerRing { get; init; }` | Gets the color of the ring around the player's dot. |

***

❰ [Back to the API reference](README.md)
