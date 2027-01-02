❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Music</h1>

</div>

This library reads Soundtrack Editor projects and plays them through the game’s mixer. It changes layers or sections at musical boundaries and plays short tunes over the song. It depends on [Shvlchck.Audio](Shvlchck.Audio.md) and [Shvlchck.Core](../../src/Shvlchck.Core/).

| Type | What it does |
| --- | --- |
| [Song](#song) | Holds a loaded Soundtrack Editor project. |
| [SongPlayer](#songplayer) | Plays a song and queues changes at beats or bars. |
| [SongPosition](#songposition) | Identifies the current section, bar and beat. |
| [SongSection](#songsection) | Names the sections of a song. |
| [SongStinger](#songstinger) | Names short tunes that play over the song. |
| [SongLayer](#songlayer) | Names the instrument layers of a song. |
| [GameMusic](#gamemusic) | Plays the music of a game and lets it follow what happens. |
| [GameMusicNames](#gamemusicnames) | The names that a game uses in its code for its music. |
| [MusicScreen](#musicscreen) | What the player looks at while the music plays. |

## Song

[Source](../../src/Shvlchck.Music/Song.cs) · [AI guide](../man/AI-Guide.md#play-a-song-of-the-soundtrack-editor)

A reusable song definition. Load it once and create a separate `SongPlayer` for each playback position.

| Member | Meaning |
| --- | --- |
| `string Name { get; }` | Name used when loading. |
| `IReadOnlyList<string> StateNames { get; }` | States defined by the project. Includes `exploration`, `combat`, `low health`, `safe`, `stealth`, `chase`, `boss` and `paused` in a valid song. |
| `static Song Load(GameData data, string fileName)` | Loads a project from the game data at the given relative path. Requires the exact lowercase `.song` extension. A different extension throws `ShvlchckException` with code `SHV7002`. |
| `static Song Load(DroppedFile file)` | Loads a file from `InputState.DroppedFiles`. Reads it anew on each call, without an extension requirement. Loading is synchronous. |

Both overloads return a song and throw `ArgumentNullException` for null inputs. Missing game data, unreadable files and invalid songs can throw `ShvlchckException`. For a dropped file, codes include `SHV4004` for read failure, `SHV7004` for a file that is not a song project, `SHV7005` and `SHV7006` for older and newer project versions, and `SHV7001` for invalid project contents.

*Not compiled.*

```csharp
Song song = Song.Load(data, "songs/test1.song");
```

## SongPlayer

[Source](../../src/Shvlchck.Music/SongPlayer.cs) · [AI guide](../man/AI-Guide.md#play-a-song-of-the-soundtrack-editor)

Create `SongPlayer(Song song, string? state = null)` while loading and give it to `SoundMixer.PlayMusic`. Null song throws `ArgumentNullException`. The optional state must exactly match a song state, or the constructor throws `ShvlchckException` with code `SHV7003`. Without a state, layer selection starts unfiltered by game state. Keep the same player to resume after stopping. A new player starts at the intro.

A beat is a pulse in the music. A bar contains four beats. The player normally plays Intro once, then repeats A, B, A and C. A queued change of the same kind replaces the old one. Queued changes need the mixer to advance audio. In a window the position follows the sound device. Use the timing for presentation.

| Property | Meaning |
| --- | --- |
| `Song Song { get; }` | Definition used for playback. |
| `string Name { get; }` | Inherited from `LiveMusic`. The song’s name. |
| `SongPosition Position { get; }` | Current section, bar and beat. Remains at the last outro beat after the song ends. |
| `bool HasEnded { get; }` | True after the outro. Echoes and stingers can still sound. |
| `string? State { get; }` | Active state name or null if none was set. |
| `string? NextState { get; }` | State waiting for a bar boundary, or null. |
| `SongSection? NextSection { get; }` | Requested section waiting to start, or null. Automatic section changes are absent from this property. |
| `SongStinger? Stinger { get; }` | Stinger currently playing, or null. Its echo can outlast it. |
| `SongStinger? NextStinger { get; }` | Stinger waiting to start, or null. |

| Method | Meaning |
| --- | --- |
| `void SetState(string stateName)` | Changes layer selection and filtering at the next bar. Layer fades take about 0.25 seconds. Asking for the current state clears a pending state change. Null throws `ArgumentNullException`. Unknown names throw `ShvlchckException` with code `SHV7003`. |
| `void GoTo(SongSection section)` | Queues the start of the given section for the next bar. After an ending, it starts on further audio generation without waiting for a bar. Undefined sections throw `ArgumentOutOfRangeException`. |
| `void End()` | Queues the outro for the next bar. If the song ended already, it clears the pending section request. |
| `void PlayStinger(SongStinger stinger, RandomNumbers random)` | Queues a short tune for the next beat or the next audio generation after an ending. Uses the song’s key and chord, lowers the music while playing and fades out an earlier stinger. When several versions exist, it excludes the last played version of that stinger and asks the random source once. A single version consumes no choice. Pass the game’s random number source for variant selection. Null throws `ArgumentNullException`. An undefined stinger throws `ArgumentOutOfRangeException`. |
| `float GetLoudness(SongLayer layer)` | Returns recent peak loudness for that layer, from 0 to 1. It measures about 0.02 to 0.03 seconds of samples before echo and reverb, independent of mixer volume and stingers. An undefined layer throws `ArgumentOutOfRangeException`. |

*Not compiled.*

```csharp
SongPlayer player = new(song, "exploration");
mixer.PlayMusic(player);
player.SetState("combat");
float drums = player.GetLoudness(SongLayer.Drums);
```

## SongPosition

[Source](../../src/Shvlchck.Music/SongPosition.cs) · [AI guide](../man/AI-Guide.md#play-a-song-of-the-soundtrack-editor)

Read this value from `SongPlayer.Position`, or construct `SongPosition(SongSection Section, int Bar, int Beat)`. The arguments become init-only properties, and `Deconstruct` returns them in that order. Playback uses bars counted from 1 within each section and beats from 1 to 4. The constructor stores the supplied values.

## SongSection

[Source](../../src/Shvlchck.Music/SongSection.cs) · [AI guide](../man/AI-Guide.md#play-a-song-of-the-soundtrack-editor)

Read it from the current song position or pass it to `SongPlayer.GoTo`.

| Value | Meaning |
| --- | --- |
| `Intro = 0` | Played once at the start. |
| `A = 1` | The first section of the part that repeats. It comes back after `B`. |
| `B = 2` | The second section of the part that repeats. |
| `Outro = 3` | Written to end a song. |
| `C = 4` | The last section of the part that repeats. |
| `Break = 5` | A few quiet bars. |

## SongStinger

[Source](../../src/Shvlchck.Music/SongStinger.cs) · [AI guide](../man/AI-Guide.md#play-a-song-of-the-soundtrack-editor)

A stinger is a short tune played over the song. Pass the desired cue to `SongPlayer.PlayStinger`.

| Value | Meaning |
| --- | --- |
| `Victory = 0` | The player has won. |
| `LevelUp = 1` | The player has reached the next level. |
| `GameOver = 2` | The game is lost. |
| `ItemGet = 3` | The player has picked up something valuable. |
| `QuestComplete = 4` | The player has finished a larger task. |
| `Danger = 5` | An enemy has seen the player. |
| `BossAppears = 6` | A strong enemy arrives. |
| `Discovery = 7` | The player has found a secret. |
| `Checkpoint = 8` | The game was saved, or the player can go on from here. |
| `PlayerDeath = 9` | The player has lost a life, and the game goes on. |
| `LowTime = 10` | There is only a little time left. |
| `PuzzleSolved = 11` | The player has solved a puzzle. |
| `AreaEntered = 12` | The player comes to a new place. |
| `Failure = 13` | Something did not work, such as a locked door. |
| `Reinforcements = 14` | Help arrives in the middle of a fight. |

## SongLayer

[Source](../../src/Shvlchck.Music/SongLayer.cs) · [AI guide](../man/AI-Guide.md#play-a-song-of-the-soundtrack-editor)

Pass a layer to `SongPlayer.GetLoudness`. A layer is the contribution of one instrument or instrument group.

| Value | Meaning |
| --- | --- |
| `Drums = 0` | The drums that keep the beat. |
| `Bass = 1` | The lowest notes. |
| `Harmony = 2` | The chords. |
| `Melody = 3` | The tune. |
| `Percussion = 4` | Smaller drums and shakers beside the main ones. |
| `Pad = 5` | Long, soft chords in the background. |
| `CounterMelody = 6` | A second tune that answers the first one. |

## GameMusic

[Source](../../src/Shvlchck.Music/GameMusic.cs) · [AI guide](../man/AI-Guide.md#music-that-follows-the-game)

`sealed class GameMusic`

Plays the music of a game and lets it follow what happens. The game says in each step what is true, where the player is and what happened. `music.json` says how that sounds. In each step, first call `SetMood` for each mood, `Play(string)` for what happened, and then `Step` once, also in menus. Without a mood that is true, the last one of the file is heard. It never changes the game: its random numbers are its own, so a recording of a game is the same with and without music. A step makes no garbage. The format is `schemas/music.schema.json`. For a song that does not follow anything, a `SongPlayer` is enough.

Load it with `GameMusic.Load`.

| Member | What it does |
| --- | --- |
| `string Mood { get; }` | Gets the name of the mood that is heard, or that was asked for. |
| `string? Place { get; }` | Gets the place that was named in the last step, or null. |
| `SongPlayer? Player { get; }` | Gets what plays the song of the place, or null before the first step. Use it to show where the song is. Its states, its beginning and its end are changed by this class. |
| `float Volume { get; }` | Gets how loud the music was asked to be in the last step. The player's setting comes on top. |
| `string? RequestedState { get; }` | Gets the state that the song was asked for in the last step, or null when it needed no other one. |
| `string? RequestedTune { get; }` | Gets the name of the short tune that the song was asked for in the last step, or null. |
| `bool IsTunePlaying { get; }` | Gets whether a short tune plays, or waits for the next beat. |
| `bool IsEnding { get; }` | Gets whether the song was asked to end, or has ended already. |
| `static GameMusic Load(GameData data, string fileName, SoundMixer mixer, int stepsPerSecond, GameMusicNames? names = null)` | Reads the file and all its songs. Nothing is heard before the first `Step`. This takes a moment, so do it while the game loads. `data` — The game's data. `fileName` — The file, such as `music.json`. `mixer` — What plays the music. `stepsPerSecond` — How many steps of the game make one second. `names` — The names that the game uses in its code, so that a missing one is found now. Null checks none. `ShvlchckException` — Thrown when the file or a song is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how to correct them. **Returns** The music. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `mixer` is null. `ArgumentOutOfRangeException` if `stepsPerSecond` is below 1. |
| `void SetMood(string mood, bool isTrue)` | Says whether a mood is true now. It stays so until this is called again. `mood` — The name of the mood in the file, such as "fight". `isTrue` — Whether it is true. `ArgumentException` — Thrown when there is no such mood. The message lists those that there are. |
| `void CalmDown()` | Goes to the last mood of the file at once, for example when the player begins again. No mood is true after it. |
| `bool Play(string tune)` | Asks for the short tune for something that happened. The next `Step` plays it. When a more important one is asked for before that step, only that one is heard. `tune` — The name of the tune in the file, such as "questFinished". `ArgumentException` — Thrown when there is no such tune. The message lists those that there are. **Returns** False when the file gives no tune for it, or the player has switched the music off. Then a sound can say it instead. |
| `void Step(string? place = null, MusicScreen screen = MusicScreen.Playing, bool isGoingOn = true)` | Goes on by one step. Call it once in each step of the game, also in menus. `place` — Where the player is, with a name from the file, or null when the music is the same everywhere. `screen` — What the player looks at. It decides how loud the music is. `isGoingOn` — Whether the game goes on. While it does not, the mood stays, and no time of a mood goes by. `ArgumentException` — Thrown when there is no such place. The message lists those that there are. |
| `void End(bool waitsForTune = false)` | Lets the song play its outro and end, for example after the finish of a race. Nothing is heard after it until `Restart`, or until the player comes to a place with another song. `waitsForTune` — Whether the outro waits until no short tune plays any more. |
| `void Restart()` | Begins the song again with its intro, for example with a new race. It need not have ended before. Before the first `Step` this does nothing, because the song begins with its intro then. |
| `void ReportState(GameState state)` | Writes down what the music was asked for and what it plays, for the state report of the game. `state` — The group to write into, such as `state.AddGroup("music")`. `ArgumentNullException` if `state` is null. |

Given `GameMusic music, string mood, bool inDanger, string place`.

```csharp
music.SetMood(mood, inDanger);
music.Step(place);
```

## GameMusicNames

[Source](../../src/Shvlchck.Music/GameMusicNames.cs) · [AI guide](../man/AI-Guide.md#music-that-follows-the-game)

`sealed record GameMusicNames`

The names that a game uses in its code for its music. With them, `GameMusic.Load` finds a name that is missing in `music.json` at the start, and not only when the first enemy comes. It also finds names in the file that the game never uses. A list without names is not checked.

Use `new GameMusicNames()`.

| Member | What it does |
| --- | --- |
| `IReadOnlyCollection<string> Moods { get; init; } = []` | Gets the moods that the game sets. The last mood of the file is heard by itself and need not be here. |
| `IReadOnlyCollection<string> Places { get; init; } = []` | Gets the places that the game names. |
| `IReadOnlyCollection<string> Tunes { get; init; } = []` | Gets the short tunes that the game asks for. |

## MusicScreen

[Source](../../src/Shvlchck.Music/MusicScreen.cs) · [AI guide](../man/AI-Guide.md#music-that-follows-the-game)

`enum MusicScreen`

What the player looks at while the music plays. It only decides how loud the music is.

Use `MusicScreen.Playing` or another value below.

| Value | What it does |
| --- | --- |
| `Playing = 0` | The game goes on. |
| `Menu = 1` | The title or another menu. |
| `Pause = 2` | The game stands still behind a menu. |

***

❰ [Back to the API reference](README.md)
