❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Voices</h1>

</div>

This library reads voice profiles and makes speech during playback. It reports text and mouth timing for the line being spoken. It depends on [Shvlchck.Audio](Shvlchck.Audio.md) and [Shvlchck.Core](../../src/Shvlchck.Core/).

| Type | What it does |
| --- | --- |
| [VoiceBank](#voicebank) | Loads voices and measures or checks lines. |
| [SpeechPlayer](#speechplayer) | Plays lines and reports their progress. |
| [SpokenWord](#spokenword) | Locates a word in the text and in time. |
| [VoiceMode](#voicemode) | Sets what the player hears during speech. |
| [Feeling](#feeling) | Adjusts pitch, speed, breath and volume for a line. |
| [FeelingsFile](#feelingsfile) | Stores voice feelings by name. |
| [PronunciationsFile](#pronunciationsfile) | Stores a spelling-to-sound dictionary. |

## VoiceBank

[Source](../../src/Shvlchck.Voices/VoiceBank.cs) · [AI guide](../man/AI-Guide.md#speak-with-a-voice)

Load this once for a set of voices. Share it between speech players.

| Member | Meaning |
| --- | --- |
| `string Name { get; }` | Relative path used to load the voices. |
| `IReadOnlyList<string> VoiceNames { get; }` | Voice names in file order. |
| `static VoiceBank Load(GameData data, string name, params ReadOnlySpan<string> pronunciationNames)` | Reads `voices.json` from any folder in the game data. The optional pronunciation paths are applied in order, with later entries taking precedence over earlier ones and the editor’s dictionary. Returns the bank. |
| `bool SaysWords(string voice)` | Whether the profile speaks words instead of murmuring. |
| `IReadOnlyList<string> FindGuessedWords(string voice, string text)` | Finds words whose pronunciation is guessed, without duplicates. Returns an empty list for a murmuring voice. Digits can appear in the result. |
| `float MeasureSeconds(string voice, string text, Feeling? feeling = null, VoiceMode mode = VoiceMode.WordsAndMurmurs)` | Measures a line in seconds without playing it. An omitted feeling leaves the profile as it is. Silent mode keeps the natural voice timing. |

Voice names are matched without regard to case. These methods reject null required references with `ArgumentNullException`. Unknown voices throw `ShvlchckException` with code `SHV14003`. Loading with a different file name throws `SHV14002`. Bad voice or pronunciation data can throw `ShvlchckException` with code `SHV14001`, and game data can report its own read or format errors.

```csharp
VoiceBank voices = VoiceBank.Load(data, "voices/voices.json", "voices/words.json");
float lineSeconds = voices.MeasureSeconds("badger", "Claws!");
```

## SpeechPlayer

[Source](../../src/Shvlchck.Voices/SpeechPlayer.cs) · [AI guide](../man/AI-Guide.md#speak-with-a-voice)

Construct `SpeechPlayer(SoundMixer mixer, VoiceBank bank)` with the game’s mixer and the loaded voices. Keep one player per conversation or independent speaker. Null arguments throw `ArgumentNullException`. Timing follows the mixer. Use it to present text or move a mouth.

| Property | Meaning |
| --- | --- |
| `VoiceBank Bank { get; set; }` | Bank for future lines. Null assignment throws `ArgumentNullException`. |
| `VoiceMode Mode { get; set; }` | Mode for the next line. Defaults to `WordsAndMurmurs`. |
| `bool IsSpeaking { get; }` | Whether the current line is active. Becomes false as soon as `Stop` succeeds, even during its fade. |
| `float SecondsSpoken { get; }` | Time played, or the full duration after the end or stop. |
| `float LineSeconds { get; }` | Total line duration in seconds. |
| `ReadOnlySpan<SpokenWord> Words { get; }` | Word timings in text order. Copy them before keeping them across new lines. |
| `int WordsBegun { get; }` | Number of words that have started. After stopping or ending, counts them all. |
| `int CharactersBegun { get; }` | Prefix length to reveal, in UTF-16 code units such as `string.Length` counts. The full line is available once all words have begun or the line has stopped or ended. |
| `float MouthOpenness { get; }` | From 0 for closed to 1 for open. Zero when inactive or pausing. Still updates for murmuring and silent playback. |

`void Say(string voice, string text, Feeling? feeling = null, float volume = 1f, float pan = 0f, SoundEcho? echo = null, MusicDip? musicDip = null)` fades the previous line and starts the new one. Pass volume from 0 to 1 and pan from −1 for left to 1 for right. The optional feeling changes the voice for this line. The optional echo adds a tail. The optional dip reduces music volume around speech. In Silent mode the mixer receives volume 0 and omits the dip.

Null text or voice throws `ArgumentNullException`. An unknown voice throws `ShvlchckException` with code `SHV14003`. Invalid pan or audible-mode volume throws `ArgumentOutOfRangeException`, including for `NaN`. An echo that needs a new slot when the mixer is full throws `InvalidOperationException`. Errors that occur after text validation can leave the previous line stopped.

`void Stop(float fadeSeconds = 0f)` marks the line as finished and asks for a fade-out. Pass 0 for a 0.01-second fade or up to 60 seconds. Repeating the call while a fade is active does not restart it. Times outside 0 to 60, including `NaN`, throw `ArgumentOutOfRangeException` even while idle.

```csharp
SpeechPlayer speech = new(mixer, voices);
speech.Say("badger", "Claws!", feeling: proud);
float openness = speech.MouthOpenness;
```

## SpokenWord

[Source](../../src/Shvlchck.Voices/SpokenWord.cs) · [AI guide](../man/AI-Guide.md#speak-with-a-voice)

Get this value from `SpeechPlayer.Words` or construct `SpokenWord(int Start, int Length, float Seconds)`. Its init-only properties describe a zero-based offset and span length in UTF-16 code units and a start time in seconds from the start of speech. A word can include punctuation. `int End { get; }` is the exclusive end offset, `Start + Length`. The generated `Deconstruct` outputs the three constructor values.

## VoiceMode

[Source](../../src/Shvlchck.Voices/VoiceMode.cs) · [AI guide](../man/AI-Guide.md#speak-with-a-voice)

Set the mode on a speech player or pass it to duration measurement.

| Value | Meaning |
| --- | --- |
| `WordsAndMurmurs = 0` | Each voice speaks as the voice editor made it: some say real words, and others murmur. |
| `OnlyMurmurs = 1` | Everybody murmurs, also a voice that could say real words. |
| `Silent = 2` |  Nobody is heard. A line still takes its time, so that text and mouths can follow it. The music does not get quieter.  |

## Feeling

[Source](../../src/Shvlchck.Voices/Feeling.cs) · [AI guide](../man/AI-Guide.md#speak-with-a-voice)

Read this record from game data or initialize it for a line. Each init-only float is nullable and defaults to null, which leaves that part of the voice unchanged. The listed ranges are enforced for data files. The voice applies and clamps the adjusted profile when preparing a line.

| Property | Meaning |
| --- | --- |
| `float? Pitch` | Pitch multiplier from 0.25 to 4. |
| `float? Speed` | Speed multiplier from 0.25 to 4, including pauses. |
| `float? Breath` | Additive breath change from −1 to 1. Resulting breath is limited to 0 through 1. |
| `float? Volume` | Loudness multiplier from 0 to 2. |

```csharp
Feeling proud = new() { Pitch = 1.1f, Speed = 0.9f };
```

## FeelingsFile

[Source](../../src/Shvlchck.Voices/FeelingsFile.cs) · [AI guide](../man/AI-Guide.md#speak-with-a-voice)

Read it with `GameData.Read` using `static DataFormat<FeelingsFile> Format { get; }`. The [schema](../../schemas/feelings.schema.json) describes the file. Its required `IReadOnlyDictionary<string, Feeling> Feelings { get; init; }` maps names to adjustments. A game can also initialize the record in code.

```csharp
Feeling proud = data.Read("voices/feelings.json", FeelingsFile.Format).Feelings["proud"];
```

## PronunciationsFile

[Source](../../src/Shvlchck.Voices/PronunciationsFile.cs) · [AI guide](../man/AI-Guide.md#speak-with-a-voice)

Supply paths to these files to `VoiceBank.Load` or read them using `static DataFormat<PronunciationsFile> Format { get; }` and `GameData.Read`. The [schema](../../schemas/pronunciations.schema.json) describes the file. Its required `IReadOnlyDictionary<string, string> Pronunciations { get; init; }` maps words to space-separated speech sounds, such as `B AE1 D ZH ER0`. Word lookup ignores case. Loading through the voice bank also checks the pronunciation entries.

***

❰ [Back to the API reference](README.md)
