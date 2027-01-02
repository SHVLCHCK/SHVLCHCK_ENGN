❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Audio</h1>

</div>

This library plays sound effects, voices and music. It loads WAV files, plays sounds made from samples, and mixes many sounds at once with a volume for each group. It depends on [Shvlchck.Core](../../src/Shvlchck.Core/) for game data and its checks.

| Type | What it does |
| --- | --- |
| [SoundMixer](#soundmixer) | Plays and controls effects, voices and music. |
| [Sound](#sound) | Holds the samples of a sound in memory. |
| [SoundLoop](#soundloop) | Controls one repeating effect. |
| [PlayingSound](#playingsound) | Reports progress and stops one effect or voice. |
| [SoundEcho](#soundecho) | Adds the echo of a place to sounds sent to it. |
| [EchoSettings](#echosettings) | Describes the size, strength and decay time of an echo. |
| [MusicDip](#musicdip) | Describes how music gets quieter around a line of speech. |
| [SoundEntry](#soundentry) | Names a WAV file and its playback volume in game data. |
| [LiveMusic](#livemusic) | Supplies music made during playback. |
| [LiveSound](#livesound) | Supplies a sound made during playback. |
| [LiveEffect](#liveeffect) | An effect that is made while it plays, in stereo, instead of being read from a WAV file. |
| [SoundRoomSettings](#soundroomsettings) | What a room sounds like, for data files. |
| [SoundDoor](#sounddoor) | A doorway, a window or any other opening through which sounds get from one room to another one. |
| [SoundFilter](#soundfilter) | What changes the tones of a sound on its way, such as a wall, water or an old radio. |
| [SoundPlace](#soundplace) | Where a sound comes from, and how far it is heard. |
| [SoundRoom](#soundroom) | A room of a game, in which the listener and sounds can be. |
| [SoundSpace](#soundspace) | Plays sounds that come from a place. |

Ranges below include their endpoints. A sample is a number that represents the sound at one instant. Volume is a multiplier with 0 for silence and 1 for full volume.

`EchoSettings`, `MusicDip` and `SoundEntry` use the standard C# record members. `Equals`, `==` and `!=` compare property values, `GetHashCode()` returns a hash based on those values, and `ToString()` displays the record and its values.

## SoundMixer

Get the running game's mixer from `devices.Mixer` in `Load` and keep it for playback in `Update`. Its public parameterless constructor, `SoundMixer()`, creates a mixer with all group volumes at 1. A mixer you construct yourself has no public way to connect to the speakers. The engine advances its own mixer even when the speakers are unavailable. The mixer can be used from several threads.

[Source](../../src/Shvlchck.Audio/SoundMixer.cs) · [Manual](../man/README.md#sound) · [AI guide](../man/AI-Guide.md#sound)

| Constant | Value and meaning |
| --- | --- |
| `MostEffects` | 64 effects that play once. The next one replaces the oldest if all places are busy. |
| `MostLoops` | 32 repeating effects. They have their own places. |
| `MostVoices` | 8 voices. The next one replaces the oldest if all places are busy. |
| `MostEchoes` | 8 distinct active echoes, including echoes still fading after a sound. |
| `LowestPitch` | 0.125 times normal speed. |
| `HighestPitch` | 8 times normal speed. |
| `LongestMusicFade` | 60 seconds. Also the maximum for `PlayingSound.Stop`. |

| Property | Meaning |
| --- | --- |
| `float EffectsVolume { get; set; }` | Volume for one-shot effects and effect loops. |
| `float VoicesVolume { get; set; }` | Volume for voices. Setting it to 0 also prevents voices from requesting a music dip. |
| `float MusicVolume { get; set; }` | Volume for WAV and live music. |

Each group volume defaults to 1 and accepts 0 to 1. A setter throws `ArgumentOutOfRangeException` for a value outside that range, including `NaN` (a value that means “not a number”).

The playback methods share these arguments where present.

| Argument | Meaning |
| --- | --- |
| `volume = 1f` | Per-sound volume from 0 to 1. The mixer also applies the group volume. |
| `pan = 0f` | Balance between speakers. −1 is left only, 0 is centered and 1 is right only. |
| `pitch = 1f` | Playback speed from 0.125 to 8. A value of 2 plays twice as fast and one octave higher. |
| `echo = null` | Echo of the place where the sound plays. Pass `null` for no echo. |
| `fadeSeconds = 0f` | Music transition in seconds, from 0 for a quick change to 60. The new piece fades in as the old one fades out. |

All playback methods throw `ArgumentNullException` for a null `sound`, `voice` or `music` argument, and `ArgumentOutOfRangeException` for an out-of-range playback number or `NaN`. An effect, voice or loop throws `InvalidOperationException` if its echo needs a new place and eight are already active. Reusing an active echo uses its existing place.

| Method | Behavior and result |
| --- | --- |
| `PlayingSound PlayEffect(Sound sound, float volume = 1f, float pan = 0f, float pitch = 1f, SoundEcho? echo = null)` | Plays `sound` once. Returns a handle for progress or early stop. |
| `PlayingSound PlayVoice(LiveSound voice, float volume = 1f, float pan = 0f, SoundEcho? echo = null, MusicDip? musicDip = null)` | Plays `voice` once and returns its handle. Use a voice that is free. `musicDip` lowers music while that voice plays. Pass `null` for no dip. A voice started at volume 0 requests no dip. |
| `SoundLoop PlayLoop(Sound sound, float volume = 1f, float pan = 0f, float pitch = 1f, SoundEcho? echo = null)` | Starts a repeating effect with a fade-in of up to 0.01 seconds. Keep the returned loop to control or stop it. Start once per effect. Throws `InvalidOperationException` if all 32 places are busy and none is fading out. |
| `void PlayMusic(Sound sound, float volume = 1f, float fadeSeconds = 0f)` | Repeats a WAV or in-memory sound until stopped or replaced. Calling it again with the same playing instance changes its volume and keeps its place. A sound selected again after stopping or replacement starts at the beginning. |
| `void PlayMusic(LiveMusic music, float volume = 1f, float fadeSeconds = 0f)` | Plays music made during playback until stopped or replaced. Calling it again with the same playing instance changes its volume and keeps its place. A previously played instance resumes where it left off. |
| `void StopMusic()` | Stops the current music with a quick fade. With no current music, it does nothing. |

A WAV with loop points plays its intro once, then repeats the marked part with `PlayLoop` or `PlayMusic`. Without loop points, the whole sound repeats. Match the end of the repeated part to its beginning to avoid clicks.

Example for `Update`. Use a mixer and sound saved during `Load`.

| Member | Behavior |
| --- | --- |
| `const int MostLiveEffects = 32` | The most effects at once that are made while they play. They have their own places. One more that plays once takes the place of the one that started first, but never of one that goes on. |
| `float MainVolume { get; set; } = 1f` | Gets or sets the volume of everything together, from 0 for silent to 1. `ArgumentOutOfRangeException` — Thrown when the volume is not from 0 to 1. |
| `SoundSpace Space { get; }` | Gets where sounds with a place are heard, with a listener, rooms and doors. It is made when a game asks for it the first time, which is best while the game loads. |
| `PlayingSound PlayEffect(LiveEffect effect, float volume = 1f, float pan = 0f, SoundEcho? echo = null)` | Plays an effect that is made while it plays, such as one that `Shvlchck.SoundMaking` makes. Keep what this returns for an effect that goes on, because only that can stop it. Such an effect fades in within a hundredth of a second. `effect` — What makes the sound. It must not be playing already. `volume` — How loud it is, from 0 for silent to 1 for as loud as it was made. `pan` — Where it is, from -1 for only left to 1 for only right. `echo` — The echo of the place where it is, or null for none. Returns the playing effect. `ArgumentNullException` — Thrown when there is no effect. `ArgumentOutOfRangeException` — Thrown when one of the numbers is outside its limits. `InvalidOperationException` — Thrown when `MostLiveEffects` that go on are playing already, or `MostEchoes` other echoes are heard. |

*Not compiled.*

```csharp
if (hasBumped)
{
    mixer.PlayEffect(bumpSound);
}
```

## Sound

A reusable sound in memory. Get one from `Load` or `FromSamples` and keep it for playback. The same instance can play several times at once.

[Source](../../src/Shvlchck.Audio/Sound.cs) · [WAV reader](../../src/Shvlchck.Audio/WavReader.cs) · [AI guide](../man/AI-Guide.md#sound)

| Property | Meaning |
| --- | --- |
| `float Seconds { get; }` | Duration in seconds at normal pitch. |

### `static Sound Load(GameData data, string fileName)`

Reads a WAV from `data`, the game's data, and returns it as a `Sound`. Give `fileName` as the exact path relative to the data folder, such as `sounds/hit.wav`.

The file can have one or two channels and 1,000 to 384,000 samples per second per channel. It can use 8-, 16-, 24- or 32-bit integer samples, or 32-bit floating-point samples. Compressed WAV formats are unsupported. If the WAV defines loops in its sampler metadata (`smpl`), the reader uses the first loop. It must play forward and stay within the sound.

Throws `ArgumentNullException` if `data` or `fileName` is null. A missing file or a damaged pack can throw `ShvlchckException` from game data. A WAV the reader rejects throws `ShvlchckException` with code `SHV5001`. File access errors such as `IOException` or `UnauthorizedAccessException` can also propagate from game data.

### `static Sound FromSamples(string name, ReadOnlySpan<float> samples, int samplesPerSecond, int channelCount = 1)`

Makes a sound and returns it. Do this in `Load`. The method copies `samples`. The `name` identifies the sound in tests and messages. Give at least one sample per channel and the same count for each channel. Use amplitudes from −1 to 1. The method accepts any finite sample and copies it unchanged. For two channels, give left and right samples in turns. The default is one channel, played on both sides.

Throws `ArgumentNullException` for a null name. Throws `ArgumentException` for an empty or whitespace-only name, missing or uneven channel samples, or any infinite or `NaN` sample. Throws `ArgumentOutOfRangeException` if `samplesPerSecond` is outside 1,000 to 192,000 or `channelCount` is outside 1 to 2.

*Not compiled.*

```csharp
Sound bumpSound = Sound.Load(data, "sounds/hit.wav");
Sound silence = Sound.FromSamples("silence", new[] { 0f }, samplesPerSecond: 22050);
```

## SoundLoop

A handle for a repeating effect. Get it from `SoundMixer.PlayLoop`. Keep it while the effect plays and call `Stop` when the effect should end. Start a new loop to play again.

[Source](../../src/Shvlchck.Audio/SoundLoop.cs) · [AI guide](../man/AI-Guide.md#sound)

| Member | Meaning |
| --- | --- |
| `bool IsPlaying { get; }` | True until `Stop` is called, even at volume 0. It becomes false as soon as the fade-out starts. |
| `float Volume { get; set; }` | Target volume from 0 to 1. |
| `float Pan { get; set; }` | Target speaker balance from −1 for left only to 1 for right only. |
| `float Pitch { get; set; }` | Target pitch and speed from 0.125 to 8. A value of 1 plays at normal speed. |
| `void Stop()` | Starts a fade-out of up to 0.01 seconds. Further calls do nothing. |

The three settings start at the values passed to `PlayLoop`. Each setter throws `ArgumentOutOfRangeException` for an out-of-range value or `NaN`. The sound follows changes smoothly. After `Stop`, setters still validate and store their values on the handle. They no longer affect playback.

*Not compiled.*

```csharp
SoundLoop wheel = mixer.PlayLoop(spinSound, volume: 0f);
wheel.Volume = 0.5f;
wheel.Pitch = 1.25f;
// Later, when the wheel stops.
wheel.Stop();
```

## PlayingSound

For a moving sound, start playback through [SoundSpace](#soundspace). An expired handle cannot change playback. `MoveTo`, `ChangeVolume` and `Stop` still check their arguments.

A value that refers to one effect or voice. Get it from `PlayEffect` or `PlayVoice`. Keep it if you need its progress or want to stop it early. The default value, including `new PlayingSound()`, represents a sound that has ended.

[Source](../../src/Shvlchck.Audio/PlayingSound.cs) · [AI guide](../man/AI-Guide.md#stop-a-sound-let-it-echo-or-make-it-in-code)

| Member | Meaning |
| --- | --- |
| `bool IsPlaying { get; }` | True while the sound is active, including a fade-out or playback at volume 0. |
| `float? SecondsPlayed { get; }` | Position in source seconds, or `null` when the sound ends or is replaced. For an effect at pitch 2, the position advances twice as fast as playback time. The position follows the mixer. Without a window it advances by game steps. |
| `void Stop(float fadeSeconds = 0f)` | Fades out the sound. Pass 0 for a quick fade of up to 0.01 seconds, or give a fade duration up to 60 seconds. A sound can end before the fade finishes. A valid call has no playback effect after the sound ends or has begun stopping. Throws `ArgumentOutOfRangeException` for a value outside 0 to 60 or `NaN`, even on an ended sound. |

| Member | Behavior |
| --- | --- |
| `void MoveTo(Vector3 position)` | Moves it in a world with depth. Do this in each step for something that moves. When it is over, this does nothing. `position` — Where it is now, in units of the game. `ArgumentOutOfRangeException` — Thrown when a number is not a usual one. `InvalidOperationException` — Thrown when it was played without a `SoundPlace`. |
| `void MoveTo(Vector2 position)` | Moves it in a flat world. Do this in each step for something that moves. When it is over, this does nothing. `position` — Where it is now, in units of the game. `ArgumentOutOfRangeException` — Thrown when a number is not a usual one. `InvalidOperationException` — Thrown when it was played without a `SoundPlace`. |
| `void ChangePlace(SoundPlace place)` | Changes everything about its place, such as the room it is in or a filter. When it is over, this does nothing. `place` — The new place. `InvalidOperationException` — Thrown when it was played without a `SoundPlace`. |
| `void ChangeVolume(float volume)` | Changes how loud it is close by. It glides there. When it is over, this does nothing. `volume` — From 0 for silent to 1 for as loud as it was made. `ArgumentOutOfRangeException` — Thrown when the volume is not from 0 to 1. `InvalidOperationException` — Thrown when it was played without a `SoundPlace`. |
| `void ChangePitch(float pitch)` | Changes how fast and high it is played, such as for a motor. When it is over, this does nothing. `pitch` — From `SoundMixer.LowestPitch` to `SoundMixer.HighestPitch`, where 1 is normal. `ArgumentOutOfRangeException` — Thrown when the pitch is outside its limits. `InvalidOperationException` — Thrown when it was played without a `SoundPlace`. |

*Not compiled.*

```csharp
PlayingSound rumble = mixer.PlayEffect(rumbleSound);
rumble.Stop(fadeSeconds: 0.2f);
```

## SoundEcho

An echo shared by sounds in one place. Make one during `Load` for each place and keep it. Use each instance with one mixer only. The echo can continue after its last sound ends.

[Source](../../src/Shvlchck.Audio/SoundEcho.cs) · [AI guide](../man/AI-Guide.md#stop-a-sound-let-it-echo-or-make-it-in-code)

| Member | Meaning |
| --- | --- |
| `SoundEcho(EchoSettings settings)` | Makes the echo using the given size, strength and decay time. |
| `EchoSettings Settings { get; set; }` | Gets the requested settings and replaces them when set. You can set them during playback. Changing the size fades the old echo down and clears it before the new size takes effect. |

The constructor and setter throw `ArgumentNullException` for null settings and `ArgumentOutOfRangeException` for a setting outside the ranges below or `NaN`.

*Not compiled.*

```csharp
EchoSettings caveSettings = new() { Size = 9f, Strength = 0.45f, Seconds = 1.8f };
SoundEcho cave = new(caveSettings);
mixer.PlayEffect(bumpSound, echo: cave);
```

## EchoSettings

A record that describes an echo. Read it from game data or use `new EchoSettings()` with an object initializer, as in the [SoundEcho example](#soundecho). All properties are required and have no defaults. The initializer stores the values. Game data checks and `SoundEcho` enforce the ranges.

[Source](../../src/Shvlchck.Audio/EchoSettings.cs) · [AI guide](../man/AI-Guide.md#stop-a-sound-let-it-echo-or-make-it-in-code)

| Property | Meaning |
| --- | --- |
| `required float Size { get; init; }` | Size of the place in meters, from 0.2 to 50. |
| `required float Strength { get; init; }` | Echo volume from 0 for none to 1 for roughly as loud as the original sound. |
| `required float Seconds { get; init; }` | Decay time in seconds, from 0.05 to 10. This sets how quickly the echo gets quieter. The audible tail can last a different time. |

## MusicDip

A record that lowers the music volume around speech. Read it from game data or create it with `new MusicDip()` and an object initializer. Give it to `PlayVoice` or to a speech player. All properties are required and have no defaults. Game data checks the ranges below. The initializer and `PlayVoice` accept the values without validating these ranges.

When several voices request a dip, the mixer uses the lowest requested music volume. After the dip is no longer requested, the music keeps moving toward that volume for `SecondsHeld` before rising again.

[Source](../../src/Shvlchck.Audio/MusicDip.cs) · [AI guide](../man/AI-Guide.md#speak-with-a-voice)

| Property | Meaning |
| --- | --- |
| `required float Volume { get; init; }` | Music volume during speech, relative to its usual volume. From 0 for silence to 1 for full volume. |
| `required float SecondsDown { get; init; }` | Time to get quieter, from 0 to 10 seconds. |
| `required float SecondsHeld { get; init; }` | Time before the music starts to rise after speech, from 0 to 10 seconds. |
| `required float SecondsUp { get; init; }` | Time to return to usual volume, from 0 to 10 seconds. |

*Not compiled.*

```csharp
MusicDip quietMusic = new()
{
    Volume = 0.35f,
    SecondsDown = 0.25f,
    SecondsHeld = 0.8f,
    SecondsUp = 1.2f
};
```

## SoundEntry

A record for a sound file and its volume. Use it as the type of a property in game data, or create it with `new SoundEntry()` and an object initializer. Both properties are required and have no defaults. The initializer stores the values. Game data checks the file extension and volume, and the mixer checks volume when the sound is played.

[Source](../../src/Shvlchck.Audio/SoundEntry.cs) · [AI guide](../man/AI-Guide.md#data-files)

| Property | Meaning |
| --- | --- |
| `required string File { get; init; }` | Path to a `.wav` file from the game data folder. |
| `required float Volume { get; init; }` | Playback volume from 0 to 1. |

*Not compiled.*

```csharp
SoundEntry hit = new() { File = "sounds/hit.wav", Volume = 0.8f };
Sound hitSound = Sound.Load(data, hit.File);
mixer.PlayEffect(hitSound, hit.Volume);
```

## LiveMusic

The abstract base for music made during playback. A game gets one from an engine library such as `Shvlchck.Music`. There is no public constructor. Keep the same instance if the music should resume from its previous position.

[Source](../../src/Shvlchck.Audio/LiveMusic.cs) · [AI guide](../man/AI-Guide.md#play-a-song-of-the-soundtrack-editor)

| Property | Meaning |
| --- | --- |
| `string Name { get; }` | File name, such as `songs/castle.song`. |

Example using `Shvlchck.Music`.

*Not compiled.*

```csharp
LiveMusic song = new SongPlayer(Song.Load(data, "songs/test1.song"));
mixer.PlayMusic(song);
```

## LiveSound

The abstract base for a sound made during playback. There is no public constructor. Games using `Shvlchck.Voices` ask `SpeechPlayer` to supply and play a line. The speech player manages the `LiveSound` instance. When calling `PlayVoice` directly with a `LiveSound`, use an instance that is no longer playing.

[Source](../../src/Shvlchck.Audio/LiveSound.cs) · [AI guide](../man/AI-Guide.md#speak-with-a-voice)

| Property | Meaning |
| --- | --- |
| `string Name { get; }` | Name used for the sound, such as the name of the speaker. |

Example using `Shvlchck.Voices`.

*Not compiled.*

```csharp
VoiceBank voices = VoiceBank.Load(data, "voices/voices.json");
SpeechPlayer speech = new(mixer, voices);
speech.Say("badger", "Claws!");
```

## LiveEffect

[Source](../../src/Shvlchck.Audio/LiveEffect.cs) · [AI guide](../man/AI-Guide.md#sounds-that-are-made-while-they-play)

An effect that is made while it plays, in stereo, instead of being read from a WAV file. It ends by itself, or goes on until the game stops it. The engine's own libraries make such effects. `Shvlchck.SoundMaking` makes rain, thunder, steps and more with it.

The engine supplies these. Games cannot construct or derive one. Use [SoundMaker](Shvlchck.SoundMaking.md#soundmaker) to play a recipe.

| Member | Behavior |
| --- | --- |
| `string Name { get; }` | Gets what it is called, such as the file that describes it. |

## SoundRoomSettings

[Source](../../src/Shvlchck.Audio/Rooms/SoundRoomSettings.cs) · [AI guide](../man/AI-Guide.md#sounds-that-come-from-a-place-and-rooms)

What a room sounds like, for data files. `SoundRoom` uses it. How long its echo lasts is not in it, because that follows from the size and the walls, as in a real room.

Use `new SoundRoomSettings { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `required float Size { get; init; }` | Gets how wide and high the room is, in meters. A small room has 3, a church 20. File range is 1 to 100. |
| `required float Hardness { get; init; }` | Gets how hard its walls are, from 0 for curtains and leaves to 1 for polished stone. Hard walls echo longer and brighter. File range is 0 to 1. |
| `required float Strength { get; init; }` | Gets how loud its echo is, from 0 for none to 1 for about as loud as the sound itself. File range is 0 to 1. |
| `float? Length { get; init; }` | Gets how long the room is, in meters, or null for as long as it is wide. A corridor is much longer. File range is 1 to 200. |

## SoundDoor

[Source](../../src/Shvlchck.Audio/Rooms/SoundDoor.cs) · [AI guide](../man/AI-Guide.md#sounds-that-come-from-a-place-and-rooms)

A doorway, a window or any other opening through which sounds get from one room to another one. `SoundSpace` makes it.

Get one from `SoundSpace.AddDoor`.

| Member | Behavior |
| --- | --- |
| `SoundRoom? From { get; }` | Gets the room on one side, or null for outside. |
| `SoundRoom? To { get; }` | Gets the room on the other side, or null for outside. |
| `Vector3 Position { get; set; }` | Gets or sets where its middle is, in units of the game. `ArgumentOutOfRangeException` — Thrown when a number is not a usual one. |
| `float Openness { get; set; }` | Gets or sets how far it is open, from 0 for closed to 1. Through a closed door a sound is still heard, but quiet and dull. A door that swings can set it in every step. `ArgumentOutOfRangeException` — Thrown when the value is not from 0 to 1. |

Example from the AI guide

*Not compiled.*

```csharp
door = mixer.Space.AddDoor(from: church, to: null, DoorPlace);
```

## SoundFilter

[Source](../../src/Shvlchck.Audio/Rooms/SoundFilter.cs) · [AI guide](../man/AI-Guide.md#sounds-that-come-from-a-place-and-rooms)

What changes the tones of a sound on its way, such as a wall, water or an old radio. Use one of the ready ones, or make one. Going from one to another one, or to none, always glides and never clicks.

A new filter passes 10 to 20,000 Hz with `Grit` at 0 and `Volume` at 1. Start with these defaults or any preset below.

| Member | Behavior |
| --- | --- |
| `static SoundFilter BehindWall { get; } = new() { High = 420f, Volume = 0.6f }` | Gets a wall between the sound and the listener. Only deep tones come through. |
| `static SoundFilter UnderWater { get; } = new() { Low = 60f, High = 320f, Volume = 1f }` | Gets water over the listener's head. It is duller than a wall, but hardly quieter. |
| `static SoundFilter OldRadio { get; } = new() { Low = 350f, High = 3800f, Grit = 0.45f, Volume = 0.9f }` | Gets a small old loudspeaker that is turned up too far. |
| `static SoundFilter Telephone { get; } = new() { Low = 700f, High = 2600f, Grit = 0.15f, Volume = 1f }` | Gets a telephone, which leaves only what speech needs. |
| `float Low { get; init; }` | Gets the deepest tone that stays, in hertz, from 10, which takes nothing away, to 20000. `ArgumentOutOfRangeException` — Thrown when the value is outside its limits. |
| `float High { get; init; }` | Gets the highest tone that stays, in hertz, from 10 to 20000, which takes nothing away. `ArgumentOutOfRangeException` — Thrown when the value is outside its limits. |
| `float Grit { get; init; }` | Gets how much it scratches, as a loudspeaker that is too loud, from 0 for clean to 1. `ArgumentOutOfRangeException` — Thrown when the value is outside its limits. |
| `float Volume { get; init; }` | Gets how loud what is left is, from 0 to 1. `ArgumentOutOfRangeException` — Thrown when the value is outside its limits. |
| `SoundFilter AtStrength(float strength)` | Gives a weaker one of the same kind, such as for a thin wall. `strength` — How much of it there is, from 0 for nothing to 1 for all of it. Returns the weaker filter. `ArgumentOutOfRangeException` — Thrown when the strength is not from 0 to 1. |

## SoundPlace

[Source](../../src/Shvlchck.Audio/Rooms/SoundPlace.cs) · [AI guide](../man/AI-Guide.md#sounds-that-come-from-a-place-and-rooms)

Where a sound comes from, and how far it is heard. `SoundSpace` plays sounds with one. The usual one is made in the line that plays the sound: `new SoundPlace(ball.Position, reach: 20f)`. Everything else can be left out.

Use one of the constructors below for a point source. For sound all around the listener, use `SoundPlace.Everywhere`. The default value also has zero reach.

| Member | Behavior |
| --- | --- |
| `SoundPlace(Vector3 position, float reach, SoundRoom? room = null)` | Makes a place in a world with depth. `position` — Where the sound comes from, in units of the game. `reach` — How far away it is still heard, in units of the game. There it is silent, and half of the way it is quiet. `room` — The room in which it is, or null for outside. `ArgumentOutOfRangeException` — Thrown when the reach is not more than 0, or a number is not a usual one. |
| `SoundPlace(Vector2 position, float reach, SoundRoom? room = null)` | Makes a place in a flat world, where x goes to the right. `position` — Where the sound comes from, in units of the game. `reach` — How far away it is still heard, in units of the game. `room` — The room in which it is, or null for outside. `ArgumentOutOfRangeException` — Thrown when the reach is not more than 0, or a number is not a usual one. |
| `static SoundPlace Everywhere { get; }` | Gets the place of a sound that is all around, such as rain. It keeps both of its sides, has no distance and gets no echo, but can have a filter. |
| `Vector3 Position { get; }` | Gets where the sound comes from. |
| `float Reach { get; }` | Gets how far away it is still heard. It is 0 for `Everywhere`. |
| `SoundRoom? Room { get; }` | Gets the room in which it is, or null for outside. |
| `SoundFilter? Filter { get; init; }` | Gets what changes its tones, such as a wall in between, or null for nothing. |
| `bool StepsBack { get; init; }` | Gets whether it gets quieter together with the music when `SoundSpace.StepBack` is called for a bang. |
| `bool IsEverywhere { get; }` | Gets whether the sound is all around. |

Example from the AI guide

*Not compiled.*

```csharp
Fire = sounds.Start(fire, new SoundPlace(FirePlace, reach: 25f, church));
```

## SoundRoom

[Source](../../src/Shvlchck.Audio/Rooms/SoundRoom.cs) · [AI guide](../man/AI-Guide.md#sounds-that-come-from-a-place-and-rooms)

A room of a game, in which the listener and sounds can be. Outside is no room, so a game says null for it. Make one for each room while the game loads. It costs almost nothing: only the room of the listener has an echo.

| Member | Behavior |
| --- | --- |
| `SoundRoom(SoundRoomSettings settings)` | `settings` — What the room sounds like. `ArgumentNullException` — Thrown when there are no settings. `ArgumentOutOfRangeException` — Thrown when one of the numbers is outside the limits that a data file has. |
| `SoundRoomSettings Settings { get; set; }` | Gets or sets what the room sounds like. When it changes while it is heard, the old echo fades into the new one. `ArgumentNullException` — Thrown when it is set to nothing. `ArgumentOutOfRangeException` — Thrown when one of the numbers is outside the limits that a data file has. |

Example from the AI guide

*Not compiled.*

```csharp
church = new SoundRoom(SoundRooms.Load(start.Data, "effects/sounds/church.json"));
```

## SoundSpace

[Source](../../src/Shvlchck.Audio/Rooms/SoundSpace.cs) · [AI guide](../man/AI-Guide.md#sounds-that-come-from-a-place-and-rooms)

Plays sounds that come from a place. There is a listener, who can be in a room, and doors between rooms. `SoundMixer.Space` has it. In each step, a game says where the listener is with `MoveListener(Vector2)`, and then plays sounds with one line each: `sounds.Space.Play(bang, new SoundPlace(position, reach: 20f))`. A sound far away is quieter and duller, and one at the side is louder on that ear. One that moves sounds higher while it comes closer and lower while it goes away. A sound in another room comes from the door. Everything glides, so nothing clicks. Something that moves more than 4 meters at once counts as a jump, which does not change the pitch. A game that never asks for it pays nothing, and its sounds stay exactly as they are.

The initial values of `MetersPerUnit`, `PitchOfMovement` and `Speed` are all 1. `ArrivesLate` starts off.

| Member | Behavior |
| --- | --- |
| `const float MetersPerSecond = 343f` | How far sound comes in a second. |
| `const int MostDoors = 64` | The most doors at once. |
| `const float SlowestSpeed = 0.1f` | The slowest and the fastest that `Speed` can be. |
| `const float FastestSpeed = 2f` | The fastest that `Speed` can be. |
| `const float LongestStepBack = 60f` | The longest time, in seconds, for which `StepBack` keeps other sounds quiet. |
| `float MetersPerUnit { get; set; }` | Gets or sets how many meters one unit of the game is. A game that counts in pixels needs a small number. Only the pitch of moving sounds, the time that far ones take, and the way around corners use it. `ArgumentOutOfRangeException` — Thrown when the value is not from 0.0001 to 10000. |
| `float PitchOfMovement { get; set; }` | Gets or sets how much movement changes the pitch: 1 is as in the real world, 0 is not at all, and more is stronger. `ArgumentOutOfRangeException` — Thrown when the value is not from 0 to 4. |
| `float Speed { get; set; }` | Gets or sets how fast the world of the game runs. In slow motion, set it to the same number as the game, and all sounds with a place get slower and lower with it. `ArgumentOutOfRangeException` — Thrown when the value is not from `SlowestSpeed` to `FastestSpeed`. |
| `bool ArrivesLate { get; set; }` | Gets or sets whether a sound that starts far away is heard later, as thunder is after the lightning. It is off at first. |
| `SoundRoom? ListenerRoom { get; set; }` | Gets or sets the room of the listener, or null for outside. Its echo is heard for all sounds with a place. Going from one to the next takes a moment. |
| `SoundFilter? Filter { get; set; }` | Gets or sets a filter for everything except the music, such as while the player is under water, or null for none. It also counts for sounds without a place and for voices. |
| `void MoveListener(Vector2 position)` | Says where the listener is in a flat world. Right is where x grows. `position` — Usually the middle of the picture, or the figure of the player. `ArgumentOutOfRangeException` — Thrown when a number is not a usual one. |
| `void MoveListener(Vector3 position, Vector3 forward, Vector3 up)` | Says where the listener is in a world with depth. Usually this is the camera. `position` — Where the listener is. `forward` — Where the listener looks. It can have any length. `up` — Where up is for the listener. It can have any length. `ArgumentOutOfRangeException` — Thrown when a number is not a usual one. |
| `PlayingSound Play(Sound sound, SoundPlace place, float volume = 1f, float pitch = 1f)` | Plays a sound once. `sound` — The sound. `place` — Where it comes from. `PlayingSound.MoveTo(Vector3)` changes it later. `volume` — How loud it is close by, from 0 for silent to 1 for as loud as in the file. `pitch` — How fast it is played, from `SoundMixer.LowestPitch` to `SoundMixer.HighestPitch`. Returns the playing sound. Only a game that wants to move or stop it needs it. `ArgumentNullException` — Thrown when there is no sound. `ArgumentOutOfRangeException` — Thrown when one of the numbers is outside its limits. |
| `PlayingSound Play(LiveEffect effect, SoundPlace place, float volume = 1f)` | Plays a sound that is made while it plays. For the recipes of effects, `SoundMaker` does this. `effect` — What makes the sound. It must not be playing already. `place` — Where it comes from. `volume` — How loud it is close by, from 0 for silent to 1 for as loud as it was made. Returns the playing sound. Keep it for one that goes on, because only that can stop it. `ArgumentNullException` — Thrown when there is no effect. `ArgumentOutOfRangeException` — Thrown when the volume is not from 0 to 1. `InvalidOperationException` — Thrown when `SoundMixer.MostLiveEffects` that go on are playing already. |
| `PlayingSound PlayLoop(Sound sound, SoundPlace place, float volume = 1f, float pitch = 1f)` | Plays a sound again and again until it is stopped, such as a motor or a waterfall. Start it once, not in every step, and keep what this returns, because only that can move or stop it. `sound` — The sound. The end of what repeats should fit to its beginning. `place` — Where it comes from. `PlayingSound.MoveTo(Vector3)` changes it later. `volume` — How loud it is close by, from 0 for silent to 1 for as loud as in the file. `pitch` — How fast it is played, from `SoundMixer.LowestPitch` to `SoundMixer.HighestPitch`. Returns the playing sound. `ArgumentNullException` — Thrown when there is no sound. `ArgumentOutOfRangeException` — Thrown when one of the numbers is outside its limits. `InvalidOperationException` — Thrown when `SoundMixer.MostLoops` are playing already and none of them is fading out. |
| `SoundDoor AddDoor(SoundRoom? from, SoundRoom? to, Vector3 position)` | Adds a doorway between two rooms in a world with depth. `from` — The room on one side, or null for outside. `to` — The room on the other side, or null for outside. `position` — The middle of the doorway. Returns the door, which can be closed. `ArgumentException` — Thrown when both sides are the same room. `ArgumentOutOfRangeException` — Thrown when a number is not a usual one. `InvalidOperationException` — Thrown when there are `MostDoors` already. |
| `SoundDoor AddDoor(SoundRoom? from, SoundRoom? to, Vector2 position)` | Adds a doorway between two rooms in a flat world. `from` — The room on one side, or null for outside. `to` — The room on the other side, or null for outside. `position` — The middle of the doorway. Returns the door, which can be closed. `ArgumentException` — Thrown when both sides are the same room. `ArgumentOutOfRangeException` — Thrown when a number is not a usual one. `InvalidOperationException` — Thrown when there are `MostDoors` already. |
| `void RemoveDoors()` | Takes all doors away, such as before the next level. |
| `void StepBack(MusicDip dip, float seconds = 0.2f)` | Lets the music get quieter for a moment, and all sounds whose place has `SoundPlace.StepsBack`, so that a bang has room. `dip` — How quiet they get, and how they come back. `seconds` — How long the bang is loud, from 0 to `LongestStepBack`. `ArgumentNullException` — Thrown when nothing says how. `ArgumentOutOfRangeException` — Thrown when the time is outside its limits. |

Example from the AI guide

*Not compiled.*

```csharp
church = new SoundRoom(SoundRooms.Load(start.Data, "effects/sounds/church.json"));
door = mixer.Space.AddDoor(from: church, to: null, DoorPlace);
```

***

❰ [Back to the API reference](README.md)
