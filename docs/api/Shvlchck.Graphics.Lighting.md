❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Graphics · light and visual effects</h1>

</div>

These types configure lighting, color changes, distortion and procedural shapes. It uses [Shvlchck.Core](Shvlchck.Core.md) and Shvlchck.Platform for window and graphics-card access.

Graphics reference pages: [drawing and resources](Shvlchck.Graphics.md), [cameras, meshes and motion](Shvlchck.Graphics.Space.md).

| Type | What it does |
| --- | --- |
| [Light](#light) | The light on a picture's meshes and lit sprites: one that shines everywhere from the same direction, like the sun, and a softer one that comes from everywhere. |
| [Sky](#sky) | A sky behind everything, whose color changes from the horizon to the top. |
| [Haze](#haze) | The haze in the air, which takes the color from what is far away and gives it its own. |
| [WorldEffects](#worldeffects) | What `Frame.UseEffects` does to the colors of the world: light, a mood, dark corners and a flash. |
| [ColorMood](#colormood) | Changes all colors of the world a little, to make them warmer, colder, paler or stronger. |
| [Lamp](#lamp) | A light with a place in the world. |
| [LampFlicker](#lampflicker) | How a flame changes its brightness: slowly and unevenly. |
| [Glow](#glow) | How a sprite or a text shines by itself in a picture with `WorldEffects` or `BrightLight`. |
| [BrightLight](#brightlight) | Lets the light in the world be brighter than white, and says how a screen shows it. |
| [EyeAdaptation](#eyeadaptation) | Makes a picture slowly brighter in the dark and darker in bright light, as eyes do. |
| [BackgroundBlur](#backgroundblur) | Blurs what is far away, as the lens of a camera does. |
| [Bend](#bend) | A place that bends the picture behind it, such as hot air or the ring of a blast. |
| [BendShape](#bendshape) | How a `Bend` moves what is behind it. |
| [Painting](#painting) | Something soft that the graphics card paints by itself, without a texture: a cloud of smoke or fire, a glow, a ring or a star. |
| [PaintingPattern](#paintingpattern) | What a `Painting` shows. |
| [PaintingLook](#paintinglook) | How a `Painting` or a `Ribbon` is drawn: soft like a photo, with hard edges like a cartoon, or in pixel art. |
| [Ribbon](#ribbon) | A band along a way, such as the light behind a sword or a rocket. |
| [RibbonPoint](#ribbonpoint) | One place on the way of a `Ribbon`. |
| [ViewShake](#viewshake) | A view that shakes for a moment and calms down, such as when something heavy hits the ground. |

## Light

[Source](../../src/Shvlchck.Graphics/Light.cs) · [AI guide](../man/AI-Guide.md#light-and-shadows)

The light on a picture's meshes and lit sprites: one that shines everywhere from the same direction, like the sun, and a softer one that comes from everywhere. Use it with `Frame.UseLight`. A surface that gets a full light of 1 from the two together shows exactly the color of its texture. Strengths are added up the way real light is, so the result looks right to the eye. More than 1 makes the surface brighter than its texture. Only a picture with `Frame.UseBrightLight` can show more than white. A new light comes from the upper left behind the viewer, and is a good start for most games.

Construct with `new Light()`.

| Member | Behavior |
| --- | --- |
| `Vector3 Direction { get; set; }` | Gets or sets the way that the light travels. (0, -1, 0) shines straight down. The length makes no difference. `ArgumentException` — Thrown when the value is not a direction, such as when all its parts are 0. Defaults to `Vector3.Normalize(new Vector3(0.4f, -1f, -0.5f))`. |
| `Color Color { get; set; } = Color.White` | Gets or sets the color of the light with a direction. Its alpha makes no difference. |
| `float Strength { get; set; }` | Gets or sets how much light a surface gets when it faces the light directly. 0 turns this light off. `ArgumentOutOfRangeException` — Thrown when the strength is not an ordinary number of at least 0. Defaults to `0.8f`. |
| `Color AmbientColor { get; set; } = Color.White` | Gets or sets the color of the light from everywhere. Its alpha makes no difference. |
| `float AmbientStrength { get; set; }` | Gets or sets how much light every surface gets, also in a shadow and on the side that faces away. `ArgumentOutOfRangeException` — Thrown when the strength is not an ordinary number of at least 0. Defaults to `0.25f`. |
| `bool HasShadows { get; set; } = true` | Gets or sets whether things throw shadows. Solid lit meshes and `SpriteFacing.Upright` sprites throw shadows, and every lit mesh and sprite shows them. A `Lamp` throws none. |
| `float? ShadowDistance { get; set; }` | Gets or sets how far from the camera's target shadows are drawn, or null for twice the height that the camera shows there. Shadows fade out just before this distance. A smaller distance makes their edges sharper. Set it when the camera zooms, because the edges move a little whenever the distance changes. `ArgumentOutOfRangeException` — Thrown when the distance is not an ordinary number above 0. |
| `Vector3? TurnAxis { get; set; }` | Gets or sets the axis around which the light turns, or null for a light that stays or turns in no order. Set it for a sun that moves, and keep it the same. The edges of the shadows then move only the way that the shadows go, and do not crawl to the side. `TimeOfDay` sets it. Only the part of it that is at a right angle to `Direction` counts. `ArgumentException` — Thrown when the value is not a direction, such as when all its parts are 0. |

*Not compiled.*

```csharp
frame.UseLight(new Light { AmbientStrength = 0.4f });
```

## Sky

[Source](../../src/Shvlchck.Graphics/Sky.cs) · [AI guide](../man/AI-Guide.md#sky-and-haze)

A sky behind everything, whose color changes from the horizon to the top. Use it with `Frame.UseSky`. It turns with the camera and is infinitely far away. It takes the place of the color from `Frame.Clear`. No light changes it. A new sky is that of a clear day.

Construct with `new Sky()`.

| Member | Behavior |
| --- | --- |
| `Color TopColor { get; set; } = new(0.25f, 0.5f, 0.85f)` | Gets or sets the color straight above. The sky is always solid, so the alpha makes no difference. |
| `Color HorizonColor { get; set; } = new(0.8f, 0.88f, 0.95f)` | Gets or sets the color at the horizon. A `Haze` without a color of its own has this one. |
| `Color GroundColor { get; set; } = new(0.55f, 0.6f, 0.62f)` | Gets or sets the color straight below, where a game draws no ground. |
| `float HorizonDegrees { get; set; }` | Gets or sets how many degrees above and below the horizon half of its color is gone. At twice as many degrees, a quarter is left. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. Defaults to `12f`. |
| `SkySun? Sun { get; set; }` | Gets or sets the sun, or null for none. It takes the place of the one from `BrightLight.SunBrightness`. |
| `SkyMoon? Moon { get; set; }` | Gets or sets the moon, or null for none. |
| `SkyStars? Stars { get; set; }` | Gets or sets the stars, or null for none. |
| `SkyClouds? Clouds { get; set; }` | Gets or sets the clouds, or null for a clear sky. |
| `SkyNorthernLights? NorthernLights { get; set; }` | Gets or sets the northern lights, or null for none. |
| `SkyShootingStars? ShootingStars { get; set; }` | Gets or sets the shooting stars, or null for none. |
| `SkyRainbow? Rainbow { get; set; }` | Gets or sets the rainbow, or null for none. It needs a `Sun`. |
| `SkyFlash? Flash { get; set; }` | Gets or sets the lightning that lights its `Clouds` from inside, or null for none. |
| `float Seconds { get; set; }` | Gets or sets for how many seconds everything on it has moved. Add the length of a step in each step. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |

*Not compiled.*

```csharp
frame.UseSky(new Sky());
```

## Haze

[Source](../../src/Shvlchck.Graphics/Haze.cs) · [AI guide](../man/AI-Guide.md#sky-and-haze)

The haze in the air, which takes the color from what is far away and gives it its own. Use it with `Frame.UseHaze`. It gets denser as real air does: every stretch of the same length halves what is left of a color. So there is no line at which things disappear.

Construct with `new Haze()`.

| Member | Behavior |
| --- | --- |
| `Color? Color { get; set; }` | Gets or sets the color, or null for that of the horizon of the `Sky`. Without a sky, null is the color from `Frame.Clear`. The alpha makes no difference. |
| `float StartDistance { get; set; }` | Gets or sets how far from the camera the haze begins, in units of the world. `ArgumentOutOfRangeException` — Thrown when the distance is not an ordinary number of at least 0. Defaults to zero. |
| `float HalfDistance { get; set; }` | Gets or sets how far behind `StartDistance` half of a color is gone. At twice as far, a quarter is left. `ArgumentOutOfRangeException` — Thrown when the distance is not an ordinary number above 0. Defaults to `100f`. |
| `float MostHaze { get; set; }` | Gets or sets how much of a color the haze takes at most, from 0 to 1. Below 1, far things stay visible in front of the sky. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. Defaults to `1f`. |

*Not compiled.*

```csharp
frame.UseHaze(new Haze { StartDistance = 8f, HalfDistance = 12f });
```

## WorldEffects

[Source](../../src/Shvlchck.Graphics/WorldEffects.cs) · [AI guide](../man/AI-Guide.md#night-lamps-and-glow)

What `Frame.UseEffects` does to the colors of the world: light, a mood, dark corners and a flash. New effects change nothing. The light is 1 everywhere, so every color is exactly as in its file. They count for sprites, texts and meshes of the world. What is drawn on the screen always keeps its colors. Everything here can change from one picture to the next.

Construct with `new WorldEffects()`.

| Member | Behavior |
| --- | --- |
| `Color LightColor { get; set; } = Color.White` | Gets or sets the light that is everywhere, also where no `Lamp` shines. White is full light. Something white looks exactly like this color. A dark blue makes a night, and a pale yellow an evening. The alpha makes no difference. |
| `ColorMood Mood { get; set; }` | Gets or sets the mood of the colors. `ArgumentException` — Thrown when the assigned mood is `default`, which was never made, or has an invalid number. The initial value is `ColorMood.None`. Defaults to `ColorMood.None`. |
| `float DarkCorners { get; set; }` | Gets or sets how much darker the corners of the picture are, from 0 for no change to 1 for black corners. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. Defaults to zero. |
| `Color Flash { get; set; } = Color.White with { Alpha = 0f }` | Gets or sets a color over the whole world. Its alpha says how much of the world it covers, and 0 is no flash. For a flash, set it and lower its alpha in each step. Never flash more than three times in one second, because that can make people with epilepsy ill. |
| `float HaloStrength { get; set; }` | Gets or sets how strong all halos are. 0 turns them off, and 1 is a good start. `ArgumentOutOfRangeException` — Thrown when the strength is not an ordinary number of at least 0. Defaults to `1f`. |
| `float HaloReach { get; set; }` | Gets or sets how far a halo reaches around what shines, in units of the world. With a perspective camera, it is that far at the camera's target. `ArgumentOutOfRangeException` — Thrown when the distance is not an ordinary number above 0. Defaults to `1f`. |
| `int? LastLayer { get; set; }` | Gets or sets the highest draw layer that the effects change, or null for all of them. Higher layers are drawn afterwards and keep their colors, such as health bars above people. |
| `float BlackAndWhite { get; set; }` | Gets or sets how much of the world is only black and white with hard edges, from 0 for no change to 1 for nothing else. What is brighter than the picture is on the whole gets white. It is for the moment of a heavy hit, for a few hundredths of a second. It counts as a flash: never use it more than three times in one second, and leave it out for players who want calm effects. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `bool IsBlackAndWhiteSwapped { get; set; }` | Gets or sets whether black and white change places, so that what is bright gets black. |

*Not compiled.*

```csharp
frame.UseEffects(new WorldEffects { LightColor = new Color(0.2f, 0.3f, 0.5f) });
```

## ColorMood

[Source](../../src/Shvlchck.Graphics/ColorMood.cs) · [AI guide](../man/AI-Guide.md#night-lamps-and-glow)

Changes all colors of the world a little, to make them warmer, colder, paler or stronger. Use it with `WorldEffects.Mood`.

Construct with `ColorMood(Color Tint, float Colorfulness = 1f, float Contrast = 1f)`.

- `Tint` — The color that every color is multiplied by. White changes nothing, and a pale orange is warm.
- `Colorfulness` — How strong the colors are. 1 changes nothing, 0 is gray, and more than 1 is stronger.
- `Contrast` — How far bright and dark are apart. 1 changes nothing, and 0 is one even gray.

| Member | Behavior |
| --- | --- |
| `static ColorMood None { get; }` | Gets the mood that changes nothing. |
| `static ColorMood Blend(ColorMood from, ColorMood to, float amount)` | Goes from one mood to another. Raise the amount a little in each step for a slow change. `from` — The mood when `amount` is 0. `to` — The mood when `amount` is 1. `amount` — How far to go from the first mood to the second, from 0 to 1. Returns the mood in between. |

## Lamp

[Source](../../src/Shvlchck.Graphics/Lamp.cs) · [AI guide](../man/AI-Guide.md#night-lamps-and-glow)

A light with a place in the world. Draw it with `Frame.Draw(in Lamp)`. It works in two ways, and the camera decides which one: With `CameraView.Flat`, it lights the picture around it, on all layers that the effects change. This needs `Frame.UseEffects`, whose `WorldEffects.LightColor` says how dark the world is without lamps. From 1 on, a color cannot get brighter than in its file. With `CameraView.Perspective`, it lights the sides of the things around it that face it: meshes, and sprites with `Sprite.IsLit`. This needs `Frame.UseLight`, whose strengths say how dark the world is without lamps. It can also be a cone that shines in one direction. One picture shows `MostInSpace` of them. The lights of all lamps are added up with the other light. No wall stops them, and they throw no shadows. The lamp itself cannot be seen, so draw something with a `Glow` or a `MeshInstance.OwnLight` at the same place.

Construct with `Lamp(float Reach)`. Set a strictly positive, finite reach and height ratio. Strength must be finite and nonnegative. A directional lamp uses a cone angle above 0 through 180 degrees and softness from 0 through 1.

- `Reach` — How far the light reaches to each side, in units of the world. It fades softly and ends there.

| Member | Behavior |
| --- | --- |
| `const int MostInSpace = 32` | The most lamps that one picture with a perspective camera shows. All of them can light the same thing. When a game draws more, the ones that matter least for the picture go out softly before others take their places, so that nothing jumps. Lamps whose light cannot be seen from the camera take no place. |
| `Vector3 Position { get; init; }` | Gets the middle of the light. Z makes no difference with a flat camera, because the light reaches everything there. |
| `Color Color { get; init; } = Color.White` | Gets the color. Its alpha makes no difference. |
| `float Strength { get; init; } = 1f` | Gets how much light there is in the middle. 1 is full light. With a perspective camera, the light gets weaker as fast as real light does: half of the way to its end, less than a fifth is left. So a lamp there needs more, such as 4 for a street lamp. |
| `float HeightForWidth { get; init; } = 1f` | Gets how high the light is for its width. 1 is a circle, and 0.7 looks right on ground that is seen at a slant. It counts only with a flat camera. |
| `Vector3 Direction { get; init; }` | Gets the way that a cone of light shines, or 0 for a lamp that shines to all sides. The length makes no difference. A cone needs a perspective camera. |
| `float ConeDegrees { get; init; } = UsualConeDegrees` | Gets how wide a cone is from one side to the other, in degrees, above 0 and at most 180. |
| `float ConeSoftness { get; init; } = UsualConeSoftness` | Gets which part of a cone gets softly darker, from 0 for a sharp edge to 1 for a light that fades from the middle on. |

*Not compiled.*

```csharp
if (frame.CanShowLamps)
{
    frame.Draw(new Lamp(4f) { Color = new Color(1f, 0.8f, 0.5f) });
}
```

## LampFlicker

[Source](../../src/Shvlchck.Graphics/LampFlicker.cs) · [AI guide](../man/AI-Guide.md#night-lamps-and-glow)

How a flame changes its brightness: slowly and unevenly. Multiply the `Lamp.Strength` by it. The time decides how bright it is, and nothing is remembered. So it needs no random numbers of the game, and the same moment always looks the same.

| Member | Behavior |
| --- | --- |
| `const float MostChangesPerSecond = 5f` | The most changes in one second. Two of them make one flash, so that there are always fewer than three in a second. More than three can make people ill. |
| `LampFlicker(float amount, float changesPerSecond)` | Describes a flame. `amount` — How much of the light can go away, from 0 for a steady light to 1. `changesPerSecond` — How often the light heads for another brightness in one second, above 0 and at most `MostChangesPerSecond`. `ArgumentOutOfRangeException` — Thrown when one of the numbers is outside its limits. |
| `float Amount { get; }` | Gets how much of the light can go away, from 0 for a steady light to 1. |
| `float ChangesPerSecond { get; }` | Gets how often the light heads for another brightness in one second. |
| `float GetBrightness(double seconds, int lampNumber)` | Finds out how bright the flame is at one moment. `seconds` — The time, such as the seconds since the game started. `lampNumber` — Any number. Lamps with different numbers do not flicker together. Returns a number from 1 - `Amount` to 1. |

*Not compiled.*

```csharp
LampFlicker flicker = new(0.2f, 3f);
float light = flicker.GetBrightness(time.TotalSeconds, lampNumber: 1);
```

## Glow

[Source](../../src/Shvlchck.Graphics/Glow.cs) · [AI guide](../man/AI-Guide.md#night-lamps-and-glow)

How a sprite or a text shines by itself in a picture with `WorldEffects` or `BrightLight`. Without them it counts only for a sprite with `Sprite.IsLit`, which the light then cannot make darker than this. Something in front covers it as usual. A halo can still be seen around the edges of what is in front.

Construct with `Glow(float Brightness, float Halo = 0f)`.

- `Brightness` — How much of its own light it has. With 1 it always has the color of its file, however dark the world is. More than that, up to 1000, is brighter than white and counts only in a picture with `BrightLight`.
- `Halo` — How strong the soft light around it is, from 0 for none to 1. `WorldEffects` says how far it reaches.

## BrightLight

[Source](../../src/Shvlchck.Graphics/BrightLight.cs) · [AI guide](../man/AI-Guide.md#light-that-is-brighter-than-white)

Lets the light in the world be brighter than white, and says how a screen shows it. Use it with `Frame.UseBrightLight`. Without it, every color ends at white. With it, a fire, a lamp or the sun can be many times brighter than that, light adds up and see-through things mix the way real light does, and a last pass turns the result into colors for a screen. A color of a file looks the same as before while none of its three parts is above 203 out of 255. Brighter ones get a little darker, to leave room for what is brighter than white. With a `WhiteFrom` of 1, all of them stay as they are, and everything brighter is cut off. What is drawn on the screen always keeps its exact colors.

Construct with `new BrightLight()`.

| Member | Behavior |
| --- | --- |
| `float Brightness { get; set; }` | Gets or sets how bright the picture is, like the exposure of a camera. 1 changes nothing, and 2 is twice as much light. `ArgumentOutOfRangeException` — Thrown when it is not a number from 0 to 1000. Defaults to `1f`. |
| `EyeAdaptation? Eyes { get; set; }` | Gets or sets what makes the picture slowly brighter in the dark and darker in bright light, or null for nothing. It multiplies `Brightness`. |
| `float WhiteFrom { get; set; }` | Gets or sets the brightness at which a color becomes the brightest that a screen can show. 1 is the white of a file. A higher number shows more differences between bright things, but makes bright colors of files a little darker. `ArgumentException` — Thrown when it is not a number from 1 to 1000. Defaults to `6f`. |
| `float GlareStrength { get; set; }` | Gets or sets how much very bright things glare, as they do in the eye and in a camera. 0 is none. It is light that spreads far over the picture. A `Glow.Halo` belongs to one thing, but this happens to everything bright. `ArgumentOutOfRangeException` — Thrown when it is not a number from 0 to 1. Defaults to `0.1f`. |
| `float GlareFrom { get; set; }` | Gets or sets how bright something must be to glare. 1 is the white of a file. `ArgumentOutOfRangeException` — Thrown when it is not a number from 0 to 1000. Defaults to `1f`. |
| `float SunBrightness { get; set; }` | Gets or sets how bright the sun in the sky is, or 0 for no sun. It stands where the light of `Frame.UseLight` comes from and has its color. It also needs a perspective camera and a `Frame.UseSky`. Everything in front covers it, and then it does not glare either. Above 100, it glares no more than at 100. `ArgumentOutOfRangeException` — Thrown when it is not a number from 0 to 1000. Defaults to zero. |
| `float SunDegrees { get; set; }` | Gets or sets how wide the sun is, in degrees. The real one has half a degree, but looks larger because it glares. `ArgumentException` — Thrown when it is not a number from 0.1 to 90. Defaults to `2f`. |

*Not compiled.*

```csharp
frame.UseBrightLight(new BrightLight { WhiteFrom = 4f });
```

## EyeAdaptation

[Source](../../src/Shvlchck.Graphics/EyeAdaptation.cs) · [AI guide](../man/AI-Guide.md#light-that-is-brighter-than-white)

Makes a picture slowly brighter in the dark and darker in bright light, as eyes do. Give it to `BrightLight.Eyes`. The graphics card measures how bright the finished world is, so the game does not have to know. Keep one of these for each view, and call `Step` in every step. The first picture is adapted at once. It changes only what is seen, so a game stays the same for the same input.

| Member | Behavior |
| --- | --- |
| `EyeAdaptation(int stepsPerSecond)` | `stepsPerSecond` — How many steps make one second, as in the `game.json` of the game. `ArgumentOutOfRangeException` — Thrown when there is not even one step. |
| `float Strength { get; set; }` | Gets or sets how much of the difference the eyes take away. With 1, a night looks as bright as a day in the end. `ArgumentOutOfRangeException` — Thrown when it is not a number from 0 to 1. Defaults to `0.6f`. |
| `float SecondsToDark { get; set; }` | Gets or sets how long it takes until the eyes see well in the dark, in seconds. `ArgumentOutOfRangeException` — Thrown when the time is not an ordinary number of at least 0. Defaults to `3f`. |
| `float SecondsToBright { get; set; }` | Gets or sets how long it takes until bright light does not dazzle anymore, in seconds. Real eyes are faster at this. `ArgumentOutOfRangeException` — Thrown when the time is not an ordinary number of at least 0. Defaults to `1f`. |
| `float MostBrighter { get; set; }` | Gets or sets how many times brighter a dark picture can get. `ArgumentException` — Thrown when it is not a number from 1 to 1000. Defaults to `8f`. |
| `float MostDarker { get; set; }` | Gets or sets how many times darker a bright picture can get. `ArgumentException` — Thrown when it is not a number from 1 to 1000. Defaults to `8f`. |
| `void Step()` | Lets the time of one step go by. |
| `void AdaptAtOnce()` | Lets the next picture be adapted at once, such as after the game jumped to another place. |

*Not compiled.*

```csharp
EyeAdaptation eyes = new(60);
BrightLight light = new() { Eyes = eyes };
```

## BackgroundBlur

[Source](../../src/Shvlchck.Graphics/BackgroundBlur.cs) · [AI guide](../man/AI-Guide.md#blur-the-background-and-bend-the-picture)

Blurs what is far away, as the lens of a camera does. Use it with `Frame.UseBackgroundBlur`. Things that are nearer than `SharpUntil` stay sharp, and their colors do not get into the blur behind them.

Construct with `new BackgroundBlur()`.

| Member | Behavior |
| --- | --- |
| `float SharpUntil { get; set; }` | Gets or sets how far away from the camera the blur begins, straight along the view and in units of the world. `Camera.GetDistance` gives the distance of a place, such as that of the player. `ArgumentOutOfRangeException` — Thrown when the distance is not an ordinary number above 0. Defaults to `10f`. |
| `float Strength { get; set; }` | Gets or sets how strong it is, from 0 for none to 1. A point that is twice as far away as `SharpUntil` gets half of it, and only something infinitely far away gets all of it. A strong blur makes a world look like a small model. `ArgumentOutOfRangeException` — Thrown when it is not a number from 0 to 1. Defaults to `0.4f`. |

*Not compiled.*

```csharp
frame.UseBackgroundBlur(new BackgroundBlur { SharpUntil = 10f, Strength = 0.5f });
```

## Bend

[Source](../../src/Shvlchck.Graphics/Bend.cs) · [AI guide](../man/AI-Guide.md#blur-the-background-and-bend-the-picture)

A place that bends the picture behind it, such as hot air or the ring of a blast. Draw it with `Frame.Draw(in Bend)`. It always faces the camera, and bends everything on its draw layer and on those below. With a perspective camera, solid things in front of it stay as they are. It never shows anything from beyond the edge of the picture.

Submit it through `Frame.Draw` with world effects enabled. Width, height and pixel size must be finite and nonnegative. Ring width must be from 0 to 1, and wavelength must be finite and positive.

Construct with `Bend(BendShape Shape, Vector2 Size)`.

- `Shape` — How it bends.
- `Size` — How wide and high it is, in units of the world.

| Member | Behavior |
| --- | --- |
| `Vector3 Position { get; init; }` | Gets where its center is. |
| `float Strength { get; init; } = 0.1f` | Gets how far the picture moves where it bends the most, in units of the world. 0 bends nothing. |
| `float RingWidth { get; init; } = 0.4f` | Gets how wide the ring of `BendShape.Ring` is, as a part of the way from its center to its edge. |
| `float WaveLength { get; init; } = 0.5f` | Gets how long the waves of `BendShape.Heat` are, in units of the world. |
| `float Seconds { get; init; }` | Gets how much time went by, in seconds. The waves of `BendShape.Heat` move with it. |
| `float PixelSize { get; init; }` | Gets how large a pixel of the art is, in units of the world, or 0 for a smooth picture. In pixel art, every pixel of the art moves by a whole number of them. With 16 pixels in a unit, this is 1/16. |
| `int Layer { get; init; }` | Gets the draw layer. It is drawn after everything else on its layer. |

*Not compiled.*

```csharp
frame.UseEffects(new WorldEffects());
frame.Draw(new Bend(BendShape.Ring, new Vector2(2f)));
```

## BendShape

[Source](../../src/Shvlchck.Graphics/Bend.cs) · [AI guide](../man/AI-Guide.md#blur-the-background-and-bend-the-picture)

How a `Bend` moves what is behind it.

| Member | Behavior |
| --- | --- |
| `Heat` | Waves that rise and swing to the sides, strongest near the bottom, like the air above a fire. |
| `Ring` | A ring at the edge, like a lens. Let it grow for a blast. |

## Painting

[Source](../../src/Shvlchck.Graphics/Painting.cs) · [AI guide](../man/AI-Guide.md#things-that-burst-painted-clouds-and-bands)

Something soft that the graphics card paints by itself, without a texture: a cloud of smoke or fire, a glow, a ring or a star. Draw it with `Frame.Draw(in Painting)`. It hides nothing, and solid things in front of it hide it.

Construct with `Painting(PaintingPattern Pattern, Vector2 Size)`.

- `Pattern` — What it shows.
- `Size` — How wide and high it is, in units of the world.

| Member | Behavior |
| --- | --- |
| `Vector3 Position { get; init; }` | Gets where its center is. |
| `float Rotation { get; init; }` | Gets how far it is turned, in radians and counterclockwise. The pixels of pixel art stay straight. |
| `SpriteFacing Facing { get; init; } = SpriteFacing.Camera` | Gets which way it faces. |
| `bool LiesOnGround { get; init; }` | Gets whether it lies on the ground, where its top points away from the positive Z direction. It then faces nothing. |
| `Color Color { get; init; } = Color.White` | Gets the color, which is that of the smoke for a cloud and that of the edge for the others. Its alpha is how much of it is seen. |
| `Color GlowColor { get; init; } = Color.White` | Gets the color of the fire in a cloud where it is not hottest. The others do not use it. |
| `Color HotColor { get; init; } = Color.White` | Gets the color where it is hottest or brightest. |
| `float Heat { get; init; }` | Gets how much of it is fire, from 0 for smoke to 1. For the others, it is how much they give light by themselves. What does not shine takes the light of the world. |
| `float Brightness { get; init; } = 1f` | Gets how bright its own light is. More than 1 counts only in a picture with `BrightLight`. |
| `float Halo { get; init; }` | Gets how strong the soft light around it is, from 0 for none to 1. It needs `WorldEffects` or `BrightLight`. |
| `float LightCover { get; init; } = 0.5f` | Gets how much light covers what is behind it, from 0 for not at all, as real light, to 1 for fully. |
| `float Wear { get; init; }` | Gets how much of it is worn off, from 0 to 1. A cloud and a ring get holes, and a star gets smaller. |
| `float Detail { get; init; } = 0.5f` | Gets how ragged a cloud is, from 0 to 1, how wide a ring is, as a part of the way to its center, or how many rays a star has. |
| `float Seconds { get; init; }` | Gets how much time went by, in seconds. The lumps of a cloud roll with it. |
| `float Seed { get; init; }` | Gets a number from 0 to 1 that makes this one look different from others. |
| `float Softness { get; init; }` | Gets how far something solid must be behind it so that it is seen fully, in units of the world. So it fades where it meets the ground. 0 lets the ground cut it off. It needs a perspective camera. |
| `bool IsLit { get; init; }` | Gets whether it takes the light of the world, as `Sprite.IsLit`. Without that, light comes from above. |
| `PaintingLook Look { get; init; }` | Gets how it is drawn. |
| `int Layer { get; init; }` | Gets the draw layer. |
| `float SurfaceReach { get; init; }` | Gets how far above and below its middle something solid can be to get painted, in units of the world. 0 is for something that floats. Above 0, it is a mark on whatever is solid there: it follows the ground, does not flicker, and nothing of it hangs over an edge, because only places are painted that look the way of `SurfaceDirection`. It also paints other solid things that stand there and look that way. See-through things get no marks. It needs a perspective camera, and with a flat one it is painted as if this was 0. |
| `Vector3 SurfaceDirection { get; init; } = Vector3.UnitY` | Gets which way the surface looks that gets the mark, such as up for the ground. It counts with `SurfaceReach`. |
| `float Opening { get; init; } = MathF.PI / 2f` | Gets how wide a `PaintingPattern.Slice` is open, in radians. The others do not use it. |

*Not compiled.*

```csharp
frame.Draw(new Painting(PaintingPattern.Cloud, new Vector2(2f)));
```

| Member | What it does |
| --- | --- |
| `bool IsBelowOthers { get; init; }` | Gets whether it is drawn before all other see-through things of its layer, for a sign or a mark that lies on the ground below everybody. Those that say so cover each other in the order in which they were drawn. What is solid still hides them. |

## PaintingPattern

[Source](../../src/Shvlchck.Graphics/PaintingPattern.cs) · [AI guide](../man/AI-Guide.md#things-that-burst-painted-clouds-and-bands)

What a `Painting` shows. The graphics card works it out with a formula, so it is sharp at any size. PaintingPatterns.hlsli has the formulas and uses the same numbers.

| Member | Behavior |
| --- | --- |
| `Cloud = 0` | A soft ball of smoke with lumps that roll. With `Painting.Heat`, it is fire. |
| `Glow = 1` | Light that gets weaker toward its edge. |
| `Ring = 2` | A ring that is sharp outside and soft inside, such as the front of a blast. |
| `Star = 3` | A star whose rays get thin toward their tips. |
| `Scorch = 6` | Burned ground with a ragged edge. With `Painting.Heat`, its middle still glows. 4 and 5 are bands, which only `Ribbon` uses. |
| `Crack = 7` | Lines that run from the middle to all sides and break into smaller ones, as in ground that something heavy hit. |
| `Hole = 8` | The hole of a bullet, with a pale ring and short cracks. |
| `Circle = 9` | A circle that fills from its middle, to warn of a hit. `Painting.Detail` says how full it is. |
| `Slice = 10` | A piece of a circle that points to the right and fills from its corner. `Painting.Opening` says how wide it is. |
| `Strip = 11` | A strip that fills from its left end to the right. |
| `Lines = 12` | Lines that run from all sides toward the middle, which stays free. In 3D, they lie in front of everything. |

## PaintingLook

[Source](../../src/Shvlchck.Graphics/PaintingLook.cs) · [AI guide](../man/AI-Guide.md#things-that-burst-painted-clouds-and-bands)

How a `Painting` or a `Ribbon` is drawn: soft like a photo, with hard edges like a cartoon, or in pixel art.

Construct with `PaintingLook(int ColorSteps = 0, bool HasHardEdges = false, float Outline = 0f, float PixelSize = 0f)`.

- `ColorSteps` — How many colors it has from one end to the other, or 0 for as many as there are.
- `HasHardEdges` — Whether its edge is sharp.
- `Outline` — How wide the dark line at the edge of a cloud is, as a part of its size, or 0 for none.
- `PixelSize` — How large a pixel of the art is, in units of the world, or 0 for none. With 16 pixels in a unit, this is 1/16.

## Ribbon

[Source](../../src/Shvlchck.Graphics/Ribbon.cs) · [AI guide](../man/AI-Guide.md#things-that-burst-painted-clouds-and-bands)

A band along a way, such as the light behind a sword or a rocket. Draw it with `Frame.Draw(in Ribbon, ReadOnlySpan{RibbonPoint})`. It always shows its broad side to the camera.

Construct with `Ribbon()`.

| Member | Behavior |
| --- | --- |
| `Color HotColor { get; init; } = Color.White` | Gets the color of its middle. Less alpha gives it less of that. |
| `float Heat { get; init; } = 1f` | Gets how much it gives light by itself, from 0 to 1. |
| `float Brightness { get; init; } = 1f` | Gets how bright its own light is. More than 1 counts only in a picture with `BrightLight`. |
| `float Halo { get; init; }` | Gets how strong the soft light around it is, from 0 for none to 1. |
| `float LightCover { get; init; } = 0.5f` | Gets how much its light covers what is behind it, from 0 to 1. |
| `PaintingLook Look { get; init; }` | Gets how it is drawn. A `PaintingLook.PixelSize` makes no difference to a band. |
| `int Layer { get; init; }` | Gets the draw layer. |

*Not compiled.*

```csharp
RibbonPoint[] points = [new(Vector3.Zero, 1f, Color.White), new(Vector3.UnitX, 1f, Color.White)];
frame.Draw(new Ribbon(), points);
```

| Member | What it does |
| --- | --- |
| `bool IsBelowOthers { get; init; }` | Gets whether it is drawn before all other see-through things of its layer, for a line that lies on the ground below everybody. Those that say so cover each other in the order in which they were drawn. What is solid still hides them. |

## RibbonPoint

[Source](../../src/Shvlchck.Graphics/Ribbon.cs) · [AI guide](../man/AI-Guide.md#things-that-burst-painted-clouds-and-bands)

One place on the way of a `Ribbon`.

Construct with `RibbonPoint(Vector3 Position, float Width, Color Color)`.

- `Position` — Where it is.
- `Width` — How wide the band is there, in units of the world.
- `Color` — The color at the edge of the band. Its alpha is how much of it is seen.

## ViewShake

[Source](../../src/Shvlchck.Graphics/ViewShake.cs) · [AI guide](../man/AI-Guide.md#particles-and-shaking)

A view that shakes for a moment and calms down, such as when something heavy hits the ground. Call `Step` in every step, and give `GetOffset` to `Frame.ShakeView` in every picture. It uses no random numbers of the game. Let players turn shaking off, because it makes some people feel sick.

Construct with `new ViewShake()`.

| Member | Behavior |
| --- | --- |
| `bool IsShaking { get; }` | Gets whether the view still shakes. |
| `void Begin(float strength, float seconds)` | Begins to shake. A stronger shake that is still going on just goes on. `strength` — How far the view moves to a side at most, in units of the world. `seconds` — After how long it is calm again. `ArgumentOutOfRangeException` — Thrown when the strength is below 0 or the time is not above 0. |
| `void Step(float stepSeconds)` | Plays one step. `stepSeconds` — The length of the step. |
| `void Stop()` | Makes the view calm at once. |
| `Vector2 GetOffset(float blend)` | Finds out how far the view is from where it belongs. `blend` — How far the drawn moment is between the last two steps, such as `Frame.Blend`. Returns the way in units of the world, never longer than the strength. |

*Not compiled.*

```csharp
frame.ShakeView(shake.GetOffset(frame.Blend));
```
