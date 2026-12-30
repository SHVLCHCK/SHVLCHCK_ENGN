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

## Song

[Source](../../src/Shvlchck.Music/Song.cs) · [AI guide](../man/AI-Guide.md#play-a-song-of-the-soundtrack-editor)

A reusable song definition. Load it once and create a separate `SongPlayer` for each playback position.

| Member | Meaning |
| --- | --- |
| `string Name { get; }` | Name used when loading. |
| `IReadOnlyList<string> StateNames { get; }` | States defined by the project. Includes `exploration`, `combat`, `low health`, `safe`, `stealth`, `chase`, `boss` and `paused` in a valid song. |
| `static Song Load(GameData data, string name)` | Loads a project from the game data at the given relative path. Requires the exact lowercase `.song` extension. A different extension throws `ShvlchckException` with code `SHV7002`. |
| `static Song Load(DroppedFile file)` | Loads a file from `InputState.DroppedFiles`. Reads it anew on each call, without an extension requirement. Loading is synchronous. |

Both overloads return a song and throw `ArgumentNullException` for null inputs. Missing game data, unreadable files and invalid songs can throw `ShvlchckException`. For a dropped file, codes include `SHV4004` for read failure, `SHV7004` for a file that is not a song project, `SHV7005` and `SHV7006` for older and newer project versions, and `SHV7001` for invalid project contents.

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

***

❰ [Back to the API reference](README.md)
