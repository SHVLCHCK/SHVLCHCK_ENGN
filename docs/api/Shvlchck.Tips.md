❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Tips</h1>

</div>

Shows first-time tips and remembers which ones the player read. The game requests useful tips each step and draws the chosen text. It uses [Shvlchck.Core](Shvlchck.Core.md).

| Type | What it does |
| --- | --- |
| [FirstTimeTips](#firsttimetips) | Tips that each player sees only once, at the moment when they need them. |

## FirstTimeTips

[Source](../../src/Shvlchck.Tips/FirstTimeTips.cs) · [AI guide](../man/AI-Guide.md#tips-for-the-first-time)

`sealed class FirstTimeTips`

Tips that each player sees only once, at the moment when they need them. One shows at a time, and the most important one comes first. In each step, call `Need` for everything that would help now, and then `Step`. The game draws `Text`. What was read is kept in the player's `tips.json`. A damaged file or a full disk never stops the game: ask `SafePlayerFiles.Problem`. The format of the game's file is `schemas/tips.schema.json`.

Load it with `FirstTimeTips.Load`.

| Member | What it does |
| --- | --- |
| `const string PlayerFileName = "tips.json"` | The name of the player's file with what was read. |
| `bool AreOn { get; set; }` | Gets or sets whether the player wants tips. Connect it with a setting of your game. Turned on again, all tips begin anew, so this is also how a player sees them once more. |
| `string? Current { get; }` | Gets the name of the tip that shows now, or null. |
| `string? Text { get; }` | Gets what the player should read now, or null. |
| `static FirstTimeTips Load(GameData data, string fileName, SafePlayerFiles files, int stepsPerSecond, IReadOnlyList<string>? names = null)` | Reads the tips of the game, and what the player has read. `data` — The game's data. `fileName` — The file with the tips, such as `tips.json`. `files` — The player's files. `stepsPerSecond` — How many steps make one second, as in the `game.json` of the game. `names` — The tips that the game uses in its code, so that a missing one is found now. Null checks none. `ShvlchckException` — Thrown when the file with the tips is missing or has a mistake. The message lists the mistakes with their lines and columns. A mistake in the player's file throws nothing. **Returns** The tips. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `files` is null. `ArgumentOutOfRangeException` if `stepsPerSecond` is below 1. |
| `void Need(string name)` | Says that a tip would help in this step. It counts until the next `Step`, so say it again for as long as it is true. A tip that was read does not come again, so the game does not have to ask. `name` — The name of the tip in the file. `ArgumentException` — Thrown when there is no such tip. The message lists those that there are. |
| `void Step()` | Goes on by one step. Do not call it while the game is paused, so that no time passes for a tip that nobody sees. |
| `void Close()` | Closes the tip that shows, because the player has read it. It does not come again, unless the player turns tips off and on with `AreOn`. Without a tip, this does nothing. |
| `void Interrupt()` | Takes the tip away before it was read, such as when the player leaves the place that it is about. It comes again when it is needed the next time. |
| `bool WasRead(string name)` | Says whether the player has read a tip. `name` — The name of the tip in the file. `ArgumentException` — Thrown when there is no such tip. The message lists those that there are. **Returns** True when they closed it, or it was there long enough. |
| `void ReportState(GameState state)` | Writes down what shows and what was read, for the state report of the game. `state` — The group to write into, such as `state.AddGroup("tips")`. `ArgumentNullException` if `state` is null. |

Given `FirstTimeTips tips, string name`.

```csharp
tips.Need(name);
tips.Step();
var text = tips.Text;
```

***

❰ [Back to the API reference](README.md)
