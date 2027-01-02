❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Figures files and settings</h1>

</div>

These types describe the artwork, faces and movement settings used by [Shvlchck.Figures](Shvlchck.Figures.md). The data formats use [Shvlchck.Core](../../src/Shvlchck.Core/).

| Type | What it does |
| --- | --- |
| [FigureFile](#figurefile) | Describes the artwork and how its parts fit together. |
| [FigureRange](#figurerange) | Maps a range of pose values to artwork choices. |
| [FigurePart](#figurepart) | Describes one drawable part and its artwork choices. |
| [FigureCell](#figurecell) | Describes the dimensions and starting row of part artwork. |
| [FigureAnchor](#figureanchor) | Names the part of the body a piece follows. |
| [FigureValue](#figurevalue) | Names the pose and expression values that select artwork. |
| [FacesFile](#facesfile) | Defines common and individual expressions. |
| [PersonFaces](#personfaces) | Overrides the common expressions for one person. |
| [FaceNumbers](#facenumbers) | Adjusts individual expression and posture values. |
| [FigureMovementFile](#figuremovementfile) | Collects the movement settings for a cast. |
| [FigureDelays](#figuredelays) | Sets response times for movement and lighting. |
| [FigureTurning](#figureturning) | Controls how people turn toward each other. |
| [FigureWalking](#figurewalking) | Sets placement, spacing and walking motion. |
| [FigureBlinking](#figureblinking) | Sets the timing and probability of blinks. |
| [FigureWaiting](#figurewaiting) | Sets idle weight shifts and glances. |
| [FigureSpeaking](#figurespeaking) | Sets nodding, mouth motion and expression timing. |
| [FigureSwinging](#figureswinging) | Sets the response of hair and clothes to head movement. |

The records below use init-only properties. A required property has no default. Optional properties default to null unless stated otherwise. Ranges apply to game data and include both endpoints. Heights of figure parts and body landmarks are measured in artwork pixels above the lower edge.

## FigureFile

[Source](../../src/Shvlchck.Figures/Files/FigureFile.cs) · [AI guide](../man/AI-Guide.md#what-a-figure-needs)

Use `static FigureFile Load(GameData data, string fileName)` to read the drawing layout and check that the parts and values agree. Null data or name throws `ArgumentNullException`. Bad data can give `ShvlchckException`, with `SHV16001` for inconsistent layout. `static DataFormat<FigureFile> Format { get; }` exposes the [file format](../../schemas/figure.schema.json) for tools.

`IReadOnlyList<string> FindMistakes(int pictureWidth, int pictureHeight)` returns artwork bounds errors for the supplied image dimensions in pixels. It expects a structurally valid definition, such as one returned by `Load`. `FigurePicture` runs the structure and artwork checks before uploading the picture.

*Not compiled.*

```csharp
FigureFile figure = FigureFile.Load(data, "figures/smith.json");
```

| Property | Meaning |
| --- | --- |
| `required string Picture` | The picture with all parts. |
| `required int HipsY` | The height below which nothing moves when the person leans or breathes. Range 0 to 1000. |
| `required int ShouldersY` | The height of the shoulders, which move the most. Range 1 to 1000. |
| `required int NeckY` | The height around which the head tilts. Range 1 to 1000. |
| `int? HeadHeight` | How high the head is above neckY. When it tilts, its top moves by the whole tilt. Without it, it is 75. Range 1 to 1000. |
| `required int EyesY` | The height of the eyes, so that others know where to look. Range 1 to 1000. |
| `required IReadOnlyList<FigureRange> Values` | The numbers that choose the pictures, and how many pictures there are for each. |
| `required IReadOnlyList<FigurePart> Parts` | The parts, from the back to the front. |

## FigureRange

[Source](../../src/Shvlchck.Figures/Files/FigureFile.cs) · [AI guide](../man/AI-Guide.md#what-a-figure-needs)

Create it under `FigureFile.Values`. Its endpoints select the first and last picture in the range. Use distinct endpoints to map the pose value to a picture.

| Property | Meaning |
| --- | --- |
| `required FigureValue Value` | Which number it is. |
| `required float From` | Pose value for the first picture. Range −10 to 10. |
| `required float To` | Pose value for the last picture. Range −10 to 10. |
| `required int Count` | How many pictures there are from the first to the last. Range 2 to 100. |

## FigurePart

[Source](../../src/Shvlchck.Figures/Files/FigureFile.cs) · [AI guide](../man/AI-Guide.md#what-a-figure-needs)

Create it under `FigureFile.Parts`. `Values` must name at least one defined range. Supply one `Lefts` entry for each step of the first range and one `Cells` entry for each combination of steps.

| Property | Meaning |
| --- | --- |
| `required string Name` | Its name. It only helps to read the file. |
| `required FigureAnchor Follows` | With what it moves. |
| `required FigureCell Cell` | The size of its pictures, and where they are. |
| `required int Top` | The height of the upper edge of its pictures. Range 1 to 1000. |
| `required IReadOnlyList<int> Lefts` | The left edge of its pictures, for each step of its first number. |
| `required IReadOnlyList<FigureValue> Values` | The numbers that choose its picture. |
| `required IReadOnlyList<int> Cells` | Which picture shows each combination of the numbers. The last number changes fastest. |

## FigureCell

[Source](../../src/Shvlchck.Figures/Files/FigureFile.cs) · [AI guide](../man/AI-Guide.md#what-a-figure-needs)

Create it for a part. Source cells are packed in rows from the image’s left edge, with pixel rows counted from the top.

| Property | Meaning |
| --- | --- |
| `required int Width` | The width of a picture. Range 1 to 2048. |
| `required int Height` | The height of a picture. Range 1 to 2048. |
| `required int Columns` | How many pictures stand in one row. Range 1 to 2048. |
| `required int FirstRow` | The row of pixels in the whole picture where the pictures of this part begin. Range 0 to 8191. |

## FigureAnchor

[Source](../../src/Shvlchck.Figures/Files/FigureFile.cs) · [AI guide](../man/AI-Guide.md#what-a-figure-needs)

Use it in the figure file to set what drives artwork for a part.

| Value | Meaning |
| --- | --- |
| `Body = 0` | It leans and breathes, more at the shoulders than at the hips. |
| `Head = 1` | It moves with the shoulders, and tilts around the neck. |
| `Face = 2` | It moves with the head, and up and down with the chin. |
| `Brows = 3` | It moves with the face, and up and down on its own. |

## FigureValue

[Source](../../src/Shvlchck.Figures/Files/FigureFile.cs) · [AI guide](../man/AI-Guide.md#what-a-figure-needs)

Use it in the figure file to set what drives artwork for a part.

| Value | Meaning |
| --- | --- |
| `HeadTurn = 0` | From -1 for left to 1 for right. |
| `BodyTurn = 1` | From -1 for left to 1 for right. |
| `HairSwing = 2` | Hair and clothes that hang, from -1 for left to 1 for right. |
| `Lids = 3` | 0 for closed eyes, 1 for open as usual, and more for wide open. |
| `EyeSmile = 4` | How far the lower lids are up, from 0 to 1. |
| `LookX = 5` | From -1 for left to 1 for right. |
| `LookY = 6` | From -1 for down to 1 for up. |
| `BrowTilt = 7` | Above 0 for worried, and below 0 for angry. |
| `MouthCurve = 8` | From -1 for sad to 1 for a smile. |
| `MouthOpen = 9` | From 0 for closed to 1. |
| `MouthWidth = 10` | 1 is as usual. |
| `LeftArm = 11` | -1 for a hand on the hip, 0 for hanging and 1 for a hand in front of the chest. |
| `RightArm = 12` | The same for the arm on the right side of the picture. |
| `Ears = 13` | From -1 for laid back to 1 for up. |

## FacesFile

[Source](../../src/Shvlchck.Figures/Files/FacesFile.cs) · [AI guide](../man/AI-Guide.md#what-a-figure-needs)

Read it with `GameData.Read` and `static DataFormat<FacesFile> Format { get; }`. See the [faces schema](../../schemas/faces.schema.json). Give it to a movement or group.

*Not compiled.*

```csharp
FacesFile faces = data.Read("faces.json", FacesFile.Format);
```

| Property | Meaning |
| --- | --- |
| `required FaceNumbers Usual` | Common face and posture without a feeling. Unspecified values use the effective defaults under FaceNumbers. |
| `required IReadOnlyDictionary<string, FaceNumbers> Feelings` | The feelings by their names. Each needs only the numbers that differ from the usual face. Games can use the same name to look up a separate voice adjustment. |
| `required IReadOnlyDictionary<string, PersonFaces> People` | What is different for somebody, by their names. |

## PersonFaces

[Source](../../src/Shvlchck.Figures/Files/FacesFile.cs) · [AI guide](../man/AI-Guide.md#what-a-figure-needs)

Create an override as a value in `FacesFile.People`. A person’s usual adjustments apply first. The common feeling then overrides them, and the person’s overrides for that feeling apply last. The common feelings list defines the available names.

| Property | Meaning |
| --- | --- |
| `FaceNumbers? Usual` | The numbers of their usual face that differ from that of everybody. |
| `IReadOnlyDictionary<string, FaceNumbers>? Feelings` | The feelings that they show in another way. Only the numbers count that are here. |

## FaceNumbers

[Source](../../src/Shvlchck.Figures/Files/FacesFile.cs) · [AI guide](../man/AI-Guide.md#what-a-figure-needs)

Create it for a common or individual entry. Each optional float defaults to null, so that field can inherit. If no layer supplies it, the effective defaults are 1 for lids, mouth width and attention, 4 seconds for breath duration, and 0 for the others.

| Property | Meaning |
| --- | --- |
| `float? Lids` | How open the eyes are. 0 is closed, 1 is as usual, and more is wide open. Range 0 to 1.2. |
| `float? EyeSmile` | How far the lower lids are up, as in a smile. Range 0 to 1. |
| `float? BrowTilt` | How the brows are tilted. Above 0 is worried, and below 0 is angry. Range −3 to 3. |
| `float? BrowLift` | How far the brows are up, in pixels. Range −6 to 6. |
| `float? MouthCurve` | The corners of the mouth, from -1 for down to 1 for up. Range −1 to 1. |
| `float? MouthWidth` | How wide the mouth is. 1 is as usual. Range 0.6 to 1.2. |
| `float? LeftArm` | The arm on the left side of the picture: -1 is a hand on the hip, 0 is hanging, and 1 is a hand in front of the chest. Range −1 to 1. |
| `float? RightArm` | Right arm in the picture, with the same scale as the left arm. Range −1 to 1. |
| `float? Ears` | Ears that can move, such as those of an animal, from -1 for laid back to 1 for up. Range −1 to 1. |
| `float? Chin` | How far the face is up, in pixels. Below 0 the chin is on the chest. Range −8 to 8. |
| `float? HeadTilt` | How far the head tilts toward whom they look at, in pixels at its top. Below 0 it tilts away. Range −10 to 10. |
| `float? HeadForward` | How far the head is in front of the shoulders, toward whom they look at, in pixels. Range −10 to 10. |
| `float? Lean` | How far they lean toward whom they look at, in pixels at the shoulders. Below 0 they lean away. Range −16 to 16. |
| `float? Shoulders` | How far the shoulders are up, in pixels. Range −8 to 8. |
| `float? Attention` | How much they turn to whom they look at. 1 is as usual, and with 0 they look straight ahead. Range 0 to 1.5. |
| `float? LookUp` | How far they look up, or down below 0. Range −1 to 1. |
| `float? BreathHeight` | How far a breath lifts the shoulders, in pixels. Range 0 to 8. |
| `float? BreathSeconds` | How long one breath takes, in seconds. Range 0.3 to 20. |

## FigureMovementFile

[Source](../../src/Shvlchck.Figures/Files/FigureMovementFile.cs) · [AI guide](../man/AI-Guide.md#what-a-figure-needs)

Read it with `GameData.Read` and `static DataFormat<FigureMovementFile> Format { get; }`. The [movement schema](../../schemas/figure-movement.schema.json) describes the fields. All seven groups are required.

*Not compiled.*

```csharp
FigureMovementFile movement = data.Read("movement.json", FigureMovementFile.Format);
```

| Property | Meaning |
| --- | --- |
| `required FigureDelays SecondsBehind` | How far everything is behind its goal, in seconds. |
| `required FigureTurning Turning` | How people turn to each other. |
| `required FigureWalking Walking` | How people come in, go away and make room. |
| `required FigureBlinking Blinking` | How people blink. |
| `required FigureWaiting Waiting` | What people do while nothing happens. |
| `required FigureSpeaking Speaking` | What people do while they speak. |
| `required FigureSwinging Swinging` | How hair and clothes swing. |

## FigureDelays

[Source](../../src/Shvlchck.Figures/Files/FigureMovementFile.cs) · [AI guide](../man/AI-Guide.md#what-a-figure-needs)

Create it for `FigureMovementFile.SecondsBehind`. All values are in seconds.

| Property | Meaning |
| --- | --- |
| `required float Eyes` | The eyes, when they look somewhere else. Range 0.01 to 5. |
| `required float Head` | The head, when it turns, tilts or nods. Range 0.01 to 5. |
| `required float Body` | The body, when it turns or leans. Range 0.01 to 5. |
| `required float Face` | Lids, brows and the corners of the mouth, when the feeling changes. Range 0.01 to 5. |
| `required float Arms` | The arms. Range 0.01 to 5. |
| `required float Ears` | The ears. Range 0.01 to 5. |
| `required float Walking` | Somebody who walks. Range 0.01 to 5. |
| `required float Light` | The light on somebody who begins or ends to speak. Range 0.01 to 5. |

## FigureTurning

[Source](../../src/Shvlchck.Figures/Files/FigureMovementFile.cs) · [AI guide](../man/AI-Guide.md#what-a-figure-needs)

Create it for `FigureMovementFile.Turning`.

| Property | Meaning |
| --- | --- |
| `required float Head` | How far the head turns to somebody. 1 is as far as it can. Range 0 to 1. |
| `required float Body` | How far the body turns with it. Range 0 to 1. |
| `required float BodyToMiddle` | How far the body turns to the middle of the stage, for somebody at its edge. Range 0 to 1. |
| `required float Eyes` | How far the eyes go to the side while the head is not there yet. Range 0 to 5. |
| `required float FullDistance` | The distance from which on somebody turns as far as they do for anybody, in the unit of the stage. To somebody nearer they turn less. Range 1 to 10000. |
| `required float FullHeight` | The difference in height for which the eyes look all the way up or down, in pixels. Range 1 to 1000. |

## FigureWalking

[Source](../../src/Shvlchck.Figures/Files/FigureMovementFile.cs) · [AI guide](../man/AI-Guide.md#what-a-figure-needs)

Create it for `FigureMovementFile.Walking`.

| Property | Meaning |
| --- | --- |
| `required float FullSpeed` | The speed from which on somebody turns all the way to where they walk, in pixels each second. Range 1 to 10000. |
| `required float StepHeight` | How far they sink between two steps, in pixels. Range 0 to 20. |
| `required float StepLength` | How far one step goes, in pixels. Range 1 to 1000. |
| `required float Lean` | How far they lean to where they walk, in pixels. Range 0 to 16. |
| `required float Nearness` | How near two people come to each other. With 1 each has all the room that they need, and with less they stand partly in front of each other. Range 0 to 2. |
| `required float Margin` | How far everybody stays away from the left and right edge, in the unit of the stage. Range 0 to 1000. |

## FigureBlinking

[Source](../../src/Shvlchck.Figures/Files/FigureMovementFile.cs) · [AI guide](../man/AI-Guide.md#what-a-figure-needs)

Create it for `FigureMovementFile.Blinking`.

| Property | Meaning |
| --- | --- |
| `required float LeastSecondsBetween` | The shortest time between two blinks, in seconds. Range 0.3 to 60. |
| `required float MostSecondsBetween` | The longest time between two blinks, in seconds. Range 0.3 to 60. |
| `required float SecondsToClose` | How long the eyes take to close, in seconds. Range 0.01 to 2. |
| `required float SecondsClosed` | How long they stay closed, in seconds. Range 0 to 2. |
| `required float SecondsToOpen` | How long they take to open, in seconds. Range 0.01 to 2. |
| `required float ChanceOfTwo` | How often a second blink follows at once. 0 is never, and 1 is always. Range 0 to 1. |

## FigureWaiting

[Source](../../src/Shvlchck.Figures/Files/FigureMovementFile.cs) · [AI guide](../man/AI-Guide.md#what-a-figure-needs)

Create it for `FigureMovementFile.Waiting`.

| Property | Meaning |
| --- | --- |
| `required float LeastSecondsBetweenShifts` | The shortest time until somebody shifts their weight, in seconds. Range 0.5 to 120. |
| `required float MostSecondsBetweenShifts` | The longest time until somebody shifts their weight, in seconds. Range 0.5 to 120. |
| `required float Shift` | How far the shoulders go to a side then, in pixels. Range 0 to 16. |
| `required float SecondsBehindShift` | How far they are behind then, in seconds. Range 0.01 to 5. |
| `required float LeastSecondsBetweenGlances` | The shortest time until the eyes wander, in seconds. Range 0.5 to 120. |
| `required float MostSecondsBetweenGlances` | The longest time until the eyes wander, in seconds. Range 0.5 to 120. |
| `required float SecondsOfGlance` | How long the eyes look somewhere else then, in seconds. Range 0.05 to 10. |

## FigureSpeaking

[Source](../../src/Shvlchck.Figures/Files/FigureMovementFile.cs) · [AI guide](../man/AI-Guide.md#what-a-figure-needs)

Create it for `FigureMovementFile.Speaking`.

| Property | Meaning |
| --- | --- |
| `required float Nod` | How far the head nods with the voice, in pixels. Range 0 to 8. |
| `required float MouthWidth` | How much the width of the mouth changes from sound to sound. Range 0 to 0.6. |
| `required float SecondsOfFeeling` | How long a feeling stays on a face after the line that it belongs to, in seconds. Range 0 to 60. |

## FigureSwinging

[Source](../../src/Shvlchck.Figures/Files/FigureMovementFile.cs) · [AI guide](../man/AI-Guide.md#what-a-figure-needs)

Create it for `FigureMovementFile.Swinging`.

| Property | Meaning |
| --- | --- |
| `required float SecondsPerSwing` | How long one swing takes, there and back, in seconds. Range 0.1 to 10. |
| `required float Friction` | How fast the swinging ends. With 1 nothing swings back, and with 0 it never ends. Range 0 to 1. |
| `required float FullSpeed` | The speed of the head that swings everything as far as it goes, in pixels each second. Range 1 to 10000. |
| `required float PixelsPerTurn` | How many pixels the hair goes to the side when the head turns from the front all the way to the side. Range 0 to 200. |

***

❰ [Back to the API reference](README.md)
