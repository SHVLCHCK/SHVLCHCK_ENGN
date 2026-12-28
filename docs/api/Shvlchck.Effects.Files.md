❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Effects.Files</h1>

</div>

These types describe effect files, art styles and settings for the whole view. File limits in the tables apply to serialized data. It uses [Shvlchck.Core](Shvlchck.Core.md), [Shvlchck.Graphics](Shvlchck.Graphics.md) and [Shvlchck.Particles](Shvlchck.Particles.md).

Effects reference pages: [playback](Shvlchck.Effects.md), [parts](Shvlchck.Effects.Parts.md).

| Type | What it does |
| --- | --- |
| [EffectFile](#effectfile) | The file of an effect. |
| [EffectSpot](#effectspot) | Where a game puts an effect. |
| [EffectTheme](#effecttheme) | A theme of the library of SFXEDTR. |
| [EffectWorld](#effectworld) | A kind of world in which an effect works. |
| [ArtStyleName](#artstylename) | One of the art styles in which effects can be drawn. |
| [EffectControl](#effectcontrol) | A control that only one effect has. |
| [CurvePoint](#curvepoint) | A point of a curve. |
| [ArtStyle](#artstyle) | How all effects are drawn, as a small file of its own. |
| [StyleEdges](#styleedges) | What the edges of things look like in an art style. |
| [MoodValues](#moodvalues) | The values of a mood in the file of an effect. `EffectMood` uses them. |
| [SkyValues](#skyvalues) | The values of a sky in the file of an effect. `EffectSky` uses them. |
| [BrightLightValues](#brightlightvalues) | The values of a bright light in the file of an effect. `EffectBrightLight` uses them. |
| [BlurValues](#blurvalues) | The values of a background blur in the file of an effect. `EffectBlur` uses them. |

## EffectFile

[Source](../../src/Shvlchck.Effects/Files/EffectFile.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

The file of an effect. Every family begins the same way, and exactly one of the last values says what it does. Read it with `Effect.Read`, `EffectMood.Read`, `EffectSky.Read`, `EffectBrightLight.Read` or `EffectBlur.Read`, which also find mistakes that a schema cannot.

Use a `new EffectFile { ... }` initializer in code and supply all required properties.

| Member | Behavior |
| --- | --- |
| `static DataFormat<EffectFile> Format { get; }` | Gets the format of the file. |
| `required string Name { get; init; }` | Gets the name that people read. |
| `required string About { get; init; }` | Gets what it is, in one sentence. |
| `required EffectTheme Theme { get; init; }` | Gets its shelf in the library. |
| `required string Group { get; init; }` | Gets the name of its card, which it shares with other versions. |
| `required IReadOnlyList<string> Tags { get; init; }` | Gets everyday words that find it. |
| `required IReadOnlyList<EffectWorld> Views { get; init; }` | Gets where it works. |
| `EffectSpot? Spot { get; init; }` | Gets where a game puts it, or null for anywhere in the air. |
| `float? Height { get; init; }` | Gets how high all of it reaches, or null when nobody measured it. File limits: minimum 0.1, maximum 1000. |
| `required ArtStyleName Style { get; init; }` | Gets the art style that it was made for. |
| `required IReadOnlyDictionary<string, Color> Colors { get; init; }` | Gets its colors by name. |
| `float? Size { get; init; }` | Gets how large it is, or null for 1. File limits: minimum 0.1, maximum 10. |
| `float? Speed { get; init; }` | Gets how fast it runs, or null for 1. File limits: minimum 0.1, maximum 10. |
| `float? Strength { get; init; }` | Gets how strong it is, or null for 1. File limits: minimum 0, maximum 3. |
| `IReadOnlyList<EffectControl>? Controls { get; init; }` | Gets up to four controls of its own, or null for none. |
| `IReadOnlyDictionary<string, IReadOnlyList<CurvePoint>>? Curves { get; init; }` | Gets curves of its own by name, or null for none. |
| `IReadOnlyDictionary<string, IReadOnlyDictionary<string, Amount>>? Styles { get; init; }` | Gets values that differ in another art style, or null for none. File limits: minimum -10000, maximum 10000. |
| `IReadOnlyList<EffectPart>? Parts { get; init; }` | Gets what it is made of, or null for the other families. |
| `MoodValues? Mood { get; init; }` | Gets the light and colors of a whole flat or deep world, or null. |
| `SkyValues? Sky { get; init; }` | Gets the sky and haze of a world with depth, or null. |
| `BrightLightValues? BrightLight { get; init; }` | Gets how light that is brighter than white is shown, or null. |
| `BlurValues? Blur { get; init; }` | Gets how the background blurs, or null. |

## EffectSpot

[Source](../../src/Shvlchck.Effects/Files/EffectFile.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

Where a game puts an effect.

| Member | Behavior |
| --- | --- |
| `Air` | Anywhere in the air, such as where something is hit. |
| `Ground` | On the ground, such as a campfire. |
| `Post` | On top of something thin, such as a candle. |
| `House` | On the ground in front of a house that is about 4 units wide and high. |
| `Chimney` | On top of a chimney. |

## EffectTheme

[Source](../../src/Shvlchck.Effects/Files/EffectFile.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

A theme of the library of SFXEDTR.

| Member | Behavior |
| --- | --- |
| `FireAndBlasts` | Fire, smoke, explosions and fireworks. |
| `Hits` | Swings, sparks, shots, marks and numbers. |
| `MagicAndEnergy` | Beams, shields, portals, healing and conditions. |
| `BreakingAndChanging` | Shattering, dissolving and teleporting. |
| `RewardsAndSigns` | Coins, confetti and treasure. |
| `ScreenAndSceneChanges` | Old screens, blur and ways from one scene to the next. |
| `LightAndMoods` | Lamps, evening and neon. |
| `Water` | Lakes, rivers, the sea and slime. |
| `WeatherAndSky` | Rain, snow, clouds, lightning and the sky. |
| `NatureAndGround` | Grass, wind, leaves, footprints and fog. |
| `Sounds` | Weather, fire, steps and rooms that are only heard. |

## EffectWorld

[Source](../../src/Shvlchck.Effects/Files/EffectFile.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

A kind of world in which an effect works.

| Member | Behavior |
| --- | --- |
| `Flat` | A flat world, seen from the side or from above. The file value is `"2d"`. |
| `Space` | A world with depth. The file value is `"3d"`. |

## ArtStyleName

[Source](../../src/Shvlchck.Effects/Files/EffectFile.cs) · [AI guide](../man/AI-Guide.md#how-often-an-effect-moves)

One of the art styles in which effects can be drawn.

| Member | Behavior |
| --- | --- |
| `Realistic` | Soft edges and many colors, and everything moves in every picture. |
| `Cartoon` | Hard edges, few steps of color and fewer pictures in a second. |
| `PixelArt` | Whole pixels of the size of the game's art, few colors and fewer pictures in a second. |

## EffectControl

[Source](../../src/Shvlchck.Effects/Files/EffectFile.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

A control that only one effect has. It multiplies values, so that 1 is the effect as it was written.

Use a `new EffectControl { ... }` initializer in code and supply all required properties.

| Member | Behavior |
| --- | --- |
| `required string Name { get; init; }` | Gets the name beside the control. |
| `required string About { get; init; }` | Gets what it does, in one sentence. |
| `float? Value { get; init; }` | Gets where it is now, or null for 1. File limits: minimum 0, maximum 10. |
| `float? Most { get; init; }` | Gets where it ends, or null for 2. File limits: minimum 1, maximum 10. |
| `required IReadOnlyList<string> Changes { get; init; }` | Gets the values that it multiplies. |

## CurvePoint

[Source](../../src/Shvlchck.Effects/Files/EffectFile.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

A point of a curve. Between two points, the curve goes straight.

Use a `new CurvePoint { ... }` initializer in code and supply all required properties.

| Member | Behavior |
| --- | --- |
| `required float At { get; init; }` | Gets when it is. File limits: minimum 0, maximum 1. |
| `required float Value { get; init; }` | Gets how much there is then. File limits: minimum 0, maximum 10. |

## ArtStyle

[Source](../../src/Shvlchck.Effects/Files/ArtStyle.cs) · [AI guide](../man/AI-Guide.md#how-often-an-effect-moves)

How all effects are drawn, as a small file of its own. The library has one for each `ArtStyleName`. A game that wants another one, for example because its art has 24 pixels in a unit, puts a file into its data folder, reads it with `GameData.Read` and gives it to `Effect.Read`.

Use a `new ArtStyle { ... }` initializer in code and supply all required properties.

| Member | Behavior |
| --- | --- |
| `static DataFormat<ArtStyle> Format { get; }` | Gets the format of the file. |
| `static ArtStyle Realistic { get; }` | Gets the usual values of `ArtStyleName.Realistic`. |
| `static ArtStyle Cartoon { get; }` | Gets the usual values of `ArtStyleName.Cartoon`. |
| `static ArtStyle PixelArt { get; }` | Gets the usual values of `ArtStyleName.PixelArt`. |
| `required StyleEdges Edges { get; init; }` | Gets what edges look like. It also decides which of the three styles this is. |
| `int? ColorSteps { get; init; }` | Gets in how many steps colors and fading change, or null for smoothly. File limits: minimum 1, maximum 32. |
| `float? PicturesPerSecond { get; init; }` | Gets how often everything moves in one second, or null for in every picture. File limits: minimum 1, maximum 60. |
| `float? Outline { get; init; }` | Gets how wide the dark outline is as a part of the width, or null for none. File limits: minimum 0, maximum 0.4. |
| `float? PixelsPerUnit { get; init; }` | Gets how many pixels of the art fit into a unit of the world, or null for 16. File limits: minimum 1, maximum 256. |
| `ArtStyleName Name { get; }` | Gets which of the three styles this is. |
| `static ArtStyle Get(ArtStyleName name)` | Gives the usual values of a style. `name` — The style. Returns the values. |

```csharp
Effect heavyHit = Effect.Read(data, "effects/heavy-hit.json", ArtStyle.Cartoon);
```

## StyleEdges

[Source](../../src/Shvlchck.Effects/Files/ArtStyle.cs) · [AI guide](../man/AI-Guide.md#how-often-an-effect-moves)

What the edges of things look like in an art style.

| Member | Behavior |
| --- | --- |
| `Soft` | They fade. |
| `Hard` | They are sharp, and can have an outline. |
| `Pixels` | They are made of whole pixels. |

## MoodValues

[Source](../../src/Shvlchck.Effects/Files/Surroundings.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

The values of a mood in the file of an effect. `EffectMood` uses them.

Use a `new MoodValues { ... }` initializer in code and supply all required properties.

| Member | Behavior |
| --- | --- |
| `string? Light { get; init; }` | Gets the name of the color of the light that is everywhere, or null for full white light. |
| `string? Tint { get; init; }` | Gets the name of the color by which every color is multiplied, or null for none. |
| `float? Colorfulness { get; init; }` | Gets how strong the colors are, or null for 1. File limits: minimum 0, maximum 5. |
| `float? Contrast { get; init; }` | Gets how far bright and dark are apart, or null for 1. File limits: minimum 0, maximum 5. |
| `float? DarkCorners { get; init; }` | Gets how much darker the corners of the picture are, or null for not at all. File limits: minimum 0, maximum 1. |

## SkyValues

[Source](../../src/Shvlchck.Effects/Files/Surroundings.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

The values of a sky in the file of an effect. `EffectSky` uses them.

Use a `new SkyValues { ... }` initializer in code and supply all required properties.

| Member | Behavior |
| --- | --- |
| `required string Top { get; init; }` | Gets the name of the color straight up. |
| `required string Horizon { get; init; }` | Gets the name of the color at the horizon. |
| `required string Below { get; init; }` | Gets the name of the color below the horizon. |
| `required float HorizonDegrees { get; init; }` | Gets how high the color of the horizon reaches, in degrees. File limits: minimum 0.1, maximum 90. |
| `float? Haze { get; init; }` | Gets how much the haze hides far away, or null for no haze. File limits: minimum 0, maximum 1. |
| `float? HazeStart { get; init; }` | Gets where the haze begins, or null for right at the camera. File limits: minimum 0, maximum 100000. |
| `float? HazeHalf { get; init; }` | Gets how much farther half of everything is hidden, or null for 100. File limits: minimum 0.01, maximum 100000. |
| `required string Sun { get; init; }` | Gets the name of the color of the sun. |
| `required float SunStrength { get; init; }` | Gets how strong the sun is. File limits: minimum 0, maximum 10. |
| `required float SunDegrees { get; init; }` | Gets how high the sun stands, in degrees. File limits: minimum 1, maximum 90. |
| `required string Shade { get; init; }` | Gets the name of the color in the shade. |
| `required float ShadeStrength { get; init; }` | Gets how much light there is in the shade. File limits: minimum 0, maximum 10. |

## BrightLightValues

[Source](../../src/Shvlchck.Effects/Files/Surroundings.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

The values of a bright light in the file of an effect. `EffectBrightLight` uses them.

Use a `new BrightLightValues { ... }` initializer in code and supply all required properties.

| Member | Behavior |
| --- | --- |
| `float? Brightness { get; init; }` | Gets how bright the picture is, or null for 1. File limits: minimum 0, maximum 1000. |
| `float? WhiteFrom { get; init; }` | Gets at which brightness a screen shows its brightest, or null for 6. File limits: minimum 1, maximum 1000. |
| `float? GlareStrength { get; init; }` | Gets how much bright things glare, or null for 0.1. File limits: minimum 0, maximum 1. |
| `float? GlareFrom { get; init; }` | Gets how bright something must be to glare, or null for 1. File limits: minimum 0, maximum 1000. |
| `float? SunBrightness { get; init; }` | Gets how bright the sun in the sky is, or null for no sun. File limits: minimum 0, maximum 1000. |
| `float? SunDegrees { get; init; }` | Gets how wide the sun is, in degrees, or null for 2. File limits: minimum 0.1, maximum 90. |
| `float? Eyes { get; init; }` | Gets how much the eyes get used to the light, or null for not at all. File limits: minimum 0, maximum 1. |
| `float? SecondsToDark { get; init; }` | Gets how long the eyes need in the dark, in seconds, or null for 3. File limits: minimum 0, maximum 600. |
| `float? SecondsToBright { get; init; }` | Gets how long the eyes need in bright light, in seconds, or null for 1. File limits: minimum 0, maximum 600. |
| `float? MostBrighter { get; init; }` | Gets how many times brighter a dark picture can get, or null for 8. File limits: minimum 1, maximum 1000. |
| `float? MostDarker { get; init; }` | Gets how many times darker a bright picture can get, or null for 8. File limits: minimum 1, maximum 1000. |

## BlurValues

[Source](../../src/Shvlchck.Effects/Files/Surroundings.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

The values of a background blur in the file of an effect. `EffectBlur` uses them.

Use a `new BlurValues { ... }` initializer in code and supply all required properties.

| Member | Behavior |
| --- | --- |
| `required float SharpUntil { get; init; }` | Gets how far away the blur begins. File limits: minimum 0.01, maximum 100000. |
| `required float Strength { get; init; }` | Gets how strong the blur is. File limits: minimum 0, maximum 1. |
| `float? MovesTo { get; init; }` | Gets where the blur begins after the focus moved, or null for a focus that stays. File limits: minimum 0.01, maximum 100000. |
| `float? MoveSeconds { get; init; }` | Gets how long the focus takes to move, in seconds, or null for 1. File limits: minimum 0, maximum 600. |
