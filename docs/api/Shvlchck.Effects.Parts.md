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
| [FeelPart](#feelpart) | What the player feels: the view shakes, or a color flashes over the picture. |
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

What the player feels: the view shakes, or a color flashes over the picture. The game does both when the effect asks for it.

It also has the members of [EffectPart](#effectpart).

Use a `new FeelPart { ... }` initializer in code and supply all required properties.

| Member | Behavior |
| --- | --- |
| `Amount? Shake { get; init; }` | Gets how far the view shakes at first, or null for not at all. File limits: minimum 0, maximum 100. |
| `Amount? Flash { get; init; }` | Gets how much of the picture the flash covers at first, or null for no flash. File limits: minimum 0, maximum 1. |
| `string? Color { get; init; }` | Gets the name of the color of the flash, or null for white. |
| `required float Seconds { get; init; }` | Gets how long it takes, in seconds. File limits: minimum 0.01, maximum 60. |

## SoundPart

[Source](../../src/Shvlchck.Effects/Files/EffectPart.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

A sound from a file of the game. The game plays it when the effect asks for it.

It also has the members of [EffectPart](#effectpart).

Use a `new SoundPart { ... }` initializer in code and supply all required properties.

| Member | Behavior |
| --- | --- |
| `required string File { get; init; }` | Gets the file. |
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

## ShapePart

[Source](../../src/Shvlchck.Effects/Files/PaintedParts.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

One painted pattern that shines, such as the flash or the ring of a blast.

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
| `float? RingWidth { get; init; }` | Gets how wide the ring is, or null for 0.25. File limits: minimum 0.01, maximum 1. |
| `int? Rays { get; init; }` | Gets how many rays the star has, or null for 4. File limits: minimum 2, maximum 32. |
| `Amount? TurnedDegrees { get; init; }` | Gets how far it is turned, in degrees, or null for not at all. File limits: minimum -360, maximum 360. |
| `Amount? TurnDegrees { get; init; }` | Gets how far it turns each second, in degrees, or null for not at all. File limits: minimum -3600, maximum 3600. |
| `float? Shine { get; init; }` | Gets how bright it is, or null for 1. File limits: minimum 0, maximum 100. |
| `float? Halo { get; init; }` | Gets how strong the soft light around it is, or null for none. File limits: minimum 0, maximum 1. |

## PieceForm

[Source](../../src/Shvlchck.Effects/Files/PaintedParts.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

What a piece is.

| Member | Behavior |
| --- | --- |
| `Stone` | A stone with corners. |
| `Shard` | A thin, sharp piece, as of glass. |
| `Plank` | A long piece, as of wood. |
| `Ball` | A ball. |

## ShapeForm

[Source](../../src/Shvlchck.Effects/Files/PaintedParts.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

The pattern of a `ShapePart`. Each is painted by a formula of the graphics library.

| Member | Behavior |
| --- | --- |
| `Glow` | Light that gets weaker toward its edge. |
| `Ring` | A ring that is sharp outside and soft inside. |
| `Star` | A star with thin rays. |
