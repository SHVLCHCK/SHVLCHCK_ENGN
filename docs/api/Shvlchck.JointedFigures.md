❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.JointedFigures</h1>

</div>

Animates figures made of parts joined at moving joints. A game can locate a joint to draw something in a hand. It uses [Shvlchck.Core](Shvlchck.Core.md), [Shvlchck.Graphics](Shvlchck.Graphics.md).

| Type | What it does |
| --- | --- |
| [JointPlace](#jointplace) | Where a joint is, in the figure's own units: X points forward, Y up and Z to its right. |
| [JointedActor](#jointedactor) | One `JointedFigure` in a room, with everything that moves on it. |
| [JointedFigure](#jointedfigure) | A figure whose parts move at their joints, with everything that all copies of it share: its pictures and its movements. |
| [JointedMovementCheck](#jointedmovementcheck) | How far a movement takes a figure apart. |
| [JointedFigureFile](#jointedfigurefile) | A figure with joints: where they are, which picture hangs on which of them, and what the pictures look like from each side. |
| [JointedBuild](#jointedbuild) | Joints, the limbs between them, and the parts that hang on both. |
| [JointEntry](#jointentry) | A place around which something turns. |
| [JointHold](#jointhold) | A place on another joint. |
| [JointSwing](#jointswing) | How something that hangs swings. |
| [JointedLimb](#jointedlimb) | Two bones between a joint and the end of an arm or a leg. |
| [JointedPart](#jointedpart) | One picture that hangs on a joint or on a bone. |
| [LimbBone](#limbbone) | The bones of a limb. |
| [JointedPartPicture](#jointedpartpicture) | What one part looks like from several sides. |
| [JointedPartSide](#jointedpartside) | A part from one side. |
| [JointedMovement](#jointedmovement) | One movement of a figure, ready to be played by a `JointedPlayer`. |
| [JointedMoment](#jointedmoment) | A moment with a name, such as the one in which a blade hits. |
| [JointedMovementsFile](#jointedmovementsfile) | How a figure moves. |
| [JointedMovementEntry](#jointedmovemententry) | One movement. |
| [JointedMovementPose](#jointedmovementpose) | Where joints are at one moment. |
| [JointPoseEntry](#jointposeentry) | What a pose does with a joint. |
| [JointedPictures](#jointedpictures) | Helps a program that draws the pictures of a `JointedFigureFile`. |
| [JointedPlayer](#jointedplayer) | Plays the movements of one figure. |
| [ViewDirections](#viewdirections) | From where something is seen. |

## JointPlace

[Source](../../src/Shvlchck.JointedFigures/JointPlace.cs) · [AI guide](../man/AI-Guide.md#somebody-with-joints)

`readonly record struct JointPlace(Vector3 Place, Quaternion Turn)`

Where a joint is, in the figure's own units: X points forward, Y up and Z to its right. `Place` — Its place. The figure stands at 0, 0, 0. `Turn` — How it is turned.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## JointedActor

[Source](../../src/Shvlchck.JointedFigures/JointedActor.cs) · [AI guide](../man/AI-Guide.md#somebody-with-joints)

`sealed class JointedActor`

One `JointedFigure` in a room, with everything that moves on it. It follows the rules of the game and never decides anything. Call `Step` in each step of the game, and `Draw` in each picture.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `JointedActor(JointedFigure figure, string movement, Vector3 feet, Vector2 heading, float height, float startsAt = 0f)` | Puts a figure somewhere. `figure` — What it looks like. `movement` — The movement with which it begins. `feet` — Where it stands in the world. `heading` — Where it looks on the ground, as X and Z. `height` — How high it is, in units of the world. `startsAt` — The part of the movement that is skipped, so that many figures do not breathe at the same time. `ArgumentException` — Thrown when the figure has no such movement. `ArgumentNullException` if `figure` is null. `ArgumentOutOfRangeException` if `height` is zero or negative. |
| `void Restart(string movement, Vector3 feet, Vector2 heading, float startsAt = 0f)` | Lets the figure be somebody else, who stands somewhere else. `movement` — The movement with which it begins. `feet` — Where it stands in the world. `heading` — Where it looks on the ground, as X and Z. `startsAt` — The part of the movement that is skipped. `ArgumentException` — Thrown when the figure has no such movement. |
| `JointedPlayer Player { get; }` | Gets what the figure does, for choosing its movements. |
| `HashSet<string> Chosen { get; } = []` | Gets what the figure holds and wears now, for the parts that are only drawn with it. |
| `Color Tint { get; set; } = Color.White` | Gets or sets the color by which the whole figure is multiplied, such as gray for one that nobody should look at now. |
| `void Step(Vector3 feet, Vector2 heading, float stepSeconds)` | Plays one step. `feet` — Where the figure stands now, in the world. `heading` — Where it looks on the ground, as X and Z. `stepSeconds` — How long the step is. |
| `Vector3 FindJoint(string joint, Camera camera)` | Finds where a joint is seen in the world after the last step, such as the blade that strikes sparks. `joint` — Its name. `camera` — The camera. `ArgumentException` — Thrown when the figure has no such joint. **Returns** The place in the world. `ArgumentNullException` if `camera` is null. |
| `void Draw(Frame frame, float blend, Vector3 feet, Camera camera)` | Draws the figure between the last two steps. The lamps of the frame light it. `frame` — The frame. `blend` — How far the drawn moment is between the last two steps, from 0 to 1. `feet` — Where it stands at that moment. `camera` — The camera of the frame. `ArgumentNullException` if `frame` is null. |
| `void CreateSprites(float blend, Vector3 feet, Camera camera, ScreenSize screen, List<Sprite> sprites)` | Makes the sprites of the figure between the last two steps, for a game that does more with them than `Draw`, such as an effect that changes the figure or a glowing line around it. `blend` — How far the drawn moment is between them, from 0 to 1. `feet` — Where it stands at that moment. `camera` — The camera of the frame. `screen` — The size of the picture. `sprites` — Gets the sprites in the order in which they are drawn. The first half are the dark shapes, which make the line around the whole figure. `ArgumentNullException` if `camera` is null. `ArgumentNullException` if `sprites` is null. |

Given `JointedActor actor, Vector3 feet, Vector2 heading, float stepSeconds`.

```csharp
actor.Step(feet, heading, stepSeconds);
```

## JointedFigure

[Source](../../src/Shvlchck.JointedFigures/JointedFigure.cs) · [AI guide](../man/AI-Guide.md#somebody-with-joints)

`sealed class JointedFigure`

A figure whose parts move at their joints, with everything that all copies of it share: its pictures and its movements. Each copy in a room is a `JointedActor`.

Load it with `JointedFigure.Load`.

| Member | What it does |
| --- | --- |
| `JointedFigure(JointedFigureFile file, JointedMovementsFile movements, SpriteSheet? sheet = null)` | Creates a figure that code made, such as one in a program that draws figures. Games load theirs from files. `file` — The figure. `movements` — Its movements. `sheet` — Its picture with 1 pixel for each unit, or null when it is never drawn. `ShvlchckException` — Thrown when something does not fit together. |
| `IReadOnlyDictionary<string, JointedMovement> Movements { get; }` | Gets its movements, by name. |
| `IReadOnlyList<string> JointNames { get; }` | Gets the names of its joints, in the order of the file. |
| `IReadOnlyList<string> Groups { get; }` | Gets the names of its groups of joints, such as `legs`. Joints without a group are in the one with an empty name. |
| `float Height { get; }` | Gets how high the standing figure is, in its own units. |
| `static JointedFigure Load(GameData data, string fileName, string movementsFileName, GraphicsDevice graphics)` | Loads a figure and its picture. `data` — The game's data. `fileName` — Its file, such as `figures/robot.json`. `movementsFileName` — The file with its movements. `graphics` — The graphics card, which keeps the picture. `ShvlchckException` — Thrown when a file is missing or has a mistake. The message names the file, the line and the column. **Returns** The figure. `ArgumentNullException` if `graphics` is null. |
| `static JointedFigure Load(GameData data, string fileName, string movementsFileName)` | Loads a figure without its picture. It moves, but cannot be drawn, such as in a test. `data` — The game's data. `fileName` — Its file, such as `figures/robot.json`. `movementsFileName` — The file with its movements. `ShvlchckException` — Thrown when a file is missing or has a mistake. The message names the file, the line and the column. **Returns** The figure. |
| `JointPlace FindJoint(string movement, float moment, string joint)` | Finds where a joint is at a moment of a movement, such as to check that a hand is on a handle. `movement` — The name of the movement. `moment` — The part of it that is over, from 0 to 1. `joint` — The name of the joint. `ArgumentException` — Thrown when there is no such movement or joint. **Returns** Its place, in the figure's own units. Nothing swings there. |
| `JointedMovementCheck CheckMovement(string movement)` | Goes through a movement and finds out how far it takes the figure apart. A test can use it, because a wrong number in a file is easy to make and often only seen for a moment. `movement` — The name of the movement. `ArgumentException` — Thrown when there is no such movement. **Returns** What it found. |

Given `GameData data, string fileName, string movementsFileName`.

```csharp
var figure = JointedFigure.Load(data, fileName, movementsFileName);
```

## JointedMovementCheck

[Source](../../src/Shvlchck.JointedFigures/JointedFigure.cs) · [AI guide](../man/AI-Guide.md#somebody-with-joints)

`readonly record struct JointedMovementCheck(float FarthestPlace, float LongestBone)`

How far a movement takes a figure apart. `JointedFigure.CheckMovement` finds it. `FarthestPlace` — How far something is away from where the figure stands, as a part of its height. `LongestBone` — How many times as long as in the file a bone becomes, because a hand or a foot is too far away. Up to 1.3 times, its picture gets longer too. A little more is hidden by a hand or a foot, and much more leaves a gap.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## JointedFigureFile

[Source](../../src/Shvlchck.JointedFigures/JointedFigureFile.cs) · [AI guide](../man/AI-Guide.md#somebody-with-joints)

`sealed record JointedFigureFile`

A figure with joints: where they are, which picture hangs on which of them, and what the pictures look like from each side. A program that draws the pictures writes this file, with the help of `JointedPictures`. All places are lists of three numbers in units of the figure: forward, up, and to its right. The ground is at height 0.

Create it with `new JointedFigureFile { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `static DataFormat<JointedFigureFile> Format { get; }` | Gets the format. Read the file with `JointedFigure.Load(GameData, string, string)`, which finds more mistakes. Format version 1. |
| `required string Picture { get; init; }` | Gets the picture that has all parts from all sides. |
| `required float PixelsPerUnit { get; init; }` | Gets how many pixels of the picture are as long as 1 in the file. In a data file, minimum `0.1`, maximum `20`. |
| `int? DarkShapesSmaller { get; init; }` | Gets how many times smaller the dark shapes are drawn than the parts, or null for the same size. In a data file, minimum `1`, maximum `4`. |
| `required float Height { get; init; }` | Gets how high the standing figure is. In a data file, minimum `0.1`, maximum `10000`. |
| `required float DegreesFromAbove { get; init; }` | Gets how far from above the pictures are drawn, in degrees. In a data file, minimum `0`, maximum `60`. |
| `required JointedBuild Build { get; init; }` | Gets how the figure is put together. |
| `required IReadOnlyDictionary<string, JointedPartPicture> Pictures { get; init; }` | Gets the pictures of the parts, by name. |

## JointedBuild

[Source](../../src/Shvlchck.JointedFigures/JointedFigureFile.cs) · [AI guide](../man/AI-Guide.md#somebody-with-joints)

`sealed record JointedBuild`

Joints, the limbs between them, and the parts that hang on both.

Create it with `new JointedBuild { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required IReadOnlyDictionary<string, JointEntry> Joints { get; init; }` | Gets the joints, by name. |
| `IReadOnlyDictionary<string, JointedLimb>? Limbs { get; init; }` | Gets the arms and legs, by name, or null for none. |
| `required IReadOnlyList<JointedPart> Parts { get; init; }` | Gets the parts that are drawn. |

## JointEntry

[Source](../../src/Shvlchck.JointedFigures/JointedFigureFile.cs) · [AI guide](../man/AI-Guide.md#somebody-with-joints)

`sealed record JointEntry`

A place around which something turns.

Create it with `new JointEntry { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required IReadOnlyList<float> At { get; init; }` | Gets where the joint is while the figure stands: forward, up and to its right. |
| `string? On { get; init; }` | Gets the joint that carries it along, or null when it stays on the ground. Left out, it stays on the ground, such as a foot. |
| `string? Group { get; init; }` | Gets the name of its group, or null. |
| `JointHold? Holds { get; init; }` | Gets something else that it can hold on to, or null. |
| `JointSwing? Swings { get; init; }` | Gets how it swings by itself, or null. |

## JointHold

[Source](../../src/Shvlchck.JointedFigures/JointedFigureFile.cs) · [AI guide](../man/AI-Guide.md#somebody-with-joints)

`sealed record JointHold`

A place on another joint.

Create it with `new JointHold { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string On { get; init; }` | Gets the joint to hold on to. |
| `required IReadOnlyList<float> At { get; init; }` | Gets the place on it, while the figure stands. |

## JointSwing

[Source](../../src/Shvlchck.JointedFigures/JointedFigureFile.cs) · [AI guide](../man/AI-Guide.md#somebody-with-joints)

`sealed record JointSwing`

How something that hangs swings.

Create it with `new JointSwing { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required IReadOnlyList<float> End { get; init; }` | Gets where the loose end is while the figure stands. |
| `required float SwingsPerSecond { get; init; }` | Gets how often it would swing back and forth in one second. In a data file, minimum `0.1`, maximum `30`. |
| `required float Calm { get; init; }` | Gets how quickly it calms down. In a data file, minimum `0`, maximum `4`. |
| `required float MostDegrees { get; init; }` | Gets how far it turns at most, in degrees. In a data file, minimum `0`, maximum `170`. |

## JointedLimb

[Source](../../src/Shvlchck.JointedFigures/JointedFigureFile.cs) · [AI guide](../man/AI-Guide.md#somebody-with-joints)

`sealed record JointedLimb`

Two bones between a joint and the end of an arm or a leg.

Create it with `new JointedLimb { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string On { get; init; }` | Gets the joint that carries the upper end. |
| `required IReadOnlyList<IReadOnlyList<float>> Points { get; init; }` | Gets the upper end, the knee or elbow, and the lower end, while the figure stands. |
| `required string To { get; init; }` | Gets the joint at the lower end. |

## JointedPart

[Source](../../src/Shvlchck.JointedFigures/JointedFigureFile.cs) · [AI guide](../man/AI-Guide.md#somebody-with-joints)

`sealed record JointedPart`

One picture that hangs on a joint or on a bone.

Create it with `new JointedPart { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Picture { get; init; }` | Gets the name of its picture. |
| `string? On { get; init; }` | Gets the joint on which it hangs, or null when it follows a bone. |
| `string? Limb { get; init; }` | Gets the limb whose bone it follows, or null. |
| `LimbBone? Bone { get; init; }` | Gets which bone of the limb it follows, or null. |
| `IReadOnlyList<float>? Turned { get; init; }` | Gets how it is turned on the joint, in degrees, or null. |
| `bool? IsMirrored { get; init; }` | Gets whether it is the mirrored picture. Null means no. |
| `string? OnlyWith { get; init; }` | Gets what must be chosen for it to be drawn, or null when it always is. |
| `float? Nearer { get; init; }` | Gets how much nearer to the viewer it counts than it is, or null for nothing. |

## LimbBone

[Source](../../src/Shvlchck.JointedFigures/JointedFigureFile.cs) · [AI guide](../man/AI-Guide.md#somebody-with-joints)

`enum LimbBone`

The bones of a limb.

Use `LimbBone.Upper` or another value below.

| Value | What it does |
| --- | --- |
| `Upper = 0` | The bone from the upper end to the knee or elbow. |
| `Lower = 1` | The bone from the knee or elbow to the lower end. |

## JointedPartPicture

[Source](../../src/Shvlchck.JointedFigures/JointedFigureFile.cs) · [AI guide](../man/AI-Guide.md#somebody-with-joints)

`sealed record JointedPartPicture`

What one part looks like from several sides.

Create it with `new JointedPartPicture { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required IReadOnlyList<float> Middle { get; init; }` | Gets its middle, seen from where it hangs. |
| `bool? IsUneven { get; init; }` | Gets whether its right side looks different from its left one. Null means no. |
| `required IReadOnlyList<JointedPartSide> Sides { get; init; }` | Gets its sides. |

## JointedPartSide

[Source](../../src/Shvlchck.JointedFigures/JointedFigureFile.cs) · [AI guide](../man/AI-Guide.md#somebody-with-joints)

`sealed record JointedPartSide`

A part from one side.

Create it with `new JointedPartSide { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required IReadOnlyList<float> From { get; init; }` | Gets from where it is seen, in degrees: around it, and how far from above. |
| `required IReadOnlyList<float> Inside { get; init; }` | Gets where it is in the picture, and the place on which it hangs. In a data file, minimum `-Image.LargestSize`, maximum `Image.LargestSize`. |
| `required IReadOnlyList<float> Line { get; init; }` | Gets the same for its dark shape. In a data file, minimum `-Image.LargestSize`, maximum `Image.LargestSize`. |

## JointedMovement

[Source](../../src/Shvlchck.JointedFigures/JointedMovement.cs) · [AI guide](../man/AI-Guide.md#somebody-with-joints)

`sealed class JointedMovement`

One movement of a figure, ready to be played by a `JointedPlayer`.

Get it from `JointedFigure.Movements`.

| Member | What it does |
| --- | --- |
| `string Name { get; }` | Gets its name. |
| `float? Seconds { get; }` | Gets how many seconds it takes once, or null when it is as fast as the figure. |
| `float? RoundLength { get; }` | Gets how far the figure goes in one round, in its own units, or null when it takes a fixed time. |
| `bool Repeats { get; }` | Gets whether it begins again when it ends. |
| `float FlowSeconds { get; }` | Gets how many seconds the figure needs to flow into it. |
| `IReadOnlyList<JointedMoment> Moments { get; }` | Gets its moments with names, in the order of the file. |
| `float FindMoment<T>(IReadOnlyList<T> parts, Func<T, string> getName, int partIndex, float partProgress)` | Finds how much of the movement is over, when something with several parts decides that, such as a move of a fight. The movement names the moment in which each part begins. So a blade is down in the step in which the blow counts, whatever the times of the parts are. The first part begins with the movement and needs no moment. The second part with the same name begins at a moment with `-2` behind the name, such as `strike-2`. `T` — The kind of the parts, such as `MovePart`. `parts` — The parts, in order. `getName` — Gives the name of a part, such as `static part => part.KindName`. `partIndex` — Which part goes on, counted from 0. `partProgress` — How much of that part is over, from 0 to 1. `ArgumentException` — Thrown when the movement does not name the moment in which a part begins. **Returns** A number from 0 to 1, for `JointedPlayer.LeadOver`. `ArgumentNullException` if `parts` is null. `ArgumentNullException` if `getName` is null. |

## JointedMoment

[Source](../../src/Shvlchck.JointedFigures/JointedMovement.cs) · [AI guide](../man/AI-Guide.md#somebody-with-joints)

`readonly record struct JointedMoment(string Name, float At)`

A moment with a name, such as the one in which a blade hits. `Name` — The name. `At` — The part of the movement that is over then, from 0 to 1.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## JointedMovementsFile

[Source](../../src/Shvlchck.JointedFigures/JointedMovementsFile.cs) · [AI guide](../man/AI-Guide.md#somebody-with-joints)

`sealed record JointedMovementsFile`

How a figure moves. A person writes this file.

Create it with `new JointedMovementsFile { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `static DataFormat<JointedMovementsFile> Format { get; }` | Gets the format. Read the file with `JointedFigure.Load(GameData, string, string)`, which finds more mistakes. Format version 1. |
| `required IReadOnlyDictionary<string, JointedMovementEntry> Movements { get; init; }` | Gets the movements, by name. |

## JointedMovementEntry

[Source](../../src/Shvlchck.JointedFigures/JointedMovementsFile.cs) · [AI guide](../man/AI-Guide.md#somebody-with-joints)

`sealed record JointedMovementEntry`

One movement.

Create it with `new JointedMovementEntry { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `float? Seconds { get; init; }` | Gets how many seconds it takes once, or null when it has a length. In a data file, minimum `0.02`, maximum `600`. |
| `float? RoundLength { get; init; }` | Gets how far the figure goes in one round, or null when it has a time. In a data file, minimum `0.1`, maximum `100000`. |
| `bool? Repeats { get; init; }` | Gets whether it begins again when it ends. Null means no. |
| `required float FlowSeconds { get; init; }` | Gets how many seconds the figure needs to flow into it. In a data file, minimum `0`, maximum `5`. |
| `IReadOnlyList<string>? LeftFollows { get; init; }` | Gets the joints whose partner on the left side does the same half a round later, or null for none. |
| `IReadOnlyDictionary<string, float>? Moments { get; init; }` | Gets the moments with names, from 0 to 1, or null for none. In a data file, minimum `0`, maximum `1`. |
| `required IReadOnlyList<JointedMovementPose> Poses { get; init; }` | Gets the poses, in order. |

## JointedMovementPose

[Source](../../src/Shvlchck.JointedFigures/JointedMovementsFile.cs) · [AI guide](../man/AI-Guide.md#somebody-with-joints)

`sealed record JointedMovementPose`

Where joints are at one moment.

Create it with `new JointedMovementPose { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float At { get; init; }` | Gets the moment, from 0 to 1. In a data file, minimum `0`, maximum `1`. |
| `required IReadOnlyDictionary<string, JointPoseEntry> Joints { get; init; }` | Gets what the joints do then, by name. |

## JointPoseEntry

[Source](../../src/Shvlchck.JointedFigures/JointedMovementsFile.cs) · [AI guide](../man/AI-Guide.md#somebody-with-joints)

`sealed record JointPoseEntry`

What a pose does with a joint. What it leaves out goes on from the pose before to the next one.

Use `new JointPoseEntry()`.

| Member | What it does |
| --- | --- |
| `IReadOnlyList<float>? Move { get; init; }` | Gets how far the joint is from its place while standing, or null when the pose does not care. |
| `IReadOnlyList<float>? Turn { get; init; }` | Gets how it is turned, in degrees, or null. |
| `float? Hold { get; init; }` | Gets how firmly it holds on to what it can hold, or null. In a data file, minimum `0`, maximum `1`. |
| `float? High { get; init; }` | Gets how many times as high everything on it is, or null. In a data file, minimum `0.1`, maximum `5`. |
| `float? Bend { get; init; }` | Gets how far its elbow or knee goes around, in degrees, or null. |

## JointedPictures

[Source](../../src/Shvlchck.JointedFigures/JointedPictures.cs) · [AI guide](../man/AI-Guide.md#somebody-with-joints)

`static class JointedPictures`

Helps a program that draws the pictures of a `JointedFigureFile`. It says where each picture hangs on the standing figure, and from where a side is seen. The game then chooses among the sides with the same numbers, so that the drawn parts fit together.

Call the methods on `JointedPictures` directly.

| Member | What it does |
| --- | --- |
| `static JointPlace FindHangingPlace(JointedBuild build, string picture, string fileName)` | Finds the joint or the bone on which a picture hangs while the figure stands. The picture is drawn as seen from there. `build` — How the figure is put together. `picture` — The name of the picture. The first part that shows it without mirroring it counts. `fileName` — The file of the figure, for messages. `ShvlchckException` — Thrown when no part shows the picture, or when the build has a mistake. **Returns** The place and the turn, in units of the figure. For a part that is turned on its joint, which is drawn by itself, this is 0, 0, 0 without a turn. `ArgumentNullException` if `build` is null. |
| `static ViewDirections GetDirections(float around, float above)` | Gives the directions of a picture that is drawn from a side, seen from where it hangs. `around` — Around the part, in degrees: 0 is its front, and 90 its right side. `above` — How far from above, in degrees. **Returns** The directions. |

## JointedPlayer

[Source](../../src/Shvlchck.JointedFigures/JointedPlayer.cs) · [AI guide](../man/AI-Guide.md#somebody-with-joints)

`sealed class JointedPlayer`

Plays the movements of one figure. A movement can change at any moment: the figure flows into the new one from wherever it is. A second movement, such as a blow, can go on over the first one, and leaves out the joints that are busy. Each `JointedActor` has one, and moves it on with every step.

Get it from `JointedActor.Player`.

| Member | What it does |
| --- | --- |
| `string Playing { get; }` | Gets the name of the movement below, such as running. |
| `string? PlayingOver { get; }` | Gets the name of the movement that goes on over it, such as a blow, or null. |
| `float Moment { get; }` | Gets the part of the movement below that is over, from 0 to 1. |
| `void Restart(string first, float startsAt = 0f)` | Forgets everything and begins anew, such as when the figure becomes somebody else. It does not flow there. `first` — The name of the movement with which it begins. `startsAt` — The part of it that is skipped, from 0 to 1. `ArgumentException` — Thrown when the figure has no such movement. |
| `void Play(string name, float startsAt = 0f)` | Begins a movement, unless it goes on already. `name` — Its name. `startsAt` — The part of it that is skipped, from 0 to 1. `ArgumentException` — Thrown when the figure has no such movement. |
| `void PlayOver(string name)` | Begins a movement over the other one. The same one begins again. `name` — Its name. `ArgumentException` — Thrown when the figure has no such movement. |
| `void LeadOver(string name, float at)` | Plays a movement over the other one, and says how far it is, so that it always fits the rules, also when they change their tempo. Call it before each step. It ends with the first step without it. `name` — Its name. `at` — The part of it that is over, from 0 to 1. When it is less than before, the movement begins again. `ArgumentException` — Thrown when the figure has no such movement. |
| `void UseOverFor(string group, float share)` | Says how much of the movement on top counts for a group of joints, such as none for legs that run. It changes softly. `group` — The name of the group. `share` — From 0 for none to 1 for all. `ArgumentException` — Thrown when the figure has no such group. |
| `bool HasReached(string momentName)` | Says whether a movement came to a moment with this name in the last step, such as for the sound of a foot. `momentName` — The name of the moment. **Returns** `true` when it did. |

Given `JointedActor actor, string movement`.

```csharp
actor.Player.Play(movement);
```

## ViewDirections

[Source](../../src/Shvlchck.JointedFigures/PartViews.cs) · [AI guide](../man/AI-Guide.md#somebody-with-joints)

`readonly record struct ViewDirections(Vector3 Toward, Vector3 Right, Vector3 Up)`

From where something is seen. All three have a length of 1. `Toward` — The way to the viewer. `Right` — The way to the right on the picture. `Up` — The way up on the picture.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

***

❰ [Back to the API reference](README.md)
