❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Records</h1>

</div>

Keeps the best scores and times for a player. Results can be grouped by course or level. It uses [Shvlchck.Core](Shvlchck.Core.md).

| Type | What it does |
| --- | --- |
| [GameRecords](#gamerecords) | The best results of a player, such as high scores and best times. |
| [GameResult](#gameresult) | A result in a list, such as the points of a game or the time of a race. |

## GameRecords

[Source](../../src/Shvlchck.Records/GameRecords.cs) · [AI guide](../man/AI-Guide.md#a-list-of-the-best-results)

`sealed class GameRecords`

The best results of a player, such as high scores and best times. They are still there after a restart. `records.json` in the game's data says which lists there are. Offer each result with `Offer`, which says which place it has. The results are kept in the player's `results.json`. A damaged file or a full disk never stops the game: ask `SafePlayerFiles.Problem`. A file that cannot be read is kept under another name when the next result is saved. Lists that the game does not have any more stay in the file. The format is `schemas/records.schema.json`.

Load it with `GameRecords.Load`.

| Member | What it does |
| --- | --- |
| `const string ResultsFileName = "results.json"` | The name of the player's file with the results. |
| `bool HasFile { get; }` | Gets whether the player had a file with results that could be read. When there is none, a game that kept its results in another file before can bring them with `AddOlder`. |
| `static GameRecords Load(GameData data, string fileName, SafePlayerFiles files, IReadOnlyList<string>? names = null)` | Reads which lists the game has, and the results of the player. `data` — The game's data. `fileName` — The file with the lists, such as `records.json`. `files` — The player's files. `names` — The lists that the game uses in its code, so that a missing one is found now. Null checks none. `ShvlchckException` — Thrown when the file with the lists is missing or has a mistake. The message lists the mistakes with their lines and columns. A mistake in the player's file throws nothing. **Returns** The lists. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `files` is null. |
| `IReadOnlyList<GameResult> GetResults(string list, string? part = null)` | Gives the results of a list, with the best one first. `list` — The name of the list in the file. `part` — The part of the list, such as a course, or null for a list without parts. `ArgumentException` — Thrown when there is no such list. The message lists those that there are. **Returns** The results. There are none when nothing was offered yet. |
| `int GetCount(string list)` | Gives how many results a list keeps, for example to show empty lines too. `list` — The name of the list in the file. `ArgumentException` — Thrown when there is no such list. The message lists those that there are. **Returns** The number from the file. |
| `double? GetBest(string list, string? part = null)` | Gives the best value of a list. `list` — The name of the list in the file. `part` — The part of the list, such as a course, or null for a list without parts. `ArgumentException` — Thrown when there is no such list. The message lists those that there are. **Returns** The value, or null when there is no result yet. A time is in seconds. |
| `int? Offer(string list, double value, string? part = null, IReadOnlyDictionary<string, double>? details = null)` | Offers a result, and saves it when it is good enough for the list. `list` — The name of the list in the file. `value` — The result. Give a time in seconds. `part` — The part of the list, such as a course, or null for a list without parts. Any name can be used. `details` — Numbers that belong to the result, such as the level that was reached, or null. `ArgumentException` — Thrown when there is no such list. The message lists those that there are. `ArgumentOutOfRangeException` — Thrown when the result, or a number that belongs to it, is not a number. **Returns** Its place in the list, or null when it was not good enough. 0 is the best, so it is a new best then. Of two equal results, the first one stays ahead. |
| `void AddOlder(string list, IEnumerable<GameResult> results, string? part = null)` | Adds results from before the game used these lists. Nothing is saved yet: that happens with the next result that is good enough. Leave the old file where it is, and call this only while `HasFile` is false. `list` — The name of the list in the file. `results` — The older results, in any order. Of equal ones, the first stays ahead. `part` — The part of the list, such as a course, or null for a list without parts. `ArgumentException` — Thrown when there is no such list. The message lists those that there are. `ArgumentNullException` if `results` is null. |
| `string Format(string list, double value)` | Writes a value of a list the way players read it: a time as 1:05.23, and a number as 1250 or 12.5. `list` — The name of the list in the file. `value` — The value. `ArgumentException` — Thrown when there is no such list. The message lists those that there are. **Returns** The text. A time is never rounded up, so nobody seems to be slower than the clock said. |
| `void ReportState(GameState state)` | Writes down the best result of each list, for the state report of the game. `state` — The group to write into, such as `state.AddGroup("records")`. `ArgumentNullException` if `state` is null. |

Given `GameRecords records, string list, double score`.

```csharp
records.Offer(list, score);
double? best = records.GetBest(list);
```

## GameResult

[Source](../../src/Shvlchck.Records/GameResult.cs) · [AI guide](../man/AI-Guide.md#a-list-of-the-best-results)

`sealed record GameResult`

A result in a list, such as the points of a game or the time of a race.

Create it with `new GameResult { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required double Value { get; init; }` | Gets the result itself. A time is in seconds. |
| `IReadOnlyDictionary<string, double>? Details { get; init; }` | Gets numbers that belong to it, by names of your own, such as the level that was reached. Null means none. They do not change the place. |
| `double? GetDetail(string name)` | Gives one of the numbers that belong to it. `name` — Its name, such as "level". **Returns** The number, or null when this result does not have it. |

***

❰ [Back to the API reference](README.md)
