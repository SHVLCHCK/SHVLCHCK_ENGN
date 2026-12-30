❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.SoundMaking</h1>

</div>

Make sounds from recipes while the game runs. Load the recipe once, then play a short sound or keep a handle to an ongoing one. This library uses [Audio](Shvlchck.Audio.md), [Core](Shvlchck.Core.md) and [Effects](Shvlchck.Effects.md).

| Type | What it does |
| --- | --- |
| [FilterReader](#filterreader) | Reads a filter for sounds from the file of an effect, such as an old radio that was made in SFXEDTR. |
| [OngoingSound](#ongoingsound) | A sound that goes on until it is stopped, such as rain. |
| [RoomReader](#roomreader) | Reads what a room sounds like from the file of an effect, such as a cave that was made in SFXEDTR. |
| [SoundMaker](#soundmaker) | Makes sounds while they play: weather, water, fire, bangs, steps, hits, magic and rewards. |
| [SoundRecipe](#soundrecipe) | What a sound is like that is made while it plays, such as rain or a step on gravel. |

## FilterReader

[Source](../../src/Shvlchck.SoundMaking/FilterReader.cs) · [AI guide](../man/AI-Guide.md#sounds-that-come-from-a-place-and-rooms)

Reads a filter for sounds from the file of an effect, such as an old radio that was made in SFXEDTR.

Load with `FilterReader.Read`.

| Member | Behavior |
| --- | --- |
| `static SoundFilter Read(GameData data, string name)` | Reads a filter from a file of the game. `data` — The game's data. `name` — The name of the file, such as `effects/old-radio.json`. Returns the filter, with the controls of the file used. Give it to a `SoundPlace` or to all sounds. `ShvlchckException` — Thrown when the file is missing, has mistakes or has no filter. |

## OngoingSound

[Source](../../src/Shvlchck.SoundMaking/OngoingSound.cs) · [AI guide](../man/AI-Guide.md#sounds-that-are-made-while-they-play)

A sound that goes on until it is stopped, such as rain. `SoundMaker.Start(SoundRecipe, float, float, float, SoundEcho?)` begins it. After playback ends, start a new sound to hear it again. The `Share` setter always checks its range and updates the generator while `IsPlaying` is true, including during a fade.

Keep the handle returned by `SoundMaker.Start`.

| Member | Behavior |
| --- | --- |
| `const float MostShare = 2f` | The most of a sound there can be, compared to what its file says. |
| `bool IsPlaying { get; }` | Gets whether it was not stopped yet, or still fades out. It also goes on while it is silent. |
| `float Share { get; set; }` | Gets or sets how much of it there is: 0 is silence, 1 is what the file says, and up to `MostShare` is more, such as in a gust of wind. Less rain is not only softer, but has fewer drops. Set it in every step if you like. It glides there, so nothing clicks. `ArgumentOutOfRangeException` — Thrown when the value is not from 0 to `MostShare`. |
| `void MoveTo(Vector3 position)` | Moves it in a world with depth. Do this in each step for something that moves. When it is over, this does nothing. `position` — Where it is now, in units of the game. `ArgumentOutOfRangeException` — Thrown when a number is not a usual one. `InvalidOperationException` — Thrown when it was started without a `SoundPlace`. |
| `void MoveTo(Vector2 position)` | Moves it in a flat world. Do this in each step for something that moves. When it is over, this does nothing. `position` — Where it is now, in units of the game. `ArgumentOutOfRangeException` — Thrown when a number is not a usual one. `InvalidOperationException` — Thrown when it was started without a `SoundPlace`. |
| `void ChangePlace(SoundPlace place)` | Changes everything about its place, such as the room it is in or a filter. When it is over, this does nothing. `place` — The new place. `InvalidOperationException` — Thrown when it was started without a `SoundPlace`. |
| `void ChangePitch(float pitch)` | Changes how fast and high it is played, such as for a motor that speeds up. When it is over, this does nothing. `pitch` — From `SoundMixer.LowestPitch` to `SoundMixer.HighestPitch`, where 1 is normal. `ArgumentOutOfRangeException` — Thrown when the pitch is outside its limits. `InvalidOperationException` — Thrown when it was started without a `SoundPlace`. |
| `void Stop(float fadeSeconds = 0f)` | Lets it fade out. When it was stopped before, this does nothing. `fadeSeconds` — How long that takes, up to `SoundMixer.LongestMusicFade`. 0 is a hundredth of a second, so that nothing clicks. `ArgumentOutOfRangeException` — Thrown when the time is outside its limits. |

Example from the AI guide

```csharp
rain!.Share = storm.Share;
```

## RoomReader

[Source](../../src/Shvlchck.SoundMaking/RoomReader.cs) · [AI guide](../man/AI-Guide.md#sounds-that-come-from-a-place-and-rooms)

Reads what a room sounds like from the file of an effect, such as a cave that was made in SFXEDTR.

Load with `RoomReader.Read`.

| Member | Behavior |
| --- | --- |
| `static RoomSettings Read(GameData data, string name)` | Reads a room from a file of the game. `data` — The game's data. `name` — The name of the file, such as `effects/cave.json`. Returns what it sounds like, with the controls of the file used. Give it to a `SoundRoom`. `ShvlchckException` — Thrown when the file is missing, has mistakes or has no room. |

Example from the AI guide

```csharp
church = new SoundRoom(RoomReader.Read(start.Data, "effects/sounds/church.json"));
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

```csharp
sounds = new SoundMaker(devices.Mixer);
rain = sounds.Start(SoundRecipe.Read(start.Data, "effects/thunderstorm.json"), share: storm.Share);
```

## SoundRecipe

[Source](../../src/Shvlchck.SoundMaking/SoundRecipe.cs) · [AI guide](../man/AI-Guide.md#sounds-that-are-made-while-they-play)

What a sound is like that is made while it plays, such as rain or a step on gravel. Load it once, and give it to a `SoundMaker` as often as needed. It is the section "sound" in the file of an effect. When the file also says what one sees, read that with its own class from the same file, such as `EffectWeather.Read`.

Load with `SoundRecipe.Read`.

| Member | Behavior |
| --- | --- |
| `string Name { get; }` | Gets the name that people read. |
| `string File { get; }` | Gets the name of the file. Tests find the sound under it in the list of played sounds. |
| `SoundKind Kind { get; }` | Gets what is heard. |
| `bool GoesOn { get; }` | Gets whether it goes on until the game stops it, as rain does. Then `SoundMaker.Start(SoundRecipe, float, float, float, SoundEcho?)` plays it, and otherwise `SoundMaker.Play(SoundRecipe, float, float, float, float?, SoundEcho?)`. |
| `SoundFilter? Filter { get; }` | Gets what changes its tones, or null. It is used when the sound is played with a `SoundPlace`. |
| `SoundMovement? Movement { get; }` | Gets how it moves, or null when only the game knows that. A game that wants the movement asks it for the place in every step. |
| `static SoundRecipe Read(GameData data, string name)` | Reads a sound from a file of the game. `data` — The game's data. `name` — The name of the file, such as `effects/downpour.json`. Returns the sound, with the controls of the file used. `ShvlchckException` — Thrown when the file is missing, has mistakes or has no sound. |

Example from the AI guide

```csharp
thunder = SoundRecipe.Read(start.Data, "effects/sounds/thunder-over-the-hills.json");
```

***

❰ [Back to the API reference](README.md)
