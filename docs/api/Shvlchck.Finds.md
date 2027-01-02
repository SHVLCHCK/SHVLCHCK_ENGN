❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Finds</h1>

</div>

Tracks carried things, keys, doors and chests. Check which places and facts a player can reach before starting the game. It uses [Shvlchck.Core](Shvlchck.Core.md), [Shvlchck.SavedGames](Shvlchck.SavedGames.md), [Shvlchck.TileMaps](Shvlchck.TileMaps.md).

| Type | What it does |
| --- | --- |
| [CarriedThing](#carriedthing) | A thing that is carried. |
| [ThingChange](#thingchange) | A thing that was given or taken. |
| [CarriedThings](#carriedthings) | What somebody carries: a list of names and how many, which is kept in the saved game. |
| [ChestOrDoor](#chestordoor) | A chest or a door on a map. |
| [OpeningOutcome](#openingoutcome) | What happened when something was asked to open. |
| [Opening](#opening) | What happened at a chest or a door. |
| [ChestsAndDoors](#chestsanddoors) | The chests and doors of one map. |
| [FindsCheck](#findscheck) | Walks through a game in thought: it begins with the start of a new game, and opens, talks and goes on until nothing new can be reached. |
| [FindsCheckResult](#findscheckresult) | What `FindsCheck` found. |
| [ThingEntry](#thingentry) | A thing that somebody can carry, such as a key or a honey cake. |
| [LockEntry](#lockentry) | What a chest or a door asks for before it opens. |
| [ChestEntry](#chestentry) | A chest, which holds things, sets facts, or both, and stays open. |
| [DoorEntry](#doorentry) | A door, which is a wall until it is opened. |
| [FindsFile](#findsfile) | The things, chests and doors of a game, from `finds.json`. |
| [MarkInArea](#markinarea) | A tile with a name on one of the maps of a game. |
| [WalkArea](#walkarea) | One map that a player walks on, for `FindsCheck`. |
| [FactSource](#factsource) | One way in which facts come to be set, for `FindsCheck`: a talk with somebody, something that happens in the game, or the steps of a quest. |
| [FindsWorld](#findsworld) | Everything that `FindsCheck` needs to know about a game beside its chests and doors. |
| [ThingWords](#thingwords) | Writes a list of things for the player, such as `2 x Apple, Key`. |

## CarriedThing

[Source](../../src/Shvlchck.Finds/CarriedThings.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`sealed record CarriedThing(string Name, ThingEntry Thing, int Count)`

A thing that is carried. `Name` — Its name in `finds.json`. `Thing` — What the file says about it. `Count` — How many of it there are, at least 1.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## ThingChange

[Source](../../src/Shvlchck.Finds/CarriedThings.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`sealed record ThingChange(string Name, ThingEntry Thing, int Count)`

A thing that was given or taken. `Name` — Its name in `finds.json`. `Thing` — What the file says about it. `Count` — How many came, or how many went, as a number below zero.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## CarriedThings

[Source](../../src/Shvlchck.Finds/CarriedThings.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`sealed class CarriedThings`

What somebody carries: a list of names and how many, which is kept in the saved game. It is no inventory with places to put things in, and it does not know what a thing does. That is a rule of the game. It lives in the `GameMemory` that is handed to it, as the numbers `carries-` and the name of the thing. The first time that a thing comes, the fact `FindsFile.GetFoundFact` is set, so a conversation or a quest can ask for it. It stays set.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `CarriedThings(FindsFile rules, GameMemory memory)` | Gets to what somebody carries in a memory. Nothing changes by this. `rules` — The things of the game. `memory` — What the game remembers. `ArgumentNullException` if `rules` is null. `ArgumentNullException` if `memory` is null. |
| `GameMemory Memory { get; }` | Gets the memory in which it is kept. |
| `FindsFile Rules { get; }` | Gets the things of the game. |
| `int Count(string thing)` | Gives how many of a thing are carried. `thing` — Its name in the file. `ArgumentException` — Thrown when the file has no such thing. The message lists those that there are. **Returns** The number, which is 0 when none is carried. |
| `bool Has(string thing)` | Says whether a thing is carried. `thing` — Its name in the file. `ArgumentException` — Thrown when the file has no such thing. **Returns** Whether at least one is. |
| `int Give(string thing, int count = 1)` | Puts a thing with what is carried. Of a thing that cannot be several, a second one is lost. `thing` — Its name in the file. `count` — How many, at least 1. `ArgumentException` — Thrown when the file has no such thing. **Returns** How many came. `ArgumentOutOfRangeException` if `count` is below 1. |
| `bool Take(string thing, int count = 1)` | Takes a thing away, such as a key that is used up. `thing` — Its name in the file. `count` — How many, at least 1. `ArgumentException` — Thrown when the file has no such thing. **Returns** Whether that many were there. When not, nothing changes. `ArgumentOutOfRangeException` if `count` is below 1. |
| `IReadOnlyList<CarriedThing> List()` | Gives everything that is carried, in the order of the file. **Returns** The things. |
| `IReadOnlyList<ThingChange> FollowFacts()` | Gives and takes what `gifts` and `takes` of the file say, for the facts that were set since the last time. Each one happens once, also after loading a saved game. Call it after a conversation and after a chest was opened, or in every step: it makes no garbage when nothing changes. **Returns** What came and went. A take when nothing of the thing is carried is not in the list, and does not happen later. |

Given `FindsFile rules, GameMemory memory, string key`.

```csharp
var bag = new CarriedThings(rules, memory);
bool hasKey = bag.Has(key);
```

## ChestOrDoor

[Source](../../src/Shvlchck.Finds/ChestOrDoor.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`sealed record ChestOrDoor(string Name, bool IsDoor, LockEntry Lock, IReadOnlyList<TileMark> Tiles)`

A chest or a door on a map. `Name` — Its name in `finds.json`, which is also the mark of its tiles. `IsDoor` — Whether it is a door. `Lock` — What the file says about what it asks for. It is a `ChestEntry` or a `DoorEntry`. `Tiles` — The tiles that have the mark, in reading order. A chest has one.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## OpeningOutcome

[Source](../../src/Shvlchck.Finds/ChestOrDoor.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`enum OpeningOutcome`

What happened when something was asked to open.

Use `OpeningOutcome.Opened` or another value below.

| Value | What it does |
| --- | --- |
| `Opened = 0` | It is open now, and a chest gave what it held. |
| `Locked = 1` | It stays shut, because a thing or a fact is missing. |
| `AlreadyOpen = 2` | It was open before, so a chest is empty. |

## Opening

[Source](../../src/Shvlchck.Finds/ChestOrDoor.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`sealed record Opening(ChestOrDoor Opened, OpeningOutcome Outcome, IReadOnlyList<ThingChange> Things, string? MissingThing = null, string? MissingFact = null)`

What happened at a chest or a door. `Opened` — The chest or the door. `Outcome` — What happened. `Things` — What came and went: what a chest held, and a key that was used up. `MissingThing` — The thing that is needed and not carried, or null. `MissingFact` — The first fact that is needed and not set, or null.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## ChestsAndDoors

[Source](../../src/Shvlchck.Finds/ChestsAndDoors.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`sealed class ChestsAndDoors`

The chests and doors of one map. A closed door is solid ground, so it is a wall for whoever walks and for whoever finds a way, and an open door is empty ground. Chests are always solid. What is open is kept as facts in the saved game. It changes the map that it is given, so give it a map that was loaded for it, or a `TileMap.Copy`. After a door opened, call `UpdateAfterMapChange` of a way finder for this map.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `ChestsAndDoors(CarriedThings carried, TileMap map)` | Finds the chests and doors on a map, and makes the closed ones solid. `carried` — What somebody carries, with the rules and the memory of the game. `map` — The map. Those of the file whose mark it does not have are on another map, and are left out here. `ArgumentNullException` if `carried` is null. `ArgumentNullException` if `map` is null. |
| `IReadOnlyList<ChestOrDoor> All { get; }` | Gets the chests and doors of this map: the chests in the order of the file, and then the doors. |
| `bool IsOpen(string name)` | Says whether a chest or a door of this map is open. `name` — Its name. **Returns** Whether it is. `ArgumentNullException` if `name` is null. |
| `ChestOrDoor? FindNear(Vector2 feet, float withinTiles)` | Finds what is near enough to open: the nearest chest, or the nearest door that is still closed. An open chest counts too, so that a game can say that it is empty. `feet` — Where somebody stands, in tiles. `withinTiles` — How far the nearest tile may be, such as 0.6. **Returns** The chest or door, or null. It makes no garbage. |
| `Opening Open(string name)` | Tries to open a chest or a door. A chest gives what it holds, and a key that is used up is gone. `name` — Its name, such as the one that `FindNear` gave. `ArgumentException` — Thrown when this map has no chest and no door with this name. **Returns** What happened. |

Given `ChestsAndDoors locks, Vector2 feet`.

```csharp
var nearby = locks.FindNear(feet, 1f);
```

## FindsCheck

[Source](../../src/Shvlchck.Finds/FindsCheck.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`static class FindsCheck`

Walks through a game in thought: it begins with the start of a new game, and opens, talks and goes on until nothing new can be reached. What is left over is a mistake: a key behind its own door, a thing that nothing gives, a fact that never comes. When keys are used up, it also tries the doors in every order, so that no player gets stuck. It takes the maps, the chests and doors, and what the game says about how facts are set. It does not look at walls that move, or at whether a fight can be won. Run it when the game loads and in a test.

Call the methods on `FindsCheck` directly.

| Member | What it does |
| --- | --- |
| `static FindsCheckResult Walk(FindsFile rules, FindsWorld world)` | Walks through the game. `rules` — The things, chests and doors. `world` — The maps, the start, and the ways in which facts are set. `ArgumentException` — Thrown when the world names an area that it does not have, or has two areas of one name. **Returns** What was reached, and what is wrong. `ArgumentNullException` if `rules` is null. `ArgumentNullException` if `world` is null. |

Given `FindsFile rules, FindsWorld world`.

```csharp
var result = FindsCheck.Walk(rules, world);
result.ThrowIfWrong();
```

## FindsCheckResult

[Source](../../src/Shvlchck.Finds/FindsCheckResult.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`sealed record FindsCheckResult(IReadOnlySet<string> Facts, IReadOnlyList<string> Mistakes, IReadOnlyList<string> Hints)`

What `FindsCheck` found. `Facts` — Every fact that a player can reach. `Mistakes` — What keeps a player from getting to something, each with its file, line and column. `Hints` — What is strange but harms nothing, such as a thing that nothing needs.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

| Member | What it does |
| --- | --- |
| `void ThrowIfWrong()` | Stops with a message when there are mistakes, such as when a game loads. `ShvlchckException` — Thrown when there are mistakes. The message lists them. |

## ThingEntry

[Source](../../src/Shvlchck.Finds/FindsEntries.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`sealed record ThingEntry`

A thing that somebody can carry, such as a key or a honey cake.

Create it with `new ThingEntry { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Name { get; init; }` | Gets the name that the player sees. |
| `required string About { get; init; }` | Gets a sentence about it. |
| `bool? CanBeSeveral { get; init; }` | Gets whether more than one can be carried. Without it, a second one is lost. |

## LockEntry

[Source](../../src/Shvlchck.Finds/FindsEntries.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`abstract record LockEntry`

What a chest or a door asks for before it opens.

Use a concrete type derived from `LockEntry`.

| Member | What it does |
| --- | --- |
| `string? NeedsThing { get; init; }` | Gets the thing that has to be carried, or null. |
| `bool? UsesItUp { get; init; }` | Gets whether the thing is gone after opening. Without it, the thing is kept. |
| `IReadOnlyList<string>? NeedsFacts { get; init; }` | Gets the facts that all have to be set, or null. |
| `string? LockedSays { get; init; }` | Gets what the game can say when it stays shut, or null. |

## ChestEntry

[Source](../../src/Shvlchck.Finds/FindsEntries.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`sealed record ChestEntry : LockEntry`

A chest, which holds things, sets facts, or both, and stays open. It is at one tile of one map, with its name as the mark.

Use `new ChestEntry()`.

| Member | What it does |
| --- | --- |
| `IReadOnlyDictionary<string, int>? Holds { get; init; }` | Gets the things inside, with how many of each, or null. In a data file, minimum `1`, maximum `999`. |
| `IReadOnlyList<string>? Sets { get; init; }` | Gets the facts that opening it sets, or null. |

## DoorEntry

[Source](../../src/Shvlchck.Finds/FindsEntries.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`sealed record DoorEntry : LockEntry`

A door, which is a wall until it is opened. It is at one or more tiles of one map, with its name as their mark.

Use `new DoorEntry()`.

## FindsFile

[Source](../../src/Shvlchck.Finds/FindsFile.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`sealed class FindsFile`

The things, chests and doors of a game, from `finds.json`. Load it once. `CarriedThings` says what somebody carries, `ChestsAndDoors` opens them on a map, and `FindsCheck` finds out whether a player can get to everything. The format is `schemas/finds.schema.json`.

Load it with `FindsFile.Load`.

| Member | What it does |
| --- | --- |
| `string FileName { get; }` | Gets the name of the file, for messages. |
| `IReadOnlyDictionary<string, ThingEntry> Things { get; }` | Gets the things that can be carried, by their names. |
| `IReadOnlyDictionary<string, ChestEntry> Chests { get; }` | Gets the chests, by the mark of their tile. |
| `IReadOnlyDictionary<string, DoorEntry> Doors { get; }` | Gets the doors, by the mark of their tiles. |
| `IReadOnlyDictionary<string, string> Gifts { get; }` | Gets what is given, by the fact that brings it. |
| `IReadOnlyDictionary<string, string> Takes { get; }` | Gets what is taken, by the fact that takes it. |
| `static string GetFoundFact(string thing)` | Gives the fact that is set when a thing is carried for the first time, which is `found-` and its name. `thing` — The name of the thing. **Returns** The fact. |
| `static string GetOpenedFact(string name)` | Gives the fact that is set when a chest or a door is opened, which is `opened-` and its name. `name` — The name of the chest or the door. **Returns** The fact. |
| `static FindsFile Load(GameData data, string fileName)` | Reads the file and finds the mistakes that no schema can find. `data` — The game's data. `fileName` — The file, such as `finds.json`. `ShvlchckException` — Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns. **Returns** The rules. `ArgumentNullException` if `data` is null. |
| `IReadOnlyList<string> ListFacts()` | Gives every fact that these chests, doors and things can set. Hand it to the check of the conversations, so that a conversation may ask for one of them. **Returns** The facts. |

Given `GameData data`.

```csharp
var finds = FindsFile.Load(data, "finds.json");
```

## MarkInArea

[Source](../../src/Shvlchck.Finds/FindsWorld.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`sealed record MarkInArea(string Area, string Mark)`

A tile with a name on one of the maps of a game. `Area` — The file of the area, as in `WalkArea.FileName`. `Mark` — The mark of the tile.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## WalkArea

[Source](../../src/Shvlchck.Finds/FindsWorld.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`sealed record WalkArea(string FileName, TileMap Map)`

One map that a player walks on, for `FindsCheck`. `FileName` — The file with the map, for messages, and to name it in `MarkInArea`. `Map` — The map. The check does not change it.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

| Member | What it does |
| --- | --- |
| `IReadOnlyDictionary<string, MarkInArea> Exits { get; init; } = new Dictionary<string, MarkInArea>()` | Gets where the ways out lead: by the mark of a tile of this map, the tile where one arrives. |

## FactSource

[Source](../../src/Shvlchck.Finds/FindsWorld.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`sealed record FactSource(FactRule Rule)`

One way in which facts come to be set, for `FindsCheck`: a talk with somebody, something that happens in the game, or the steps of a quest. `Rule` — What has to be set before, and what is set then.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

| Member | What it does |
| --- | --- |
| `MarkInArea? At { get; init; }` | Gets where somebody has to be for it, such as at the person who is talked to, or null when it needs no place. |

## FindsWorld

[Source](../../src/Shvlchck.Finds/FindsWorld.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`sealed record FindsWorld(IReadOnlyList<WalkArea> Areas, MarkInArea Start)`

Everything that `FindsCheck` needs to know about a game beside its chests and doors. `Areas` — The maps. `Start` — Where a new game begins.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

| Member | What it does |
| --- | --- |
| `IReadOnlyList<FactSource> Sources { get; init; } = []` | Gets the ways in which facts are set, such as the conversations and what only the code of the game does. |
| `IReadOnlyList<string> Goals { get; init; } = []` | Gets the facts that a player has to be able to reach, such as the ones that quests set when they are done. |
| `IReadOnlyList<string> StartFacts { get; init; } = []` | Gets the facts that a new game begins with. |

## ThingWords

[Source](../../src/Shvlchck.Finds/ThingWords.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`static class ThingWords`

Writes a list of things for the player, such as `2 x Apple, Key`.

Call the methods on `ThingWords` directly.

| Member | What it does |
| --- | --- |
| `static string Write(IEnumerable<ThingChange> changes)` | Writes which things came or went. `changes` — What came or went. **Returns** The list, which is empty when nothing did. `ArgumentNullException` if `changes` is null. |
| `static string Write(IEnumerable<CarriedThing> things)` | Writes which things are carried. `things` — The things, such as from `CarriedThings.List`. **Returns** The list, which is empty when there are none. `ArgumentNullException` if `things` is null. |
| `static string Write(string name, int count)` | Writes a thing with how many there are. `name` — Its name. `count` — How many there are. For things that went, it can be below 0. **Returns** Only the name for a single one. |

***

❰ [Back to the API reference](README.md)
