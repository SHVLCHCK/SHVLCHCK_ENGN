❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Effects.Parts</h1>

</div>

These types describe the pieces that an effect can play. File limits in the tables apply to serialized data. It uses [Shvlchck.Core](Shvlchck.Core.md), [Shvlchck.Graphics](Shvlchck.Graphics.md) and [Shvlchck.Particles](Shvlchck.Particles.md).

Effects reference pages: [playback](Shvlchck.Effects.md), [files and styles](Shvlchck.Effects.Files.md).

| Type | What it does |
| --- | --- |
| [EffectPart](#effectpart) | One part of an effect, such as its smoke. |
| [FlyingPart](#flyingpart) | Many things that fly, fall or float: `ParticlesPart`, `PuffsPart` or `PiecesPart`. |
| [ParticlesPart](#particlespart) | Many small flat pictures, such as sparks, dust or leaves. |
| [LampPart](#lamppart) | A light on everything around the effect. |
| [FeelPart](#feelpart) | Requests shake, flashes, a freeze, zoom, black and white or vibration. |
| [SoundPart](#soundpart) | A sound from a file of the game. |
| [BendPart](#bendpart) | A place where the picture behind the effect bends, such as in hot air or at the ring of a blast. |
| [BendForm](#bendform) | How a part bends the picture behind it. |
| [ParticlePicture](#particlepicture) | What a particle looks like. |
| [PartImportance](#partimportance) | What is left out first when very many effects run at once. |
| [PuffsPart](#puffspart) | Soft clouds that roll: smoke, steam, dust and fire. |
| [PiecesPart](#piecespart) | Small solid things that fly and turn: in 3D with depth, and in 2D and in pixel art as painted pictures. |
| [RibbonPart](#ribbonpart) | A band behind something that moves: behind the whole effect, or behind each thing of another part. |
| [ShapePart](#shapepart) | One painted pattern that shines, such as the flash or the ring of a blast. |
| [PieceForm](#pieceform) | What a piece is. |
| [ShapeForm](#shapeform) | The pattern of a `ShapePart`. |
| [BeamForm](#beamform) | What way a `BeamPart` takes. |
| [BeamPart](#beampart) | A line from the place of the effect to another one, such as a beam or lightning. |
| [EffectMaterial](#effectmaterial) | What a thing is made of that breaks. |
| [LookForm](#lookform) | What a `LookPart` changes. |
| [LookPart](#lookpart) | Something that changes a figure or a thing itself. |
| [MarkForm](#markform) | The pattern of a `MarkPart`. |
| [MarkPart](#markpart) | Something that stays on the ground or a wall when the rest of the effect is over, such as burned ground. |
| [WordPart](#wordpart) | A number or a short word that pops up, flies and fades. |

## EffectPart

[Source](../../src/Shvlchck.Effects/Files/EffectPart.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

One part of an effect, such as its smoke. Lengths are in units of the world.

| Member | Behavior |
| --- | --- |
| `required string Id { get; init; }` | Gets the name by which controls and other parts find it. |
| `Amount? Start { get; init; }` | Gets when it starts, in seconds, or null for at once. File limits: minimum 0, maximum 600. |
| `string? StartWith { get; init; }` | Gets the part with whose beginning its time starts, or null. |
| `string? StartAfter { get; init; }` | Gets the part with whose end its time starts, or null. |
| `float? Right { get; init; }` | Gets how far to the right of the effect's place it is, or null for not at all. File limits: minimum -1000, maximum 1000. |
| `float? Up { get; init; }` | Gets how far above the effect's place it is, or null for not at all. File limits: minimum -1000, maximum 1000. |
| `PartImportance? Importance { get; init; }` | Gets how important it is when very many effects run at once, or null for the usual importance of its kind. |
| `bool? AtEnd { get; init; }` | Gets whether it is at the other end of the beam, or null for no. |
| `bool? OnHit { get; init; }` | Gets whether it begins each time the game says that something hit the effect, or null for no. |
| `bool? IsOff { get; init; }` | Gets whether it is switched off, or null for no. |

## FlyingPart

[Source](../../src/Shvlchck.Effects/Files/EffectPart.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

Many things that fly, fall or float: `ParticlesPart`, `PuffsPart` or `PiecesPart`. Each of them chooses its own number from a range. A curve goes on while one of them gets older.

It also has the members of [EffectPart](#effectpart).

| Member | Behavior |
| --- | --- |
| `required string Color { get; init; }` | Gets the name of the color. |
| `string? OtherColor { get; init; }` | Gets the name of the color of about every second one, or null. |
| `string? EndColor { get; init; }` | Gets the name of the color to which all of them change, or null. |
| `Amount? Count { get; init; }` | Gets how many begin, or null for a stream. File limits: minimum 0, maximum 1000. |
| `Amount? PerSecond { get; init; }` | Gets how many begin in each second, or null when they are counted. File limits: minimum 0, maximum 2000. |
| `float? Seconds { get; init; }` | Gets for how long new ones begin, in seconds, or null. File limits: minimum 0.01, maximum 600. |
| `required Amount Life { get; init; }` | Gets how long each one is there, in seconds. File limits: minimum 0.05, maximum 60. |
| `required Amount Size { get; init; }` | Gets how wide and high each one is. File limits: minimum 0, maximum 1000. |
| `Amount? Opacity { get; init; }` | Gets how solid each one is, or null for fully. File limits: minimum 0, maximum 1. |
| `Amount? Spread { get; init; }` | Gets how far to each side they begin, or null for all at one place. File limits: minimum 0, maximum 1000. |
| `Amount? SpreadUp { get; init; }` | Gets how far up they begin, or null for all at one height. File limits: minimum -1000, maximum 1000. |
| `Amount? SidewaysSpeed { get; init; }` | Gets how fast they fly apart along the ground, or null for not at all. File limits: minimum 0, maximum 1000. |
| `Amount? UpwardSpeed { get; init; }` | Gets how fast they fly up, or null for not at all. File limits: minimum -1000, maximum 1000. |
| `Amount? OutwardSpeed { get; init; }` | Gets how fast they fly apart in every direction, or null for not at all. File limits: minimum 0, maximum 1000. |
| `Amount? ForwardSpeed { get; init; }` | Gets how fast they fly in the direction of the effect, or null for not at all. File limits: minimum -1000, maximum 1000. |
| `Amount? Gravity { get; init; }` | Gets how much faster they fall each second, or null for not at all. File limits: minimum 0, maximum 1000. |
| `Amount? Rising { get; init; }` | Gets how fast they rise all the time, or null for not at all. File limits: minimum -1000, maximum 1000. |
| `Amount? Wind { get; init; }` | Gets how fast they are blown to the right all the time, or null for not at all. File limits: minimum -1000, maximum 1000. |
| `Amount? FollowsWind { get; init; }` | Gets how much of the wind of the game takes them along, or null for nothing. File limits: minimum 0, maximum 2. |
| `Amount? Slowing { get; init; }` | Gets which part of their speed they lose each second, or null for none. File limits: minimum 0, maximum 100. |
| `Amount? BendDegrees { get; init; }` | Gets how far their way bends each second, in degrees, or null for straight ways. File limits: minimum -3600, maximum 3600. |
| `Amount? CircleDegrees { get; init; }` | Gets how far they circle around the effect's place each second, in degrees, or null for not at all. File limits: minimum -3600, maximum 3600. |
| `Amount? Pull { get; init; }` | Gets how strongly they are pulled to the effect's place, or null for not at all. File limits: minimum -1000, maximum 1000. |
| `Amount? TurnDegrees { get; init; }` | Gets how far they turn each second, in degrees, or null when they stand straight. File limits: minimum -3600, maximum 3600. |
| `float? GroundBelow { get; init; }` | Gets how far below the effect's place they land, or null when they fall on. File limits: minimum 0, maximum 1000. |
| `Amount? Bounce { get; init; }` | Gets how much of their speed they keep when they hit the ground, or null for nothing. File limits: minimum 0, maximum 1. |
| `IReadOnlyList<string>? BurstInto { get; init; }` | Gets the parts into which each of them bursts, or null. |
| `Amount? BurstAfter { get; init; }` | Gets after how many seconds each of them bursts, or null for when its time is over. File limits: minimum 0, maximum 60. |
| `bool? MovesAlong { get; init; }` | Gets whether they move along with the effect, or null for no. |
| `float? Shine { get; init; }` | Gets how bright they are by themselves, or null for not at all. File limits: minimum 0, maximum 100. |
| `float? Halo { get; init; }` | Gets how strong the soft light around each one is, or null for none. File limits: minimum 0, maximum 1. |
| `bool? IsLit { get; init; }` | Gets whether the light of a 3D world falls on them, or null for the usual of the kind. |
| `float? Hollow { get; init; }` | Gets how much of the middle stays empty, or null for none. File range is 0 to 1. |
| `Amount? CircleWidening { get; init; }` | Gets how fast their circle gets wider, or null for not at all. File range is -1000 to 1000. |
| `float? FliesToEnd { get; init; }` | Gets after which part of their time they set out to where the effect ends, or null when they never go there. File range is 0 to 0.9. |

## ParticlesPart

[Source](../../src/Shvlchck.Effects/Files/EffectPart.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

Many small flat pictures, such as sparks, dust or leaves.

It also has the members of [FlyingPart](#flyingpart).

Use a `new ParticlesPart { ... }` initializer in code and supply all required properties.

| Member | Behavior |
| --- | --- |
| `required ParticlePicture Picture { get; init; }` | Gets what each one looks like. |

## LampPart

[Source](../../src/Shvlchck.Effects/Files/EffectPart.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

A light on everything around the effect. A flat world needs `frame.UseEffects` for it, and a 3D world `frame.UseLight`.

It also has the members of [EffectPart](#effectpart).

Use a `new LampPart { ... }` initializer in code and supply all required properties.

| Member | Behavior |
| --- | --- |
| `required string Color { get; init; }` | Gets the name of the color. |
| `required Amount Strength { get; init; }` | Gets how much light there is in the middle. File limits: minimum 0, maximum 10. |
| `required Amount Reach { get; init; }` | Gets how far the light reaches. File limits: minimum 0.01, maximum 1000. |
| `float? Seconds { get; init; }` | Gets for how long it shines, in seconds, or null. File limits: minimum 0.01, maximum 600. |
| `float? HeightForWidth { get; init; }` | Gets how high the light is for its width, or null for a circle. File limits: minimum 0.1, maximum 10. |
| `float? Spot { get; init; }` | Gets how wide the bright spot is that shows the lamp itself, or null for a light without one. File limits: minimum 0, maximum 1000. |
| `float? Halo { get; init; }` | Gets how strong the soft light around the spot is, or null for none. File limits: minimum 0, maximum 1. |
| `float? Flicker { get; init; }` | Gets how much of the light can go away for a moment, or null for a steady light. File limits: minimum 0, maximum 1. |
| `float? ChangesPerSecond { get; init; }` | Gets how often a flickering light changes in one second, or null for 3. File limits: minimum 0.1, maximum 5. |
| `float? ConeDegrees { get; init; }` | Gets how wide a cone of light is in 3D, in degrees, or null for a lamp that shines to all sides. File limits: minimum 1, maximum 180. |
| `float? ConeSoftness { get; init; }` | Gets which part of the cone gets softly darker, or null for half of it. File limits: minimum 0, maximum 1. |
| `float? RaisedDegrees { get; init; }` | Gets how far the cone is raised from straight down, in degrees, or null for 0. File limits: minimum 0, maximum 180. |
| `float? AimDegrees { get; init; }` | Gets which way a raised cone points, in degrees, or null for the direction that the game gives the effect. File limits: minimum 0, maximum 360. |

## FeelPart

[Source](../../src/Shvlchck.Effects/Files/EffectPart.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

What the player feels, such as a view that shakes, or a game that stands still for a moment. The game does it when the effect asks for it. `EffectFeel` does all of it for a game.

It also has the members of [EffectPart](#effectpart).

Use a `new FeelPart { ... }` initializer in code and supply all required properties.

| Member | Behavior |
| --- | --- |
| `Amount? Shake { get; init; }` | Gets how far the view shakes at first, or null for not at all. File limits: minimum 0, maximum 100. |
| `Amount? Flash { get; init; }` | Gets how much of the picture the flash covers at first, or null for no flash. File limits: minimum 0, maximum 1. |
| `string? Color { get; init; }` | Gets the name of the color of the flash, or null for white. |
| `required float Seconds { get; init; }` | Gets how long it takes, in seconds. File range is 0.01 to 60. |
| `Amount? Freeze { get; init; }` | Gets for how long the game stands still, in seconds, or null for not at all. File range is 0 to 0.5. |
| `Amount? Zoom { get; init; }` | Gets how much larger the view gets at first, or null for not at all. File range is 0 to 0.5. |
| `Amount? BlackAndWhite { get; init; }` | Gets how much of the picture is only black and white, or null for nothing. File range is 0 to 1. |
| `bool? IsSwapped { get; init; }` | Gets whether black and white change places, or null for no. |
| `Amount? VibrateSlow { get; init; }` | Gets how strongly the slow motor of the gamepad runs, or null for not at all. File range is 0 to 1. |
| `Amount? VibrateQuick { get; init; }` | Gets how strongly the quick motor of the gamepad runs, or null for not at all. File range is 0 to 1. |

## SoundPart

[Source](../../src/Shvlchck.Effects/Files/EffectPart.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

A sound from a file of the game. The game plays it when the effect asks for it.

It also has the members of [EffectPart](#effectpart).

Use a `new SoundPart { ... }` initializer in code and supply all required properties.

| Member | Behavior |
| --- | --- |
| `required string File { get; init; }` | Path to a WAV file or a sound recipe in a JSON file. Handle the sound wish with the mixer or [SoundMaker](Shvlchck.SoundMaking.md#soundmaker), respectively. |
| `Amount? Volume { get; init; }` | Gets how loud it is, or null for 1. File limits: minimum 0, maximum 1. |
| `Amount? Pitch { get; init; }` | Gets how high it sounds, or null for 1. File limits: minimum 0.25, maximum 4. |
| `Amount? RepeatAfter { get; init; }` | Gets after how many seconds it plays again, or null for once. File limits: minimum 0.1, maximum 600. |

## BendPart

[Source](../../src/Shvlchck.Effects/Files/EffectPart.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

A place where the picture behind the effect bends, such as in hot air or at the ring of a blast.

It also has the members of [EffectPart](#effectpart).

Use a `new BendPart { ... }` initializer in code and supply all required properties.

| Member | Behavior |
| --- | --- |
| `required BendForm Form { get; init; }` | Gets how it bends. |
| `required Amount Strength { get; init; }` | Gets how far the picture moves where it bends the most. File limits: minimum -100, maximum 100. |
| `required Amount Size { get; init; }` | Gets how wide it is. File limits: minimum 0, maximum 1000. |
| `float? HeightForWidth { get; init; }` | Gets how high it is for its width, or null for as high as wide. File limits: minimum 0.1, maximum 10. |
| `float? Seconds { get; init; }` | Gets for how long it bends, in seconds, or null. File limits: minimum 0.01, maximum 600. |
| `float? RingWidth { get; init; }` | Gets how wide the ring is, or null for 0.4. File limits: minimum 0.01, maximum 1. |
| `float? WaveLength { get; init; }` | Gets how long the waves of heat are, or null for 0.5. File limits: minimum 0.01, maximum 100. |

## BendForm

[Source](../../src/Shvlchck.Effects/Files/EffectPart.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

How a part bends the picture behind it.

| Member | Behavior |
| --- | --- |
| `Heat` | Waves that rise and swing to the sides. |
| `Ring` | A ring at the edge. |

## ParticlePicture

[Source](../../src/Shvlchck.Effects/Files/EffectPart.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

What a particle looks like. The library paints all of them itself.

| Member | Behavior |
| --- | --- |
| `Glow` | A round spot that is brightest in its middle, such as dust in the light. |
| `Disk` | A round disk. |
| `Square` | A square. |
| `Star` | A star with four points. |
| `Leaf` | A leaf with a point at both ends. |
| `Heart` | A heart. |

## PartImportance

[Source](../../src/Shvlchck.Effects/Files/EffectPart.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

What is left out first when very many effects run at once.

| Member | Behavior |
| --- | --- |
| `Low` | It goes first, such as smoke. |
| `Medium` | It goes when everything of low importance is gone. |
| `High` | It goes last, such as the flash that shows a hit. |

## PuffsPart

[Source](../../src/Shvlchck.Effects/Files/PaintedParts.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

Soft clouds that roll: smoke, steam, dust and fire. Fire glows from within, and turns into smoke when it cools down.

It also has the members of [FlyingPart](#flyingpart).

Use a `new PuffsPart { ... }` initializer in code and supply all required properties.

| Member | Behavior |
| --- | --- |
| `Amount? Heat { get; init; }` | Gets how much of each one is fire, or null for smoke. File limits: minimum 0, maximum 1. |
| `string? GlowColor { get; init; }` | Gets the name of the color of the fire, or null for smoke. |
| `string? HotColor { get; init; }` | Gets the name of the color of the hottest fire, or null for `GlowColor`. |
| `Amount? Wear { get; init; }` | Gets how much of each one is worn off, or null for more and more until its end. File limits: minimum 0, maximum 1. |
| `float? Ragged { get; init; }` | Gets how ragged their edges are, or null for 0.5. File limits: minimum 0, maximum 1. |
| `float? HeightForWidth { get; init; }` | Gets how high each one is for its width, or null for as high as wide. File limits: minimum 0.1, maximum 10. |
| `float? Softness { get; init; }` | Gets how softly they meet the ground in 3D, or null for half their size. File limits: minimum 0, maximum 100. |

## PiecesPart

[Source](../../src/Shvlchck.Effects/Files/PaintedParts.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

Small solid things that fly and turn: in 3D with depth, and in 2D and in pixel art as painted pictures.

It also has the members of [FlyingPart](#flyingpart).

Use a `new PiecesPart { ... }` initializer in code and supply all required properties.

| Member | Behavior |
| --- | --- |
| `required PieceForm Form { get; init; }` | Gets what each one is. |
| `EffectMaterial? Material { get; init; }` | Gets of what a thing is made that falls into its own pieces, or null for clay. |
| `bool? FromGround { get; init; }` | Gets whether each crystal grows out of the ground, or null for no. |

## RibbonPart

[Source](../../src/Shvlchck.Effects/Files/PaintedParts.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

A band behind something that moves: behind the whole effect, or behind each thing of another part.

It also has the members of [EffectPart](#effectpart).

Use a `new RibbonPart { ... }` initializer in code and supply all required properties.

| Member | Behavior |
| --- | --- |
| `string? Behind { get; init; }` | Gets the part behind whose things it is, or null for behind the effect. |
| `required string Color { get; init; }` | Gets the name of the color at the front. |
| `string? EndColor { get; init; }` | Gets the name of the color at the back, or null for the same. |
| `string? HotColor { get; init; }` | Gets the name of the color of the middle, or null for none. |
| `required Amount Width { get; init; }` | Gets how wide it is. File limits: minimum 0, maximum 1000. |
| `Amount? Opacity { get; init; }` | Gets how solid it is, or null for less and less toward the back. File limits: minimum 0, maximum 1. |
| `required float Life { get; init; }` | Gets for how long each piece of it is there, in seconds. File limits: minimum 0.02, maximum 10. |
| `float? Shine { get; init; }` | Gets how bright it is by itself, or null for not at all. File limits: minimum 0, maximum 100. |
| `float? Halo { get; init; }` | Gets how strong the soft light around it is, or null for none. File limits: minimum 0, maximum 1. |
| `bool? IsSwing { get; init; }` | Gets whether it lies between the handle and the tip of a weapon, or null for a line behind one place. |

## ShapePart

[Source](../../src/Shvlchck.Effects/Files/PaintedParts.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

One painted pattern that shines, such as the flash or the ring of a blast, or an area that warns of a hit.

It also has the members of [EffectPart](#effectpart).

Use a `new ShapePart { ... }` initializer in code and supply all required properties.

| Member | Behavior |
| --- | --- |
| `required ShapeForm Form { get; init; }` | Gets the pattern. |
| `required string Color { get; init; }` | Gets the name of the color. |
| `string? HotColor { get; init; }` | Gets the name of the color where it is brightest, or null for the same. |
| `required Amount Size { get; init; }` | Gets how wide it is. File limits: minimum 0, maximum 1000. |
| `Amount? Opacity { get; init; }` | Gets how solid it is, or null for fully. File limits: minimum 0, maximum 1. |
| `float? Seconds { get; init; }` | Gets for how long it is there, in seconds, or null. File limits: minimum 0.02, maximum 600. |
| `bool? LiesOnGround { get; init; }` | Gets whether it lies on the ground, or null for no. |
| `float? HeightForWidth { get; init; }` | Gets how high it is for its width, or null for as high as wide. File limits: minimum 0.05, maximum 20. |
| `Amount? Wear { get; init; }` | Gets how much of it is worn off, or null for nothing. File limits: minimum 0, maximum 1. |
| `float? RingWidth { get; init; }` | Gets how wide the ring is, or null for 0.25. File range is 0.01 to 1. |
| `int? Rays { get; init; }` | Gets how many rays a star has, or how many lines there are, or null for the usual number. File range is 2 to 200. |
| `Amount? TurnedDegrees { get; init; }` | Gets how far it is turned, in degrees, or null for not at all. File limits: minimum -360, maximum 360. |
| `Amount? TurnDegrees { get; init; }` | Gets how far it turns each second, in degrees, or null for not at all. File limits: minimum -3600, maximum 3600. |
| `float? Shine { get; init; }` | Gets how bright it is, or null for 1. File limits: minimum 0, maximum 100. |
| `float? Halo { get; init; }` | Gets how strong the soft light around it is, or null for none. File limits: minimum 0, maximum 1. |
| `Amount? Full { get; init; }` | Gets how full an area is that warns of a hit, or null for more and more until its end. File range is 0 to 1. |
| `float? OpenDegrees { get; init; }` | Gets how wide a slice is open, in degrees, or null for 90. File range is 5 to 360. |
| `EffectPattern? Pattern { get; init; }` | Gets the painted pattern, or null for clouds. |
| `EffectPattern? SecondPattern { get; init; }` | Gets a second painted pattern, or null for none. |
| `EffectPatternMix? Mix { get; init; }` | Gets how the two patterns come together, or null for only where both are. |
| `EffectPatternMask? Mask { get; init; }` | Gets where the pattern is seen, or null for in a circle. |
| `float? Repeat { get; init; }` | Gets how often the pattern comes from the middle to the edge, or null for 3. File range is 0.1 to 100. |
| `float? SecondRepeat { get; init; }` | Gets the same for the second pattern, or null for 3. File range is 0.1 to 100. |
| `float? FlowRight { get; init; }` | Gets how fast the pattern moves to the right, in halves of its size each second, or null for not at all. File range is -20 to 20. |
| `float? FlowUp { get; init; }` | Gets how fast the pattern moves up, in halves of its size each second, or null for not at all. File range is -20 to 20. |
| `float? Stretch { get; init; }` | Gets how much the pattern gets larger and smaller again and again, or null for not at all. File range is 0 to 1. |
| `float? Wobble { get; init; }` | Gets how much the pattern swings, or null for not at all. File range is 0 to 1. |
| `float? Fill { get; init; }` | Gets how much of the color is also between the lines of the pattern, or null for nothing. File range is 0 to 1. |
| `Amount? Grown { get; init; }` | Gets how much of the pattern is there, or null for all of it. File range is 0 to 1. |
| `float? GrowSeconds { get; init; }` | Gets how long it takes until all of it is there, in seconds, or null for at once. File range is 0.01 to 60. |
| `EffectPatternGrowth? Grows { get; init; }` | Gets in which order its places appear, or null for in uneven spots. |
| `bool? OnBall { get; init; }` | Gets whether the pattern covers a ball, or null for no. |
| `bool? OnWall { get; init; }` | Gets whether it is a wall, or null for no. |
| `float? GroundGlow { get; init; }` | Gets how far from the ground its edge glows, or null for not at all. File range is 0 to 100. |
| `float? GroundBelow { get; init; }` | Gets how far below its place the ground is in 2D, or null for no ground. File range is 0 to 1000. |

## PieceForm

[Source](../../src/Shvlchck.Effects/Files/PaintedParts.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

What a piece is.

| Member | Behavior |
| --- | --- |
| `Stone` | A stone with corners. |
| `Shard` | A thin, sharp piece, as of glass. |
| `Plank` | A long piece, as of wood. |
| `Ball` | A ball. |
| `Crystal` | A long crystal with a point. |
| `Own` | A piece of the figure or thing on which the effect is shown. That thing is broken then. |

## ShapeForm

[Source](../../src/Shvlchck.Effects/Files/PaintedParts.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

The pattern of a `ShapePart`. Each is painted by a formula of the graphics library.

| Member | Behavior |
| --- | --- |
| `Glow` | Light that gets weaker toward its edge. |
| `Ring` | A ring that is sharp outside and soft inside. |
| `Star` | A star with thin rays. |
| `Circle` | A circle that fills from its middle. |
| `Slice` | A piece of a circle that fills from its corner, which is at the place. |
| `Strip` | A strip that begins at the place and fills to its other end. |
| `Lines` | Lines from all sides toward the middle, which stays free. |
| `Painted` | One or two of the painted patterns. See `EffectPattern`. |

## BeamForm

[Source](../../src/Shvlchck.Effects/Files/BeamPart.cs) · [AI guide](../man/AI-Guide.md#cast-a-spell)

What way a `BeamPart` takes.

| Value | Behavior |
| --- | --- |
| `Straight` | The shortest way. |
| `Bent` | A round way to one side. |
| `Lightning` | A ragged way that can have forks. |

## BeamPart

[Source](../../src/Shvlchck.Effects/Files/BeamPart.cs) · [AI guide](../man/AI-Guide.md#cast-a-spell)

A line from the place of the effect to another one, such as a beam or lightning. Both can move. The game says with `PlayingEffect.ReachTo` where it ends, and with `PlayingEffect.ReachAlong` over which places it jumps.

Use `new BeamPart { … }` and set all required properties. Also set the inherited [EffectPart](#effectpart) values.

| Member | Behavior |
| --- | --- |
| `required BeamForm Form { get; init; }` | Gets what way it takes. |
| `required string Color { get; init; }` | Gets the name of the color of its soft edge. |
| `string? HotColor { get; init; }` | Gets the name of the color of its middle, or null for the same. |
| `required Amount Width { get; init; }` | Gets how wide it is. File range is 0 to 100. |
| `float? Core { get; init; }` | Gets how wide its middle is, or null for 0.35. File range is 0 to 1. |
| `Amount? Opacity { get; init; }` | Gets how solid it is, or null for fully. File range is 0 to 1. |
| `float? Seconds { get; init; }` | Gets for how long it is there, in seconds, or null. File range is 0.02 to 600. |
| `float? GrowSeconds { get; init; }` | Gets how long it takes from one end to the other, in seconds, or null for at once. File range is 0.01 to 60. |
| `float? Reach { get; init; }` | Gets how long it is when the game does not say where it ends, or null for 6. File range is 0.1 to 1000. |
| `EffectPattern? Pattern { get; init; }` | Gets the pattern that runs along it, or null for none. |
| `float? Repeat { get; init; }` | Gets how often the pattern comes in one unit of the world, or null for 1. File range is 0.05 to 50. |
| `float? Flow { get; init; }` | Gets how fast the pattern runs to the other end, in units each second, or null for not at all. File range is -100 to 100. |
| `float? Bend { get; init; }` | Gets how far the middle of a bent one is aside, as a part of its length, or null for 0.2. File range is -2 to 2. |
| `float? Wobble { get; init; }` | Gets how much it swings like a rope, or null for not at all. File range is 0 to 1. |
| `float? StartWidth { get; init; }` | Gets how wide it is at its start, or null for 1. File range is 0 to 10. |
| `float? EndWidth { get; init; }` | Gets how wide it is at its end, or null for 1. File range is 0 to 10. |
| `float? StartGlow { get; init; }` | Gets how large the light at its start is, or null for none. File range is 0 to 100. |
| `float? EndGlow { get; init; }` | Gets how large the light at its end is, or null for none. File range is 0 to 100. |
| `float? Jagged { get; init; }` | Gets how ragged lightning is, or null for 0.5. File range is 0 to 2. |
| `int? Forks { get; init; }` | Gets how many forks lightning has, or null for none. File range is 0 to 12. |
| `float? WaysPerSecond { get; init; }` | Gets how often lightning takes another way in one second, or null for never. File range is 0.1 to 5. |
| `float? JumpSeconds { get; init; }` | Gets how long it waits before it jumps on, in seconds, or null for not at all. File range is 0 to 10. |
| `float? Flicker { get; init; }` | Gets how much of its light can go away while it flickers, or null for a steady one. File range is 0 to 1. |
| `float? ChangesPerSecond { get; init; }` | Gets how often its brightness changes in one second, or null for 3. File range is 0.1 to 5. |
| `float? Shine { get; init; }` | Gets how bright it is, or null for 1. File range is 0 to 100. |
| `float? Halo { get; init; }` | Gets how strong the soft light around it is, or null for none. File range is 0 to 1. |

## EffectMaterial

[Source](../../src/Shvlchck.Effects/Files/PaintedParts.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

What a thing is made of that breaks. The numbers are those of `Graphics.BreakMaterial`.

| Value | Behavior |
| --- | --- |
| `Glass = 0` | Long, sharp splinters around the place of the hit. |
| `Clay = 1` | A few thick, uneven pieces. |
| `Metal = 2` | A few long plates. |
| `Earth = 3` | Many small crumbs. |

## LookForm

[Source](../../src/Shvlchck.Effects/Files/HitParts.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

What a `LookPart` changes.

| Value | Behavior |
| --- | --- |
| `Flash` | One color covers the figure. |
| `Outline` | A line around the figure. |
| `Copies` | Copies in one color that stay behind a fast move. |
| `Tint` | A pattern that covers the figure, such as frost or stone. |
| `Dissolve` | It goes or comes bit by bit, with a glowing border. |
| `Hologram` | It is made of light in one color, with lines that move up. |
| `Signal` | Its rows slip to the side, and its colors come apart. |
| `Light` | It is seen only where a lamp shines: that of the effect, or `FigureLook.Lamp`. |
| `Scan` | It is seen for a moment, where a line of light passes. |
| `Shimmer` | It cannot be seen, but it bends the picture behind it a little. |

## LookPart

[Source](../../src/Shvlchck.Effects/Files/HitParts.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

Something that changes a figure or a thing itself. The game gives it a `FigureLook` with `PlayingEffect.ShowOn`.

Use `new LookPart { … }` and set all required properties. Also set the inherited [EffectPart](#effectpart) values.

| Member | Behavior |
| --- | --- |
| `required LookForm Form { get; init; }` | Gets what changes. |
| `required string Color { get; init; }` | Gets the name of the color. |
| `float? Seconds { get; init; }` | Gets for how long it is there, in seconds, or null. File range is 0.02 to 600. |
| `Amount? Opacity { get; init; }` | Gets how solid it is, or null for fully. File range is 0 to 1. |
| `float? LineWidth { get; init; }` | Gets how wide an outline is, or null for 0.06. File range is 0 to 10. |
| `bool? ThroughWalls { get; init; }` | Gets whether an outline also shows a figure that is behind something, or null for no. |
| `int? Copies { get; init; }` | Gets how many copies there are, or null for 5. File range is 1 to 12. |
| `float? Gap { get; init; }` | Gets how many seconds are between two copies, or null for 0.03. File range is 0.01 to 1. |
| `EffectPattern? Pattern { get; init; }` | Gets the pattern of a tint, or the one in which something dissolves, or null for clouds. |
| `EffectPattern? SecondPattern { get; init; }` | Gets the second pattern of a tint, or null for none. |
| `EffectPatternMix? Mix { get; init; }` | Gets how the two patterns come together, or null for only where both are. |
| `float? Repeat { get; init; }` | Gets how often the pattern comes in one unit of the world, or null for 2. File range is 0.1 to 50. |
| `float? SecondRepeat { get; init; }` | Gets the same for the second pattern, or null for 2. File range is 0.1 to 50. |
| `string? HotColor { get; init; }` | Gets the name of the color where it is brightest, or null for the same. |
| `float? FlowUp { get; init; }` | Gets how fast the pattern moves up, in units each second, or null for not at all. File range is -20 to 20. |
| `float? Fill { get; init; }` | Gets how much of the color is also between the lines of the pattern, or null for 0.4. File range is 0 to 1. |
| `float? GrowSeconds { get; init; }` | Gets how long it takes until all of it is there, in seconds, or null for at once. File range is 0.01 to 60. |
| `EffectPatternGrowth? Grows { get; init; }` | Gets in which order its places appear, or null for in uneven spots. |
| `float? Glows { get; init; }` | Gets how much a tint or a border shines by itself, or null for the usual. File range is 0 to 1. |
| `Amount? Grown { get; init; }` | Gets how much of the thing is there while it dissolves, or how far a scan has come, or null for the usual curve. File range is 0 to 1. |
| `EffectBeginning? From { get; init; }` | Gets which places go or come first, or null for uneven spots. |
| `float? EdgeWidth { get; init; }` | Gets how wide the glowing border is, or null for 0.12. File range is 0 to 1. |
| `float? Ragged { get; init; }` | Gets how ragged the border is, or null for 0.3. File range is 0 to 1. |
| `float? Blackens { get; init; }` | Gets how dark a thing gets before it goes, or null for not at all. File range is 0 to 1. |
| `float? Halo { get; init; }` | Gets how strong the soft light around it is, or null for none. File range is 0 to 1. |

## MarkForm

[Source](../../src/Shvlchck.Effects/Files/HitParts.cs) · [AI guide](../man/AI-Guide.md#make-a-hit-feel-strong)

The pattern of a `MarkPart`.

| Value | Behavior |
| --- | --- |
| `Scorch` | Burned ground with a ragged edge. |
| `Crack` | Lines that run to all sides and break into smaller ones. |
| `Hole` | The hole of a bullet. |

## MarkPart

[Source](../../src/Shvlchck.Effects/Files/HitParts.cs) · [AI guide](../man/AI-Guide.md#make-a-hit-feel-strong)

Something that stays on the ground or a wall when the rest of the effect is over, such as burned ground. There is a limit for all effects together, and the oldest marks fade first. See `EffectPlayer.MostMarks`.

Use `new MarkPart { … }` and set all required properties. Also set the inherited [EffectPart](#effectpart) values.

| Member | Behavior |
| --- | --- |
| `required MarkForm Form { get; init; }` | Gets the pattern. |
| `required string Color { get; init; }` | Gets the name of the color. |
| `string? HotColor { get; init; }` | Gets the name of the other color, or null for the same. |
| `string? GlowColor { get; init; }` | Gets the name of the color that still glows, or null for none. |
| `float? Heat { get; init; }` | Gets how much of a scorch still glows, or null for nothing. File range is 0 to 1. |
| `required Amount Size { get; init; }` | Gets how wide it is. File range is 0 to 1000. |
| `Amount? Opacity { get; init; }` | Gets how solid it is, or null for fully. File range is 0 to 1. |
| `required float Seconds { get; init; }` | Gets for how long it stays, in seconds. File range is 0.1 to 600. |
| `bool? OnWall { get; init; }` | Gets whether it is on a wall, or null for on the ground. |
| `float? Depth { get; init; }` | Gets how far above and below its place the ground can be in 3D, or null for a third of its size. File range is 0.01 to 100. |
| `float? Ragged { get; init; }` | Gets how ragged it is, or null for 0.6. File range is 0 to 1. |
| `int? Rays { get; init; }` | Gets into how many directions a crack runs, or null for 6. File range is 2 to 9. |

## WordPart

[Source](../../src/Shvlchck.Effects/Files/HitParts.cs) · [AI guide](../man/AI-Guide.md#make-a-hit-feel-strong)

A number or a short word that pops up, flies and fades. The game says it with `PlayingEffect.Say(int)`. It is drawn on the screen with a dark edge, so that it can be read over everything, and stays inside of the picture.

Use `new WordPart { … }` and set all required properties. Also set the inherited [EffectPart](#effectpart) values.

| Member | Behavior |
| --- | --- |
| `string? Text { get; init; }` | Gets what it says when the game says nothing, or null for nothing. |
| `required string Color { get; init; }` | Gets the name of the color. |
| `string? EdgeColor { get; init; }` | Gets the name of the color of its edge, or null for a very dark shade of its color. |
| `required Amount Size { get; init; }` | Gets how high its letters are. File range is 0.01 to 100. |
| `Amount? Opacity { get; init; }` | Gets how solid it is, or null for solid until it fades at its end. File range is 0 to 1. |
| `required float Seconds { get; init; }` | Gets for how long it is there, in seconds. File range is 0.1 to 60. |
| `Amount? UpwardSpeed { get; init; }` | Gets how fast it flies up, or null for not at all. File range is -1000 to 1000. |
| `Amount? SidewaysSpeed { get; init; }` | Gets how fast it flies to the side, or null for not at all. File range is 0 to 1000. |
| `Amount? Gravity { get; init; }` | Gets how much faster it falls each second, or null for not at all. File range is 0 to 1000. |
