❰ [Back to the manual](README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Give somebody a voice</h1>

</div>

Start with [VoiceGame.cs](../../tests/Shvlchck.Samples.Tests/Guide/VoiceGame.cs). Pressing a button starts a line. Pressing it again while the badger speaks cuts the line short. The example shows the words as they begin and changes the height of a rectangle as the mouth opens.

## Set up one voice

1. Add the [project reference for Shvlchck.Voices](AI-Guide.md#speak-with-a-voice) to the game. Adjust the path from your project to the engine.
2. Put [these three files](../../tests/Shvlchck.Samples.Tests/Guide/voice-game/voices) in `data/voices/` to try the example. When you export your own voices from the editor, keep the name `voices.json`. The check command finds the file by that name.
3. In `Load`, call `VoiceBank.Load(start.Data, "voices/voices.json", "voices/words.json")`. Leave out the last argument if you have no extra words. Read `voices/feelings.json` separately with `FeelingsFile.Format` if you want to change how a line sounds.
4. Keep a `SpeechPlayer` made with `devices.Mixer` and the bank. Call `Say` once when a line begins. Try the voice `badger` and the feeling `proud`. Leave out the feeling to hear the difference. A second call cuts off the first line, so give two people who speak at once separate players.

## Keep the words and the face together

Keep the exact string you gave to `Say`. Show its first `CharactersBegun` characters. For a highlight, `WordsBegun` counts the words that have started. Each entry in `Words` gives a start and length in the string and a start time in seconds. The next line replaces the list.

Pass `MouthOpenness` to [the figure](Figures.md) each step. Try `VoiceMode.Silent` before starting the next line. The mouth and words still follow the line, even without a window. To reveal the rest immediately, call `Stop()`. Even during the fade, `IsSpeaking` is already false and the whole text is available.

## When a name sounds wrong

Check `SaysWords` first. A murmuring voice cannot pronounce a name. For a speaking voice, call `FindGuessedWords` with the voice name and the line. Try a spelling of the sounds like those in [words.json](../../tests/Shvlchck.Samples.Tests/Guide/voice-game/voices/words.json). Extra files override the editor's pronunciations in the order you pass them to `Load`, with the last one winning.

Use `MeasureSeconds` with the same voice, text, feeling and mode to plan a pause. Listen in the space for voices of [Common Ground](../../games/Spaces/src/Sound/README.md) to judge the result. For a whole [story](Scenes.md), write a small class with `ILineSpeaker` around your player, which connects it to the reader.

***

❰ [Back to the manual](README.md)
