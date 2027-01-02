❰ [Back to the engine design](../Engine-Design.md)

<div align="center">

  <img src="../../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Sound</h1>

</div>

The engine mixes all sounds itself. It plays effects, loops, music that follows the game, voices, and sounds that are calculated while they play, such as rain. A sound can have a place, and a room can echo.

## Libraries

| Library | What it does | Uses |
|---|---|---|
| `Shvlchck.Audio` | The mixer, sound files, loops, echoes, places and rooms. Every game has it | `Core` |
| `Shvlchck.Music` | Plays songs of the Soundtrack Editor live, and lets music follow the game | `Audio`, `Core` |
| `Shvlchck.Composing` | Composes, changes and saves songs of the Soundtrack Editor. Only tools and editors use it, and it has no public types | `Core`, `Music` |
| `Shvlchck.SoundMaking` | Rain, thunder, fire, steps and more, calculated while they play | `Audio`, `Core`, `Effects` |
| `Shvlchck.Voices` | Voices from the file of the voice editor | `Audio`, `Core` |

## Public names

- **Audio:** `SoundMixer`, `Sound`, `SoundEntry`, `PlayingSound`, `SoundLoop`, `SoundEcho`, `EchoSettings`, `MusicDip`, `SoundFilter`, `SoundSpace`, `SoundPlace`, `SoundRoom`, `SoundRoomSettings`, `SoundDoor`, `LiveSound`, `LiveMusic`, `LiveEffect`
- **Music:** `Song`, `SongPlayer`, `SongPosition`, `SongSection`, `SongLayer`, `SongStinger`, `GameMusic`, `GameMusicNames`, `MusicScreen`
- **SoundMaking:** `SoundMaker`, `SoundRecipe`, `OngoingSound`, `EffectSounds`, `SoundFilters`, `SoundRooms`
- **Voices:** `VoiceBank`, `SpeechPlayer`, `SpokenWord`, `Feeling`, `FeelingsFile`, `PronunciationsFile`

Errors: `SHV7001` to `SHV7007` for songs and `music.json`, and `SHV7101` for composing.

## Decisions that hold

**The mixer**

- **It works at 48,000 samples a second** with 64 effects, 32 loops, 32 calculated sounds and 8 voices at once. One effect more takes the place of an older one. One loop more is an error, because a game that starts so many has forgotten to stop them.
- **Loud moments are squeezed, not cut off.** Values glide, so nothing clicks.
- **No sound device is not an error.** The game goes on in silence.
- **Volumes go from 0 to 100, and the loudness is the square of that,** so that a slider sounds even.
- **A WAV file says itself what repeats,** in its loop points.
- **Every sound that starts is listed** in `HeadlessGame.PlayedSounds` and in `state.json`. So a test can check sounds without hearing them.
- **The sounds of a card match** are in [Cards](Cards.md), because they wait for its effects.
- **Short sounds are described in a game's `src/sounds`** and made by the `sounds` command.

**Songs**

- **The samples are the same as in the editor.** A test compares checksums. When the editor's sound changes on purpose, `tools/Shvlchck.SongReferences` makes them again.
- **States and sections change at the next bar, stingers begin at the next beat.** After `End`, only `GoTo` with the intro begins anew.
- **The same seed gives the same song, byte for byte.** A change in `Shvlchck.Composing` may not alter which random numbers are drawn, or their order. The order of notes counts too, because it decides which voice plays them. The composer's version in the files stays 2 for as long as that holds.
- **Whole files are compared with those of the old editor,** and not only their notes, because then nothing can be forgotten. `tools/Shvlchck.ComposingReferences` makes them again.
- **Composing is hidden from games,** so its types can still change while the new Soundtrack Editor is built.
- **`GameMusic` follows `music.json`.** A mood is true until the game says otherwise. A place can choose another state for a mood. A pause stops the time of the moods.

**Calculated sounds**

- **`Start` is for a sound that goes on, `Play` for one that ends.** The wrong one is an error.
- **They follow the loudspeakers and not the steps of the game,** so a slow picture does not make them stutter.
- **They follow measurements of real sounds,** which [the inspirations](../Inspiration.md) name. For rain in the air, none was found.

**Places and rooms**

- **Loudness falls with the distance,** and the pitch changes when the distance does. A jump of more than 4 meters fades instead.
- **Only the listener's room echoes.** What has no way through open doors is silent, and a closed door lets a dull quarter through.

**Voices**

- **A line is made in small pieces while it is heard.** So a long line does not make the picture wait and can be cut off.
- **Word times and the openness of the mouth come from the plan of the sounds,** before the first sample.
- **A game's own pronunciations win over those of the editor.** `check` finds words that no list knows, in texts with `IsSpoken`.
- **Samples are the same as in version 0.1.3 of the voice editor.** `tools/Shvlchck.VoiceReferences` makes the checksums.

## What is still weak

- No compressed files and no SoundFonts.
- Sounds are left or right, near or far, and not above or behind. Walls do not dull them.
- Voices sound like a computer of the 1980s. Feelings are their weakest part, and bright voices get a harsh edge when their pitch goes up.
- Claude made the sounds without hearing them. Only a person can say whether they are nice.
- **For the voice editor,** if csb wants it one day: word times, mouths, feelings as a file, a second list of words, a warning for guessed words and digits, and the curved apostrophe.

## Read next

- [The space Sound](../../../games/Spaces/src/Sound/README.md) in Common Ground, to hear music that follows what happens, sounds from a place, and voices
- [Sound](../../man/AI-Guide.md#sound) in the guide, with [music that follows the game](../../man/AI-Guide.md#music-that-follows-the-game) and [voices](../../man/AI-Guide.md#speak-with-a-voice), and the manual [Voices](../../man/Voices.md)
- [The rules for voices](../../../.github/agents/SHVLCHCK-Voices.agent.md), [for calculated sounds and places](../../../.github/agents/SHVLCHCK-Effects.agent.md) and [for music that follows the game](../../../.github/agents/SHVLCHCK-Fights.agent.md)

**History:** steps 6, 18, 20 to 24, 71, 96, 97, 108, in [the old design document](../Engine-Design.md#the-history-of-the-steps).

***

❰ [Back to the engine design](../Engine-Design.md)
