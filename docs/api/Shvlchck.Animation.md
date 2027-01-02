❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Animation</h1>

</div>

This library plays sprite animations from a picture divided into equal cells. It advances an animation by time or distance and reports named moments such as footsteps. It depends on [Shvlchck.Core](../../src/Shvlchck.Core/) and [Shvlchck.Graphics](../../src/Shvlchck.Graphics/).

| Type | What it does |
| --- | --- |
| [AnimationSheet](#animationsheet) | Loads and looks up animations that share one picture. |
| [SpriteAnimation](#spriteanimation) | Describes the frames and moments of one animation. |
| [AnimationPlayer](#animationplayer) | Tracks playback for an instance of an animation. |
| [AnimationPicture](#animationpicture) | Owns the texture and creates a sprite for a cell. |
| [AnimationViewer](#animationviewer) | Previews animations at different rates or one frame at a time. |

A frame is one position in an animation. A cell is the rectangle in the shared picture that a frame uses. Both count from 0. A moment is a name attached to a frame.

## AnimationSheet

[Source](../../src/Shvlchck.Animation/AnimationSheet.cs) · [AI guide](../man/AI-Guide.md#an-animation)

Get a reusable sheet from `Load`. Multiple players can use one sheet with independent playback positions.

| Member | Meaning |
| --- | --- |
| `IReadOnlyList<string> Names { get; }` | Names in ordinal order, which compares character values. |
| `Image Picture { get; }` | The picture containing all cells. Use it to build an [AnimationPicture](#animationpicture) for drawing. |
| `SpriteAnimation this[string name] { get; }` | Animation with that exact name. A missing name throws `ArgumentException`. A null name throws `ArgumentNullException`. |
| `bool Contains(string name)` | Returns whether an exact name exists. Null throws `ArgumentNullException`. |

`static AnimationSheet Load(GameData data, string fileName, params IReadOnlyList<string> neededNames)` reads the [animation file](../../schemas/animations.schema.json) and its picture and returns a checked sheet. Pass a path relative to game data and optionally list the names the game will use. Null data, file name or list throws `ArgumentNullException`. Missing or invalid data or pictures can throw `ShvlchckException`. A missing requested animation or failed sheet consistency check throws it with code `SHV9001`. File read failures can propagate from the data source.

*Not compiled.*

```csharp
AnimationSheet sheet = AnimationSheet.Load(data, "walker.json", "stand", "walk");
```

| Member | What it does |
| --- | --- |
| `float PixelsPerUnit { get; }` | Gets how many pixels of the picture are as wide as one unit of the world. |
| `Vector2 Origin { get; }` | Gets the point in every frame that stands on the place in the world, such as between the feet, in pixels from its top left corner. |
| `PixelRegion GetFrame(int cell)` | Gives the part of `Picture` that is one frame. `cell` — The place of the frame, such as `AnimationPlayer.Cell`. 0 is at the top left, and they go on row by row. `ArgumentOutOfRangeException` — Thrown when the picture has no such place. **Returns** The part, in pixels. |

## SpriteAnimation

[Source](../../src/Shvlchck.Animation/SpriteAnimation.cs) · [AI guide](../man/AI-Guide.md#an-animation)

Get one from the sheet by name or from `AnimationPlayer.Animation`.

| Member | Meaning |
| --- | --- |
| `string Name { get; }` | Name in the sheet. |
| `int FrameCount { get; }` | Number of frames, at least one for a loaded animation. |
| `bool Repeats { get; }` | Whether playback loops. |
| `float? FramesPerSecond { get; }` | Time rate from 0.1 to 1,000 frames per second, or `null` for a distance-based animation. |
| `float? FramesPerUnit { get; }` | Rate from 0.1 to 1,000 frames per world unit of movement, or `null` for a time-based animation. |
| `float UsualUnitsPerSecond { get; }` | Reference movement speed for previews, 0.01 to 1,000 world units per second when supplied. Returns 0 if omitted. |
| `int GetCell(int frame)` | Cell number from the picture’s top left in row order. Throws `ArgumentOutOfRangeException` unless the frame is 0 through `FrameCount - 1`. |
| `IReadOnlyList<string> GetMoments(int frame)` | Moment names at that frame, in file order. Returns an empty list where no moment matches. |
| `int? FindFrame(string moment, int startingAt = 0)` | First matching moment frame at or after `startingAt`. A repeating animation can wrap back to the earliest match. Otherwise returns `null` if there is no match. |
| `string? FindLastMoment(int frame, params ReadOnlySpan<string> names)` | Last of the named moments at or before `frame`. Repeating animations wrap to the last matching frame when needed. For ties, the later entry in the file wins. Returns `null` if there is no match. |

*Not compiled.*

```csharp
SpriteAnimation walk = sheet["walk"];
int? stepFrame = walk.FindFrame("step");
```

## AnimationPlayer

[Source](../../src/Shvlchck.Animation/AnimationPlayer.cs) · [AI guide](../man/AI-Guide.md#an-animation)

Construct `AnimationPlayer(AnimationSheet sheet, string name, int stepsPerSecond)` once for each independent playback. It begins at frame 0. Use a positive game step rate. Null sheet or name throws `ArgumentNullException`, unknown animation names throw `ArgumentException`, and nonpositive rates throw `ArgumentOutOfRangeException`.

| Property | Meaning |
| --- | --- |
| `SpriteAnimation Animation { get; }` | Animation playing now. It can change automatically at the end. |
| `int Frame { get; }` | Current frame in that animation. |
| `int Cell { get; }` | Picture cell used by that frame. |
| `bool HasEnded { get; }` | True once playback reaches the end of a nonrepeating animation with no successor. |
| `IReadOnlyList<string> Moments { get; }` | Moments reported by the latest step. The next step reuses the list. Copy it if you need to keep those results. |

| Method | Meaning |
| --- | --- |
| `void Play(string name, int frame = 0)` | Starts the named animation at the given frame, even if it already plays. A missing name throws `ArgumentException`, null throws `ArgumentNullException`, and invalid frame indices throw `ArgumentOutOfRangeException`. |
| `void ContinueAs(string name)` | Switches to another animation while keeping the current frame position. Time and distance rates and repeat behavior must match. Repeating animations also need equal frame counts. The new animation needs the current frame. Missing names and incompatible animations throw `ArgumentException`, and a null name throws `ArgumentNullException`. Selecting the current animation does nothing. |
| `void Step(float stepDistance = 0f)` | Updates once per game step. Distance-based playback uses absolute distance in world units. The first call after `Play` reports the starting frame’s moments without advancing. Nonfinite distance throws `ArgumentException`. |
| `int GetCellBetweenSteps(float blend)` | Gets a cell for drawing at a fraction of the way from the previous step (0) to the current one (1). Interpolates frame position for distance-based playback with a previous position. Otherwise returns `Cell`. |

*Not compiled.*

```csharp
AnimationPlayer player = new(sheet, "stand", stepsPerSecond);
if (player.Animation.Name != name)
{
    player.Play(name);
}
player.Step(distance);
```

## AnimationPicture

[Source](../../src/Shvlchck.Animation/AnimationPicture.cs) · [AI guide](../man/AI-Guide.md#an-animation)

Construct `AnimationPicture(AnimationSheet animations, GraphicsDevice graphics, TextureFilter filter = TextureFilter.Pixelated)` once when loading drawing resources. It uploads the picture to the graphics device. Null animations or graphics throws `ArgumentNullException`. A disposed graphics device throws `ObjectDisposedException`. Texture creation can throw `ShvlchckException`.

`Sprite CreateSprite(int cell, Vector2 origin, bool isMirrored = false, float scale = 1f)` returns a sprite for the cell. Use a valid cell from the sheet. `origin` is the world position where the frame’s configured origin goes, such as the point between the feet. The mirror flag flips horizontally around that origin. `scale` multiplies the sprite size. This method calculates the picture region without validating the cell or scale.

`void Dispose()` frees the texture. Dispose it with the game’s drawing resources and stop drawing sprites that use it.

*Not compiled.*

```csharp
// While loading.
AnimationPicture picture = new(sheet, graphics);
// During Draw.
frame.Draw(picture.CreateSprite(player.GetCellBetweenSteps(frame.Blend), feet, isMirrored: facesLeft));
```

## AnimationViewer

[Source](../../src/Shvlchck.Animation/AnimationViewer.cs) · [AI guide](../man/AI-Guide.md#an-animation)

Create a viewer when the game needs to preview animations. `AnimationViewer(AnimationSheet animations, IReadOnlyList<int> slownesses, int stepsPerSecond, int stepsAfterEnd)` requires a sheet with animations, a nonempty list of step intervals, a positive game step rate and a nonnegative end wait. A slowness of 1 plays at the usual rate and 2 advances every second viewer step. Use positive intervals. The constructor checks the list count, while the update treats a nonpositive interval as advancing every step. The end wait is counted in playback updates after an animation ends or hands off to another one. Null sheet or list throws `ArgumentNullException`. Empty interval lists, nonpositive game step rates and negative waits throw `ArgumentOutOfRangeException`. An empty sheet also fails when the constructor accesses its first name.

| Member | Meaning |
| --- | --- |
| `string Name { get; }` | Selected name. Starts at the first name in the sheet. |
| `AnimationPlayer Player { get; }` | Playback player. During a handoff it can show a different animation than `Name`. |
| `double Distance { get; }` | Preview ground movement in world units, starting at 0. Accumulates across selections. |
| `int Slowness { get; }` | Current playback interval. Starts with the first supplied interval. |
| `bool IsPaused { get; }` | Whether automatic stepping is paused. Initially false. |
| `void Choose(int change)` | Moves through sheet names by the given offset, wrapping and showing frame 0. |
| `void Choose(string name)` | Chooses a name and shows frame 0. A missing name leaves the selection as it was. Null throws `ArgumentNullException`. |
| `void ChooseAtSameFrame(string name)` | Keeps the frame if the selected animation still plays and the new one has that frame. Otherwise shows frame 0. A missing name throws `ArgumentException` and a null name throws `ArgumentNullException`, whether the selected animation or its successor is showing. |
| `void ChangeSpeed()` | Cycles to the next interval and resets the wait before the next update. |
| `void TogglePause()` | Switches between paused and running. |
| `void MoveByFrame(int change)` | Pauses and moves by the signed frame offset, wrapping. If a successor is playing, returns to frame 0 of the selected animation. Adjusts preview distance for distance-based playback. |
| `void Step()` | Advances the preview when running and its interval has elapsed. Restarts the selected animation after the end wait. |

*Not compiled.*

```csharp
AnimationViewer viewer = new(sheet, [1, 2, 4], stepsPerSecond, stepsAfterEnd: 30);
viewer.Step();
int cell = viewer.Player.Cell;
```

***

❰ [Back to the API reference](README.md)
