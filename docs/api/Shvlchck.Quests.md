❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Quests</h1>

</div>

Follows quests and their steps through saved facts. The log reports changes when the game checks those facts. It uses [Shvlchck.Core](Shvlchck.Core.md), [Shvlchck.SavedGames](Shvlchck.SavedGames.md).

| Type | What it does |
| --- | --- |
| [QuestStepEntry](#queststepentry) | One step of a quest. |
| [QuestEntry](#questentry) | One quest: what begins it, its steps, and what it says at the end. |
| [QuestLog](#questlog) | Follows the quests of a game through the facts of a `GameMemory`. |
| [QuestStatus](#queststatus) | How far a quest is. |
| [QuestState](#queststate) | A quest as it is now. |
| [QuestEventKind](#questeventkind) | What happened to a quest. |
| [QuestEvent](#questevent) | Something new about a quest, so that a game can show a line, or play a sound or a tune. |
| [QuestsFile](#questsfile) | The quests of a game, from `quests.json`. |

## QuestStepEntry

[Source](../../src/Shvlchck.Quests/QuestEntries.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`sealed record QuestStepEntry`

One step of a quest.

Create it with `new QuestStepEntry { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `IReadOnlyList<string>? DoneWith { get; init; }` | Gets the facts that all have to be set for the step to be done, or null when `DoneWithOneOf` is given. |
| `IReadOnlyList<string>? DoneWithOneOf { get; init; }` | Gets the facts of which one is enough, or null when `DoneWith` is given. |
| `required string Says { get; init; }` | Gets the sentence that says what to do now. |

## QuestEntry

[Source](../../src/Shvlchck.Quests/QuestEntries.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`sealed record QuestEntry`

One quest: what begins it, its steps, and what it says at the end.

Create it with `new QuestEntry { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Id { get; init; }` | Gets the name that the game and saved games use, such as `the-feast`. |
| `required string Name { get; init; }` | Gets the name that the player sees. |
| `IReadOnlyList<string>? BeginsWith { get; init; }` | Gets the facts that begin it, or null when it is open from the start. |
| `required IReadOnlyList<QuestStepEntry> Steps { get; init; }` | Gets the steps, in the order in which a player is meant to do them. |
| `IReadOnlyList<string>? FailsWith { get; init; }` | Gets the facts of which any one makes the quest fail, or null when it cannot fail. |
| `string? Failed { get; init; }` | Gets the sentence for a quest that failed, or null. |
| `required string Finished { get; init; }` | Gets the sentence for a finished quest. |

## QuestLog

[Source](../../src/Shvlchck.Quests/QuestLog.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`sealed class QuestLog`

Follows the quests of a game through the facts of a `GameMemory`. It keeps nothing of its own beside them, so a loaded saved game is where it was, and a game that gets new quests can load old saved games. A step can be done before it was reached, because players do things in another order. Then it is left out, and the first step that is not done is the current one.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `QuestLog(QuestsFile rules, GameMemory memory)` | Looks at where the quests are in a memory. What happened before is not told again. `rules` — The quests. `memory` — What the game remembers. `ArgumentNullException` if `rules` is null. `ArgumentNullException` if `memory` is null. |
| `IReadOnlyList<QuestState> Quests { get; }` | Gets all quests, in the order of the file. |
| `IReadOnlyList<QuestEvent> Step()` | Looks at the facts that were set since the last time, and says what is new. Call it in every step: without new facts it does nothing and makes no garbage. **Returns** What happened, in the order of the quests. A step that was done sets the fact that finishes or fails its quest. |
| `void ReportState(GameState state)` | Writes every quest into a report on the game, with how far it is and what it says. `state` — The report. `ArgumentNullException` if `state` is null. |

Given `QuestsFile rules, GameMemory memory`.

```csharp
var log = new QuestLog(rules, memory);
var changes = log.Step();
```

## QuestStatus

[Source](../../src/Shvlchck.Quests/QuestState.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`enum QuestStatus`

How far a quest is.

Use `QuestStatus.NotBegun` or another value below.

| Value | What it does |
| --- | --- |
| `NotBegun = 0` | Nobody has begun it, so the player does not know of it. |
| `Open = 1` | It is being followed. |
| `Finished = 2` | All steps are done. It stays finished. |
| `Failed = 3` | It can no longer be finished. It stays failed. |

## QuestState

[Source](../../src/Shvlchck.Quests/QuestState.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`sealed record QuestState(string Id, string Name, QuestStatus Status, string Says)`

A quest as it is now. `Id` — Its name in the file. `Name` — The name that the player sees. `Status` — How far it is. `Says` — The sentence of the current step, of the end or of the failure, and nothing for a quest that has not begun.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## QuestEventKind

[Source](../../src/Shvlchck.Quests/QuestState.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`enum QuestEventKind`

What happened to a quest.

Use `QuestEventKind.Began` or another value below.

| Value | What it does |
| --- | --- |
| `Began = 0` | It began, and `QuestState.Says` says what to do. |
| `NewStep = 1` | A step was done, and there is a new one. |
| `Finished = 2` | It is finished. |
| `Failed = 3` | It failed. |

## QuestEvent

[Source](../../src/Shvlchck.Quests/QuestState.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`sealed record QuestEvent(QuestEventKind Kind, QuestState Quest)`

Something new about a quest, so that a game can show a line, or play a sound or a tune. `Kind` — What happened. `Quest` — The quest as it is now.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## QuestsFile

[Source](../../src/Shvlchck.Quests/QuestsFile.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`sealed class QuestsFile`

The quests of a game, from `quests.json`. A quest is a list of steps, each with the facts that finish it. Load it once, and let `QuestLog` follow it. The format is `schemas/quests.schema.json`.

Load it with `QuestsFile.Load`.

| Member | What it does |
| --- | --- |
| `string FileName { get; }` | Gets the name of the file, for messages. |
| `IReadOnlyList<QuestEntry> Quests { get; }` | Gets the quests, in the order of the file. |
| `static string GetFinishedFact(string quest)` | Gives the fact that is set when a quest is finished, which is `finished-` and its name. `quest` — The name of the quest. **Returns** The fact. |
| `static string GetFailedFact(string quest)` | Gives the fact that is set when a quest failed, which is `failed-` and its name. `quest` — The name of the quest. **Returns** The fact. |
| `static QuestsFile Load(GameData data, string fileName)` | Reads the file and finds the mistakes that no schema can find. `data` — The game's data. `fileName` — The file, such as `quests.json`. `ShvlchckException` — Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns. **Returns** The quests. `ArgumentNullException` if `data` is null. |
| `IReadOnlyList<FactRule> ListFactRules()` | Gives how the steps of the quests set facts, so that a check of what a player can reach knows it: `finished-` and the name of each quest once its steps can be done, and `failed-` and its name for each way to fail. **Returns** The ways. |
| `IReadOnlyList<string> FindMistakes(IReadOnlySet<string> facts, Func<string, string?>? findSentenceMistake = null)` | Finds what keeps a quest from working: it never begins, a step can never be done, it can never fail although the file says how, or a sentence does not fit where it is shown. `facts` — Every fact that a player can reach, such as `Facts` of the check of the chests and doors. `findSentenceMistake` — Says what is wrong with a sentence where the game shows it, or null when it fits, such as `QuestsMenu.FindMistake`. Without it, no sentence is looked at. **Returns** The mistakes, each with its file, line and column. `ArgumentNullException` if `facts` is null. |
| `void ThrowIfWrong(IReadOnlySet<string> facts, Func<string, string?>? findSentenceMistake = null)` | Stops with a message when `FindMistakes` finds something, such as when a game loads. `facts` — Every fact that a player can reach. `findSentenceMistake` — Says what is wrong with a sentence, or null. `ShvlchckException` — Thrown when there are mistakes. The message lists them. |

Given `GameData data, IReadOnlySet<string> facts`.

```csharp
var quests = QuestsFile.Load(data, "quests.json");
quests.ThrowIfWrong(facts);
```

***

❰ [Back to the API reference](README.md)
