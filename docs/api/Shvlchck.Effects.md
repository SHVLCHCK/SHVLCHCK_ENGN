❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Effects</h1>

</div>

Load effects, start and move them, and draw them with the game’s camera. Read the player’s wishes after each step. [EffectFeel](#effectfeel) handles shake, flashes, zoom, freezes, black and white and vibration. [EffectSounds](Shvlchck.SoundMaking.md#effectsounds) can play the sound requests. It uses [Shvlchck.Core](Shvlchck.Core.md), [Shvlchck.Graphics](Shvlchck.Graphics.md) and [Shvlchck.Particles](Shvlchck.Particles.md).

Effects reference pages: [files and styles](Shvlchck.Effects.Files.md), [parts](Shvlchck.Effects.Parts.md).

| Type | What it does |
| --- | --- |
| [Effect](#effect) | An effect made of parts, ready to be played by an `EffectPlayer`. |
| [EffectPlayer](#effectplayer) | Plays effects in any game: starts them, moves them on and draws them. |
| [PlayingEffect](#playingeffect) | An effect that an `EffectPlayer` started. |
| [EffectWish](#effectwish) | One wish of an effect. `EffectPlayer.Wishes` has those of the last step. |
| [EffectWishKind](#effectwishkind) | What an effect would like the game to do. |
| [ViewFlash](#viewflash) | A color that flashes over the picture and fades. |
| [EffectMood](#effectmood) | The light and the colors of a whole picture, from the file of an effect. |
| [EffectSky](#effectsky) | Loads a fixed sky or one that changes with time. |
| [EffectBrightLight](#effectbrightlight) | How a picture shows light that is brighter than white, from the file of an effect. |
| [EffectBlur](#effectblur) | How everything far away blurs, from the file of an effect. |
| [EffectChange](#effectchange) | A way from one picture to the next, from the file of an effect. |
| [EffectFeel](#effectfeel) | Does for a game what effects wish for: the view shakes, zooms and flashes, the gamepad vibrates, and the game stands still for a moment. |
| [EffectFlatWeather](#effectflatweather) | A weather from the file of an effect for a flat view: rain, snow, hail, ash or fog in several depths, also with lightning. |
| [EffectGrass](#effectgrass) | The look of grass from the file of an effect, such as a meadow or a dry steppe. |
| [EffectJelly](#effectjelly) | Jelly from the file of an effect: a picture that wobbles when it lands, is pushed or is hit, and then comes to rest. |
| [EffectMarks](#effectmarks) | The marks from the file of an effect, such as footprints in snow or a trace in the grass. |
| [EffectScreen](#effectscreen) | A look of the whole picture, from the file of an effect, such as an old TV or rain on the lens. |
| [EffectSideWater](#effectsidewater) | Water from the file of an effect for a flat view, seen from the side: a pond, a stream or a world under water. |
| [EffectSlime](#effectslime) | Slime from the file of an effect: a puddle whose drops flow into each other and apart again, with drops that fall from a ceiling. |
| [EffectSurface](#effectsurface) | A material from the file of an effect, such as gold, glass or a lawn. |
| [EffectWater](#effectwater) | Water from the file of an effect, with its time and its rings. |
| [EffectWeather](#effectweather) | A weather from the file of an effect, such as a drizzle, a blizzard or a thunderstorm. |
| [EffectWind](#effectwind) | A wind from the file of an effect, such as a light breeze or a sandstorm. |
| [FigureLook](#figurelook) | What effects do to one figure or thing: a flash of one color, an outline, copies behind a fast move, and patterns such as frost. |

## Effect

[Source](../../src/Shvlchck.Effects/Playing/Effect.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

An effect made of parts, ready to be played by an `EffectPlayer`. Load it once, and start it as often as needed. The other families do not play. Read them with `EffectMood.Load`, `EffectSky.Load`, `EffectBrightLight.Load`, `EffectBlur.Load`, `EffectScreen.Load` or `EffectChange.Load`.

Load a validated effect with `Load`. Give it to an `EffectPlayer` to start it.

| Member | Behavior |
| --- | --- |
| `string Name { get; }` | Gets the name that people read. |
| `ArtStyle Style { get; }` | Gets the style in which it is drawn. |
| `float? Seconds { get; }` | Gets how long it takes at most until nothing of it is left, in seconds, or null when it goes on until the game ends it. |
| `static Effect Load(GameData data, string fileName, ArtStyle? style = null)` | Reads an effect from a file of the game. `data` — The game's data. `fileName` — The name of the file, such as `effects/heavy-hit.json`. `style` — The style in which it is drawn, or null for the usual values of the one that it was made for. Returns the effect. `ShvlchckException` — Thrown when the file is missing or has mistakes, or when it belongs to another family, such as a mood. The message says what to do. |

*Not compiled.*

```csharp
Effect heavyHit = Effect.Load(data, "effects/heavy-hit.json");
```

## EffectPlayer

[Source](../../src/Shvlchck.Effects/Playing/EffectPlayer.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

Plays effects in any game: starts them, moves them on and draws them. It has a fixed number of places for effects and for the things that fly, and makes no garbage while it plays. When all places are taken, what is least important goes first, such as smoke, so that hits can still be seen. A file can say how important each part is. It never changes the game. After each step, `Wishes` has what the effects would like: a shake, flash, sound, freeze, zoom, black and white or vibration. The game does it, or not. An effect takes no random numbers from the game. The same effect with the same number for chance always looks the same.

Create one with the game’s graphics device and a particle view. Capacity arguments must each be at least 1. A null device, effect or frame throws `ArgumentNullException`. A negative or nonfinite step duration throws `ArgumentOutOfRangeException`. Read wishes after `Step`, before the next step or clear, because the span refers to reused storage.

| Member | Behavior |
| --- | --- |
| `EffectPlayer(GraphicsDevice graphics, ParticleView view, int mostThings = 1000, int mostEffects = 32, int mostMarks = 64)` | Gets ready to play effects. `graphics` — The connection to the graphics card, which the game gets when it loads. `view` — From where the game shows its world. `mostThings` — The most particles, puffs and pieces of all effects at once. `mostEffects` — The most effects at once. `mostMarks` — The most marks at once, such as burned ground. After that, the oldest ones fade. `ArgumentOutOfRangeException` — Thrown when one of the numbers is below 1. Passing null for `graphics` throws `ArgumentNullException`. |
| `ParticleView View { get; }` | Gets from where the game shows its world. |
| `bool IsCalm { get; set; }` | Gets or sets whether effects are calm: lamps do not flicker, flashes and shaking keep only `CalmShare` of their strength, and the view neither zooms nor gets black and white. Connect it to a setting that players can find. For everybody, the view never flashes more than three times in one second. |
| `float CalmShare { get; set; }` | Gets or sets how much is left of flashes and shaking while effects are calm, from 0 to 1. Defaults to 0.2. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `int ThingCount { get; }` | Gets how many particles, puffs and pieces there are now. |
| `int EffectCount { get; }` | Gets how many effects are playing now. |
| `ReadOnlySpan<EffectWish> Wishes { get; }` | Gets what the effects wished for in the last step. Read it after each `Step`. |
| `void UseWind(Vector3 direction, float strength)` | Lets a wind blow from now on. It takes only what follows the wind in its file, such as smoke. `direction` — Where it blows to. Its length makes no difference. `strength` — How fast it blows, in units each second. 0 ends it. `ArgumentException` — Thrown when the direction points nowhere, or the strength is below 0. |
| `void Prepare(Effect effect)` | Prepares the pictures for an effect. Without it, the first start of an effect in a new style takes a moment longer. `effect` — The effect. |
| `PlayingEffect Start(Effect effect, Vector3 place, int? seed = null)` | Starts an effect. `effect` — The effect. `place` — Where it is. In `ParticleView.FromAbove`, `ParticleCloud.GetPlace` makes it. `seed` — The number for chance, or null for another one each time. Returns the playing effect, to move or end it. When all places are taken, it gets that of a less important one, however far that is, or else of an equally important one that is at least half over. An effect without an end keeps its place. The returned one is not playing when there is no such place. `ArgumentException` — Thrown when the place is not made of ordinary numbers. `InvalidOperationException` — Thrown when the effect has words, and `WordFont` is not set. Passing null for `effect` throws `ArgumentNullException`. |
| `void Step(float stepSeconds)` | Moves everything on. Call it once in every step in which the game goes on. `stepSeconds` — The length of the step. |
| `void Clear()` | Ends all effects at once, for example because the player is suddenly somewhere else. |
| `void Draw(Frame frame, float blend, int layer = 0)` | Draws all effects on one layer. Words are on the screen, on the layer with the same number there. Their lamps shine only when the game called `Frame.UseEffects` before in a flat world, or `Frame.UseLight` in one with depth. Particles that are brighter than white are only white, unless the game called `Frame.UseBrightLight` before. `frame` — The picture. It already uses the camera. `blend` — How far the drawn moment is between the last two steps, or 1 while everything stands still. `layer` — The layer. Passing null for `frame` throws `ArgumentNullException`. |
| `float MeasurePaintedArea()` | Adds up the areas of everything that is drawn, in square units of the world. Where things cover each other, each of them counts, because the graphics card paints all of them. Returns the area. |
| `int MostMarks { get; }` | Gets the most marks at once. When there are more, the oldest ones fade first. |
| `int MarkCount { get; }` | Gets how many marks are on the ground and the walls now, also those that fade. |
| `int WordCount { get; }` | Gets how many words are flying now. |
| `Font? WordFont { get; set; }` | Gets or sets the font for the words of effects, such as the damage of a hit. The game loads it and frees it. |
| `void UseWind(Wind newWind)` | Lets the wind of the world blow from now on, with its gusts. Each particle gets the wind of its own place. It takes only what follows the wind in its file, such as smoke. `newWind` — The wind. The game calls its `Wind.Step`, once in each step and before the player's. Passing null for `newWind` throws `ArgumentNullException`. |
| `void ClearMarks()` | Removes all marks from the ground and the walls, such as when a new round begins. Everything else goes on. |

*Not compiled.*

```csharp
effects.Start(heavyHit, place);
effects.Step(time.StepSeconds);
```

## PlayingEffect

[Source](../../src/Shvlchck.Effects/Playing/PlayingEffect.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

An effect that an `EffectPlayer` started. Keep it to move or end the effect. Calls cannot change an expired effect. They still check arguments, including the positions in `ReachAlong`, the word in `Say` and the figure in `ShowOn`.

Get it from `EffectPlayer.Start`. It identifies one play of an effect, even when the player reuses that slot. The default handle is inactive. `MoveTo` requires finite coordinates and `PointAlong` requires a finite nonzero direction. Both throw `ArgumentException` for invalid values. `Adjust` requires positive finite size and speed and finite nonnegative strength, even on an inactive handle, and throws `ArgumentOutOfRangeException` on failure.

| Member | Behavior |
| --- | --- |
| `bool IsPlaying { get; }` | Gets whether something of it is left. |
| `void MoveTo(Vector3 place)` | Moves it to another place, such as along with the figure that it belongs to. Call it before the step. `place` — The place. `ArgumentException` — Thrown when the place is not made of ordinary numbers. |
| `void PointAlong(Vector3 direction)` | Turns it. Only what flies in the direction of the effect looks at it. At first, that is to the right. `direction` — The direction. Its length makes no difference. `ArgumentException` — Thrown when it points nowhere. |
| `void Adjust(float size = 1f, float speed = 1f, float strength = 1f)` | Changes how large, fast and strong it is, on top of what its file says. What flies already keeps its size. `size` — How large it is. 1 is as in the file. `speed` — How fast it runs. `strength` — How strong it is, from 0 for none. `ArgumentOutOfRangeException` — Thrown when the size or speed is not above 0, or the strength is below 0. |
| `void End()` | Ends it softly. Nothing new begins, and what is there fades as usual. |
| `void Stop()` | Ends it at once, with its words. Only the marks that it left on the ground or a wall stay. Once it is over, this does nothing, also when a word of it still flies. |
| `void Swing(Vector3 handle, Vector3 tip)` | Moves it along with a weapon that swings, so that the band behind it is a crescent. Its own place is then the tip. Call it right after the start and before each step. `handle` — Where the blade begins, near the hand. `tip` — Where it ends. `ArgumentException` — Thrown when a place is not made of ordinary numbers. |
| `void ReachTo(Vector3 end)` | Says where its beam or its lightning ends. That place can move, as its own can. Call it right after the start and before each step. Without it, a beam goes in the direction of the effect. `end` — Where it ends. `ArgumentException` — Thrown when the place is not made of ordinary numbers. |
| `void ReachAlong(ReadOnlySpan<Vector3> places)` | Says over which places its lightning jumps, such as from one enemy to the next. It begins at the place of the effect. Call it right after the start and before each step. It can jump to 8 places, and more of them make no difference. `places` — The places, one after the other. `ArgumentException` — Thrown when there is no place, or one is not made of ordinary numbers. |
| `void Hit(Vector3 place)` | Says that something hit it, such as a shield. A ripple spreads from there over its painted patterns, and the parts begin that wait for a hit. Up to 8 ripples are seen at once. One more takes the place of the oldest. `place` — Where it was hit. On a ball, it can also be inside or outside, because only the direction counts. `ArgumentException` — Thrown when the place is not made of ordinary numbers. |
| `void Say(int shownNumber)` | Gives it the number that its words show, such as the damage. Call it right after the start. `shownNumber` — The number. |
| `void Say(string word)` | Gives it the word that its words show. Call it right after the start. `word` — The word. A short one is easier to read. |
| `void ShowOn(FigureLook figure)` | Lets it change a figure: its flash, its outline, its copies and its tints, such as frost. It can also let it dissolve, hide or break. Call it right after the start. `figure` — The look with which the game draws the figure. Passing null for `figure` throws `ArgumentNullException`. |

*Not compiled.*

```csharp
if (playing.IsPlaying)
{
    playing.MoveTo(place);
}
```

After playback, methods still reject invalid arguments.

## EffectWish

[Source](../../src/Shvlchck.Effects/Playing/EffectWish.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

One wish of an effect. `EffectPlayer.Wishes` has those of the last step.

Read these values from `EffectPlayer.Wishes`. Use `Kind` to decide which payload fields matter.

Construct with `EffectWish(EffectWishKind Kind)`. The arguments are also init-only properties. `Deconstruct` returns them in the same order.

- `Kind` — What the game should do. It decides which of the other values count.

| Member | Behavior |
| --- | --- |
| `float Strength { get; init; }` | Gets how strong it is at first: units of the world to each side for a shake, the part of the picture that is covered for a flash or for black and white, how much larger everything gets for a zoom, such as 0.05, and how strongly the slow motor runs for a vibration, from 0 to 1. |
| `float Seconds { get; init; }` | Gets how long it takes, in seconds. A sound does not say it. |
| `Color Color { get; init; }` | Gets the color of the flash. |
| `string? File { get; init; }` | Gets the sound file, or null for other wishes. |
| `float Volume { get; init; }` | Gets how loud the sound is, from 0 to 1. |
| `float Pitch { get; init; }` | Gets how high the sound is. 1 is as in the file. |
| `Vector3 Place { get; init; }` | Gets where the effect is, such as to play the sound from there. |
| `float QuickStrength { get; init; }` | Gets how strongly the quick motor of the gamepad runs, from 0 to 1. |
| `bool IsSwapped { get; init; }` | Gets whether black and white change places. |
| `float? Distance { get; init; }` | Gets how far away the lightning was, in units, or null for every other sound. Give it to `SoundMaker.Play`, and near and far thunder sound different. |

*Not compiled.*

```csharp
foreach (EffectWish wish in effects.Wishes)
{
    if (wish.Kind == EffectWishKind.Flash)
    {
        flash.Begin(wish);
    }
}
```

## EffectWishKind

[Source](../../src/Shvlchck.Effects/Playing/EffectWish.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

What an effect would like the game to do. An effect never does it by itself, because only the game may change the game.

| Member | Behavior |
| --- | --- |
| `Shake` | Shake the view, such as with `Graphics.ViewShake.Begin`. |
| `Flash` | Let a color flash over the picture, such as with `ViewFlash.Begin(in EffectWish)`. |
| `Sound` | Play a sound: a WAV file, or one that `Shvlchck.SoundMaking` makes from the file of an effect. |
| `Freeze` | `EffectFeel` counts the time. While `IsFrozen` is true, skip game movement and keep stepping the effects. |
| `Zoom` | Show the world a little larger for a moment, such as with `Graphics.Frame.ZoomView`. |
| `BlackAndWhite` | Show the world only in black and white for a moment, such as with `Graphics.WorldEffects.BlackAndWhite`. |
| `Vibrate` | Let the gamepad vibrate, such as with `GamepadVibration.Vibrate`. |

## ViewFlash

[Source](../../src/Shvlchck.Effects/Playing/ViewFlash.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

A color that flashes over the picture and fades. Give `GetColor` to `Graphics.WorldEffects.Flash`.

Construct with `new ViewFlash()`.

| Member | Behavior |
| --- | --- |
| `bool IsFlashing { get; }` | Gets whether something of it is still seen. |
| `void Begin(in EffectWish wish)` | Begins what an effect wishes for. A weaker flash does not replace a stronger one that is still seen. `wish` — A wish of the kind `EffectWishKind.Flash`. `ArgumentException` — Thrown when the wish is something else. |
| `void Step(float stepSeconds)` | Lets it fade. Call it once in every step. `stepSeconds` — The length of the step. |
| `Color GetColor(float blend)` | Gives the color that covers the picture now. Its alpha is 0 when there is no flash. `blend` — How far the drawn moment is between the last two steps. Returns the color. |
| `void Stop()` | Ends it at once. |

*Not compiled.*

```csharp
flash.Step(time.StepSeconds);
```

## EffectMood

[Source](../../src/Shvlchck.Effects/Playing/EffectSurroundings.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

The light and the colors of a whole picture, from the file of an effect.

Load with `Load` and apply to the game’s `WorldEffects`. The share is from 0 to 1. A null target or a share outside that interval throws `ArgumentNullException` or `ArgumentOutOfRangeException`, respectively.

| Member | Behavior |
| --- | --- |
| `string Name { get; }` | Gets the name that people read. |
| `static EffectMood Load(GameData data, string fileName)` | Reads a mood from a file of the game. `data` — The game's data. `fileName` — The name of the file, such as `effects/blue-night.json`. Returns the mood. `ShvlchckException` — Thrown when the file is missing, has mistakes or is no mood. |
| `void Apply(WorldEffects effects, float share = 1f)` | Changes the light, the mood and the corners of a picture. Its flash and halos stay as they are. `effects` — What the game gives to `Frame.UseEffects`. `share` — How much of the mood there is, from 0 for none to 1. Raise it slowly to let an evening come. |

*Not compiled.*

```csharp
mood.Apply(world);
```

## EffectSky

[Source](../../src/Shvlchck.Effects/Playing/EffectSky.cs) · [AI guide](../man/AI-Guide.md#sun-moon-clouds-and-the-time-of-day)

The sky, the light and the air of a world with depth, from the file of an effect: colors or a time of the day, a sun, a moon, stars, clouds and more, haze, fog on the ground and beams of light. Call `Step` once in every step, and `Use` in every picture. A sky with only colors stands still and needs no steps. When the file has a time, `Day` lets a game change it or follow a clock.

Load with `EffectSky.Load`.

| Member | Behavior |
| --- | --- |
| `string Name { get; }` | Gets the name that people read. |
| `TimeOfDay? Day { get; }` | Gets the time of the day, or null for a sky whose colors the file says itself. Set its `TimeOfDay.Hours`, or call its `TimeOfDay.SetClock` to follow a clock. `Step` and `Use` do the rest. |
| `Sky Sky { get; }` | Gets the sky for `Frame.UseSky`. With a `Day`, its colors come from the time for each picture. |
| `Haze Haze { get; }` | Gets the haze for `Frame.UseHaze`. It hides nothing when the file has none. |
| `Light Light { get; }` | Gets the sun or the moon for `Frame.UseLight`. A game can choose how far its shadows are seen, and turn it when there is no `Day`. |
| `GroundFog? GroundFog { get; }` | Gets the fog for `Frame.UseGroundFog`, or null when the file has none. |
| `Sunbeams? Sunbeams { get; }` | Gets the beams of light for `Frame.UseSunbeams`, or null when the file has none. |
| `ColorMood Mood { get; }` | Gets the mood of the time for `WorldEffects.Mood`, which is colder at night. Without a `Day`, it changes nothing. |
| `float Seconds { get; }` | Gets for how many seconds the sky has moved in the last step. |
| `bool IsCalm { get; set; }` | Gets or sets whether it is calm: stars twinkle less, and shooting stars are weaker. Connect it to the same setting as `EffectPlayer.IsCalm`. |
| `float CalmShare { get; set; } = 0.2f` | Gets or sets how much is left of what twinkles and shoots while it is calm, from 0 to 1. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `static EffectSky Load(GameData data, string fileName)` | Reads a sky from a file of the game. `data` — The game's data. `fileName` — The name of the file, such as `effects/clear-day.json`. Returns the sky. `ShvlchckException` — Thrown when the file is missing, has mistakes or is no sky. |
| `void Step(float stepSeconds)` | Lets time go by for the day, the clouds and everything else that moves. Call it once in every step. `stepSeconds` — The length of the step. |
| `void GoTo(double moment)` | Goes to a moment at once, such as after a saved game. The day is then as far as if that much time had gone by. `moment` — For how many seconds the sky has moved. |
| `void Use(Frame frame)` | Uses the sky, the haze, the light, the fog and the beams for a picture. `frame` — The picture. Passing null for `frame` throws `ArgumentNullException`. |

Example from the AI guide

*Not compiled.*

```csharp
sky = EffectSky.Load(start.Data, "effects/whole-day.json");
```

During drawing, use the loaded sky.

*Not compiled.*

```csharp
sky.Use(frame);
```

## EffectBrightLight

[Source](../../src/Shvlchck.Effects/Playing/EffectSurroundings.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

How a picture shows light that is brighter than white, from the file of an effect.

Load with `Load`. Step it during updates and use it on the current draw frame. A null frame throws `ArgumentNullException`.

| Member | Behavior |
| --- | --- |
| `string Name { get; }` | Gets the name that people read. |
| `BrightLight BrightLight { get; }` | Gets the light for `Frame.UseBrightLight`. A game can change its values at any time. |
| `static EffectBrightLight Load(GameData data, string fileName)` | Reads a bright light from a file of the game. `data` — The game's data. `fileName` — The name of the file, such as `effects/sun-glare.json`. Returns the bright light. Keep one for each view, because eyes remember what they are used to. `ShvlchckException` — Thrown when the file is missing, has mistakes or is no bright light. |
| `void Step()` | Lets the eyes get used to the light. Call it once in every step. Without eyes, it does nothing. |
| `void Use(Frame frame)` | Uses the light for a picture. `frame` — The picture. |

*Not compiled.*

```csharp
light.Use(frame);
```

## EffectBlur

[Source](../../src/Shvlchck.Effects/Playing/EffectSurroundings.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

How everything far away blurs, from the file of an effect. Its focus can move softly from one distance to another.

Load with `Load`. Focus distances must be finite and positive. Step seconds must be finite and nonnegative. Violations throw `ArgumentOutOfRangeException`. A null frame throws `ArgumentNullException`.

| Member | Behavior |
| --- | --- |
| `string Name { get; }` | Gets the name that people read. |
| `float SharpUntil { get; }` | Gets how far from the camera the blur begins at first, as the file says. |
| `float? MovesTo { get; }` | Gets the second distance of the file, or null when it has only one. Give it to `FocusOn`. |
| `float Strength { get; }` | Gets how strong the blur is, from 0 to 1. |
| `float Distance { get; }` | Gets how far from the camera the blur begins now. |
| `static EffectBlur Load(GameData data, string fileName)` | Reads a background blur from a file of the game. `data` — The game's data. `fileName` — The name of the file, such as `effects/toy-world.json`. Returns the blur. `ShvlchckException` — Thrown when the file is missing, has mistakes or is no background blur. |
| `void FocusOn(float distance)` | Lets the focus move softly to another distance. It needs as long as the file says. `distance` — How far from the camera the blur begins then, such as `MovesTo`. `Camera.GetDistance` measures the distance of something in the world. `ArgumentOutOfRangeException` — Thrown when the distance is not above 0. |
| `void FocusAtOnce(float distance)` | Sets the focus at once, such as after the camera jumped, or in every step for something that moves all the time. `distance` — How far from the camera the blur begins. `ArgumentOutOfRangeException` — Thrown when the distance is not above 0. |
| `void Step(float stepSeconds)` | Moves the focus on. Call it once in every step. `stepSeconds` — The length of the step. |
| `void Use(Frame frame)` | Uses the blur for a picture. The picture needs a perspective camera. `frame` — The picture. |

*Not compiled.*

```csharp
blur.FocusOn(12f);
```

## EffectChange

[Source](../../src/Shvlchck.Effects/Playing/EffectChange.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

A way from one picture to the next, from the file of an effect. A `PictureChanger` shows it.

Load with `EffectChange.Load`.

| Member | Behavior |
| --- | --- |
| `string Name { get; }` | Gets the name that people read. |
| `float Seconds { get; }` | Gets how long it takes, in seconds. |
| `string? SoundName { get; }` | Gets the name of its sound file, or null for none. The game loads and plays it. |
| `ChangeLook Look { get; }` | Gets what it looks like. A game can change a copy of it, and give that to `PictureChanger.Start` itself. |
| `static EffectChange Load(GameData data, string fileName)` | Reads a change from a file of the game. `data` — The game's data. `fileName` — The name of the file, such as `effects/burning-picture.json`. Returns the change. It can be started as often as needed. `ShvlchckException` — Thrown when the file is missing, has mistakes or is no change of scenes. |
| `void Start(PictureChanger changer, ScreenSize size, Action<Frame> drawWhatIsSeenNow, Vector2? point = null, float seed = 0f)` | Starts it. Call it before the game changes to its next scene. `changer` — What shows it. A game needs only one. `size` — How large the window is, such as the last `Frame.ScreenSize`. `drawWhatIsSeenNow` — Draws the picture that is on the screen now, such as `Game.Draw`. `point` — Where a circle, a slash or shattering begins, from (0, 0) for the top left corner of the picture to (1, 1), or null for the middle. `seed` — A number from 0 to 1 that makes this change different from others. `ArgumentException` — Thrown when one of the numbers is not possible. Passing null for `changer` throws `ArgumentNullException`. |

Example from the AI guide

*Not compiled.*

```csharp
change!.Start(changer!, lastSize, Draw);
```

## EffectFeel

[Source](../../src/Shvlchck.Effects/Playing/EffectFeel.cs) · [AI guide](../man/AI-Guide.md#make-a-hit-feel-strong)

Does for a game what effects wish for: the view shakes, zooms and flashes, the gamepad vibrates, and the game stands still for a moment. Call `Step` in each step, right after `EffectPlayer.Step`. While `IsFrozen` is true, the game leaves out everything of its own in that step, but not the effects. Then call `Show` in each picture. A freeze is counted in steps of the game and not in real time, and calm effects do not change it. So a recorded game with freezes plays the same again. Sounds are left to the game.

Create with `new EffectFeel()`.

| Member | Behavior |
| --- | --- |
| `bool CanFreeze { get; set; } = true` | Gets or sets whether the game may stand still. A game with several players at once should not. It changes how a recorded game goes on, so it must not be a setting of the player unless the recording has it too. |
| `GamepadVibration? Vibration { get; set; }` | Gets or sets what makes the gamepad vibrate, which is `devices.Vibration`, or null when the game lets it rest. |
| `bool IsFrozen { get; }` | Gets whether the figures of the game stand still in this step. |
| `void Step(float stepSeconds, ReadOnlySpan<EffectWish> wishes)` | Goes on by one step, and begins what effects wished for in it. `stepSeconds` — The length of the step. With 0, everything stands still. `wishes` — The wishes of the last step of the effects. |
| `void Show(Frame frame, float blend, WorldEffects? effects = null)` | Changes a picture. Call it after `Frame.UseCamera` and before `Frame.UseEffects`. `frame` — The picture. `blend` — How far the drawn moment is between the last two steps. `effects` — The effects of light of the game, which get the flash and the black and white, or null to leave these out. Passing null for `frame` throws `ArgumentNullException`. |
| `void Clear()` | Ends everything at once, such as when the player goes to another area. |

Example from the AI guide

*Not compiled.*

```csharp
feel.Step(time.StepSeconds, effects.Wishes);
```

Use [EffectSounds](Shvlchck.SoundMaking.md#effectsounds) to play the sound requests.

## EffectFlatWeather

[Source](../../src/Shvlchck.Effects/Playing/EffectFlatWeather.cs) · [AI guide](../man/AI-Guide.md#water-weather-slime-and-jelly-in-2d)

A weather from the file of an effect for a flat view: rain, snow, hail, ash or fog in several depths, also with lightning. Say with `FlatWeather.SetLedges` of `Falling` where things can land. Call `Step` once in every step, and `Draw` in every picture. `FindLight` gives the light of the world on such a day. For a world with depth, there is `EffectWeather`.

Load with `EffectFlatWeather.Load`.

| Member | Behavior |
| --- | --- |
| `string Name { get; }` | Gets the name that people read. |
| `FlatWeather Falling { get; }` | Gets what falls, where it lands, and the fog. A game says there what its ground and its water are. |
| `Weather Weather { get; }` | Gets the weather itself, which knows how white the world is. |
| `EffectWind? Wind { get; }` | Gets the wind of the file, or null when it has none. `Step` lets it go on. |
| `Effect? Bolt { get; }` | Gets one strike of lightning, or null when the file has none. `Step` starts it. |
| `ReadOnlySpan<EffectWish> Wishes { get; }` | Gets what the weather wished for in the last step: the sound of thunder. Read it after each `Step`. |
| `float FlashStrength { get; }` | Gets how bright lightning lights the world now, from 0 for not at all. It is part of `FindLight` already. |
| `float Ground { get; set; }` | Gets or sets how high the ground is, along Y. Lightning strikes there, and fog that does not fill the view lies there. `ArgumentException` — Thrown when the value is not an ordinary number. |
| `bool IsCalm { get; set; }` | Gets or sets whether it is calm, so that lightning lights the world only a little. Connect it to the same setting as `EffectPlayer.IsCalm`. |
| `float CalmShare { get; set; }` | Gets or sets how much of the light of lightning is left while it is calm, from 0 to 1. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float Share { get; set; }` | Gets or sets how much of it there is, from 0 for none to 1 for what the file says. A storm can come up and go away with it. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `static EffectFlatWeather Load(GameData data, string fileName, ArtStyle? style = null)` | Reads a weather from a file of the game. `data` — The game's data. `fileName` — The name of the file, such as `effects/downpour-2d.json`. `style` — How the game is drawn, or null for the style that the file was made for. Returns the weather, over a world without snow. `ShvlchckException` — Thrown when the file is missing, has mistakes or has no weather for a flat view. |
| `void Settle()` | Makes the world as white at once as this weather can make it. |
| `void ContinueFrom(EffectFlatWeather other)` | Begins where another weather is: what falls stays where it is, the world is as white, and the time of the next lightning is the same. `other` — The other weather. Passing null for `other` throws `ArgumentNullException`. |
| `void Step(float stepSeconds, Vector2 viewCenter, Vector2 viewSize, EffectPlayer? player = null)` | Lets time go by: things fall and land, the wind blows, snow gets higher, and lightning strikes. `stepSeconds` — The length of the step. `viewCenter` — The middle of what the camera shows. `viewSize` — How wide and high that is, in units. `player` — What plays the strikes of lightning, or null to see only their light. Call this before `EffectPlayer.Step`. Both together never flash more than three times in one second. |
| `Color FindLight(Color light)` | Gives the light of the world in this weather: gray below clouds, darker before a storm, and bright while lightning strikes. `light` — The light without the weather, such as `WorldEffects.LightColor` of the game. Returns the light to use in its place. |
| `void Draw(Frame frame)` | Draws what falls, the snow on the ledges and the fog. The picture needs a flat camera. `frame` — The picture. |

Example from the AI guide

*Not compiled.*

```csharp
rain = EffectFlatWeather.Load(start.Data, "effects/downpour-2d.json", style);
```

## EffectGrass

[Source](../../src/Shvlchck.Effects/Playing/EffectGrass.cs) · [AI guide](../man/AI-Guide.md#wind-grass-trees-and-flags)

The look of grass from the file of an effect, such as a meadow or a dry steppe. The file does not know the ground of a game. Plant the blades with `GraphicsDevice.CreateGrassField`, and draw them as a `Grass` with this `Look`. Give the ground the `GrassLook.GroundColor`.

Load with `EffectGrass.Load`.

| Member | Behavior |
| --- | --- |
| `string Name { get; }` | Gets the name that people read. |
| `GrassLook Look { get; }` | Gets the look itself. A game can change it at any time, such as `GrassLook.Dryness` in summer. |
| `static EffectGrass Load(GameData data, string fileName)` | Reads the look of grass from a file of the game. `data` — The game's data. `fileName` — The name of the file, such as `effects/meadow.json`. Returns the grass. `ShvlchckException` — Thrown when the file is missing, has mistakes or is no grass. |

Example from the AI guide

*Not compiled.*

```csharp
grass = EffectGrass.Load(start.Data, "effects/meadow.json");
```

## EffectJelly

[Source](../../src/Shvlchck.Effects/Playing/EffectJelly.cs) · [AI guide](../man/AI-Guide.md#water-weather-slime-and-jelly-in-2d)

Jelly from the file of an effect: a picture that wobbles when it lands, is pushed or is hit, and then comes to rest. Each thing that wobbles needs one of its own. Tell `Wobble` what happens to the thing, call `Step` once in every step, and `Draw` in every picture instead of drawing the sprite. What the thing is in the game stays as large as it is.

Load with `EffectJelly.Load`.

| Member | Behavior |
| --- | --- |
| `string Name { get; }` | Gets the name that people read. |
| `JellyWobble Wobble { get; }` | Gets how it wobbles. Call its methods when the thing lands, jumps, is pushed or is hit. |
| `Color? Color { get; }` | Gets the color that is multiplied with the picture, or null to leave the picture as it is. |
| `static EffectJelly Load(GameData data, string fileName, ArtStyle? style = null)` | Reads jelly from a file of the game. `data` — The game's data. `fileName` — The name of the file, such as `effects/wobbling-jelly-2d.json`. `style` — How the game is drawn, or null for the style that the file was made for. Returns the jelly, at rest. `ShvlchckException` — Thrown when the file is missing, has mistakes or is no jelly. |
| `void Step(float stepSeconds)` | Lets it wobble on. Call it once in every step. `stepSeconds` — The length of the step. |
| `void Draw(Frame frame, in Sprite sprite)` | Draws the picture as it is bent now. The picture needs a flat camera. `frame` — The picture. `sprite` — What the thing looks like at rest. It cannot be turned. Passing null for `frame` throws `ArgumentNullException`. |

Example from the AI guide

*Not compiled.*

```csharp
jelly = EffectJelly.Load(start.Data, "effects/wobbling-jelly-2d.json", style);
```

## EffectMarks

[Source](../../src/Shvlchck.Effects/Playing/EffectMarks.cs) · [AI guide](../man/AI-Guide.md#footprints-tracks-and-fog-that-parts)

The marks from the file of an effect, such as footprints in snow or a trace in the grass. A game has one `GroundMemory` for its world. Call `SetUp` with it once, and then `Press` or `Stir` where something goes. The rest of the file is read with its own class, such as `EffectSurface`.

Load with `EffectMarks.Load`.

| Member | Behavior |
| --- | --- |
| `string Name { get; }` | Gets the name that people read. |
| `MarkShape Shape { get; }` | Gets what leaves the marks. |
| `float Width { get; }` | Gets how wide a mark is. |
| `float Depth { get; }` | Gets how deep a mark is, which is 0 in grass and in fog. |
| `bool IsInFog { get; }` | Gets whether they are in the fog, so that a game calls `Stir` and not `Press`. |
| `static EffectMarks Load(GameData data, string fileName)` | Reads the marks from a file of the game. `data` — The game's data. `fileName` — The name of the file, such as `effects/footprints-in-snow.json`. Returns the marks. `ShvlchckException` — Thrown when the file is missing, has mistakes or has no marks. |
| `void SetUp(GroundMemory memory)` | Tells a memory how long these marks stay, and how deep and how high they are at most. It changes only what belongs to these marks. A game with footprints in snow, a meadow and fog can set up the same memory with a file for each of them. `memory` — The memory of the game. Passing null for `memory` throws `ArgumentNullException`. |
| `void Press(GroundMemory memory, Vector2 from, Vector2 to, bool isLeft = false, float rolled = 0f)` | Leaves a mark where something goes. For a foot, that is once for each step, and for the others in each step of the game. `memory` — The memory of the game. `from` — The X and Z where the way begins. A foot points from here to `to`. `to` — The X and Z where the way ends. A foot stands here. `isLeft` — Whether it is the left foot. For the others, it makes no difference. `rolled` — How far a wheel had rolled in all at the first place, so that its tread goes on evenly. Passing null for `memory` throws `ArgumentNullException`. |
| `void Stir(GroundMemory memory, Vector2 place, Vector2 velocity)` | Opens the fog where somebody goes. Call it in every step of the game. `memory` — The memory of the game. `place` — The X and Z of where they are. `velocity` — How fast they go along X and Z, in units for each second. Passing null for `memory` throws `ArgumentNullException`. |

Example from the AI guide

*Not compiled.*

```csharp
footprints = EffectMarks.Load(start.Data, "effects/footprints-in-snow.json");
```

## EffectScreen

[Source](../../src/Shvlchck.Effects/Playing/EffectScreen.cs) · [AI guide](../man/AI-Guide.md#break-dissolve-and-change-the-picture)

A look of the whole picture, from the file of an effect, such as an old TV or rain on the lens. It can come and go softly. Call `Step` in every step, and `Use(Frame)` for every picture. To use several at once, give all of them to `Use(Frame, ReadOnlySpan<EffectScreen>)`. `PictureLooks` explains in which order the picture goes through them.

Load with `EffectScreen.Load`.

| Member | Behavior |
| --- | --- |
| `string Name { get; }` | Gets the name that people read. |
| `ScreenForm Form { get; }` | Gets which look it is. |
| `float Share { get; set; } = 1f` | Gets or sets how much of it the game wants, from 0 for nothing to 1 for what the file says. Danger can follow the life of a player this way. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `bool IsCalm { get; set; }` | Gets or sets whether it is calm: a broken signal and color fringes keep only `CalmShare` of their strength, danger does not beat, and an old film stands still. Connect it to the same setting as `EffectPlayer.IsCalm`. |
| `float CalmShare { get; set; } = 0.2f` | Gets or sets how much is left of a broken signal and color fringes while it is calm, from 0 to 1. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `bool IsVisible { get; }` | Gets whether something of it is seen at the moment. |
| `static EffectScreen Load(GameData data, string fileName)` | Reads a look of the screen from a file of the game. `data` — The game's data. `fileName` — The name of the file, such as `effects/old-tv.json`. Returns the look. It is there from the beginning. Call `HideAtOnce` when it should come later. `ShvlchckException` — Thrown when the file is missing, has mistakes or is no look of the screen. |
| `void Show()` | Lets it come. It needs as long as the file says. |
| `void Hide()` | Lets it go. It needs as long as the file says. |
| `void HideAtOnce()` | Takes it away at once, such as before it comes for the first time. |
| `void Step(float stepSeconds)` | Lets time go by. Call it once in every step. `stepSeconds` — The length of the step. |
| `void Use(Frame frame)` | Uses only this look for a picture. `frame` — The picture. |
| `static void Use(Frame frame, params ReadOnlySpan<EffectScreen> screens)` | Uses several looks at once for a picture. Their order makes no difference. Of two with the same form, the last one counts. Texts and menus change too when one of the looks that are seen wants it. `frame` — The picture. `screens` — The looks. Passing null for `frame` throws `ArgumentNullException`. |

Example from the AI guide

*Not compiled.*

```csharp
EffectScreen.Use(frame, tv!, danger!);
```

## EffectSideWater

[Source](../../src/Shvlchck.Effects/Playing/EffectSideWater.cs) · [AI guide](../man/AI-Guide.md#water-weather-slime-and-jelly-in-2d)

Water from the file of an effect for a flat view, seen from the side: a pond, a stream or a world under water. Call `AddLine` once for each pond, `Step` once in every step, and `Draw` in every picture after everything that the water mirrors or colors. When something falls in, call `WaterLine.Splash`. For a world with depth, there is `EffectWater`.

Load with `EffectSideWater.Load`.

| Member | Behavior |
| --- | --- |
| `string Name { get; }` | Gets the name that people read. |
| `SideWaterLook Look { get; set; }` | Gets or sets what the water looks like. The file says what it is at first. |
| `IReadOnlyList<WaterLine> Lines { get; }` | Gets the ponds, each with its waves and its splashes. |
| `bool IsCalm { get; set; }` | Gets or sets whether it is calm: the light in the water keeps only `CalmShare` of its strength, and nothing sways. Connect it to the same setting as `EffectPlayer.IsCalm`. Waves stay as high as they are, because things float on them. |
| `float CalmShare { get; set; } = 0.2f` | Gets or sets how much is left of the light and the swaying while it is calm, from 0 to 1. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `static EffectSideWater Load(GameData data, string fileName, ArtStyle? style = null)` | Reads water from a file of the game. `data` — The game's data. `fileName` — The name of the file, such as `effects/calm-pond-2d.json`. `style` — How the game is drawn, or null for the style that the file was made for. Returns the water, without a pond yet. `ShvlchckException` — Thrown when the file is missing, has mistakes or is no water for a flat view. |
| `WaterLine AddLine(float left, float right, float height, float spacing = 0.125f)` | Adds a pond whose waves, splashes and speeds are as the file says. `left` — Its left end, along X. Waves come back from there. `right` — Its right end. `height` — How high still water is, along Y. `spacing` — How far apart its springs are. Smaller ones give finer waves. Returns the surface of the pond. `ArgumentException` — Thrown when the ends are not possible, or when it would need too many springs. |
| `void Step(float stepSeconds)` | Lets time go by in all ponds. Call it once in every step. `stepSeconds` — The length of the step. |
| `void Draw(Frame frame, int layer = 0, float bottom = -1000f)` | Draws all ponds over what is in the picture so far. The picture needs a flat camera. `frame` — The picture. `layer` — The draw layer. Everything on lower layers is mirrored and colored. `bottom` — How far down the water reaches, along Y. Passing null for `frame` throws `ArgumentNullException`. |

Example from the AI guide

*Not compiled.*

```csharp
water = EffectSideWater.Load(start.Data, "effects/calm-pond-2d.json", style);
```

## EffectSlime

[Source](../../src/Shvlchck.Effects/Playing/EffectSlime.cs) · [AI guide](../man/AI-Guide.md#water-weather-slime-and-jelly-in-2d)

Slime from the file of an effect: a puddle whose drops flow into each other and apart again, with drops that fall from a ceiling. It lies at `Place`. Call `Step` once in every step and `Draw` in every picture. When something steps in or lands in it, call `Push`. The same steps always give the same slime. It is only seen: a game decides itself what the slime does.

Load with `EffectSlime.Load`.

| Member | Behavior |
| --- | --- |
| `string Name { get; }` | Gets the name that people read. |
| `Vector2 Place { get; set; }` | Gets or sets where the middle of the puddle lies on the ground. All of the slime moves along at once. `ArgumentException` — Thrown when the value is not an ordinary number. |
| `float? Ceiling { get; set; }` | Gets or sets how high above the ground the ceiling is from which drops fall, or null for none. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number above 0. |
| `float Width { get; }` | Gets how wide the puddle is, in units. |
| `int FallenCount { get; }` | Gets how many drops have fallen into the puddle so far. |
| `static EffectSlime Load(GameData data, string fileName, ArtStyle? style = null)` | Reads slime from a file of the game. `data` — The game's data. `fileName` — The name of the file, such as `effects/green-slime-2d.json`. `style` — How the game is drawn, or null for the style that the file was made for. Returns the slime, at the middle of the world. `ShvlchckException` — Thrown when the file is missing, has mistakes or is no slime. |
| `void ContinueFrom(EffectSlime other)` | Begins where another slime is, so that a change of its look does not let it jump. `other` — The other slime. With another number of drops, they begin where they want to be. Passing null for `other` throws `ArgumentNullException`. |
| `void Push(Vector2 place, float reach, float pushSpeed)` | Pushes the slime away from a place, such as when somebody lands in it. Then it flows back. `place` — The place in the world. `reach` — How far away drops still notice it, in units. `pushSpeed` — How fast the nearest drops fly away, in units each second. `ArgumentException` — Thrown when a number is not an ordinary one, or the reach is not above 0. |
| `void Step(float stepSeconds)` | Lets the slime move. Call it once in every step. `stepSeconds` — The length of the step. |
| `void Draw(Frame frame, int layer = 0, float depth = 0f)` | Draws the slime. The picture needs a flat camera. `frame` — The picture. `layer` — The draw layer. `depth` — Where it is between other things of its layer. Passing null for `frame` throws `ArgumentNullException`. |

Example from the AI guide

*Not compiled.*

```csharp
slime = EffectSlime.Load(start.Data, "effects/green-slime-2d.json", style);
```

## EffectSurface

[Source](../../src/Shvlchck.Effects/Playing/EffectSurface.cs) · [AI guide](../man/AI-Guide.md#metal-glass-wood-and-ground)

A material from the file of an effect, such as gold, glass or a lawn. Many things can wear it. Give `Material` to `MeshInstance.Material`. Call `Step` once in every step when it is lava, because only that moves. Things mirror more than the sky only after `Frame.UseSurroundings`.

Load with `EffectSurface.Load`.

| Member | Behavior |
| --- | --- |
| `string Name { get; }` | Gets the name that people read. |
| `Material Material { get; }` | Gets the material itself. A game can change it at any time, such as `Material.Wetness` when it rains. Without that, it stays as the file says. When the file is for the floor, its pattern stays in its place in the world, and goes on from one piece to the next. |
| `double Seconds { get; }` | Gets for how many seconds lava has moved. A slow one has fewer than went by. |
| `static EffectSurface Load(GameData data, string fileName)` | Reads a material from a file of the game. `data` — The game's data. `fileName` — The name of the file, such as `effects/gold.json`. Returns the material. `ShvlchckException` — Thrown when the file is missing, has mistakes or is no material. |
| `void Step(float stepSeconds)` | Lets time go by, which moves lava. Everything else stays as it is. `stepSeconds` — The length of the step. |
| `void GoTo(double moment)` | Goes to a moment at once, such as after a saved game. `moment` — For how many seconds lava has moved. |

Example from the AI guide

*Not compiled.*

```csharp
gold = EffectSurface.Load(start.Data, "effects/gold.json");
```

## EffectWater

[Source](../../src/Shvlchck.Effects/Playing/EffectWater.cs) · [AI guide](../man/AI-Guide.md#water-that-mirrors-the-world)

Water from the file of an effect, with its time and its rings. One can draw many areas, such as all puddles of a yard. Call `Step` once in every step, and `Draw` for each area in every picture, or `DrawSea` once for a sea. For rings, call `AddRings` once and then `Touch` whenever something hits the water. To let things float, give `FindPoint` to the library Shvlchck.Floating. For a flat view, there is `EffectSideWater`.

Load with `EffectWater.Load`.

| Member | Behavior |
| --- | --- |
| `string Name { get; }` | Gets the name that people read. |
| `WaterLook Look { get; }` | Gets what the water looks like. A game can change it at any time, such as its ripples when wind comes up. Only the glitter and the light on the ground come from the file again for each picture. |
| `SeaWaves? Waves { get; }` | Gets the large waves, or null for water without them. |
| `bool IsRiver { get; }` | Gets whether it flows. Then it needs a `River`. |
| `float Height { get; set; }` | Gets or sets how high the sea or still water is, for `DrawSea` and `FindPoint`. |
| `River? River { get; set; }` | Gets or sets the way that the water flows, or null when it does not. The river gets the speed from the file. |
| `float Seconds { get; }` | Gets for how many seconds the water has moved in the last step. |
| `WaterRings? Rings { get; set; }` | Gets or sets the rings, or null before `AddRings`. Rings from another water get the speed of this one, such as when a lake turns to mud. |
| `bool IsCalm { get; set; }` | Gets or sets whether it is calm: the glitter and the light on the ground keep only `CalmShare` of their strength. Connect it to the same setting as `EffectPlayer.IsCalm`. Waves stay as high as they are, because things float on them. |
| `float CalmShare { get; set; } = 0.2f` | Gets or sets how much is left of the glitter and of the light on the ground while it is calm, from 0 to 1. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `static EffectWater Load(GameData data, string fileName)` | Reads water from a file of the game. `data` — The game's data. `fileName` — The name of the file, such as `effects/mountain-lake.json`. Returns the water. `ShvlchckException` — Thrown when the file is missing, has mistakes or is no water. |
| `WaterRings AddRings(Vector2 corner, Vector2 size, float cellSize, Func<Vector2, bool> isWater)` | Says where the water is, so that rings can run on it. They are as fast and last as long as the file says. `corner` — The corner with the smallest X and Z, as X and Z of the world. `size` — How far the rings can run along X and along Z, in units of the world. `cellSize` — How large the cells are in which rings are worked out. Rings are smooth when they are at least six cells wide. `isWater` — Says for the X and Z of a place whether there is water. Rings come back from everything else, such as rocks. Returns the rings. `ArgumentException` — Thrown when a size is not possible, or when there would be more than `WaterRings.MostCells` cells along one side. |
| `void Touch(Vector2 place, float radius, float depth)` | Lets something hit the water, which starts a ring. Where there is no water, nothing happens. `place` — The X and Z of the place in the world. `radius` — How wide the thing is, from its middle to its edge. `depth` — How far it pushes the water down in its middle, in units of the world. `InvalidOperationException` — Thrown when nobody called `AddRings`. |
| `void Step(float stepSeconds)` | Lets time go by for the ripples and the rings. Call it once in every step. `stepSeconds` — The length of the step. |
| `WaterPoint? FindPoint(Vector2 place)` | Finds the water at a place, with its waves, its rings and the way that it flows. It is what the last step has left. `place` — The X and Z of the place in the world. Returns the water, or null beside a river. Still water and a sea are everywhere, so the game has to say where their shores are. |
| `void GoTo(double moment)` | Goes to a moment at once, such as after a saved game, so that the ripples do not begin again. `moment` — For how many seconds the ripples have moved. The rings stay as they are. |
| `void Draw(Frame frame, Mesh area, Vector3 position = default, int layer = 0)` | Draws one area of the water. The picture needs a perspective camera. `frame` — The picture. `area` — The outline of the water. All of its corners must have the same Y. `position` — Where the center of the outline is. `layer` — The draw layer. Passing null for `frame` throws `ArgumentNullException`. |
| `void DrawSea(Frame frame, int layer = 0)` | Draws a sea that reaches the horizon on all sides, at `Height`. The picture needs a perspective camera. `frame` — The picture. `layer` — The draw layer. `InvalidOperationException` — Thrown when the file has no waves. Passing null for `frame` throws `ArgumentNullException`. |

Example from the AI guide

*Not compiled.*

```csharp
sea = EffectWater.Load(start.Data, "effects/gentle-sea.json");
```

## EffectWeather

[Source](../../src/Shvlchck.Effects/Playing/EffectWeather.cs) · [AI guide](../man/AI-Guide.md#rain-snow-and-thunderstorms)

A weather from the file of an effect, such as a drizzle, a blizzard or a thunderstorm. Call `Step` once in every step, and in every picture `Use(Frame, Sky, Haze, Light)` right after the sky, or `Use(Frame)` to leave the sky as it is. The world begins dry. A saved game needs only `Graphics.Weather.Wetness` and `Graphics.Weather.SnowCover`.

Load with `EffectWeather.Load`.

| Member | Behavior |
| --- | --- |
| `string Name { get; }` | Gets the name that people read. |
| `Weather Weather { get; }` | Gets the weather itself, which knows how wet and how white the world is. |
| `EffectWind? Wind { get; }` | Gets the wind of the file, or null when it has none. `Step` lets it go on. Give it to grass, trees, flags and water too. A game with a wind of its own sets `Graphics.Weather.Wind` in place of it. |
| `Effect? Bolt { get; }` | Gets one strike of lightning, or null when the file has none. `Step` starts it. |
| `ReadOnlySpan<EffectWish> Wishes { get; }` | Gets what the weather wished for in the last step: the sound of thunder. Read it after each `Step`. |
| `float FlashStrength { get; }` | Gets how bright lightning lights the world now, from 0 for not at all. It is part of the light already in `Use(Frame, Sky, Haze, Light)`. |
| `float LightningDegrees { get; set; } = 90f` | Gets or sets where lightning strikes, seen from above, in degrees. 0 is right, and 90 away from the viewer. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number. |
| `float LightningSpread { get; set; } = 180f` | Gets or sets how far to both sides of `LightningDegrees` it strikes, in degrees. 180 is all around. `ArgumentOutOfRangeException` — Thrown when the value is not an ordinary number of at least 0. |
| `bool IsCalm { get; set; }` | Gets or sets whether it is calm, so that lightning lights the world only a little. Connect it to the same setting as `EffectPlayer.IsCalm`. |
| `float CalmShare { get; set; } = 0.2f` | Gets or sets how much of the light of lightning is left while it is calm, from 0 to 1. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `float Share { get; set; } = 1f` | Gets or sets how much of it there is, from 0 for none to 1 for what the file says. A storm can come up and go away with it. It changes what falls, the sky, the haze and the wind. How wet and how white the world is follows slowly. Below a half, no lightning strikes. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `static EffectWeather Load(GameData data, string fileName)` | Reads a weather from a file of the game. `data` — The game's data. `fileName` — The name of the file, such as `effects/thunderstorm.json`. Returns the weather, over a dry world. `ShvlchckException` — Thrown when the file is missing, has mistakes or has no weather. |
| `void Settle()` | Makes the world as wet and as white at once as this weather can make it. |
| `void ContinueFrom(EffectWeather other)` | Begins where another weather is: the world is as wet and as white, and the time of the next lightning is the same. A game can let one weather become another with it. `other` — The other weather. Passing null for `other` throws `ArgumentNullException`. |
| `void Step(float stepSeconds, Vector3 viewer = default, EffectPlayer? player = null)` | Lets time go by: things fall, the wind blows, the world changes, and lightning strikes. `stepSeconds` — The length of the step. `viewer` — Where the camera is. Lightning strikes around it. `player` — What plays the strikes of lightning, or null to see only their light. Call this before `EffectPlayer.Step`. Both together never flash more than three times in one second. |
| `void Use(Frame frame)` | Lets it fall in a picture, and makes the world wet and white. The sky, the haze and the light stay as they are. `frame` — The picture. Passing null for `frame` throws `ArgumentNullException`. |
| `void Use(Frame frame, Sky sky, Haze haze, Light light)` | Does the same, and changes the sky, the haze and the light as the file says. Call it after those were given to the picture. `frame` — The picture. `sky` — The sky of the picture, such as `EffectSky.Sky`. This changes a copy. `haze` — The haze of the picture. `light` — The light of the picture. Passing null for `frame` or `sky` or `haze` or `light` throws `ArgumentNullException`. |

Example from the AI guide

*Not compiled.*

```csharp
storm = EffectWeather.Load(start.Data, "effects/thunderstorm.json");
```

## EffectWind

[Source](../../src/Shvlchck.Effects/Playing/EffectWind.cs) · [AI guide](../man/AI-Guide.md#wind-grass-trees-and-flags)

A wind from the file of an effect, such as a light breeze or a sandstorm. Call `Step` once in every step, before everything that moves in the wind. Give `Wind` to grass, trees, flags, water, clouds and `EffectPlayer.UseWind(Wind)`, and `Haze` to `Frame.UseHaze`. When the file has parts too, such as flying sand, read them with `Effect.Load` from the same file.

Load with `EffectWind.Load`.

| Member | Behavior |
| --- | --- |
| `string Name { get; }` | Gets the name that people read. |
| `Wind Wind { get; }` | Gets the wind itself. A game can turn it slowly with `Wind.Degrees`. |
| `Haze? Haze { get; }` | Gets the dust that hides what is far away, or null when the wind carries none. |
| `float Share { get; set; } = 1f` | Gets or sets how much of it there is, from 0 for no wind to 1 for what the file says. A storm can come up slowly with it. It sets `Wind.Speed`, and how much the dust hides. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `static EffectWind Load(GameData data, string fileName)` | Reads a wind from a file of the game. `data` — The game's data. `fileName` — The name of the file, such as `effects/storm.json`. Returns the wind. `ShvlchckException` — Thrown when the file is missing, has mistakes or has no wind. |
| `void Step(float stepSeconds)` | Lets time go by. The gusts travel on. `stepSeconds` — The length of the step. |

Example from the AI guide

*Not compiled.*

```csharp
wind = EffectWind.Load(start.Data, "effects/gusts.json");
```

## FigureLook

[Source](../../src/Shvlchck.Effects/Playing/FigureLook.cs) · [AI guide](../man/AI-Guide.md#make-a-hit-feel-strong)

What effects do to one figure or thing: a flash of one color, an outline, copies behind a fast move, and patterns such as frost. It can also dissolve, become a hologram, hide, or fall into its own pieces. Make one for each figure, give it to an effect with `PlayingEffect.ShowOn`, and draw the figure with `Draw(Frame, ReadOnlySpan<Sprite>)` instead of `Frame.Draw(in Sprite)`. Without an effect, the figure is drawn exactly as before. After it dissolved or broke, nothing of it is drawn any more until `Restore`, or until an effect lets it appear.

Create with `new FigureLook()`.

| Member | Behavior |
| --- | --- |
| `float Thickness { get; set; } = 0.5f` | Gets or sets how far in front of the figure something must be to count as a wall, in units of the world. About half the figure is right, so that its own arm does not hide it. `ArgumentOutOfRangeException` — Thrown when the value is below 0. |
| `float Height { get; set; } = 1.5f` | Gets or sets how high the figure is, in units of the world. A tint such as frost grows over this way. `ArgumentOutOfRangeException` — Thrown when the value is not above 0. |
| `Lamp? Lamp { get; set; }` | Gets or sets the lamp in whose light the figure is seen when an effect shows it only there, or null for the first lamp of the effect. |
| `BrokenMesh? BreaksInto { get; set; }` | Gets or sets the solid pieces into which the first mesh of the figure falls, or null. Without them, a figure of several meshes falls apart into these. Make them while the game loads, because that takes a moment. The game frees them. |
| `bool IsGone { get; }` | Gets whether the figure dissolved, broke or was hidden, so that nothing whole is seen of it. |
| `bool IsChanged { get; }` | Gets whether an effect changes the figure at the moment. |
| `void Hide()` | Hides the figure at once, such as a mine that only a scan shows. |
| `void Restore()` | Shows the whole figure again, such as at the beginning of a new round. Pieces that still fly are gone. |
| `void Draw(Frame frame, in Sprite sprite)` | Draws a figure of one sprite. `frame` — The picture. `sprite` — The sprite. |
| `void Draw(Frame frame, in MeshInstance mesh)` | Draws a figure of one mesh. `frame` — The picture. `mesh` — The mesh. |
| `void Draw(Frame frame, ReadOnlySpan<Sprite> pieces)` | Draws a figure of several sprites. Call it once for all of them, so that no line is between them. `frame` — The picture. `pieces` — The sprites, in the order in which they cover each other. Passing null for `frame` throws `ArgumentNullException`. |
| `void Draw(Frame frame, ReadOnlySpan<MeshInstance> pieces)` | Draws a figure of several meshes. Call it once for all of them. `frame` — The picture. `pieces` — The meshes. Passing null for `frame` throws `ArgumentNullException`. |
| `void Remember(ReadOnlySpan<Sprite> pieces)` | Remembers how the figure stands in a step, for its copies and its pieces. Drawing it does the same, so a game needs this only when it does not draw every step, such as for a single picture of a moment. `pieces` — The sprites of the figure. |
| `void Remember(ReadOnlySpan<MeshInstance> pieces)` | Remembers how the figure stands in a step, for its copies and its pieces. Drawing it does the same, so a game needs this only when it does not draw every step, such as for a single picture of a moment. `pieces` — The meshes of the figure. |

Example from the AI guide

*Not compiled.*

```csharp
effects.Start(flash!, place).ShowOn(postLook);
```
