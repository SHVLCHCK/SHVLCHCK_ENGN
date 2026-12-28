❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.SavedGames</h1>

</div>

This library keeps facts, whole numbers and changed tiles in memory, and saves them with the player’s location. It reads and writes named slots in the player’s files. Its only direct library dependency is [Shvlchck.Core](../../src/Shvlchck.Core/).

| Type | What it does |
| --- | --- |
| [GameMemory](#gamememory) | Tracks facts, numbers and changed tiles while a game runs. |
| [SaveSlots](#saveslots) | Loads slots and writes new saves. |
| [SavedGame](#savedgame) | Holds the player’s location and a snapshot of game memory. |
| [SavedPlace](#savedplace) | Supplies the location to record in a save. |
| [SavedTile](#savedtile) | Holds the coordinates of one changed tile. |
| [SlotState](#slotstate) | Tells whether a slot is empty, used or unreadable. |

## GameMemory

[Source](../../src/Shvlchck.SavedGames/GameMemory.cs) · [AI guide](../man/AI-Guide.md#save-the-game)

Create an empty memory with `GameMemory()`, or restore facts, numbers and tiles with `GameMemory(SavedGame saved)`. Null `saved` throws `ArgumentNullException`. The saved location is available separately on the `SavedGame`.

| Member | Meaning |
| --- | --- |
| `IReadOnlyCollection<string> Facts { get; }` | Live read-only view of the names that are set, in ordinal order. Ordinal order compares character values. |
| `void AddFact(string name)` | Sets a fact by name. Adding an existing fact leaves it set. |
| `bool HasFact(string name)` | Returns whether that fact is set. |
| `void SetNumber(string name, int number)` | Stores a whole number, replacing any value under that name. |
| `int? GetNumber(string name)` | Returns the value, or `null` if the name has no value. |
| `void SetTiles(string area, string change, IEnumerable<(int Column, int Row)> changedTiles)` | Replaces the set of changed tiles for an area file and change name. Repeated coordinates are stored once. An empty sequence clears that set. |
| `IReadOnlySet<(int Column, int Row)> GetTiles(string area, string change)` | Returns a separate set of coordinates, or an empty set when none are stored. |

Names are case-sensitive. Tile columns and rows count from 0 at the lower left. `SetTiles` accepts any integer coordinates in memory. Saved tile coordinates must meet the file range below. Each method rejects null arguments with `ArgumentNullException`.

```csharp
GameMemory memory = new();
memory.AddFact("met-the-baker");
memory.SetNumber("hitsLeft", 3);
```

## SaveSlots

[Source](../../src/Shvlchck.SavedGames/SaveSlots.cs) · [AI guide](../man/AI-Guide.md#save-the-game)

Create `SaveSlots(PlayerFiles files, int count, TextWriter? warnings = null)` with the game’s player files and at least one slot. Construction reads all slots. Warnings go to the supplied writer or standard error by default. A null `files` throws `ArgumentNullException`. A count below 1 throws `ArgumentOutOfRangeException`.

| Member | Meaning |
| --- | --- |
| `int Count { get; }` | Number of slots. |
| `int? Newest { get; }` | Index of the slot with the highest save number, or `null` if none holds a readable or in-memory save. Ties pick the lower index. |
| `int? FirstEmpty { get; }` | First empty slot index, or `null` if all are used or unreadable. |
| `PlayerFileProblem Problem { get; }` | `NotSaved` if any slot’s last write failed, otherwise `Unreadable` if any slot is unreadable, otherwise `None`. |
| `SlotState GetState(int slot)` | Returns the slot’s current state. |
| `SavedGame? GetGame(int slot)` | Returns the slot’s save, or `null` if it has no readable or in-memory save. |
| `SavedGame Save(int slot, GameMemory memory, SavedPlace place)` | Replaces the slot with a snapshot of the memory and location. The save number is one above the current highest, or 1 for the first save. Returns the new snapshot. A failed write still leaves the new save in memory. |

Slot indices range from 0 to `Count - 1`. Index 0 uses `saves/slot-1.json`. The three methods that take a slot reject out-of-range indices with `ArgumentOutOfRangeException`. `Save` rejects null memory with `ArgumentNullException`. Check `Problem` for a failed write. When writing a replacement, the player-file handler moves an invalid old file to a name ending in `.unreadable`, with a number added if necessary.

```csharp
SaveSlots slots = new(files, count: 1);
SavedGame saved = slots.Save(0, memory, place);
```

## SavedGame

[Source](../../src/Shvlchck.SavedGames/SavedGame.cs) · [AI guide](../man/AI-Guide.md#save-the-game)

Get a snapshot from `SaveSlots.Save` or `GetGame`. A game can also initialize one with `new SavedGame()`. All properties below are required and have no defaults. Ranges are for the saved-file format. An object initializer stores the supplied values.

| Property | Meaning |
| --- | --- |
| `int Number { get; init; }` | Save sequence number from 1 to 1,000,000,000. |
| `string Title { get; init; }` | Place name shown to the player. |
| `string AreaPath { get; init; }` | File of the area. |
| `float X { get; init; }` | Position in tiles from the left edge, from −100,000 to 100,000. |
| `float Y { get; init; }` | Position in tiles from the lower edge, from −100,000 to 100,000. |
| `string Direction { get; init; }` | The game’s name for the facing direction. |
| `IReadOnlyDictionary<string, int> Numbers { get; init; }` | Stored numbers by name. |
| `IReadOnlyList<string> Facts { get; init; }` | Set facts by name. |
| `IReadOnlyDictionary<string, IReadOnlyDictionary<string, IReadOnlyList<SavedTile>>> Tiles { get; init; }` | Changed tiles by area file and then by change name. |

```csharp
SavedGame? saved = slots.GetGame(0);
GameMemory memory = saved is null ? new GameMemory() : new GameMemory(saved);
```

## SavedPlace

[Source](../../src/Shvlchck.SavedGames/SavedPlace.cs) · [AI guide](../man/AI-Guide.md#save-the-game)

Create a location to pass to `SaveSlots.Save`. The constructor is `SavedPlace(string Title, string AreaPath, float X, float Y, string Direction)`. Each parameter becomes an init-only property of the same name. `Title` is the display name. `AreaPath` is the area file. `X` and `Y` are in tiles from the left and lower edges. `Direction` is a game-defined name. The constructor accepts the values without checking them. Use the file ranges in [SavedGame](#savedgame). The generated `Deconstruct` outputs the five values in constructor order.

```csharp
SavedPlace place = new("Forest", "areas/forest.json", 3.5f, 2f, "south");
```

## SavedTile

[Source](../../src/Shvlchck.SavedGames/SavedTile.cs) · [AI guide](../man/AI-Guide.md#save-the-game)

A tile coordinate in the saved record. `GameMemory` builds these when saving. To make one directly, initialize both required properties on `new SavedTile()`. The saved file accepts 0 to 100,000 for either coordinate.

| Property | Meaning |
| --- | --- |
| `int Column { get; init; }` | Column from 0 at the left edge. |
| `int Row { get; init; }` | Row from 0 at the lower edge. |

## SlotState

[Source](../../src/Shvlchck.SavedGames/SlotState.cs) · [AI guide](../man/AI-Guide.md#save-the-game)

Read this enum with `SaveSlots.GetState`.

| Value | Meaning |
| --- | --- |
| `Empty = 0` | The slot has no file. |
| `Used = 1` | The slot has a save on disk or in memory. |
| `Unreadable = 2` | There is a file that could not be loaded, such as an incompatible or damaged save. |

***

❰ [Back to the API reference](README.md)
