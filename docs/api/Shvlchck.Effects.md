❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Effects</h1>

</div>

Load effects, start and move them, and draw them with the game’s camera. The player also reports requests for game-managed sound, shaking and flashes. It uses [Shvlchck.Core](Shvlchck.Core.md), [Shvlchck.Graphics](Shvlchck.Graphics.md) and [Shvlchck.Particles](Shvlchck.Particles.md).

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
| [EffectSky](#effectsky) | The sky, the haze and the sun of a world with depth, from the file of an effect. |
| [EffectBrightLight](#effectbrightlight) | How a picture shows light that is brighter than white, from the file of an effect. |
| [EffectBlur](#effectblur) | How everything far away blurs, from the file of an effect. |

## Effect

[Source](../../src/Shvlchck.Effects/Playing/Effect.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

An effect made of parts, ready to be played by an `EffectPlayer`. Load it once, and start it as often as needed. The other families do not play. Read them with `EffectMood.Read`, `EffectSky.Read`, `EffectBrightLight.Read` or `EffectBlur.Read`.

Load a validated effect with `Read`. Give it to an `EffectPlayer` to start it.

| Member | Behavior |
| --- | --- |
| `string Name { get; }` | Gets the name that people read. |
| `ArtStyle Style { get; }` | Gets the style in which it is drawn. |
| `float? Seconds { get; }` | Gets how long it takes at most until nothing of it is left, in seconds, or null when it goes on until the game ends it. |
| `static Effect Read(GameData data, string name, ArtStyle? style = null)` | Reads an effect from a file of the game. `data` — The game's data. `name` — The name of the file, such as `effects/heavy-hit.json`. `style` — The style in which it is drawn, or null for the usual values of the one that it was made for. Returns the effect. `ShvlchckException` — Thrown when the file is missing or has mistakes, or when it belongs to another family, such as a mood. The message says what to do. |

```csharp
Effect heavyHit = Effect.Read(data, "effects/heavy-hit.json");
```

## EffectPlayer

[Source](../../src/Shvlchck.Effects/Playing/EffectPlayer.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

Plays effects in any game: starts them, moves them on and draws them. It has a fixed number of places for effects and for the things that fly, and makes no garbage while it plays. When all places are taken, what is least important goes first, such as smoke, so that hits can still be seen. A file can say how important each part is. It never changes the game. After each step, `Wishes` has what the effects would like: that the view shakes, that a color flashes, or that a sound plays. The game does it, or not. An effect takes no random numbers from the game. The same effect with the same number for chance always looks the same.

Create one with the game’s graphics device and a particle view. Capacity arguments must each be at least 1. A null device, effect or frame throws `ArgumentNullException`. A negative or nonfinite step duration throws `ArgumentOutOfRangeException`. Read wishes after `Step`, before the next step or clear, because the span refers to reused storage.

| Member | Behavior |
| --- | --- |
| `EffectPlayer(GraphicsDevice graphics, ParticleView view, int mostThings = 1000, int mostEffects = 32)` | Gets ready to play effects. `graphics` — The connection to the graphics card, which the game gets when it loads. `view` — From where the game shows its world. `mostThings` — The most particles, puffs and pieces of all effects at once. `mostEffects` — The most effects at once. `ArgumentOutOfRangeException` — Thrown when one of the numbers is below 1. |
| `ParticleView View { get; }` | Gets from where the game shows its world. |
| `bool IsCalm { get; set; }` | Gets or sets whether effects are calm: lamps do not flicker, and flashes and shaking keep only `CalmShare` of their strength. Connect it to a setting that players can find. For everybody, the view never flashes more than three times in one second. |
| `float CalmShare { get; set; }` | Gets or sets how much is left of flashes and shaking while effects are calm, from 0 to 1. Defaults to 0.2. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `int ThingCount { get; }` | Gets how many particles, puffs and pieces there are now. |
| `int EffectCount { get; }` | Gets how many effects are playing now. |
| `ReadOnlySpan<EffectWish> Wishes { get; }` | Gets what the effects wished for in the last step. Read it after each `Step`. |
| `void UseWind(Vector3 direction, float strength)` | Lets a wind blow from now on. It takes only what follows the wind in its file, such as smoke. `direction` — Where it blows to. Its length makes no difference. `strength` — How fast it blows, in units each second. 0 ends it. `ArgumentException` — Thrown when the direction points nowhere, or the strength is below 0. |
| `void Prepare(Effect effect)` | Prepares the pictures for an effect. Without it, the first start of an effect in a new style takes a moment longer. `effect` — The effect. |
| `PlayingEffect Start(Effect effect, Vector3 place, int? chance = null)` | Starts an effect. `effect` — The effect. `place` — Where it is. In `ParticleView.FromAbove`, `ParticleCloud.GetPlace` makes it. `chance` — The number for chance, or null for another one each time. Returns the playing effect, to move or end it. When all places are taken, it gets that of a less important one, however far that is, or else of an equally important one that is at least half over. An effect without an end keeps its place. The returned one is not playing when there is no such place. `ArgumentException` — Thrown when the place is not made of ordinary numbers. |
| `void Step(float seconds)` | Moves everything on. Call it once in every step in which the game goes on. `seconds` — The length of the step. |
| `void Clear()` | Ends all effects at once, for example because the player is suddenly somewhere else. |
| `void Draw(Frame frame, float blend, int layer = 0)` | Draws all effects on one layer. Their lamps shine only when the game called `Frame.UseEffects` before in a flat world, or `Frame.UseLight` in one with depth. Particles that are brighter than white are only white, unless the game called `Frame.UseBrightLight` before. `frame` — The picture. It already uses the camera. `blend` — How far the drawn moment is between the last two steps, or 1 while everything stands still. `layer` — The layer. |
| `float MeasurePaintedArea()` | Adds up the areas of everything that is drawn, in square units of the world. Where things cover each other, each of them counts, because the graphics card paints all of them. Returns the area. |

```csharp
effects.Start(heavyHit, place);
effects.Step(time.StepSeconds);
```

## PlayingEffect

[Source](../../src/Shvlchck.Effects/Playing/PlayingEffect.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

An effect that an `EffectPlayer` started. Keep it to move or end the effect. Everything here does nothing once the effect is over, so nobody has to remember whether it still plays.

Get it from `EffectPlayer.Start`. It identifies one play of an effect, even when the player reuses that slot. The default handle is inactive. `MoveTo` requires finite coordinates and `PointAlong` requires a finite nonzero direction. Both throw `ArgumentException` for invalid values. `Adjust` requires positive finite size and speed and finite nonnegative strength, even on an inactive handle, and throws `ArgumentOutOfRangeException` on failure.

| Member | Behavior |
| --- | --- |
| `bool IsPlaying { get; }` | Gets whether something of it is left. |
| `void MoveTo(Vector3 place)` | Moves it to another place, such as along with the figure that it belongs to. Call it before the step. `place` — The place. `ArgumentException` — Thrown when the place is not made of ordinary numbers. |
| `void PointAlong(Vector3 direction)` | Turns it. Only what flies in the direction of the effect looks at it. At first, that is to the right. `direction` — The direction. Its length makes no difference. `ArgumentException` — Thrown when it points nowhere. |
| `void Adjust(float size = 1f, float speed = 1f, float strength = 1f)` | Changes how large, fast and strong it is, on top of what its file says. What flies already keeps its size. `size` — How large it is. 1 is as in the file. `speed` — How fast it runs. `strength` — How strong it is, from 0 for none. `ArgumentOutOfRangeException` — Thrown when the size or speed is not above 0, or the strength is below 0. |
| `void End()` | Ends it softly. Nothing new begins, and what is there fades as usual. |
| `void Stop()` | Ends it at once. Nothing of it is left. |

```csharp
if (playing.IsPlaying)
{
    playing.MoveTo(place);
}
```

## EffectWish

[Source](../../src/Shvlchck.Effects/Playing/EffectWish.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

One wish of an effect. `EffectPlayer.Wishes` has those of the last step.

Read these values from `EffectPlayer.Wishes`. Use `Kind` to decide which payload fields matter.

Construct with `EffectWish(EffectWishKind Kind)`. The arguments are also init-only properties. `Deconstruct` returns them in the same order.

- `Kind` — What the game should do. It decides which of the other values count.

| Member | Behavior |
| --- | --- |
| `float Strength { get; init; }` | Gets how strong the shake or flash is at first: units of the world to each side, or the part of the picture that is covered. |
| `float Seconds { get; init; }` | Gets how long the shake or flash takes, in seconds. |
| `Color Color { get; init; }` | Gets the color of the flash. |
| `string? File { get; init; }` | Gets the sound file, or null for other wishes. |
| `float Volume { get; init; }` | Gets how loud the sound is, from 0 to 1. |
| `float Pitch { get; init; }` | Gets how high the sound is. 1 is as in the file. |
| `Vector3 Place { get; init; }` | Gets where the effect is, such as to play the sound from there. |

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
| `Sound` | Play a sound file. |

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

```csharp
flash.Step(time.StepSeconds);
```

## EffectMood

[Source](../../src/Shvlchck.Effects/Playing/EffectSurroundings.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

The light and the colors of a whole picture, from the file of an effect.

Load with `Read` and apply to the game’s `WorldEffects`. The share is from 0 to 1. A null target or a share outside that interval throws `ArgumentNullException` or `ArgumentOutOfRangeException`, respectively.

| Member | Behavior |
| --- | --- |
| `string Name { get; }` | Gets the name that people read. |
| `static EffectMood Read(GameData data, string name)` | Reads a mood from a file of the game. `data` — The game's data. `name` — The name of the file, such as `effects/blue-night.json`. Returns the mood. `ShvlchckException` — Thrown when the file is missing, has mistakes or is no mood. |
| `void Apply(WorldEffects effects, float share = 1f)` | Changes the light, the mood and the corners of a picture. Its flash and halos stay as they are. `effects` — What the game gives to `Frame.UseEffects`. `share` — How much of the mood there is, from 0 for none to 1. Raise it slowly to let an evening come. |

```csharp
mood.Apply(world);
```

## EffectSky

[Source](../../src/Shvlchck.Effects/Playing/EffectSurroundings.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

The sky, the haze and the sun of a world with depth, from the file of an effect.

Load with `Read`, then call `Use` during drawing. A null frame throws `ArgumentNullException`.

| Member | Behavior |
| --- | --- |
| `string Name { get; }` | Gets the name that people read. |
| `Sky Sky { get; }` | Gets the sky for `Frame.UseSky`. |
| `Haze Haze { get; }` | Gets the haze for `Frame.UseHaze`. It hides nothing when the file has none. |
| `Light Light { get; }` | Gets the sun for `Frame.UseLight`. A game can turn it and choose how far its shadows are seen. |
| `static EffectSky Read(GameData data, string name)` | Reads a sky from a file of the game. `data` — The game's data. `name` — The name of the file, such as `effects/clear-day.json`. Returns the sky. `ShvlchckException` — Thrown when the file is missing, has mistakes or is no sky. |
| `void Use(Frame frame)` | Uses the sky, the haze and the sun for a picture. `frame` — The picture. |

```csharp
sky.Use(frame);
```

## EffectBrightLight

[Source](../../src/Shvlchck.Effects/Playing/EffectSurroundings.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

How a picture shows light that is brighter than white, from the file of an effect.

Load with `Read`. Step it during updates and use it on the current draw frame. A null frame throws `ArgumentNullException`.

| Member | Behavior |
| --- | --- |
| `string Name { get; }` | Gets the name that people read. |
| `BrightLight BrightLight { get; }` | Gets the light for `Frame.UseBrightLight`. A game can change its values at any time. |
| `static EffectBrightLight Read(GameData data, string name)` | Reads a bright light from a file of the game. `data` — The game's data. `name` — The name of the file, such as `effects/sun-glare.json`. Returns the bright light. Keep one for each view, because eyes remember what they are used to. `ShvlchckException` — Thrown when the file is missing, has mistakes or is no bright light. |
| `void Step()` | Lets the eyes get used to the light. Call it once in every step. Without eyes, it does nothing. |
| `void Use(Frame frame)` | Uses the light for a picture. `frame` — The picture. |

```csharp
light.Use(frame);
```

## EffectBlur

[Source](../../src/Shvlchck.Effects/Playing/EffectSurroundings.cs) · [AI guide](../man/AI-Guide.md#play-an-effect-from-the-library)

How everything far away blurs, from the file of an effect. Its focus can move softly from one distance to another.

Load with `Read`. Focus distances must be finite and positive. Step seconds must be finite and nonnegative. Violations throw `ArgumentOutOfRangeException`. A null frame throws `ArgumentNullException`.

| Member | Behavior |
| --- | --- |
| `string Name { get; }` | Gets the name that people read. |
| `float SharpUntil { get; }` | Gets how far from the camera the blur begins at first, as the file says. |
| `float? MovesTo { get; }` | Gets the second distance of the file, or null when it has only one. Give it to `FocusOn`. |
| `float Strength { get; }` | Gets how strong the blur is, from 0 to 1. |
| `float Distance { get; }` | Gets how far from the camera the blur begins now. |
| `static EffectBlur Read(GameData data, string name)` | Reads a background blur from a file of the game. `data` — The game's data. `name` — The name of the file, such as `effects/toy-world.json`. Returns the blur. `ShvlchckException` — Thrown when the file is missing, has mistakes or is no background blur. |
| `void FocusOn(float distance)` | Lets the focus move softly to another distance. It needs as long as the file says. `distance` — How far from the camera the blur begins then, such as `MovesTo`. `Camera.GetDistance` measures the distance of something in the world. `ArgumentOutOfRangeException` — Thrown when the distance is not above 0. |
| `void FocusAtOnce(float distance)` | Sets the focus at once, such as after the camera jumped, or in every step for something that moves all the time. `distance` — How far from the camera the blur begins. `ArgumentOutOfRangeException` — Thrown when the distance is not above 0. |
| `void Step(float stepSeconds)` | Moves the focus on. Call it once in every step. `stepSeconds` — The length of the step. |
| `void Use(Frame frame)` | Uses the blur for a picture. The picture needs a perspective camera. `frame` — The picture. |

```csharp
blur.FocusOn(12f);
```
