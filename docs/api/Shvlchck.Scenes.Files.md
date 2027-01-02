❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Scenes files</h1>

</div>

These types describe the files and validation settings for [Shvlchck.Scenes](Shvlchck.Scenes.md). The file records can be initialized in code or read using their data formats. Required properties have no defaults. Optional properties default to null unless otherwise noted.

| Type | What it does |
| --- | --- |
| [SceneFile](#scenefile) | Defines a scene’s parts, start and end. |
| [SceneWay](#sceneway) | Names a possible next scene and the facts it requires. |
| [ScenePart](#scenepart) | Defines lines, facts and what happens after the part. |
| [SceneLine](#sceneline) | Defines one line with its speaker and optional directions. |
| [StageDirection](#stagedirection) | Defines what happens before a line. |
| [StorySettings](#storysettings) | Supplies cast, styles and rules for loading a story. |
| [StageSpot](#stagespot) | Names the possible horizontal stage spots. |
| [StageAction](#stageaction) | Carries a direction field name and its value. |
| [SceneFormat](#sceneformat) | Supplies the validation shape for scene files. |
| [StoryFile](#storyfile) | Lists the scene files for one story. |
| [StoryRule](#storyrule) | Derives one fact from other facts. |
| [SceneLook](#scenelook) | Supplies a style variant to check during story loading. |

## SceneFile

[Source](../../src/Shvlchck.Scenes/Files/SceneFile.cs) · [AI guide](../man/AI-Guide.md#a-scene)

Read the scene with `SceneFormat.Usual` or a custom format. `TDirection : StageDirection`. Supply either next scenes or an ending. Use the first eligible beginning, with an unconditional beginning last.

| Init-only property | Meaning |
| --- | --- |
| `required string Title` | The name of the scene, for the saved game. |
| `required IReadOnlyList<ConversationWay> Beginnings` |  Gets where the scene can begin. The first one whose facts are right counts. The last one has no 'needs' and no 'unless'.  |
| `required IReadOnlyDictionary<string, ScenePart<TDirection>> Parts` |  Gets the parts of the scene, by names of your own, such as 'hello'. A name has only lowercase letters, digits and hyphens. 'end' is no part, but the end of the scene.  |
| `IReadOnlyList<SceneWay>? Next` |  Gets the scene that follows. The first one whose facts are right counts. The last one has no 'needs' and no 'unless'. A scene has either this or 'ending'.  |
| `string? Ending` | The name of the ending, when the story is over after this scene. A scene has either this or 'next'. |

## SceneWay

[Source](../../src/Shvlchck.Scenes/Files/SceneFile.cs) · [AI guide](../man/AI-Guide.md#a-scene)

Read it from `SceneFile<TDirection>.Next` or initialize it. A route can be followed when every needed fact is set and none of the blocking facts are set.

| Init-only property | Meaning |
| --- | --- |
| `IReadOnlyList<string>? Needs` | The facts that must all be set for this way to be open. |
| `IReadOnlyList<string>? Unless` | The facts that close this way. It is open while none of them is set. |
| `required string Scene` | The file of the scene. It has to be in the file with all scenes too. |

## ScenePart

[Source](../../src/Shvlchck.Scenes/Files/SceneFile.cs) · [AI guide](../man/AI-Guide.md#a-scene)

Read it from the scene’s part dictionary. `TDirection : StageDirection`. A valid part has at least one line and exactly one of choices, a direct destination or conditional ways.

| Init-only property | Meaning |
| --- | --- |
| `IReadOnlyList<string>? Sets` | The facts that are set as soon as this part begins. |
| `required IReadOnlyList<SceneLine<TDirection>> Lines` | What is said, one line after the other. |
| `IReadOnlyList<ConversationChoice>? Choices` |  Gets what the player can choose after the last line: up to three choices. At least one has no 'needs' and no 'unless'. A part has exactly one of 'choices', 'goTo' and 'ways'.  |
| `string? GoTo` |  Gets the name of the part that follows without a choice, or 'end' for the end of the scene. A part has exactly one of 'choices', 'goTo' and 'ways'.  |
| `IReadOnlyList<ConversationWay>? Ways` |  Gets where the scene goes on when facts decide it and not the player. The first one whose facts are right counts. The last one has no 'needs' and no 'unless'. A part has exactly one of 'choices', 'goTo' and 'ways'.  |

## SceneLine

[Source](../../src/Shvlchck.Scenes/Files/SceneFile.cs) · [AI guide](../man/AI-Guide.md#a-scene)

Read it from the part’s lines. `TDirection : StageDirection`. Directions run before text is revealed.

| Init-only property | Meaning |
| --- | --- |
| `IReadOnlyList<TDirection>? Before` | What happens on the stage before the line, one after the other. |
| `string? Who` | Who speaks, by the name in the cast. Without it, nobody speaks and the text only tells something. |
| `string? Voice` | Another voice than the usual one of who speaks, by its name. |
| `string? Feeling` | How it is said, by the name of a feeling. The face shows it too. Without it, the voice is as usual. |
| `required string Says` | The words. They have to fit into the box. |

## StageDirection

[Source](../../src/Shvlchck.Scenes/Files/StageDirection.cs) · [AI guide](../man/AI-Guide.md#a-scene)

Read it from a scene line or build it with an initializer. All properties are optional and default to null. In checked story data, supply one action, plus any accompanying values like a spot for an entrance or a person for a look.

| Init-only property | Meaning |
| --- | --- |
| `string? Enter` | Who comes in, by the name in the cast. |
| `StageSpot? At` | Where somebody who comes in stands. Only with 'enter'. Without it, they stand where the cast says. |
| `string? Leave` | Who goes away. |
| `string? Who` | Who looks at somebody or feels something. Only with 'lookAt' or 'feels', and needed there. |
| `string? LookAt` | At whom they look, until the next line begins. Without a direction, everybody looks at whoever speaks. |
| `string? Feels` |  Gets what their face shows, by the name of the face, until the next line begins and a moment longer. The voice stays as it is. The feeling of a line shows on the face of who speaks without a direction.  |
| `string? ChangePlace` | The place that is seen from now on, by its name. Everybody who is there comes along. |
| `float? Wait` | How long nothing else happens, in seconds. The button ends it. Range 0.05 to 10. |
| `string? PlaySound` | The sound that is heard, by its name. |

A game adds directions of its own, such as opening a jar, in a record that inherits this one. It overrides these protected methods for them, so that skipping, going back, saved games and `StoryExplorer` know them. What the player sees and hears of them is done by an `IDirectionHandler`.

| Method to override | Meaning |
| --- | --- |
| `IReadOnlyList<StageAction> ListActions()` | Everything that can happen in a direction, of which exactly one must be there. Add your own to those of the engine, such as `[.. base.ListActions(), new("open", Open)]`. |
| `IReadOnlyList<StageAction> ListPeople()` | The people that a direction of your own is about, each with a name from the cast or null. Each has to be in the cast, and on the stage when it happens. Empty by default. |
| `Stage Change(Stage stage)` | The stage as it is after your direction, such as with `Stage.Mark`. It must follow only from the direction and the stage, because it is done again after loading and going back. By default, the stage stays as it is. |
| `string? FindMistake(Stage stage)` | Why your direction cannot happen on this stage and how to correct it, or null when it can. Null by default. |

## StorySettings

[Source](../../src/Shvlchck.Scenes/Telling/StorySettings.cs) · [AI guide](../man/AI-Guide.md#a-scene)

Initialize it for `Story.Load` or the in-memory story constructor. The file loader needs at least one entry in Looks. Optional references without initializers default to null.

| Init-only property | Meaning |
| --- | --- |
| `required IReadOnlyDictionary<string, SceneCastMember> Cast` | Everybody who can speak and be on the stage, by the names that the scenes use. |
| `IReadOnlyList<SceneLook> Looks` |  Gets all looks of the words that a player can choose, such as usual and large ones. Every text of the story has to fit into each of them. Loading a story needs at least one.  Defaults to `[]`. |
| `IReadOnlyList<StoryRule> Rules` | The rules for what no scene can say with facts alone. Defaults to `[]`. |
| `IReadOnlyList<string> StartingFacts` |  Gets the facts that a story can begin with because the game says so, such as something that happened in the world around the scenes. See `StoryProgress.Begin`. Without this list, a scene that asks for them would be reported.  Defaults to `[]`. |
| `Func<string, string?>? FindFactForNextStory` |  Gets what a story leaves behind for the next one, or null for nothing. It gets a fact from the end of a story and gives the fact that the next one begins with, or null when this one is forgotten. The names should differ, because the same thing can happen again.  |
| `IReadOnlyCollection<string>? Places` |  Gets the names of all places, or null in a game whose scenes never change the place. With places, every scene has to begin with one.  |
| `IReadOnlyCollection<string>? Sounds` | The names of all sounds for `StageDirection.PlaySound`, or null. |
| `IReadOnlyCollection<string>? Voices` | The names of all voices, or null. |
| `IReadOnlyCollection<string>? Feelings` | The names of all feelings with which a line can be said, or null. |
| `IReadOnlyCollection<string>? Faces` | The names of all feelings that a face can show, for `StageDirection.Feels`, or null. |

## StageSpot

[Source](../../src/Shvlchck.Scenes/Files/StageSpot.cs) · [AI guide](../man/AI-Guide.md#a-scene)

Supply it with a cast entry or an entrance direction. The values are `FarLeft = 0`, `Left = 1`, `Middle = 2`, `Right = 3` and `FarRight = 4`. The game decides the screen coordinate for each.

## StageAction

[Source](../../src/Shvlchck.Scenes/Files/StageDirection.cs) · [AI guide](../man/AI-Guide.md#a-scene)

Use `StageAction(string Name, object? Value)` when describing a direction action. Its init-only properties store the field name in the scene file and the field value. Null value means the direction omits that action. `Deconstruct` outputs name and value.

## SceneFormat

[Source](../../src/Shvlchck.Scenes/Files/SceneFormat.cs) · [AI guide](../man/AI-Guide.md#a-scene)

Use `static DataFormat<SceneFile<StageDirection>> Usual { get; }` to read ordinary scenes or `static DataFormat<SceneFile<TDirection>> Create<TDirection>(JsonTypeInfo<SceneFile<TDirection>> typeInfo)` to build a scene format for a derived direction record. `TDirection : StageDirection`. Pass the JSON type information generated for that record’s scene file. The resulting scene format uses version 1.

`const string NamePattern = "^[a-z0-9]+(-[a-z0-9]+)*$"` is the allowed form for names that use this pattern. `const string NamePatternMeaning` gives its description: lowercase letters and digits, with hyphens between words, such as heard-the-first-jar.

*Not compiled.*

```csharp
SceneFile<StageDirection> scene = data.Read("scenes/start.json", SceneFormat.Usual);
```

## StoryFile

[Source](../../src/Shvlchck.Scenes/Files/StoryFile.cs) · [AI guide](../man/AI-Guide.md#a-scene)

Read it through `static DataFormat<StoryFile> Format { get; }` or initialize a record with `required IReadOnlyList<string> Scenes { get; init; }`. Use relative paths in game data. The loader requires a nonempty list with each file listed once. Its first entry is the story’s initial scene.

## StoryRule

[Source](../../src/Shvlchck.Scenes/Telling/StoryRule.cs) · [AI guide](../man/AI-Guide.md#a-scene)

Create `StoryRule(string Sets, IReadOnlyList<string> Reads, Func<IReadOnlySet<string>, bool> IsFulfilled)` for `StorySettings.Rules`. `Sets` names the resulting fact. `Reads` lists the facts the predicate needs. `IsFulfilled` returns true when the rule should set its fact. Use a deterministic predicate. The constructor values are init-only properties and deconstruct in the same order.

## SceneLook

[Source](../../src/Shvlchck.Scenes/Telling/StorySettings.cs) · [AI guide](../man/AI-Guide.md#a-scene)

Construct `SceneLook(ConversationStyle Box, SaidPageStyle? SaidPage = null, string? Name = null)`. The conversation box style is required. The optional history style checks how lines fit on that page. The optional name identifies the look in diagnostics. The values become init-only properties and deconstruct in constructor order.

***

❰ [Back to the API reference](README.md)
