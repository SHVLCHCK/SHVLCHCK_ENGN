❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.SoundMaking</h1>

</div>

Make sounds from recipes while the game runs. Load the recipe once, then play a short sound or keep a handle to an ongoing one. This library uses [Audio](Shvlchck.Audio.md), [Core](Shvlchck.Core.md) and [Effects](Shvlchck.Effects.md).

| Type | What it does |
| --- | --- |
| [SoundFilters](#soundfilters) | Reads a filter for sounds from the file of an effect, such as an old radio that was made in SFXEDTR. |
| [OngoingSound](#ongoingsound) | A sound that goes on until it is stopped, such as rain. |
| [SoundRooms](#soundrooms) | Reads what a room sounds like from the file of an effect, such as a cave that was made in SFXEDTR. |
| [SoundMaker](#soundmaker) | Makes sounds while they play: weather, water, fire, bangs, steps, hits, magic and rewards. |
| [SoundRecipe](#soundrecipe) | What a sound is like that is made while it plays, such as rain or a step on gravel. |
| [EffectSounds](#effectsounds) | Plays the sounds that effects wish for: WAV files, and sounds that are made while they play. |

## SoundFilters

[Source](../../src/Shvlchck.SoundMaking/SoundFilters.cs) · [AI guide](../man/AI-Guide.md#sounds-that-come-from-a-place-and-rooms)

`static class SoundFilters`

Reads a filter for sounds from the file of an effect, such as an old radio that was made in SFXEDTR.

Call the methods on `SoundFilters` directly.

| Member | What it does |
| --- | --- |
| `static SoundFilter Load(GameData data, string fileName)` | Reads a filter from a file of the game. `data` — The game's data. `fileName` — The name of the file, such as `effects/old-radio.json`. `ShvlchckException` — Thrown when the file is missing, has mistakes or has no filter. **Returns** The filter, with the controls of the file used. Give it to a `SoundPlace` or to all sounds. |

Given `GameData data, string fileName`.

```csharp
var filter = SoundFilters.Load(data, fileName);
```

## OngoingSound

[Source](../../src/Shvlchck.SoundMaking/OngoingSound.cs) · [AI guide](../man/AI-Guide.md#sounds-that-are-made-while-they-play)

`sealed class OngoingSound`

A sound that goes on until it is stopped, such as rain. `SoundMaker.Start(SoundRecipe, float, float, float, SoundEcho?)` begins it. When it is over, changing it does nothing, although a value that is not allowed is still refused. While it fades out, it can still be changed. Start a new one to hear it again.

Get it from `SoundMaker.Start`.

| Member | What it does |
| --- | --- |
| `const float MostShare = 2f` | The most of a sound there can be, compared to what its file says. |
| `bool IsPlaying { get; }` | Gets whether it was not stopped yet, or still fades out. It also goes on while it is silent. |
| `float Share { get; set; }` | Gets or sets how much of it there is: 0 is silence, 1 is what the file says, and up to `MostShare` is more, such as in a gust of wind. Less rain is not only softer, but has fewer drops. Set it in every step if you like. It glides there, so nothing clicks. `ArgumentOutOfRangeException` — Thrown when the value is not from 0 to `MostShare`. |
| `void MoveTo(Vector3 position)` | Moves it in a world with depth. Do this in each step for something that moves. When it is over, this does nothing. `position` — Where it is now, in units of the game. `ArgumentOutOfRangeException` — Thrown when a number is not a usual one. `InvalidOperationException` — Thrown when it was started without a `SoundPlace`. |
| `void MoveTo(Vector2 position)` | Moves it in a flat world. Do this in each step for something that moves. When it is over, this does nothing. `position` — Where it is now, in units of the game. `ArgumentOutOfRangeException` — Thrown when a number is not a usual one. `InvalidOperationException` — Thrown when it was started without a `SoundPlace`. |
| `void ChangePlace(SoundPlace place)` | Changes everything about its place, such as the room it is in or a filter. When it is over, this does nothing. `place` — The new place. `InvalidOperationException` — Thrown when it was started without a `SoundPlace`. |
| `void ChangePitch(float pitch)` | Changes how fast and high it is played, such as for a motor that speeds up. When it is over, this does nothing. `pitch` — From `SoundMixer.LowestPitch` to `SoundMixer.HighestPitch`, where 1 is normal. `ArgumentOutOfRangeException` — Thrown when the pitch is outside its limits. `InvalidOperationException` — Thrown when it was started without a `SoundPlace`. |
| `void Stop(float fadeSeconds = 0f)` | Lets it fade out. When it was stopped before, this does nothing. `fadeSeconds` — How long that takes, up to `SoundMixer.LongestMusicFade`. 0 is a hundredth of a second, so that nothing clicks. `ArgumentOutOfRangeException` — Thrown when the time is outside its limits. |

*Not compiled.*

```csharp
rain!.Share = storm.Share;
```

## SoundRooms

[Source](../../src/Shvlchck.SoundMaking/SoundRooms.cs) · [AI guide](../man/AI-Guide.md#sounds-that-come-from-a-place-and-rooms)

`static class SoundRooms`

Reads what a room sounds like from the file of an effect, such as a cave that was made in SFXEDTR.

Call the methods on `SoundRooms` directly.

| Member | What it does |
| --- | --- |
| `static SoundRoomSettings Load(GameData data, string fileName)` | Reads a room from a file of the game. `data` — The game's data. `fileName` — The name of the file, such as `effects/cave.json`. `ShvlchckException` — Thrown when the file is missing, has mistakes or has no room. **Returns** What it sounds like, with the controls of the file used. Give it to a `SoundRoom`. |

Given `GameData data, string fileName`.

```csharp
var room = SoundRooms.Load(data, fileName);
```

## SoundMaker

Check `recipe.GoesOn` to choose between `Start` and `Play`. Both reject a null recipe with `ArgumentNullException`. Use a share from 0 to 2. A distance in meters must be finite and nonnegative.

[Source](../../src/Shvlchck.SoundMaking/SoundMaker.cs) · [AI guide](../man/AI-Guide.md#sounds-that-are-made-while-they-play)

Makes sounds while they play: weather, water, fire, bangs, steps, hits, magic and rewards. A game makes one of these when it loads, and uses it for all such sounds. Each sound is a little different each time, and never the same twice in a row. The same game with the same `seed` still sounds the same in each run. Everything it needs is made at the beginning. Playing a sound once makes no garbage.

| Member | Behavior |
| --- | --- |
| `const int MostOngoingOfOneKind = 8` | The most sounds of one kind that go on at once, such as fires. |
| `const int MostPlayingOfOneKind = 8` | So many sounds of one kind that play once are heard at once. One more lets the oldest one fade out. |
| `SoundMaker(SoundMixer mixer, int seed = 0)` | `mixer` — The mixer of the game. `seed` — Another number lets each sound differ in another way. `ArgumentNullException` — Thrown when there is no mixer. |
| `PlayingSound Play(SoundRecipe recipe, float volume = 1f, float pan = 0f, float share = 1f, float? distance = null, SoundEcho? echo = null)` | Plays a sound once, such as a step or thunder. `recipe` — What it is like. `volume` — How loud it is, from 0 for silent to 1 for as loud as in the file. `pan` — Where it is, from -1 for only left to 1 for only right. `share` — How strong it is compared to the file, up to `OngoingSound.MostShare`. A harder step also sounds different, not only louder. `distance` — How far away it happens, in meters, or null for what the file says. Only thunder, blasts and rockets use it, and `EffectWish.Distance` has it for the thunder of a weather. `echo` — The echo of the place where it is, or null for none. Returns the playing sound. Only a game that wants to stop it early needs it. `ArgumentException` — Thrown when the sound goes on until it is stopped. `Start(SoundRecipe, float, float, float, SoundEcho?)` plays it. `ArgumentOutOfRangeException` — Thrown when one of the numbers is outside its limits. |
| `PlayingSound Play(SoundRecipe recipe, SoundPlace place, float volume = 1f, float share = 1f)` | Plays a sound once that comes from a place, such as a step in the next room. When it has a filter in its file and the place has none, that one is used. Thunder, blasts and rockets are made for the distance to the listener. `recipe` — What it is like. `place` — Where it comes from. `PlayingSound.MoveTo(System.Numerics.Vector3)` changes it later. `volume` — How loud it is close by, from 0 for silent to 1 for as loud as in the file. `share` — How strong it is compared to the file, up to `OngoingSound.MostShare`. Returns the playing sound. Only a game that wants to move or stop it needs it. `ArgumentException` — Thrown when the sound goes on until it is stopped. `Start(SoundRecipe, SoundPlace, float, float)` plays it. `ArgumentOutOfRangeException` — Thrown when one of the numbers is outside its limits. |
| `OngoingSound Start(SoundRecipe recipe, float volume = 1f, float pan = 0f, float share = 1f, SoundEcho? echo = null)` | Begins a sound that goes on until it is stopped, such as rain or a fire. Start it once, not in every step, and keep what this returns, because only that can change or stop it. `recipe` — What it is like. `volume` — How loud it is, from 0 for silent to 1 for as loud as in the file. `pan` — Where it is, from -1 for only left to 1 for only right. `share` — How much of it there is at first. `OngoingSound.Share` changes it later. `echo` — The echo of the place where it is, or null for none. Returns the sound. `ArgumentException` — Thrown when the sound plays only once. `Play(SoundRecipe, float, float, float, float?, SoundEcho?)` plays it. `ArgumentOutOfRangeException` — Thrown when one of the numbers is outside its limits. `InvalidOperationException` — Thrown when `MostOngoingOfOneKind` sounds of this kind go on already. |
| `OngoingSound Start(SoundRecipe recipe, SoundPlace place, float volume = 1f, float share = 1f)` | Begins a sound that goes on and comes from a place, such as a fire or a bee. Start it once, not in every step, and keep what this returns, because only that can move or stop it. Rain that is all around has no place. Start it without one, or with `SoundPlace.Everywhere`. `recipe` — What it is like. `place` — Where it comes from. `OngoingSound.MoveTo(System.Numerics.Vector3)` changes it later. `volume` — How loud it is close by, from 0 for silent to 1 for as loud as in the file. `share` — How much of it there is at first. `OngoingSound.Share` changes it later. Returns the sound. `ArgumentException` — Thrown when the sound plays only once. `Play(SoundRecipe, SoundPlace, float, float)` plays it. `ArgumentOutOfRangeException` — Thrown when one of the numbers is outside its limits. `InvalidOperationException` — Thrown when `MostOngoingOfOneKind` sounds of this kind go on already. |

Example from the AI guide

*Not compiled.*

```csharp
sounds = new SoundMaker(devices.Mixer);
rain = sounds.Start(SoundRecipe.Load(start.Data, "effects/thunderstorm.json"), share: storm.Share);
```

## SoundRecipe

[Source](../../src/Shvlchck.SoundMaking/SoundRecipe.cs) · [AI guide](../man/AI-Guide.md#sounds-that-are-made-while-they-play)

`sealed class SoundRecipe`

What a sound is like that is made while it plays, such as rain or a step on gravel. Load it once, and give it to a `SoundMaker` as often as needed. It is the section "sound" in the file of an effect. When the file also says what one sees, read that with its own class from the same file, such as `EffectWeather.Load`.

Load it with `SoundRecipe.Load`.

| Member | What it does |
| --- | --- |
| `string Name { get; }` | Gets the name that people read. |
| `string File { get; }` | Gets the name of the file. Tests find the sound under it in the list of played sounds. |
| `SoundKind Kind { get; }` | Gets what is heard. |
| `bool GoesOn { get; }` | Gets whether it goes on until the game stops it, as rain does. Then `SoundMaker.Start(SoundRecipe, float, float, float, SoundEcho?)` plays it, and otherwise `SoundMaker.Play(SoundRecipe, float, float, float, float?, SoundEcho?)`. |
| `SoundFilter? Filter { get; }` | Gets what changes its tones, or null. It is used when the sound is played with a `SoundPlace`. |
| `SoundMovement? Movement { get; }` | Gets how it moves, or null when only the game knows that. A game that wants the movement asks it for the place in every step. |
| `static SoundRecipe Load(GameData data, string fileName)` | Reads a sound from a file of the game. `data` — The game's data. `fileName` — The name of the file, such as `effects/downpour.json`. `ShvlchckException` — Thrown when the file is missing, has mistakes or has no sound. **Returns** The sound, with the controls of the file used. |

*Not compiled.*

```csharp
thunder = SoundRecipe.Load(start.Data, "effects/sounds/thunder-over-the-hills.json");
```

## EffectSounds

[Source](../../src/Shvlchck.SoundMaking/EffectSounds.cs) · [AI guide](../man/AI-Guide.md#sounds-that-are-made-while-they-play)

`sealed class EffectSounds`

Plays the sounds that effects wish for: WAV files, and sounds that are made while they play. `EffectFeel` does the other wishes. Call `Play` in each step, right after `EffectPlayer.Step`. A sound that goes on, such as rain, is not a sound of a wish. Start it with `SoundMaker.Start(SoundRecipe, float, float, float, SoundEcho?)`.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `EffectSounds(GameData data, SoundMixer mixer, SoundMaker? maker = null)` | Prepares to play sounds. `data` — The game's data, with the files of the sounds. `mixer` — What plays them. `maker` — What makes sounds. A game that has one already gives it here. Without it, this makes its own. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `mixer` is null. |
| `void Prepare(string name)` | Loads a sound before it is needed, so that the first time takes no longer than the others. `name` — The file, as the effect names it. `ShvlchckException` — Thrown when the file is missing or has a mistake. `ArgumentNullException` if `name` is null. |
| `void Play(ReadOnlySpan<EffectWish> wishes, Func<EffectWish, SoundPlace?>? findPlace = null)` | Plays the sounds among some wishes. All other wishes are left out. `wishes` — The wishes of the last step of the effects. `findPlace` — Finds from where a sound is heard, or gives null for one that is heard everywhere the same. Without it, all of them are. `ShvlchckException` — Thrown when a file is missing or has a mistake. |

Given `EffectSounds sounds, ReadOnlySpan<EffectWish> wishes`.

```csharp
sounds.Play(wishes);
```

***

❰ [Back to the API reference](README.md)
