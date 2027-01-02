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
| [ChangeValues](#changevalues) | The values of a change from one picture to the next in the file of an effect. |
| [EffectBeginning](#effectbeginning) | Where something begins to go, to come or to be scanned. |
| [EffectPattern](#effectpattern) | A pattern that the graphics library paints by a formula. |
| [EffectPatternGrowth](#effectpatterngrowth) | In which order the places of a pattern appear while it grows. |
| [EffectPatternMask](#effectpatternmask) | Where a pattern is seen. |
| [EffectPatternMix](#effectpatternmix) | How two patterns come together. |
| [EffectWeapon](#effectweapon) | A weapon with which SFXEDTR shows an effect. |
| [FilterKind](#filterkind) | What is between a sound and the listener. |
| [FilterValues](#filtervalues) | What changes the tones of a sound, in the file of an effect. |
| [GrassValues](#grassvalues) | The values of grass in the file of an effect. |
| [JellyValues](#jellyvalues) | The values of jelly in the file of an effect. |
| [MarkShape](#markshape) | What leaves a mark. |
| [MarksValues](#marksvalues) | The marks that something leaves in the ground, in the grass or in the fog of an effect file. |
| [MaterialValues](#materialvalues) | The values of a material in the file of an effect. |
| [MovementKind](#movementkind) | How something that makes a sound moves. |
| [MovementValues](#movementvalues) | How the thing that makes a sound moves around the listener, in the file of an effect. |
| [RoomValues](#roomvalues) | What a room sounds like, in the file of an effect. |
| [SceneChangeForm](#scenechangeform) | How one picture becomes the next. |
| [ScreenForm](#screenform) | What the whole picture looks like. |
| [ScreenValues](#screenvalues) | The values of a look of the whole picture in the file of an effect. |
| [SlimeValues](#slimevalues) | The values of slime in the file of an effect. |
| [SoundGround](#soundground) | What rain falls on, a foot steps on, something hits, or wind blows through. |
| [SoundKind](#soundkind) | What is heard. |
| [SoundMovement](#soundmovement) | Says where something is that makes a sound and moves, such as a bee or a car that goes by. |
| [SoundValues](#soundvalues) | The values of a sound that is made while it plays, in the file of an effect. |
| [SurfacePattern](#surfacepattern) | What covers a material. |
| [WaterValues](#watervalues) | The values of water in the file of an effect. |
| [WeatherKind](#weatherkind) | What falls in a weather. |
| [WeatherValues](#weathervalues) | The values of a weather in the file of an effect. |
| [WindValues](#windvalues) | The values of a wind in the file of an effect. |

## EffectFile

[Source](../../src/Shvlchck.Effects/Files/EffectFile.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

The file of an effect. Every family begins the same way, and exactly one of the last values says what it does. Only a wind and a weather can have parts too, and be together. Marks come with one of the others. A sound comes with any of them, or alone. Read it with `Effect.Load`, `EffectMood.Load`, `EffectSky.Load`, `EffectBrightLight.Load`, `EffectBlur.Load`, `EffectScreen.Load`, `EffectChange.Load`, `EffectWater.Load`, `EffectSurface.Load`, `EffectWind.Load`, `EffectGrass.Load`, `EffectWeather.Load`, `EffectSideWater.Load`, `EffectFlatWeather.Load`, `EffectSlime.Load`, `EffectJelly.Load` or `EffectMarks.Load`, which also find mistakes that a schema cannot. The library `Shvlchck.SoundMaking` reads its sound.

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
| `EffectWeapon? Weapon { get; init; }` | Gets the weapon with which SFXEDTR shows it, or null for the sword. |
| `ScreenValues? Screen { get; init; }` | Gets how the whole picture looks, or null. |
| `ChangeValues? Change { get; init; }` | Gets how one picture becomes the next, or null. |
| `WaterValues? Water { get; init; }` | Gets what water looks like, or null. |
| `MaterialValues? Material { get; init; }` | Gets what things are made of in a world with depth, or null. |
| `WindValues? Wind { get; init; }` | Gets how the wind blows, or null. |
| `GrassValues? Grass { get; init; }` | Gets what grass looks like in a world with depth, or null. |
| `WeatherValues? Weather { get; init; }` | Gets what falls from the sky, and how wet and white that makes the world, or null. |
| `SlimeValues? Slime { get; init; }` | Gets what slime looks like and how it moves in a flat view, or null. |
| `JellyValues? Jelly { get; init; }` | Gets how a picture wobbles in a flat view, or null. |
| `MarksValues? Marks { get; init; }` | Gets the marks that something leaves in the ground, the grass or the fog, or null for none. |
| `SoundValues? Sound { get; init; }` | Gets a sound that is made while it plays, or null for none. |
| `RoomValues? Room { get; init; }` | Gets what a room sounds like, or null. |
| `FilterValues? Filter { get; init; }` | Gets what changes the tones of sounds, or null. |
| `MovementValues? Movement { get; init; }` | Gets how the thing that makes the sound moves, or null when the game says where it is. |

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
| `Weapon` | At a weapon: along its blade while it swings, or where a shot leaves it. |
| `Shot` | On what flies from a weapon to what it hits, such as a bullet. |
| `Hit` | Where a weapon hits something. |
| `Figure` | On a figure, which the effect changes. |
| `Beam` | From one figure to another, such as lightning. The game says where it ends. |
| `Missile` | On what flies from one figure to another, such as a fireball. The game ends the effect where it hits. |
| `Shield` | Around a figure or in front of it. The game says where it is hit. |
| `Brick` | Where a ball hits a brick or something else that breaks. |
| `Pickup` | Where something is picked up, such as a coin. The game says where it flies to, such as where coins are counted. |
| `Chest` | At a chest that opens. |
| `Card` | On a card or another flat picture, which the effect changes. |
| `Lake` | Water between hills or meadows, such as a lake or a pond. |
| `Pool` | Water in a basin with straight walls, such as a swimming pool. |
| `Puddles` | Water that is only a little deep, such as puddles in a yard. |
| `Sea` | An open sea, or something that falls into it. |
| `River` | A river, or something that falls into it. |
| `Waterfall` | Along the edge over which a river falls, with the water below it. |
| `Thing` | On things that wear a material, such as a bottle or a chest. |
| `Floor` | On all of the ground, such as a lawn. The pattern of a material then goes on from one piece of the ground to the next. |
| `Meadow` | On open land with grass, such as a whirlwind. |
| `Viewer` | Around the camera, such as flying sand. The game moves the effect along with the camera. |
| `Pond` | In a pond of a flat world that is seen from the side. |
| `UnderWater` | All around, because the camera is under water in a flat world. |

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
| `Materials` | Metal, glass, wood, stone and what the ground is made of. |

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

How all effects are drawn, as a small file of its own. The library has one for each `ArtStyleName`. A game that wants another one, for example because its art has 24 pixels in a unit, puts a file into its data folder, reads it with `GameData.Read` and gives it to `Effect.Load`.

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

*Not compiled.*

```csharp
Effect heavyHit = Effect.Load(data, "effects/heavy-hit.json", ArtStyle.Cartoon);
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

[Source](../../src/Shvlchck.Effects/Files/SkyValues.cs) · [AI guide](../man/AI-Guide.md#sun-moon-clouds-and-the-time-of-day)

The values of a sky in the file of an effect. `EffectSky` uses them. Either `Hour` says what the sky and the light look like, or the file says it itself.

Use `new SkyValues { … }` and set the properties you need.

| Member | Behavior |
| --- | --- |
| `float? Hour { get; init; }` | Gets the time of the day in hours, or null for a sky whose colors the file says itself. File range is 0 to 24. |
| `float? DaySeconds { get; init; }` | Gets how many seconds a whole day takes, or null when the time stands still. File range is 1 to 86400. |
| `string? Top { get; init; }` | Gets the name of the color straight up. |
| `string? Horizon { get; init; }` | Gets the name of the color at the horizon. |
| `string? Below { get; init; }` | Gets the name of the color below the horizon. |
| `float? HorizonDegrees { get; init; }` | Gets how high the color of the horizon reaches, in degrees. File range is 0.1 to 90. |
| `float? Haze { get; init; }` | Gets how much the haze hides far away, or null for no haze. File range is 0 to 1. |
| `float? HazeStart { get; init; }` | Gets where the haze begins, or null for right at the camera. File range is 0 to 100000. |
| `float? HazeHalf { get; init; }` | Gets how much farther half of everything is hidden, or null for 100. File range is 0.01 to 100000. |
| `string? Sun { get; init; }` | Gets the name of the color of the sun. |
| `float? SunStrength { get; init; }` | Gets how strong the sun is. File range is 0 to 10. |
| `float? SunDegrees { get; init; }` | Gets how high the sun stands, in degrees. File range is 1 to 90. |
| `float? SunToward { get; init; }` | Gets where the sun stands, or null for behind the viewer. File range is -360 to 360. |
| `float? SunWidth { get; init; }` | Gets how wide the sun in the sky is, in degrees, or null for no sun to see. File range is 0.1 to 90. |
| `float? SunGlow { get; init; }` | Gets how strong the glow around the sun is, or null for 1. File range is 0 to 5. |
| `string? Shade { get; init; }` | Gets the name of the color in the shade. |
| `float? ShadeStrength { get; init; }` | Gets how much light there is in the shade. File range is 0 to 10. |
| `float? MoonStrength { get; init; }` | Gets how strong the light of the moon is, or null for 0.28. File range is 0 to 10. |
| `float? MoonWidth { get; init; }` | Gets how wide the moon is, in degrees, or null for 3. File range is 0.1 to 90. |
| `float? MoonPhase { get; init; }` | Gets the phase of the moon, or null for a full one. File range is 0 to 1. |
| `float? Stars { get; init; }` | Gets how bright the stars are, or null for the usual. File range is 0 to 5. |
| `float? StarAmount { get; init; }` | Gets how many stars there are, or null for 0.6. File range is 0 to 1. |
| `float? StarTwinkle { get; init; }` | Gets how much the stars twinkle, or null for 0.4. File range is 0 to 1. |
| `float? MilkyWay { get; init; }` | Gets how bright the Milky Way is, or null for 0.4. File range is 0 to 1. |
| `float? Clouds { get; init; }` | Gets how much of the sky the clouds cover, or null for no clouds. File range is 0 to 1. |
| `float? CloudSize { get; init; }` | Gets how large the clouds are, or null for 1. File range is 0.05 to 20. |
| `float? CloudSoftness { get; init; }` | Gets how soft the clouds are, or null for 0.2. File range is 0 to 1. |
| `float? CloudThickness { get; init; }` | Gets how thick the clouds are, or null for 0.6. File range is 0 to 1. |
| `float? CloudSpeed { get; init; }` | Gets how fast the clouds move, or null for 1. File range is 0 to 100. |
| `float? CloudDegrees { get; init; }` | Gets where the clouds move to, in degrees, or null for 0. File range is -360 to 360. |
| `string? CloudColor { get; init; }` | Gets the name of the color of clouds in the light, or null for white. |
| `string? CloudShade { get; init; }` | Gets the name of the color of clouds in the shade, or null for a gray blue. |
| `float? NorthernLights { get; init; }` | Gets how strong the northern lights are, or null for none. File range is 0 to 5. |
| `string? NorthernLow { get; init; }` | Gets the name of the color of the lower edge of the northern lights, or null for green. |
| `string? NorthernHigh { get; init; }` | Gets the name of the color of the northern lights high up, or null for violet. |
| `float? ShootingStars { get; init; }` | Gets about how many shooting stars come in one minute, or null for none. File range is 0 to 120. |
| `float? Rainbow { get; init; }` | Gets how strong the rainbow is, or null for none. File range is 0 to 1. |
| `float? GroundFog { get; init; }` | Gets how much the fog on the ground hides, or null for no fog. File range is 0 to 1. |
| `float? FogTop { get; init; }` | Gets up to which height the fog is dense, or null for 0. File range is -10000 to 10000. |
| `float? FogHeight { get; init; }` | Gets how much higher the fog is half as dense, or null for 1. File range is 0.01 to 10000. |
| `float? FogHalf { get; init; }` | Gets on which way through the fog half is hidden, or null for 12. File range is 0.01 to 100000. |
| `float? FogLumps { get; init; }` | Gets how uneven the fog is, or null for 0.5. File range is 0 to 1. |
| `float? FogSpeed { get; init; }` | Gets how fast the fog moves, or null for 0.3. File range is 0 to 1000. |
| `string? FogColor { get; init; }` | Gets the name of the color of the fog, or null for that of the horizon. |
| `float? Sunbeams { get; init; }` | Gets how bright the beams of light in the air are, or null for none. File range is 0 to 5. |
| `float? BeamReach { get; init; }` | Gets how far from the camera beams are seen, or null for 40. File range is 0.1 to 10000. |
| `float? BeamDust { get; init; }` | Gets how much dust hangs in the beams, or null for none. File range is 0 to 1. |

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

## ChangeValues

[Source](../../src/Shvlchck.Effects/Files/PictureValues.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

The values of a change from one picture to the next in the file of an effect. `EffectChange` uses them.

Use `new ChangeValues { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `required SceneChangeForm Form { get; init; }` | Gets how the picture changes. |
| `required float Seconds { get; init; }` | Gets how long it takes, in seconds. File range is 0.1 to 30. |
| `string? Color { get; init; }` | Gets the name of the color of the border, or null for the usual one. |
| `string? HotColor { get; init; }` | Gets the name of the color where the border is brightest, or null for the usual one. |
| `string? Between { get; init; }` | Gets the name of a color between both pictures, or null for none. |
| `float? EdgeWidth { get; init; }` | Gets how wide the border is, or null for 0.3. File range is 0 to 1. |
| `float? FromDegrees { get; init; }` | Gets the side that changes first, in degrees, or null for the left. File range is 0 to 360. |
| `int? Count { get; init; }` | Gets how many slats, columns, pixels or lumps there are, or null for what looks good. File range is 1 to 64. |
| `string? Sound { get; init; }` | Gets its sound, or null for none. |

## EffectBeginning

[Source](../../src/Shvlchck.Effects/Files/HitParts.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

Where something begins to go, to come or to be scanned.

| Value | Behavior |
| --- | --- |
| `Spots` | In uneven spots, where the pattern is weak. |
| `Top` | At the top. |
| `Bottom` | At the bottom. |
| `Left` | On the left. |
| `Right` | On the right. |
| `Hit` | Where the thing was hit, or else at the place of the effect. |

## EffectPattern

[Source](../../src/Shvlchck.Effects/Files/PatternNames.cs) · [AI guide](../man/AI-Guide.md#cast-a-spell)

A pattern that the graphics library paints by a formula. All of them can be mixed with each other. Each has the number that it has in the graphics library, so a new one is added at the end of both lists.

| Value | Behavior |
| --- | --- |
| `Clouds = 1` | Soft lumps, such as mist or smoke. |
| `Flames = 2` | Tongues of fire that rise. |
| `Waves = 3` | Bright lines that swing and cross, like light on the ground of a pool. |
| `Swirl = 4` | Mist that is drawn around the middle. |
| `Sparks = 5` | Thin branches of electricity that never stand still. |
| `Frost = 6` | Feathers of ice, as on a cold window. |
| `Cracks = 7` | Ragged cracks between uneven pieces. |
| `Crystals = 8` | Flat pieces that each catch the light in their own way, like cut glass. |
| `Honeycomb = 9` | Fields with six sides. |
| `Scales = 10` | Round scales that cover each other in rows. |
| `Net = 11` | Straight lines that cross. |
| `Bubbles = 12` | Round bubbles of different sizes. |
| `Stars = 13` | Small stars that twinkle. |
| `Crosses = 14` | Plus signs of different sizes. |
| `Arrows = 15` | Arrows that point up. |
| `Runes = 16` | Rows of signs that belong to no real writing. |
| `RuneRing = 17` | The same signs around the middle, between two thin circles. |
| `Seal = 18` | A star of long straight lines between two circles. |
| `Rings = 19` | Rings that lie in each other. |
| `Rays = 20` | Rays that run outward from the middle. |
| `Spiral = 21` | Arms that wind around the middle. |
| `Strands = 22` | Threads that wind along each other. |
| `Pulses = 23` | Bright lumps that follow each other, such as strength that flows through a beam. |
| `Drips = 24` | Thick drops that run down. |
| `Gleam = 25` | A bright slanted band, such as the shine that runs over a card. |
| `Falls = 26` | Long strands that hang down, such as falling water. Let it flow down for a waterfall. |

## EffectPatternGrowth

[Source](../../src/Shvlchck.Effects/Files/PatternNames.cs) · [AI guide](../man/AI-Guide.md#cast-a-spell)

In which order the places of a pattern appear while it grows.

| Value | Behavior |
| --- | --- |
| `Spots = 0` | In uneven spots, as if it burned away or froze over. |
| `Outward = 1` | From the middle to the edge. On a ball, it is from the top to the bottom. |
| `Upward = 2` | From the bottom to the top. |
| `Pieces = 3` | One piece after the other, such as the fields of a honeycomb. |
| `Around = 4` | Around the middle, as if somebody drew it. |

## EffectPatternMask

[Source](../../src/Shvlchck.Effects/Files/PatternNames.cs) · [AI guide](../man/AI-Guide.md#cast-a-spell)

Where a pattern is seen.

| Value | Behavior |
| --- | --- |
| `Disk = 0` | In a circle with a soft edge. On a ball, it is all of it. |
| `Whole = 1` | Everywhere. |
| `Ring = 2` | In a ring. On a ball, it is a belt around its middle. |
| `Edge = 3` | Mostly at the edge, as on a bubble. |
| `FadesUp = 4` | Solid at the bottom, and gone at the top. |
| `Crystal = 5` | In the shape of a pointed crystal. |
| `Gap = 6` | In a ragged gap that is pointed at both ends, as if something was torn. |

## EffectPatternMix

[Source](../../src/Shvlchck.Effects/Files/PatternNames.cs) · [AI guide](../man/AI-Guide.md#cast-a-spell)

How two patterns come together.

| Value | Behavior |
| --- | --- |
| `Both = 0` | Only where both are. |
| `Either = 1` | Wherever one of them is. |
| `Without = 2` | The first one, except where the second one is. |
| `Bends = 3` | The second one is not seen, but it bends the first one. |

## EffectWeapon

[Source](../../src/Shvlchck.Effects/Files/EffectFile.cs) · [AI guide](../man/AI-Guide.md#make-a-hit-feel-strong)

A weapon with which SFXEDTR shows an effect. A game can have others.

| Value | Behavior |
| --- | --- |
| `Sword` | A sword that swings once. |
| `Axe` | A heavy axe for two hands. |
| `DoubleCut` | A sword that swings down and up again. |
| `Claws` | Claws on a hand. |
| `Whip` | A long whip. |
| `Shovel` | A shovel that digs. |
| `Pistol` | A pistol. |
| `Shotgun` | A shotgun. |
| `Cannon` | A cannon that is carried. |

## FilterKind

[Source](../../src/Shvlchck.Effects/Files/SurroundingsValues.cs) · [AI guide](../man/AI-Guide.md#sounds-that-come-from-a-place-and-rooms)

What is between a sound and the listener.

| Value | Behavior |
| --- | --- |
| `Wall` | A wall, through which only deep tones come. |
| `Water` | Water over the head of the listener. |
| `Radio` | A small old loudspeaker. |
| `Telephone` | A telephone, which leaves only what speech needs. |

## FilterValues

[Source](../../src/Shvlchck.Effects/Files/SurroundingsValues.cs) · [AI guide](../man/AI-Guide.md#sounds-that-come-from-a-place-and-rooms)

What changes the tones of a sound, in the file of an effect. `SoundFilters` of `Shvlchck.SoundMaking` uses it.

Use `new FilterValues { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `required FilterKind Kind { get; init; }` | Gets what is between the sound and the listener. |
| `float? Strength { get; init; }` | Gets how much of it there is, or null for all of it. File range is 0 to 1. |
| `float? Low { get; init; }` | Gets the deepest tone that stays, or null for the usual of its kind. File range is 10 to 20000. |
| `float? High { get; init; }` | Gets the highest tone that stays, or null for the usual of its kind. File range is 10 to 20000. |
| `float? Grit { get; init; }` | Gets how much it scratches, or null for the usual of its kind. File range is 0 to 1. |
| `float? Volume { get; init; }` | Gets how loud what is left is, or null for the usual of its kind. File range is 0 to 1. |

## GrassValues

[Source](../../src/Shvlchck.Effects/Files/GrassValues.cs) · [AI guide](../man/AI-Guide.md#wind-grass-trees-and-flags)

The values of grass in the file of an effect. `EffectGrass` uses them.

Use `new GrassValues { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `required string RootColor { get; init; }` | Gets the name of the color at the ground. |
| `required string TipColor { get; init; }` | Gets the name of the color at the tips. |
| `string? DryColor { get; init; }` | Gets the name of the color of dry blades. |
| `float? Dryness { get; init; }` | Gets how many blades are dry, or null for none. File range is 0 to 1. |
| `float? Amount { get; init; }` | Gets how much grass there is, or null for all of it. File range is 0 to 1. |
| `required float Height { get; init; }` | Gets how long the longest blades are. File range is 0.001 to 100. |
| `float? HeightDifference { get; init; }` | Gets how much shorter others are, or null for 0.5. File range is 0 to 1. |
| `required float Width { get; init; }` | Gets how wide a blade is at the ground. File range is 0.0001 to 10. |
| `float? Softness { get; init; }` | Gets how far the wind bends it, or null for 0.7. File range is 0 to 1. |
| `float? Lean { get; init; }` | Gets how far blades lean without wind, or null for 0.4. File range is 0 to 1. |
| `float? Shine { get; init; }` | Gets how much brighter blades get in the wind, or null for 0.5. File range is 0 to 1. |
| `float? FullDistance { get; init; }` | Gets up to where all blades are drawn, or null for 10. File range is 0.1 to 1000. |
| `float? Reach { get; init; }` | Gets where the last blades end, or null for 90. File range is 0.1 to 10000. |

## JellyValues

[Source](../../src/Shvlchck.Effects/Files/JellyValues.cs) · [AI guide](../man/AI-Guide.md#water-weather-slime-and-jelly-in-2d)

The values of jelly in the file of an effect. `EffectJelly` uses them.

Use `new JellyValues { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `required float Softness { get; init; }` | Gets how far it gives way. File range is 0 to 3. |
| `float? WobblesPerSecond { get; init; }` | Gets how often it wobbles in one second, or null for 2.6. File range is 0.2 to 12. |
| `float? HalfSeconds { get; init; }` | Gets after how many seconds it wobbles half as far, or null for 0.35. File range is 0.05 to 10. |
| `string? Color { get; init; }` | Gets the name of the color in which its picture is drawn, or null for that of the picture. |

## MarkShape

[Source](../../src/Shvlchck.Effects/Files/MarksValues.cs) · [AI guide](../man/AI-Guide.md#footprints-tracks-and-fog-that-parts)

What leaves a mark. The kinds are those that a `Graphics.GroundPress` can have.

| Value | Behavior |
| --- | --- |
| `Foot` | A shoe or a paw, one after the other. |
| `Wheel` | A wheel with a tread. |
| `Round` | A ball, or a body that goes through grass or fog. |

## MarksValues

[Source](../../src/Shvlchck.Effects/Files/MarksValues.cs) · [AI guide](../man/AI-Guide.md#footprints-tracks-and-fog-that-parts)

The marks that something leaves in the ground, in the grass or in the fog of an effect file. `EffectMarks` uses them.

Use `new MarksValues { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `required MarkShape Shape { get; init; }` | Gets what leaves them. |
| `required float Width { get; init; }` | Gets how wide they are. File range is 0.01 to 10. |
| `float? Depth { get; init; }` | Gets how deep they are, or null for 0.05. File range is 0 to 2. |
| `float? Edge { get; init; }` | Gets how high the ground rises beside them, or null for 0.35. File range is 0 to 1. |
| `float? Flatness { get; init; }` | Gets how flat grass lies, or null for 1. File range is 0 to 1. |
| `float? Seconds { get; init; }` | Gets how long they stay, or null for always, and in fog for 6. File range is 0.1 to 36000. |

## MaterialValues

[Source](../../src/Shvlchck.Effects/Files/MaterialValues.cs) · [AI guide](../man/AI-Guide.md#metal-glass-wood-and-ground)

The values of a material in the file of an effect. `EffectSurface` uses them.

Use `new MaterialValues { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `required string Color { get; init; }` | Gets the name of its color. |
| `required float Roughness { get; init; }` | Gets how rough it is. File range is 0 to 1. |
| `float? Metalness { get; init; }` | Gets how much of it is metal, or null for none. File range is 0 to 1. |
| `float? Coat { get; init; }` | Gets how much of it has a clear coat, or null for none. File range is 0 to 1. |
| `SurfacePattern? Pattern { get; init; }` | Gets what covers it, or null for one color. |
| `string? PatternColor { get; init; }` | Gets the name of the second color of the pattern. |
| `float? PatternStrength { get; init; }` | Gets how strongly the colors of the pattern differ, or null for 1. File range is 0 to 1. |
| `float? PatternSize { get; init; }` | Gets how large the pattern is, or null for 0.1. File range is 0.001 to 1000. |
| `float? Bumps { get; init; }` | Gets how deep the bumps are, or null for none. File range is 0 to 4. |
| `float? Wetness { get; init; }` | Gets how wet it is, or null for dry. File range is 0 to 1. |
| `string? GlowColor { get; init; }` | Gets the name of the color in which it shines by itself. |
| `float? GlowStrength { get; init; }` | Gets how strongly it shines by itself, or null for not at all. File range is 0 to 100. |
| `float? FlowSpeed { get; init; }` | Gets how fast lava moves, or null for 1. File range is 0 to 20. |
| `float? Clearness { get; init; }` | Gets how clear it is, or null for solid. File range is 0 to 1. |
| `float? Thickness { get; init; }` | Gets how thick the glass is, or null for 0.1. File range is 0.001 to 1000. |
| `float? Bending { get; init; }` | Gets how strongly glass bends what is behind it, or null for 1. File range is 0 to 3. |

## MovementKind

[Source](../../src/Shvlchck.Effects/Files/SurroundingsValues.cs) · [AI guide](../man/AI-Guide.md#sounds-that-come-from-a-place-and-rooms)

How something that makes a sound moves.

| Value | Behavior |
| --- | --- |
| `Still` | It stays where it is. |
| `Pass` | It goes by in a straight line, such as a car. |
| `Circle` | It goes around the listener. |
| `Wander` | It flies here and there, such as a bee. |

## MovementValues

[Source](../../src/Shvlchck.Effects/Files/SurroundingsValues.cs) · [AI guide](../man/AI-Guide.md#sounds-that-come-from-a-place-and-rooms)

How the thing that makes a sound moves around the listener, in the file of an effect. `SoundMovement` uses it.

Use `new MovementValues { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `required MovementKind Kind { get; init; }` | Gets how it moves. |
| `required float Distance { get; init; }` | Gets how far away it is, in meters. File range is 0.1 to 20000. |
| `float? Speed { get; init; }` | Gets how fast it is, in meters each second, or null for something that stands still. File range is 0.1 to 200. |
| `required float Reach { get; init; }` | Gets how far away it is heard, in meters. File range is 0.5 to 50000. |

## RoomValues

[Source](../../src/Shvlchck.Effects/Files/SurroundingsValues.cs) · [AI guide](../man/AI-Guide.md#sounds-that-come-from-a-place-and-rooms)

What a room sounds like, in the file of an effect. `SoundRooms` of the library `Shvlchck.SoundMaking` uses it.

Use `new RoomValues { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `required float Size { get; init; }` | Gets how wide and high the room is, in meters. File range is 1 to 100. |
| `required float Hardness { get; init; }` | Gets how hard its walls are, from 0 to 1. File range is 0 to 1. |
| `required float Strength { get; init; }` | Gets how loud its echo is, from 0 to 1. File range is 0 to 1. |
| `float? Length { get; init; }` | Gets how long the room is, in meters, or null for as long as it is wide. File range is 1 to 200. |

## SceneChangeForm

[Source](../../src/Shvlchck.Effects/Files/PictureValues.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

How one picture becomes the next. The numbers are those of `Graphics.ChangeForm`.

| Value | Behavior |
| --- | --- |
| `Fade = 0` | The new picture comes softly. |
| `Circle = 1` | A circle grows. |
| `Wipe = 2` | The new picture comes from one side. |
| `BigPixels = 3` | The pixels grow and shrink again. |
| `Melting = 4` | The old picture runs down like wax. |
| `Blinds = 5` | The slats of a blind turn. |
| `Slash = 6` | A cut goes through the old picture. |
| `Burning = 7` | The old picture burns away. |
| `Shattering = 8` | The old picture breaks like glass. |
| `TvOff = 9` | An old TV goes out and on again. |

## ScreenForm

[Source](../../src/Shvlchck.Effects/Files/PictureValues.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

What the whole picture looks like.

| Value | Behavior |
| --- | --- |
| `Tv` | The screen of an old TV. |
| `Signal` | A bad signal, with rows that slip. |
| `Film` | An old film with scratches. |
| `Fringes` | Colors that come apart. |
| `Danger` | Danger that creeps in from the edges. |
| `NightVision` | Glasses for the night. |
| `Fisheye` | A very wide, round lens. |
| `BigPixels` | Few and large pixels. |
| `Rain` | Rain drops on the lens. |
| `Frost` | Frost on the lens. |

## ScreenValues

[Source](../../src/Shvlchck.Effects/Files/PictureValues.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

The values of a look of the whole picture in the file of an effect. `EffectScreen` uses them.

Use `new ScreenValues { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `required ScreenForm Form { get; init; }` | Gets what the picture looks like. |
| `float? Strength { get; init; }` | Gets how much of it is seen, or null for all of it. File range is 0 to 1. |
| `float? GrowSeconds { get; init; }` | Gets how long it takes to come and to go, in seconds, or null for at once. File range is 0.01 to 60. |
| `bool? CoversTexts { get; init; }` | Gets whether texts and menus change too, or null for no. |
| `string? Color { get; init; }` | Gets the name of the color, or null for the usual one. |
| `float? Curve { get; init; }` | Gets how curved the screen of a TV is, or null for 0.5. File range is 0 to 1. |
| `float? Lines { get; init; }` | Gets how dark the lines of a TV are, or null for 0.5. File range is 0 to 1. |
| `int? LineCount { get; init; }` | Gets how many rows a TV has, or null for 240. File range is 60 to 540. |
| `float? Softness { get; init; }` | Gets how soft the picture of a TV is, or null for 0.5. File range is 0 to 1. |
| `float? Stripes { get; init; }` | Gets how clearly the colored stripes of a TV are seen, or null for 0.4. File range is 0 to 1. |
| `float? Band { get; init; }` | Gets how clearly a brighter band moves down a TV, or null for 0.4. File range is 0 to 1. |
| `float? DarkEdge { get; init; }` | Gets how dark the edge of a TV or a film is, or null for 0.5. File range is 0 to 1. |
| `float? Slip { get; init; }` | Gets how far the rows of a broken signal slip, or null for 0.6. File range is 0 to 1. |
| `float? Fringes { get; init; }` | Gets how far the colors of a broken signal come apart, or null for 0.5. File range is 0 to 1. |
| `float? Blocks { get; init; }` | Gets how many blocks of a broken signal are wrong, or null for 0.5. File range is 0 to 1. |
| `float? Grain { get; init; }` | Gets how much grain a film or night vision has, or null for 0.5. File range is 0 to 1. |
| `float? Scratches { get; init; }` | Gets how many scratches a film has, or null for 0.5. File range is 0 to 1. |
| `float? Unrest { get; init; }` | Gets how unsteady a film is, or null for 0.5. File range is 0 to 1. |
| `float? InMiddle { get; init; }` | Gets how much of the color fringes is also in the middle, or null for none. File range is 0 to 1. |
| `float? Reach { get; init; }` | Gets how far the danger reaches into the picture, or null for 0.5. File range is 0 to 1. |
| `float? Ragged { get; init; }` | Gets how ragged the border of the danger is, or null for 0.6. File range is 0 to 1. |
| `float? Beats { get; init; }` | Gets how many times in one second the danger beats, or null for 1. File range is 0 to 2. |
| `float? BeatStrength { get; init; }` | Gets how strong the beat of the danger is, or null for 0.6. File range is 0 to 1. |
| `float? Boost { get; init; }` | Gets how much brighter night vision makes dark places, or null for 0.6. File range is 0 to 1. |
| `float? Glasses { get; init; }` | Gets how much of the round edge of the glasses is seen, or null for all of it. File range is 0 to 1. |
| `int? Rows { get; init; }` | Gets how many big pixels are above each other, or null for 180. File range is 8 to 1080. |
| `int? ColorSteps { get; init; }` | Gets how many steps of brightness each color has, or null for all of them. File range is 2 to 64. |
| `float? DropSize { get; init; }` | Gets how large the rain drops are, or null for 1. File range is 0.25 to 4. |
| `float? DropSpeed { get; init; }` | Gets how fast the drops run down, or null for 1. File range is 0 to 3. |
| `float? Mist { get; init; }` | Gets how misty the lens is between the drops, or null for 0.5. File range is 0 to 1. |
| `float? Needles { get; init; }` | Gets how clearly the needles of the frost are seen, or null for 0.7. File range is 0 to 1. |
| `float? Thickness { get; init; }` | Gets how much the frost hides, or null for 0.8. File range is 0 to 1. |

## SlimeValues

[Source](../../src/Shvlchck.Effects/Files/SlimeValues.cs) · [AI guide](../man/AI-Guide.md#water-weather-slime-and-jelly-in-2d)

The values of slime in the file of an effect. `EffectSlime` uses them.

Use `new SlimeValues { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `required string Color { get; init; }` | Gets the name of the color of the slime. |
| `string? EdgeColor { get; init; }` | Gets the name of the color of its edge, or null for a dark green. |
| `string? ShineColor { get; init; }` | Gets the name of the color of the light on it, or null for a pale green. |
| `required int Drops { get; init; }` | Gets of how many drops the puddle is made. File range is 1 to 32. |
| `required float DropSize { get; init; }` | Gets how large the drops are. File range is 0.02 to 100. |
| `required float Width { get; init; }` | Gets how wide the puddle is. File range is 0.1 to 1000. |
| `float? Rise { get; init; }` | Gets how high lumps rise out of it, or null for 0.6. File range is 0 to 100. |
| `float? DripSeconds { get; init; }` | Gets after how many seconds a drop falls from the ceiling, or null for never. File range is 0.5 to 600. |
| `float? Clearness { get; init; }` | Gets how far one can see through it, or null for 0.2. File range is 0 to 1. |
| `float? EdgeWidth { get; init; }` | Gets how wide its edge is, or null for 0.06. File range is 0 to 10. |
| `float? Shine { get; init; }` | Gets how strong the light on it is, or null for 0.8. File range is 0 to 1. |
| `float? Heat { get; init; }` | Gets how much of it glows, or null for none. File range is 0 to 1. |
| `float? Brightness { get; init; }` | Gets how bright what glows is, or null for 1. File range is 0 to 20. |
| `float? Halo { get; init; }` | Gets how strong the soft light around what glows is, or null for none. File range is 0 to 1. |

## SoundGround

[Source](../../src/Shvlchck.Effects/Files/SoundValues.cs) · [AI guide](../man/AI-Guide.md#sounds-that-are-made-while-they-play)

What rain falls on, a foot steps on, something hits, or wind blows through.

| Value | Behavior |
| --- | --- |
| `Leaves` | Leaves on a tree or on the ground. |
| `Grass` | Grass. |
| `Stone` | Stone, a street or tiles. |
| `Wood` | Wood, such as boards. |
| `Metal` | Metal, such as a tin roof or a grating. |
| `Cloth` | Cloth, such as a tent, an umbrella or a jacket. |
| `Water` | Water, such as a puddle or a lake. |
| `Gravel` | Small stones. |
| `Sand` | Dry sand. |
| `Mud` | Wet earth. |
| `Snow` | Snow. |
| `Glass` | Glass. |

## SoundKind

[Source](../../src/Shvlchck.Effects/Files/SoundValues.cs) · [AI guide](../man/AI-Guide.md#sounds-that-are-made-while-they-play)

What is heard. The kinds up to `Motor` go on until the game stops them.

| Value | Behavior |
| --- | --- |
| `Rain` | Rain, from single drops to a roar. |
| `Wind` | Wind, which can howl and rustle. |
| `Stream` | Water that runs, from a trickle to rapids. |
| `Waves` | Waves on a beach. |
| `Drops` | Drops that fall into water. |
| `Fire` | A fire with its crackles. |
| `Buzz` | An insect that flies, such as a bee. |
| `Motor` | A motor with its tires, such as a car. |
| `Thunder` | Thunder, near or far. |
| `Blast` | An explosion. |
| `Rocket` | A rocket that whistles on its way up. |
| `Step` | One step of a person. |
| `Hit` | One thing that hits another one. |
| `Swing` | Something that swings through the air. |
| `Magic` | A spell. |
| `Reward` | A few notes that say well done. |

## SoundMovement

[Source](../../src/Shvlchck.Effects/Files/SoundMovement.cs) · [AI guide](../man/AI-Guide.md#sounds-that-come-from-a-place-and-rooms)

Says where something is that makes a sound and moves, such as a bee or a car that goes by. The same time always gives the same place, so a game only has to count seconds.

Read `SoundRecipe.Movement` from [SoundMaking](Shvlchck.SoundMaking.md#soundrecipe).

| Member | Behavior |
| --- | --- |
| `float Reach { get; }` | Gets how far away it is still heard, in meters. |
| `Vector2 Find(float seconds)` | Finds where it is. `seconds` — The time since its beginning. Returns how many meters it is to the right of the listener, and how many ahead. |

## SoundValues

[Source](../../src/Shvlchck.Effects/Files/SoundValues.cs) · [AI guide](../man/AI-Guide.md#sounds-that-are-made-while-they-play)

The values of a sound that is made while it plays, in the file of an effect. `SoundRecipe` of the library `Shvlchck.SoundMaking` uses them. Each value means the same in every kind of sound. `SoundRules` knows which kind uses which values.

Use `new SoundValues { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `required SoundKind Kind { get; init; }` | Gets what is heard. |
| `SoundGround? Ground { get; init; }` | Gets what the sound is made on, or null for the usual one. |
| `float? Volume { get; init; }` | Gets how loud it is, or null for 1. File range is 0 to 1. |
| `float? Strength { get; init; }` | Gets how much of it there is, or null for the usual. File range is 0 to 1. |
| `float? Size { get; init; }` | Gets how large that is what makes the sound, or null for 1. File range is 0.1 to 10. |
| `float? Seconds { get; init; }` | Gets how long it takes, or null for the usual of its kind. File range is 0.05 to 60. |
| `float? Distance { get; init; }` | Gets how far away it is, or null for the usual of its kind. File range is 1 to 20000. |
| `float? Grains { get; init; }` | Gets about how many single sounds are in one second, or null for the usual of its kind. File range is 0 to 2000. |
| `float? Rush { get; init; }` | Gets how much even rushing there is, or null for 0.5. File range is 0 to 1. |
| `float? Low { get; init; }` | Gets the lowest tones that are left, or null for all. File range is 20 to 20000. |
| `float? High { get; init; }` | Gets the highest tones that are left, or null for all. File range is 20 to 20000. |
| `float? Tone { get; init; }` | Gets how clearly one hears a single tone, or null for the usual of its kind. File range is 0 to 1. |
| `float? Pitch { get; init; }` | Gets how high that tone is, or null for the usual of its kind. File range is 20 to 8000. |
| `float? Rise { get; init; }` | Gets by how much the tone rises until the end, or null for the usual of its kind. File range is -48 to 48. |
| `IReadOnlyList<float>? Notes { get; init; }` | Gets the notes, or null for the usual of its kind. File range is -36 to 48. |
| `float? Gusts { get; init; }` | Gets how much it comes and goes, or null for the usual of its kind. File range is 0 to 1. |
| `float? Width { get; init; }` | Gets how wide it is from left to right, or null for the usual of its kind. File range is 0 to 1. |
| `float? Variety { get; init; }` | Gets how different it is each time, or null for 0.5. File range is 0 to 1. |

## SurfacePattern

[Source](../../src/Shvlchck.Effects/Files/MaterialValues.cs) · [AI guide](../man/AI-Guide.md#metal-glass-wood-and-ground)

What covers a material.

| Value | Behavior |
| --- | --- |
| `Wood` | The rings and fibers of a trunk that lies from left to right in the thing. |
| `Scratches` | Thin scratches in all directions. |
| `Brushed` | Very fine lines, such as on brushed steel. |
| `Stone` | Raw rock. |
| `Cracks` | Broken plates with cracks between them, which can glow. |
| `Gravel` | Pebbles. |
| `Grass` | A short lawn. |
| `Paving` | Rows of cut stones. |
| `Soil` | Crumbs of earth. |
| `Lava` | A dark crust that slowly moves on something hot. |

## WaterValues

[Source](../../src/Shvlchck.Effects/Files/WaterValues.cs) · [AI guide](../man/AI-Guide.md#water-that-mirrors-the-world)

The values of water in the file of an effect. `EffectWater` uses them, and `EffectSideWater` in a flat view.

Use `new WaterValues { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `required string DeepColor { get; init; }` | Gets the name of the color of deep water. |
| `required float ClearDistance { get; init; }` | Gets the way through the water on which half of the light gets lost. File range is 0.001 to 100000. |
| `float? Mirror { get; init; }` | Gets how strongly it mirrors, or null for 1. File range is 0 to 1. |
| `float? MirrorSize { get; init; }` | Gets how wide and high the picture in the mirror is, or null for 0.5. File range is 0.1 to 1. |
| `required float RippleStrength { get; init; }` | Gets how steep the ripples are. File range is 0 to 1. |
| `float? RippleSize { get; init; }` | Gets how long the largest ripples are, or null for 1.2. File range is 0.01 to 1000. |
| `float? RippleSpeed { get; init; }` | Gets how fast the ripples run, or null for 0.7. File range is 0 to 100. |
| `float? Gusts { get; init; }` | Gets how much the wind comes in gusts, or null for 0.6. File range is 0 to 1. |
| `float? GustSize { get; init; }` | Gets how wide a gust is, or null for 9. File range is 0.1 to 10000. |
| `float? Bending { get; init; }` | Gets how much the ground is bent, or null for 1. File range is 0 to 1. |
| `float? Glitter { get; init; }` | Gets how strongly the lights glitter, or null for 1. File range is 0 to 10. |
| `float? ShoreDepth { get; init; }` | Gets how deep the water is where its edge has faded in, or null for 0.08. File range is 0 to 1000. |
| `float? RingSpeed { get; init; }` | Gets how fast rings run, or null for 1.5. File range is 0.01 to 1000. |
| `float? RingHalfSeconds { get; init; }` | Gets after how many seconds rings are half as high, or null for 1.2. File range is 0.01 to 600. |
| `float? LightPatterns { get; init; }` | Gets how strong the net of light on the ground is, or null for none. File range is 0 to 1. |
| `float? WaveHeight { get; init; }` | Gets how high the large waves are, or null for water without them. File range is 0 to 1000. |
| `float? WaveLength { get; init; }` | Gets how far it is from one large wave to the next. File range is 0.1 to 10000. |
| `float? WaveSteepness { get; init; }` | Gets how sharp the tops of the waves are, or null for 0.6. File range is 0 to 1. |
| `float? WaveDegrees { get; init; }` | Gets where the waves run to, or null for 0. File range is -360 to 360. |
| `float? WaveSpread { get; init; }` | Gets how much the directions of the waves differ, or null for 60. File range is 0 to 360. |
| `float? FlowSpeed { get; init; }` | Gets how fast a river flows, or null for water that stands still. File range is 0 to 100. |
| `float? Foam { get; init; }` | Gets how much foam there is, or null for 1. File range is 0 to 3. |
| `string? FoamColor { get; init; }` | Gets the name of the color of foam, or null for nearly white. |
| `string? CrestColor { get; init; }` | Gets the name of the color of the light in the tops of waves, or null for a green blue. |
| `string? LineColor { get; init; }` | Gets the name of the color of the line along the surface, or null for a pale blue. |
| `float? Tint { get; init; }` | Gets how much of the deep color is everywhere under water, or null for 0.3. File range is 0 to 1. |
| `float? MirrorReach { get; init; }` | Gets how far down the mirror picture is half as strong, or null for 2. File range is 0.01 to 10000. |
| `float? SurfaceDepth { get; init; }` | Gets how much of the surface is seen from slightly above, or null for none. File range is 0 to 1000. |
| `float? Beams { get; init; }` | Gets how strong the beams of light from above are, or null for none. File range is 0 to 1. |
| `float? Splash { get; init; }` | Gets how high a splash is, or null for 1. File range is 0 to 5. |

## WeatherKind

[Source](../../src/Shvlchck.Effects/Files/WeatherValues.cs) · [AI guide](../man/AI-Guide.md#rain-snow-and-thunderstorms)

What falls in a weather. The kinds are those of `Graphics.FallingKind`, in the same order, and then fog.

| Value | Behavior |
| --- | --- |
| `Rain` | Fast streaks that splash. |
| `Hail` | Balls of ice that bounce once. |
| `Snow` | Slow white flakes. |
| `Ash` | Slow dark flakes, some of which can glow. |
| `Fog` | Nothing falls, and fog lies on the ground of a flat view. |

## WeatherValues

[Source](../../src/Shvlchck.Effects/Files/WeatherValues.cs) · [AI guide](../man/AI-Guide.md#rain-snow-and-thunderstorms)

The values of a weather in the file of an effect. `EffectWeather` uses them, and `EffectFlatWeather` in a flat view.

Use `new WeatherValues { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `required WeatherKind Kind { get; init; }` | Gets what falls, or fog. |
| `required float Amount { get; init; }` | Gets how much falls. File range is 0 to 1. |
| `float? DropSize { get; init; }` | Gets how large drops or flakes are, or null for 1. File range is 0.1 to 10. |
| `float? FallSpeed { get; init; }` | Gets how fast they fall, or null for 1. File range is 0.1 to 10. |
| `float? Sway { get; init; }` | Gets how far flakes sway, or null for 1. File range is 0 to 10. |
| `float? Glow { get; init; }` | Gets how much of the ash glows, or null for none. File range is 0 to 1. |
| `string? Color { get; init; }` | Gets the name of the color of what falls, or null for the usual one. |
| `float? Wetness { get; init; }` | Gets how wet the world gets, or null for as wet as it can. File range is 0 to 1. |
| `float? Puddles { get; init; }` | Gets how much of flat ground is under water in the end, or null for 0.4. File range is 0 to 1. |
| `float? Cover { get; init; }` | Gets how white the world gets, or null for as white as it can. File range is 0 to 1. |
| `string? CoverColor { get; init; }` | Gets the name of the color of what lies on the ground, or null for snow white. |
| `float? SecondsToChange { get; init; }` | Gets how long the world takes to change, or null for 30. File range is 0.1 to 3600. |
| `float? SecondsToEnd { get; init; }` | Gets how long the world takes to be dry and green again, or null for 120. File range is 0.1 to 36000. |
| `float? Clouds { get; init; }` | Gets how much of the sky its clouds cover, or null to leave the sky as it is. File range is 0 to 1. |
| `float? Darkness { get; init; }` | Gets how dark it gets, or null for no darker. File range is 0 to 1. |
| `float? Haze { get; init; }` | Gets how much the haze hides, or null to leave the haze as it is. File range is 0 to 1. |
| `string? HazeColor { get; init; }` | Gets the name of the color of the haze, or null for that of the horizon. |
| `float? HazeStart { get; init; }` | Gets how far away the haze begins, or null for at once. File range is 0 to 10000. |
| `float? HazeHalf { get; init; }` | Gets after how many more units half of the view is hidden, or null for 40. File range is 0.1 to 10000. |
| `float? Lightning { get; init; }` | Gets about how often lightning strikes in one minute, or null for never. File range is 0 to 20. |
| `string? LightningColor { get; init; }` | Gets the name of the color of the light of lightning, or null for a bluish white. |
| `float? LightningLight { get; init; }` | Gets how bright lightning lights the clouds and the world, or null for 1. File range is 0 to 3. |
| `float? LightningNear { get; init; }` | Gets how near lightning strikes at least, or null for 90. File range is 1 to 10000. |
| `float? LightningFar { get; init; }` | Gets how far away lightning strikes at most, or null for 500. File range is 1 to 10000. |
| `string? Thunder { get; init; }` | Gets the file with the sound of thunder, or null for none. |
| `float? FogHeight { get; init; }` | Gets how high the fog reaches, or null for all of the view. File range is 0.05 to 1000. |
| `float? FogSize { get; init; }` | Gets how large the lumps of the fog are, or null for 3. File range is 0.1 to 1000. |
| `float? CoverDepth { get; init; }` | Gets how high snow lies in the end, or null for 0.25. File range is 0 to 100. |

## WindValues

[Source](../../src/Shvlchck.Effects/Files/WindValues.cs) · [AI guide](../man/AI-Guide.md#wind-grass-trees-and-flags)

The values of a wind in the file of an effect. `EffectWind` uses them.

Use `new WindValues { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `required float Speed { get; init; }` | Gets how fast it blows on average. File range is 0 to 100. |
| `float? Degrees { get; init; }` | Gets where it blows to, or null for the right. File range is 0 to 360. |
| `float? Gusts { get; init; }` | Gets how uneven it is, or null for 0.5. File range is 0 to 1. |
| `float? GustSize { get; init; }` | Gets how far it is from one gust to the next, or null for 14. File range is 0.1 to 1000. |
| `float? Haze { get; init; }` | Gets how much of far things its dust hides, or null for no dust. File range is 0 to 1. |
| `string? HazeColor { get; init; }` | Gets the name of the color of the dust. |
| `float? HazeStart { get; init; }` | Gets how far away the dust begins to hide things, or null for at once. File range is 0 to 10000. |
| `float? HazeHalf { get; init; }` | Gets after how many more units half of the view is hidden, or null for 10. File range is 0.1 to 10000. |
