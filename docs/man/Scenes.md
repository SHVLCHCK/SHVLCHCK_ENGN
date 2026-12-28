❰ [Back to the manual](README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Tell a story with choices</h1>

</div>

Try [the smith and the bucket](../../tests/Shvlchck.Samples.Tests/Guide/MarketGame.cs). There are two answers, one ending and a reason to talk to the smith twice. Add the `Shvlchck.Scenes` reference shown in [the guide](AI-Guide.md#stories-with-scenes-and-large-figures). You can tell the story without drawing any figures.

## Make one decision matter

Read [story.json](../../tests/Shvlchck.Samples.Tests/Guide/market-game/story.json) and [the scene](../../tests/Shvlchck.Samples.Tests/Guide/market-game/scenes/bucket.json) together. List the scene files by their paths in the game data, starting with the first scene to play.

1. In `beginnings`, put the way that needs `has-bucket` first and the way open to everybody last. On a first visit the smith starts at `hello`.
2. Use `before` for actions in order. Bring the speakers in with `enter` before they speak. Each line has `says`. Give it `who` for a speaker and `feeling` for how that line is said.
3. Give each choice a `text` and a `goTo`. Taking the bucket leads to a part that `sets` the fact. Leaving it goes straight to `end`. Here `end` finishes the scene and `ending` names the result. For another scene instead, use `next` with the ways to it.
4. When the story ends, keep `Progress.Facts` in the game. Pass them to `StoryProgress.Begin` on the next visit. Only a player who took the bucket should now hear the question about its bottom.

The example adds `bucketTo` in [MarketFiles.cs](../../tests/Shvlchck.Samples.Tests/Guide/MarketFiles.cs). For an ordinary scene, omit those directions and use [the standard schema](../../schemas/scene.schema.json) and the three arguments of `Story.Load`. Give it the game data, the list file's name and `StorySettings`. Supply the cast, the names the scene uses for places, sounds, voices, feelings and faces, and a `SceneLook` for each layout you want checked for text fit.

Give the settings at least one look. A null list of voices skips the name check in [SceneCheck](../../src/Shvlchck.Scenes/Checking/SceneCheck.cs). The [command line check](Command-Line.md#check) works separately. In a game without `voices.json`, it accepts the names in `who`. A `voice` in a line still needs the file.

## Play and resume

Make a `SceneReader` with the new progress, the [reader settings](AI-Guide.md#a-scene) and `isNew: true`. Each step, pass a `SceneInput` to `Step`. Use `reader.Stage` for [who is visible](Figures.md) and draw `reader.Box` only when `IsBoxVisible`. A direction can take time. Give `Directions` an [IDirectionHandler](../../games/prototypes/WellSpoken/src/Playback/SceneDirections.cs) for sounds or a task and `Speaker` a [line speaker](Voices.md) for speech.

When `IsTimeToSave` is true, use `StoryBook.Save` with a slot, `Progress.Position` and a title. Load the position and pass it to `StoryProgress.Continue` with the story. For an unfinished story make the reader with `isNew: false` so it runs only the directions still to do. Check `Progress.Ending` before creating a reader. It cannot start with a finished story.

Keep the record of lines read separately. Give the settings a `ReadLines` and call its `Save` to keep that record between runs. Use `Progress.ListSaid()` for what was said on the current path.

Pass `SceneCommand.GoBack` to try the last choice again, `Skip` to skip familiar lines or `ReadBySelf` to let the reader go on. Handle `ShowSaid` in your game by opening a `SaidPage`. Keep clicks on those buttons out of the conversation input so they cannot also advance the line.

## Check both answers

Follow [MarketGameTests.cs](../../tests/Shvlchck.Samples.Tests/Guide/MarketGameTests.cs). `StoryExplorer.Explore` checks what depends on the route, including whether a speaker is there. Include the starting facts of a returning player. Check `Mistakes` and `Endings`. To compare the lengths of the routes, use `StoryWays.ReadAll` and supply `StoryWaysSettings.MeasureSeconds` for your lines. Look at `LongestSecondsWithoutChoice` to find long stretches where the player has nothing to decide.

***

❰ [Back to the manual](README.md)
