❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Scenes</h1>

</div>

This library runs stories made of conversations and stage directions. It tracks progress and drives text, speech and game-supplied tasks. It depends on [Shvlchck.Conversations](Shvlchck.Conversations.md), [Shvlchck.Core](../../src/Shvlchck.Core/), [Shvlchck.Graphics](../../src/Shvlchck.Graphics/), [Shvlchck.Menus](Shvlchck.Menus.md) and [Shvlchck.SavedGames](Shvlchck.SavedGames.md). See also [files and settings](Shvlchck.Scenes.Files.md) and [saving, history and checking](Shvlchck.Scenes.Progress.md).

| Type | What it does |
| --- | --- |
| [Story](#story) | Holds a checked story and its cast. |
| [StoryScene](#storyscene) | Adapts a scene file into a conversation with directions. |
| [StoryLine](#storyline) | Holds spoken text and the directions that precede it. |
| [StoryProgress](#storyprogress) | Tracks the current line, choices, facts and stage. |
| [SceneReader](#scenereader) | Advances directions, speech and the conversation box. |
| [SceneInput](#sceneinput) | Supplies one reading step’s input. |
| [SceneCommand](#scenecommand) | Names the commands outside normal text input. |
| [Stage](#stage) | Describes the people, place and marks on a stage. |
| [StagePerson](#stageperson) | Identifies a visible person and their stage spot. |
| [ILineSpeaker](#ilinespeaker) | Connects the reader to the game’s speech system. |
| [IDirectionHandler](#idirectionhandler) | Supplies game-specific effects and tasks for directions. |
| [ISceneTask](#iscenetask) | Lets an activity temporarily control a scene step. |
| [SceneReaderSettings](#scenereadersettings) | Supplies the reader’s style, timing and game adapters. |
| [SelfReadingSettings](#selfreadingsettings) | Sets the timing for automatic reading. |
| [SceneCastMember](#scenecastmember) | Stores a cast member’s display name and placement defaults. |

## Story

[Source](../../src/Shvlchck.Scenes/Telling/Story.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Load it from the story’s scene list or construct `Story(IReadOnlyList<StoryScene> scenes, StorySettings settings)`. The first list entry is the first scene. The constructor requires at least one scene and unique scene names. It assembles the story without the file loader’s checks. Null inputs throw `ArgumentNullException`; empty or duplicate scenes throw `ArgumentException`.

| Member | Meaning |
| --- | --- |
| `string FirstScene { get; }` | Name of the first scene. |
| `IReadOnlyDictionary<string, StoryScene> Scenes { get; }` | Scenes by name. |
| `IReadOnlyDictionary<string, SceneCastMember> Cast { get; }` | Cast keyed by story identifiers. |
| `IReadOnlyList<string> Endings { get; }` | Distinct ending names across the scenes. |
| `IReadOnlySet<string> Facts { get; }` | Names of the facts defined for this story. A fact is a named flag. |
| `IReadOnlyList<string> FindFactsForNextStory(IEnumerable<string> facts)` | Maps final facts into starting facts for another story using the settings callback. Drops null mappings and sorts the result in ordinal order. Duplicate mapped facts can remain. With no callback returns an empty list. Null facts throw `ArgumentNullException`. |

`static Story Load(GameData data, string fileName, StorySettings settings)` reads the listed scenes with the usual direction format. `static Story Load<TDirection>(GameData data, string fileName, StorySettings settings, DataFormat<SceneFile<TDirection>> format)` reads them with a supplied format. `TDirection` derives from `StageDirection`. Both return a validated story. Supply at least one look for text checks. Null required arguments throw `ArgumentNullException`. Missing looks throw `ArgumentException`. Bad story or scene data can throw `ShvlchckException`, including code `SHV15001` for story checks. Data and font failures can propagate.

*Not compiled.*

```csharp
Story story = Story.Load(data, "story.json", settings);
StoryProgress progress = StoryProgress.Begin(story);
```

## StoryScene

[Source](../../src/Shvlchck.Scenes/Telling/StoryScene.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Get it from `Story.Scenes` or call `static StoryScene Create<TDirection>(string name, SceneFile<TDirection> file, IReadOnlyDictionary<string, SceneCastMember> cast)` with the scene identifier, contents and cast. `TDirection : StageDirection`. It converts the scene into a conversation, using cast display names, and keeps the richer story lines separately. Null inputs throw `ArgumentNullException`. A blank name throws `ArgumentException`. Use validated scene data.

| Member | Meaning |
| --- | --- |
| `string Name { get; }` | Scene identifier used to refer to this scene. |
| `string Title { get; }` | Display title. |
| `ConversationFile Conversation { get; }` | Conversation layer of this scene. |
| `IReadOnlyList<SceneWay>? Next { get; }` | Candidate transitions to the next scene, or null. |
| `string? Ending { get; }` | Ending identifier if this scene ends the story. |
| `IReadOnlyList<StoryLine> GetLines(string part)` | Story lines for a part. Null throws `ArgumentNullException`. Unknown part throws `ArgumentException`. |

## StoryLine

[Source](../../src/Shvlchck.Scenes/Telling/StoryScene.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Get one from `StoryProgress.Line` or `StoryScene.GetLines`. The constructor `StoryLine(string? Who, string Says)` fills the init-only cast identifier and text, which can be deconstructed in that order. Null `Who` is narration. Its optional `string? Voice { get; init; }` overrides the speaker’s voice, `string? Feeling { get; init; }` names an expression, and `IReadOnlyList<StageDirection> Directions { get; init; }` lists actions to perform before the line. The first two default to null and the list to empty.

## StoryProgress

[Source](../../src/Shvlchck.Scenes/Telling/StoryProgress.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Use `Begin` or `Continue` to obtain progress. A `SceneReader` can advance it and can replace the progress object when going back.

| Member | Meaning |
| --- | --- |
| `StoryScene Scene { get; }` | Current scene, or the last one after the end. |
| `Conversation Conversation { get; }` | Conversation currently being advanced. |
| `IReadOnlySet<string> Facts { get; }` | Current facts including those implied by rules. |
| `Stage StageBefore { get; }` | Stage before the current line’s directions. |
| `Stage Stage { get; }` | Stage after those directions. |
| `string? Ending { get; }` | Ending name, or null while the story is active. |
| `bool CanGoBack { get; }` | Whether the route has a previous choice. |
| `StoryLine? Line { get; }` | Current line, or null when the conversation has ended. |
| `StoryPosition Position { get; }` | Current route and zero-based line for saving. After the end it identifies the last line. |
| `static StoryProgress Begin(Story story, IReadOnlyList<string>? startingFacts = null)` | Starts the first scene. Pass the actual starting facts or omit them for none. The story settings list the names allowed at startup for validation. Null story throws `ArgumentNullException`. |
| `static StoryProgress Continue(Story story, StoryPosition position)` | Replays a saved route and returns restored progress. It drops missing parts and clamps the line to what still exists. If no part survives, it begins the story. Null arguments throw `ArgumentNullException`. |
| `StoryProgress GoBack()` | Returns progress at the last choice so the player can choose again. Returns this instance when there is no previous choice. |
| `bool Follow()` | Updates progress after the conversation moves. Returns true for a new line, scene or ending, and false when there was no change. |
| `IReadOnlyList<SaidLine> ListSaid()` | Returns spoken lines and chosen answers so far. Includes the current line once its words start. |

*Not compiled.*

```csharp
StoryPosition position = progress.Position;
StoryProgress restored = StoryProgress.Continue(story, position);
```

## SceneReader

[Source](../../src/Shvlchck.Scenes/Reading/SceneReader.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Construct `SceneReader(StoryProgress progress, SceneReaderSettings settings, bool isNew)`. Use true to run directions at the first line of a new story. Use false when restoring to resume any pending directions or start the saved line’s words. Null arguments throw `ArgumentNullException`. An ended story throws `ArgumentException`. A nonpositive step rate throws `ArgumentOutOfRangeException`.

| Member | Meaning |
| --- | --- |
| `StoryProgress Progress { get; }` | Current progress. Read it again after going back. |
| `ConversationBox Box { get; }` | Current box. It may be replaced when the conversation or style changes. |
| `Stage Stage { get; }` | Stage as of the directions already performed. |
| `ISceneTask? Task { get; }` | Task the game should draw and wait for, or null. |
| `bool IsBoxVisible { get; }` | Whether to draw the words and choices. |
| `string? Speaker { get; }` | Current cast identifier, or null while the box is hidden or there is no speaker. |
| `bool IsReadingBySelf { get; }`, `bool IsSkipping { get; }` | Whether automatic reading or skipping is active. |
| `bool CanSkip { get; }`, `bool WasLineRead { get; }` | Whether skipping can start now and whether the current line had been read before this visit. |
| `bool HasNewLine { get; }` | Whether a new line began. The next step resets the flag before processing. |
| `bool IsTimeToSave { get; }` | Save signal when a line or its words begin or a task completes. The next step resets the flag before processing. |
| `bool HasJumped { get; }` | A new reader or a jump to another point in the story. Use it to reset display positions. |
| `void Step(in SceneInput input)` | Processes one game step, including a command, task, direction or text input. Rules, directions and speaker callbacks can propagate exceptions. |
| `void Restyle(SceneReaderSettings newSettings)` | Rebuilds the box with new settings and finishes the visible line when possible. Null settings or a nonpositive step rate throw `ArgumentNullException` or `ArgumentOutOfRangeException`, respectively. |
| `void FinishLine()` | Reveals the whole line and stops speech when the reader is showing a line. During directions or after the ending it does nothing. |

*Not compiled.*

```csharp
SceneReader reader = new(progress, settings, isNew: true);
reader.Step(new SceneInput(words));
if (reader.IsTimeToSave)
{
    book.Save(0, reader.Progress.Position, reader.Progress.Scene.Title);
}
```

## SceneInput

[Source](../../src/Shvlchck.Scenes/Reading/SceneInput.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Construct `SceneInput(ConversationInput Words, SceneCommand? Command = null)` with input for the words and choices and an optional command. Both are init-only properties and can be deconstructed in that order. Leave out clicks handled by the game. `bool IsGoOnDown { get; init; }` and `bool IsClickDown { get; init; }` report held buttons for tasks and default to false.

## SceneCommand

[Source](../../src/Shvlchck.Scenes/Reading/SceneInput.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Send a command in `SceneInput`.

| Value | Meaning |
| --- | --- |
| `GoBack = 0` | Reopens the previous choice if available. |
| `ShowSaid = 1` | Signals the game to open the history page. Handle it in the game and pause reader stepping while the page is open. |
| `Skip = 2` | Toggles skipping previously read lines when permitted. |
| `ReadBySelf = 3` | Toggles automatic reading. |

## Stage

[Source](../../src/Shvlchck.Scenes/Telling/Stage.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Start from `Stage.Empty` or read a stage from the progress or reader. Changes return a stage value to keep for the next step.

| Member | Meaning |
| --- | --- |
| `static Stage Empty { get; }` | Stage with no named place or people. |
| `string? Place { get; }` | Current place identifier, or null. |
| `ImmutableArray<StagePerson> People { get; }` | People currently on stage, in stage order. |
| `bool Has(string name)` | Whether that cast member is on stage. |
| `bool TryFind(string name, out StagePerson person)` | Looks up a cast member. Returns false and a default value if absent. |
| `string? FindLook(string name)`, `string? FindFeeling(string name)` | Current look target or expression from a direction, or null. Null keys can throw `ArgumentNullException`. |
| `bool HasMark(string name, string mark)` | Whether the member carries the named mark. |
| `Stage Mark(string name, string mark)` | Returns a stage with the mark set. A null or blank name or mark throws `ArgumentNullException` or `ArgumentException`, respectively. |
| `Stage Unmark(string name, string mark)` | Returns a stage with the mark removed. |
| `Stage After(StageDirection direction, IReadOnlyDictionary<string, SceneCastMember> cast)` | Applies the direction and returns the resulting stage. Uses cast positions for entrances. Null arguments throw `ArgumentNullException`. |
| `string Describe()` | Returns stable diagnostic text for the place, people and marks. |

*Not compiled.*

```csharp
Stage stage = Stage.Empty.After(new StageDirection { Enter = "smith", At = StageSpot.Left }, cast);
bool isPresent = stage.Has("smith");
```

## StagePerson

[Source](../../src/Shvlchck.Scenes/Telling/Stage.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Get a person from `Stage.People`. `StagePerson(string Name, StageSpot? Spot)` stores the cast identifier and optional position as init-only properties. `Deconstruct` outputs them in constructor order. Null spot leaves placement to the game.

## ILineSpeaker

[Source](../../src/Shvlchck.Scenes/Reading/ILineSpeaker.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Implement it and pass it through `SceneReaderSettings.Speaker`. A game can wrap a speech player.

| Member | Meaning |
| --- | --- |
| `bool IsSpeaking { get; }` | Whether the current line is still speaking. |
| `int CharactersBegun { get; }` | Count of UTF-16 code units whose words have begun. Supply at least the whole length when done. |
| `bool Say(StoryLine line, string? place)` | Starts a line, with optional place for its echo or other style. Returns true if speech starts. False leaves text to the box timing. |
| `void Stop()` | Stops the current line, normally with a fade. |

## IDirectionHandler

[Source](../../src/Shvlchck.Scenes/Reading/IDirectionHandler.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Implement it and pass it through `SceneReaderSettings.Directions`. The story can reconstruct stage state when replaying without these live effects.

| Method | Meaning |
| --- | --- |
| `void Handle(StageDirection direction, Stage stage)` | Runs a live effect for the direction with the stage after it. |
| `ISceneTask? CreateTask(StageDirection direction, Stage stage)` | Returns a task to complete before applying the direction, using the stage before it. The default returns null. |

## ISceneTask

[Source](../../src/Shvlchck.Scenes/Reading/IDirectionHandler.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Implement this for a task returned by a direction handler. Draw it while `SceneReader.Task` points to it. `bool Step(in SceneInput input, bool isReadingBySelf)` uses one step of input and returns true when complete. If automatic reading is active, the task should be able to finish by itself.

## SceneReaderSettings

[Source](../../src/Shvlchck.Scenes/Reading/SceneReaderSettings.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Initialize it for the reader. Required fields have no defaults. Optional references default to null.

| Init-only property | Meaning |
| --- | --- |
| `required ConversationStyle Box` | How the box with the words looks. It has to be one of those with which the story was loaded, so that every text fits. |
| `required Font Font` | The font of the box. One without a graphics card is enough, because the reader only measures with it. |
| `required SelfReadingSettings SelfReading` | How long a line stays when the story goes on by itself. |
| `required int StepsPerSecond` | How often `SceneReader.Step` is called in a second, as in the `game.json` of the game. |
| `float SecondsPerSkippedLine` | How long each line shows while lines are skipped that were read before, in seconds. Defaults to `0.1f`. |
| `ReadLines? ReadLines` | Which lines the player has read, or null in a game without skipping. |
| `ILineSpeaker? Speaker` | What says the lines aloud, or null in a game without voices. |
| `IDirectionHandler? Directions` | What plays the sounds of directions and does those of the game, or null for silent ones. |

## SelfReadingSettings

[Source](../../src/Shvlchck.Scenes/Reading/SceneReaderSettings.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Initialize it for the reader. Required fields have no defaults. Optional references default to null.

| Init-only property | Meaning |
| --- | --- |
| `required float SecondsAfterLine` | The pause after every line, in seconds. It begins when the voice is silent. Range 0 to 60. |
| `required float SecondsPerSilentLetter` | The pause for each letter of a text that nobody speaks, in seconds, because it appears faster than it can be read. Range 0 to 5. |

## SceneCastMember

[Source](../../src/Shvlchck.Scenes/Telling/SceneCastMember.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Construct `SceneCastMember(string Name, StageSpot? Stands = null, Color? NameColor = null)` for an entry in `StorySettings.Cast`. The key in the cast is the identifier. `Name` is the display name. `Stands` is a fallback spot for entrance, and `NameColor` can override the default text color. The three values are init-only and can be deconstructed in that order.

***

❰ [Back to the API reference](README.md)
