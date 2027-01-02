❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Figures</h1>

</div>

This library animates and draws large figures built from pixel-art parts. A group positions them on a stage, animates entrances and exits, and turns them toward speakers. It depends on [Shvlchck.Core](../../src/Shvlchck.Core/) and [Shvlchck.Graphics](../../src/Shvlchck.Graphics/). The [file and settings reference](Shvlchck.Figures.Files.md) covers the graphics, expressions and movement data.

| Type | What it does |
| --- | --- |
| [FigureGroup](#figuregroup) | Positions a cast and updates its movement and lighting. |
| [ShownFigure](#shownfigure) | Reports one visible or departing member of the group. |
| [FigureMember](#figuremember) | Describes a person or object the stage can show. |
| [FigureStage](#figurestage) | Sets the stage width, unit scale and listener lighting. |
| [FigurePlace](#figureplace) | Pairs a cast member with a place and optional look target or expression. |
| [FigureSpeech](#figurespeech) | Identifies a speaker and supplies mouth motion. |
| [FigureMovement](#figuremovement) | Updates poses and selects artwork for one figure. |
| [FigureGoal](#figuregoal) | Describes what one figure should do in a step. |
| [FigurePicture](#figurepicture) | Owns the artwork texture and draws a moving figure. |

## FigureGroup

[Source](../../src/Shvlchck.Figures/FigureGroup.cs) · [AI guide](../man/AI-Guide.md#a-person-with-two-feelings)

Construct `FigureGroup(IReadOnlyDictionary<string, FigureMember> members, FacesFile faces, FigureMovementFile movement, FigureStage stage, int stepsPerSecond)` with the full cast by name, expression and movement data, a stage and the game step rate. The group starts empty. Null references throw `ArgumentNullException`. A nonpositive stage width, scale or step rate throws `ArgumentOutOfRangeException`. Supply finite stage values.

| Member | Meaning |
| --- | --- |
| `IReadOnlyList<ShownFigure> Figures { get; }` | Live list in drawing order from back to front, including departing figures. |
| `bool IsCalm { get; set; }` | Enables reduced movement. Initially false. |
| `void Step(ReadOnlySpan<FigurePlace> people, in FigureSpeech speech = default)` | Updates the stage for one step. New people enter and absent people leave. Default speech means nobody speaks. |
| `void Jump(ReadOnlySpan<FigurePlace> people, in FigureSpeech speech = default)` | Rebuilds the stage at the given places without entrance or exit motion. Clears previous speaker history. Get fresh shown figures after this call. |
| `void RemoveAbsent(ReadOnlySpan<FigurePlace> people)` | Removes anyone whose name is absent immediately. |
| `ShownFigure? Find(string? name)` | Looks up a shown figure by exact name, including during departure. Returns null for a missing or null name. |
| `float FindPixel(ShownFigure figure, float viewWidth, float blend)` | Returns the interpolated horizontal offset from stage center, rounded to whole artwork pixels. Give a figure from this group, the visible width in artwork pixels and a blend from 0 to 1. Null figure throws `ArgumentNullException`. An unrecognized member name throws `ArgumentException`. |

Use cast names from the member dictionary in `Step` and `Jump`. An unknown placed member throws `ArgumentException`. A missing requested facial expression for a figure throws `ShvlchckException` with code `SHV16002`.

*Not compiled.*

```csharp
FigureMember member = new() { Figure = figure, Room = 200f };
FigureStage stage = new() { Width = 1280f };
FigureGroup group = new(new Dictionary<string, FigureMember> { ["smith"] = member }, faces, movement, stage, stepsPerSecond);
group.Jump([new FigurePlace("smith", 250f)]);
group.Step([new FigurePlace("smith", 300f)], new FigureSpeech("smith", "glad", MouthOpenness: 0.5f));
```

## ShownFigure

[Source](../../src/Shvlchck.Figures/ShownFigure.cs) · [AI guide](../man/AI-Guide.md#a-person-with-two-feelings)

Get this from `FigureGroup.Figures` or `Find`. It belongs to the current group roster and may be replaced by a jump or when a member leaves and comes back.

| Property | Meaning |
| --- | --- |
| `string Name { get; }` | Name in the cast. |
| `FigureMovement? Movement { get; }` | Pose and expression for a figure. Null for an object the game draws itself. |
| `BlendedValue Spot { get; }` | Settled stage location in stage units. For drawing a figure at its current stage position, use `FigureGroup.FindPixel`. |
| `BlendedValue Presence { get; }` | Interpolated presence, 0 for gone and 1 for fully present. |
| `BlendedValue Brightness { get; }` | Interpolated brightness. The speaker targets 1. |
| `float MouthOpenness { get; }` | Supplied mouth openness, normally from 0 to 1. |
| `string? Feeling { get; }` | Current expression name, or null. |
| `bool IsHeld { get; set; }` | Keeps this figure present even if absent from the requested roster. Defaults to false. |
| `bool IsLeaving { get; }` | Whether the member is absent from the requested roster and leaving. |
| `bool IsFromLeft { get; }` | Whether it enters or exits on the left. |

*Not compiled.*

```csharp
foreach (ShownFigure shown in group.Figures)
{
    float light = shown.Brightness.Get(frame.Blend);
    useLight(shown.Name, light);
}
```

## FigureMember

[Source](../../src/Shvlchck.Figures/FigureMember.cs) · [AI guide](../man/AI-Guide.md#a-person-with-two-feelings)

Initialize one for each named entry in the cast passed to `FigureGroup`.

| Property | Meaning |
| --- | --- |
| `FigureFile? Figure { get; init; }` | Artwork definition. Defaults to null for an object the game draws. |
| `float Room { get; init; }` | Horizontal space in stage units. Defaults to 0. |
| `int Depth { get; init; }` | Draw order. Larger values are in front. Defaults to 0. |
| `float EyesY { get; init; }` | Height others look at for an object without a figure, in artwork pixels above its lower edge. Defaults to 0. |

## FigureStage

[Source](../../src/Shvlchck.Figures/FigureMember.cs) · [AI guide](../man/AI-Guide.md#a-person-with-two-feelings)

Initialize these values when creating a group. All locations passed to the stage use the same horizontal unit.

| Property | Meaning |
| --- | --- |
| `required float Width { get; init; }` | Stage width, above 0, with no default. |
| `float UnitsPerPixel { get; init; }` | Stage units per artwork pixel, above 0. Defaults to 1. |
| `float BrightnessOfListeners { get; init; }` | Target brightness of other figures while someone speaks. Use 0 for black through 1 for full brightness. Defaults to 0.72. |

## FigurePlace

[Source](../../src/Shvlchck.Figures/FigureMember.cs) · [AI guide](../man/AI-Guide.md#a-person-with-two-feelings)

Construct `FigurePlace(string Name, float Place, string? LooksAt = null, string? Feeling = null)` for each member to show. The arguments become init-only properties and can be deconstructed in that order. `Name` is a cast member and `Place` its nominal center measured from the left edge in stage units. The group can shift members to make room. `LooksAt` names the look target or leaves it to speaker tracking. `Feeling` names an expression or allows the speech feeling to apply.

## FigureSpeech

[Source](../../src/Shvlchck.Figures/FigureSpeech.cs) · [AI guide](../man/AI-Guide.md#a-person-with-two-feelings)

Construct `FigureSpeech(string? Speaker, string? Feeling = null, float MouthOpenness = 0f)` for `Step` or `Jump`. Its init-only properties can be deconstructed in constructor order. Null speaker means nobody speaks. The optional expression is by name. Use mouth openness from 0 to 1, such as `SpeechPlayer.MouthOpenness`. The default value has no speaker, no expression and a closed mouth.

## FigureMovement

[Source](../../src/Shvlchck.Figures/FigureMovement.cs) · [AI guide](../man/AI-Guide.md#a-person-with-two-feelings)

Construct `FigureMovement(FigureFile figure, FacesFile faces, string person, FigureMovementFile movement, RandomNumbers random, int stepsPerSecond)` for an independent figure, or get one from `ShownFigure.Movement`. A name with no person-specific face entry uses the common faces. Use a separate seeded random stream for each independent figure so their blinking and movement can differ. Null references throw `ArgumentNullException`. A step rate below 1 throws `ArgumentOutOfRangeException`. Use checked figure and movement data. Both picture query methods throw `IndexOutOfRangeException` for an undefined `FigureValue`.

| Method | Meaning |
| --- | --- |
| `int GetPicture(FigureValue value)` | Current zero-based artwork choice for this value. Returns 0 when the figure does not define that value. |
| `int GetPictureCount(FigureValue value)` | Number of artwork choices, or 1 for a value the figure does not define. |
| `void Step(in FigureGoal goal, bool isAtOnce = false)` | Updates the pose by one game step, or applies the goal without smoothing if requested. Unknown expression names throw `ShvlchckException` with code `SHV16002`. |

*Not compiled.*

```csharp
FigureMovement pose = new(figure, faces, "smith", movement, random, stepsPerSecond);
pose.Step(new FigureGoal(Feeling: "glad", LookX: 0.5f));
int mouth = pose.GetPicture(FigureValue.MouthOpen);
```

## FigureGoal

[Source](../../src/Shvlchck.Figures/FigureGoal.cs) · [AI guide](../man/AI-Guide.md#a-person-with-two-feelings)

Construct a goal for `FigureMovement.Step`. Its arguments become init-only properties and can be deconstructed in constructor order. All are optional. The default describes a stationary figure.

| Parameter | Type, default and meaning |
| --- | --- |
| `Feeling` | `string? = null`. Expression by name. |
| `LookX` | `float = 0f`. Horizontal look from −1 left to 1 right. |
| `LookY` | `float = 0f`. Vertical look from −1 down to 1 up. |
| `ToMiddle` | `float = 0f`. Direction of stage center from −1 left to 1 right. |
| `WalkSpeed` | `float = 0f`. Signed speed in artwork pixels per second, positive to the right. |
| `MouthOpenness` | `float? = null`. Use 0 through 1 when speaking, null when silent. |
| `IsCalm` | `bool = false`. Reduces swaying, bobbing and swinging. |

## FigurePicture

[Source](../../src/Shvlchck.Figures/FigurePicture.cs) · [AI guide](../man/AI-Guide.md#a-person-with-two-feelings)

Construct `FigurePicture(FigureFile file, Image picture, GraphicsDevice graphics)` to upload game-supplied artwork while loading. It uses the given image. To read the named artwork from the game data, use `static FigurePicture Load(GameData data, string fileName, GraphicsDevice graphics)`. Both validate the artwork layout. Null inputs throw `ArgumentNullException`. Invalid figure layout throws `ShvlchckException` with code `SHV16001`. File and texture failures can throw their own errors.

| Method | Meaning |
| --- | --- |
| `void Draw(Frame frame, FigureMovement movement, Vector2 foot, float blend, Color tint, int layer = 0)` | Draws in world coordinates with one artwork pixel per world unit. `foot` is the midpoint of the lower edge. |
| `void DrawOnScreen(Frame frame, FigureMovement movement, Vector2 foot, float scale, float blend, Color tint, int layer = 0)` | Draws over the world. `foot` is in screen pixels from the top left and `scale` is screen pixels per artwork pixel. Nonpositive scale throws `ArgumentOutOfRangeException`. Supply finite scale. |
| `void Dispose()` | Frees the texture. Dispose when replacing or releasing these drawing resources. |

Draw with the current frame, a movement created for the same figure definition, and `blend` from 0 for the previous step to 1 for the current step. White tint leaves the image unchanged. `layer` orders drawing as for sprites. Null frame or movement throws `ArgumentNullException`.

*Not compiled.*

```csharp
FigurePicture picture = FigurePicture.Load(data, "figures/smith.json", graphics);
// In Draw.
picture.DrawOnScreen(frame, pose, foot, scale: 2f, frame.Blend, Color.White);
```

***

❰ [Back to the API reference](README.md)
