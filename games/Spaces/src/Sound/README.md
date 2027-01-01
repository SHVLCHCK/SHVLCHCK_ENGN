# Sound

## What it does

**Music:** the song changes with what happens. It is calm while you walk, gets exciting when the small red block follows you, and heavy when the large one does. In the green home, nobody follows you and the music is soft. A yellow block plays a short tune in time with the song.

![A blue block between walls, a red block, a yellow one and a green home](../../docs/man/img/music.png)

**Sounds from a place:** a fire burns in a hall, a river flows past the yard, and a bee flies around. You hear on which side each of them is and how far away. The hall echoes. One key closes its door, so that the fire sounds dull from the yard, and another one stops the rain. Rings show where the sounds are.

![A yard with a river, a bee and the door of a hall with a fire](../../docs/man/img/sounds-from-a-place.png)

**Voices:** four blocks speak. The engine makes their voices while the game runs, so there are no recordings. Each mouth moves with the sound, and each word appears when it is said. You choose who speaks and with which feeling, and whether you hear words or only murmurs.

![Four blocks with faces, and the first one speaks](../../docs/man/img/voices.png)

## Which files to change

| To change | Data | Code | Engine |
|---|---|---|---|
| **Music:** the map, who follows you and which mood that is | [placeholder_music-map.json](../data/sound/music/placeholder_music-map.json) | [MusicSpace.cs](Music/MusicSpace.cs) | [Shvlchck.TopDown](../../../../src/Shvlchck.TopDown) |
| **Music:** the song, its moods and how fast they change | [placeholder_music.json](../data/sound/music/placeholder_music.json) | The same | [Shvlchck.Music](../../../../src/Shvlchck.Music) |
| **Sounds from a place:** the map, and how far and loud each sound is | [placeholder_places.json](../data/sound/sounds-from-a-place/placeholder_places.json) | [PlacesSpace.cs](SoundsFromAPlace/PlacesSpace.cs) for what you see, and [PlaceSounds.cs](SoundsFromAPlace/PlaceSounds.cs) for what you hear | [Shvlchck.Audio](../../../../src/Shvlchck.Audio) |
| **Sounds from a place:** the fire, the river, the bee, the rain, the steps and the echo | [placeholder_small-campfire.json](../data/sound/sounds-from-a-place/placeholder_small-campfire.json) and the others beside it, which SFXEDTR opens | The same | [Shvlchck.SoundMaking](../../../../src/Shvlchck.SoundMaking) |
| **Voices:** who speaks, and the lines | [placeholder_speakers.json](../data/sound/voices/placeholder_speakers.json) | [VoicesSpace.cs](Voices/VoicesSpace.cs) | [Shvlchck.Voices](../../../../src/Shvlchck.Voices) |
| **Voices:** how each voice sounds | [voices.json](../data/sound/voices/voices.json), whose name the engine gives | The same | The same |
| **Voices:** the feelings, and words that are said in another way | [placeholder_feelings.json](../data/sound/voices/placeholder_feelings.json) and [placeholder_words.json](../data/sound/voices/placeholder_words.json) | The same | The same |

The code is in the namespace `Hearing` and not `Sound`, because the engine has a class with that name.

**From blocks to pictures:** the sounds are already the real ones, and only the map has blocks. The guide shows how to draw one in [Draw a map seen from above](../../../../docs/man/AI-Guide.md#draw-a-map-seen-from-above). It has more about [Music that follows the game](../../../../docs/man/AI-Guide.md#music-that-follows-the-game), [Sounds that come from a place, and rooms](../../../../docs/man/AI-Guide.md#sounds-that-come-from-a-place-and-rooms), [Sounds that are made while they play](../../../../docs/man/AI-Guide.md#sounds-that-are-made-while-they-play) and [Speak with a voice](../../../../docs/man/AI-Guide.md#speak-with-a-voice).

## What usually goes wrong

- **The music jumps between two moods.** Somebody is right at the edge of noticing you. Raise `lastsOnSeconds` and `shortestSeconds` of the mood.
- **The music goes on in the next place.** Who starts a song also stops it, here in `Dispose`.
- **The short tune is silent.** The player turned the music off. Then `Play` gives false, and a sound can say the same.
- **Nobody hears the hall from the yard.** A room without a door is closed for sounds. Add a `SoundDoor` and change its `Openness`.
- **A sound goes on behind the pause menu.** A sound that is made while it plays knows nothing about the menu. Set its `Share` to 0 until the game goes on.
- **Someone is silent.** The name of the voice has to be in `voices.json`. The command `check` finds a wrong one.
- **A game waits for the end of a voice and behaves differently each time.** The voice follows the loudspeakers. Count steps for the rules, and use the voice only for what is seen.
