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

### `static Sound Load(GameData data, string name)`

Reads a WAV from `data`, the game's data, and returns it as a `Sound`. Give `name` as the exact path relative to the data folder, such as `sounds/hit.wav`.

The file can have one or two channels and 1,000 to 384,000 samples per second per channel. It can use 8-, 16-, 24- or 32-bit integer samples, or 32-bit floating-point samples. Compressed WAV formats are unsupported. If the WAV defines loops in its sampler metadata (`smpl`), the reader uses the first loop. It must play forward and stay within the sound.

Throws `ArgumentNullException` if `data` or `name` is null. A missing file or a damaged pack can throw `ShvlchckException` from game data. A WAV the reader rejects throws `ShvlchckException` with code `SHV5001`. File access errors such as `IOException` or `UnauthorizedAccessException` can also propagate from game data.

### `static Sound FromSamples(string name, ReadOnlySpan<float> samples, int samplesPerSecond, int channelCount = 1)`

Makes a sound and returns it. Do this in `Load`. The method copies `samples`. The `name` identifies the sound in tests and messages. Give at least one sample per channel and the same count for each channel. Use amplitudes from −1 to 1. The method accepts any finite sample and copies it unchanged. For two channels, give left and right samples in turns. The default is one channel, played on both sides.

Throws `ArgumentNullException` for a null name. Throws `ArgumentException` for an empty or whitespace-only name, missing or uneven channel samples, or any infinite or `NaN` sample. Throws `ArgumentOutOfRangeException` if `samplesPerSecond` is outside 1,000 to 192,000 or `channelCount` is outside 1 to 2.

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

```csharp
SoundLoop wheel = mixer.PlayLoop(spinSound, volume: 0f);
wheel.Volume = 0.5f;
wheel.Pitch = 1.25f;
// Later, when the wheel stops.
wheel.Stop();
```

## PlayingSound

A value that refers to one effect or voice. Get it from `PlayEffect` or `PlayVoice`. Keep it if you need its progress or want to stop it early. The default value, including `new PlayingSound()`, represents a sound that has ended.

[Source](../../src/Shvlchck.Audio/PlayingSound.cs) · [AI guide](../man/AI-Guide.md#stop-a-sound-let-it-echo-or-make-it-in-code)

| Member | Meaning |
| --- | --- |
| `bool IsPlaying { get; }` | True while the sound is active, including a fade-out or playback at volume 0. |
| `float? SecondsPlayed { get; }` | Position in source seconds, or `null` when the sound ends or is replaced. For an effect at pitch 2, the position advances twice as fast as playback time. The position follows the mixer. Without a window it advances by game steps. |
| `void Stop(float fadeSeconds = 0f)` | Fades out the sound. Pass 0 for a quick fade of up to 0.01 seconds, or give a fade duration up to 60 seconds. A sound can end before the fade finishes. A valid call has no playback effect after the sound ends or has begun stopping. Throws `ArgumentOutOfRangeException` for a value outside 0 to 60 or `NaN`, even on an ended sound. |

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

```csharp
VoiceBank voices = VoiceBank.Load(data, "voices/voices.json");
SpeechPlayer speech = new(mixer, voices);
speech.Say("badger", "Claws!");
```

***

❰ [Back to the API reference](README.md)
