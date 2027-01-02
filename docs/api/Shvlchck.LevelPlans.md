❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.LevelPlans</h1>

</div>

Builds repeatable plans of rooms and paths from a number. A game supplies the rooms and the rules for connecting them. It uses [Shvlchck.Core](Shvlchck.Core.md).

| Type | What it does |
| --- | --- |
| [LevelPlanRoom](#levelplanroom) | A room that a plan can use. |
| [LevelPlanPlace](#levelplanplace) | One place of a plan, which is a room with a certain way there and certain ways on. |
| [LevelPlan](#levelplan) | Rooms and the ways between them. |
| [LevelPlanMistake](#levelplanmistake) | Something that is wrong with a plan. |
| [LevelPlanCheck](#levelplancheck) | Looks at a finished plan and finds whatever is not as the rules say. |
| [LevelPlanMaker](#levelplanmaker) | Makes a plan from a number: which rooms there are, and which ways lead from one to another. |
| [LevelPlanMap](#levelplanmap) | Finds where the places of a plan are on a picture of it. |
| [LevelPlanRules](#levelplanrules) | What every plan has in common, for data files. |
| [LevelPlanKind](#levelplankind) | A kind of place. |
| [LevelPlanWays](#levelplanways) | How many ways lead on from a place. |
| [LevelPlanLevel](#levelplanlevel) | A part of a plan. |
| [LevelPlanRow](#levelplanrow) | Places from which the player chooses one. |
| [LevelPlanRulesCheck](#levelplanrulescheck) | Finds out before the first plan is made whether every number will give one. |

## LevelPlanRoom

[Source](../../src/Shvlchck.LevelPlans/LevelPlan.cs) · [AI guide](../man/AI-Guide.md#rooms-that-are-different-each-time)

`sealed record LevelPlanRoom(string Name, string Kind, IReadOnlyList<int>? Levels, int ExitCount)`

A room that a plan can use. `Name` — Its name, such as the one of its file. `Kind` — Its kind, which is one of `LevelPlanRules.Kinds`. `Levels` — On which levels it can be, counted from 1, or null for all. `ExitCount` — How many ways can lead out of it.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

| Member | What it does |
| --- | --- |
| `bool FitsLevel(int level)` | Finds out whether it can be on a level. `level` — The level, counted from 0. **Returns** Whether it can. |

## LevelPlanPlace

[Source](../../src/Shvlchck.LevelPlans/LevelPlan.cs) · [AI guide](../man/AI-Guide.md#rooms-that-are-different-each-time)

`sealed record LevelPlanPlace(int Number, int Level, int Row, int Column, string Kind, string Room, bool IsMirrored, IReadOnlyList<int> LeadsTo)`

One place of a plan, which is a room with a certain way there and certain ways on. `Number` — Its number in the plan. It is also its place in `LevelPlan.Places`. `Level` — Its level, counted from 0. `Row` — Its row in the level, counted from 0. `Column` — Its place in the row from left to right, counted from 0. `Kind` — Its kind. `Room` — The name of its room. `IsMirrored` — Whether left and right of the room change sides. `LeadsTo` — The numbers of the places to which its ways lead, from left to right.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## LevelPlan

[Source](../../src/Shvlchck.LevelPlans/LevelPlan.cs) · [AI guide](../man/AI-Guide.md#rooms-that-are-different-each-time)

`sealed record LevelPlan(int Number, IReadOnlyList<LevelPlanPlace> Places)`

Rooms and the ways between them. With the same rules and rooms, the same number always gives the same plan, on every computer. `Number` — The number from which it was made. `Places` — All places. The first one is where it begins, and every way leads to a place farther back in this list.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

| Member | What it does |
| --- | --- |
| `int GetSeed(int place)` | Gives a seed for the chance at one place, so that whatever happens there changes no other place and not the plan. `place` — The number of the place. **Returns** The seed. |
| `int GetSeedOfChoice(int place, int choice)` | Gives a seed for what the player can choose at one place, so that neither a fight nor the way there changes the offer. Each place has two of its own. The third one is the first of the next place, which nobody notices when it is used for something else. `place` — The number of the place. `choice` — Which choice it is at that place, counted from 0. **Returns** The seed. |
| `string Describe()` | Writes the plan as text, with one line for each place, for tests and for looking at it. **Returns** The text. |

Given `LevelPlan plan`.

```csharp
string description = plan.Describe();
```

## LevelPlanMistake

[Source](../../src/Shvlchck.LevelPlans/LevelPlanCheck.cs) · [AI guide](../man/AI-Guide.md#rooms-that-are-different-each-time)

`readonly record struct LevelPlanMistake(LevelPlanPlace? Place, string Message)`

Something that is wrong with a plan. `Place` — The place, or null when it is about the whole plan. `Message` — What is wrong.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## LevelPlanCheck

[Source](../../src/Shvlchck.LevelPlans/LevelPlanCheck.cs) · [AI guide](../man/AI-Guide.md#rooms-that-are-different-each-time)

`static class LevelPlanCheck`

Looks at a finished plan and finds whatever is not as the rules say. It counts again by itself and never asks `LevelPlanMaker`, so it also finds mistakes in that class.

Call the methods on `LevelPlanCheck` directly.

| Member | What it does |
| --- | --- |
| `static IEnumerable<LevelPlanMistake> FindMistakes(LevelPlan plan, LevelPlanRules rules, IReadOnlyDictionary<string, LevelPlanRoom> rooms)` | Finds all mistakes of a plan. `plan` — The plan. `rules` — What all plans have in common. `rooms` — The rooms by their names. **Returns** What is wrong, or nothing. `ArgumentNullException` if `plan` is null. `ArgumentNullException` if `rules` is null. `ArgumentNullException` if `rooms` is null. |

## LevelPlanMaker

[Source](../../src/Shvlchck.LevelPlans/LevelPlanMaker.cs) · [AI guide](../man/AI-Guide.md#rooms-that-are-different-each-time)

`sealed class LevelPlanMaker`

Makes a plan from a number: which rooms there are, and which ways lead from one to another. It knows nothing about what happens in the rooms. It draws lots in a fixed order, so the same number always gives the same plan.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `LevelPlanMaker(LevelPlanRules rules, IReadOnlyList<LevelPlanRoom> rooms)` | Checks the rules and the rooms. `rules` — What all plans have in common. `rooms` — The rooms, in any order. With another room, all plans can change. `ArgumentException` — Thrown when a plan could not be made with every number. `LevelPlanRulesCheck` says why. `ArgumentNullException` if `rules` is null. `ArgumentNullException` if `rooms` is null. |
| `LevelPlan Make(int number)` | Makes a plan. `number` — Any number. The same one always gives the same plan with the same rules and rooms. Another one nearly always gives another plan, but two can be alike, and from 4,194,304 numbers on they repeat. **Returns** The plan. |

Given `LevelPlanRules rules, IReadOnlyList<LevelPlanRoom> rooms`.

```csharp
var maker = new LevelPlanMaker(rules, rooms);
LevelPlan plan = maker.Make(42);
```

## LevelPlanMap

[Source](../../src/Shvlchck.LevelPlans/LevelPlanMap.cs) · [AI guide](../man/AI-Guide.md#rooms-that-are-different-each-time)

`sealed class LevelPlanMap`

Finds where the places of a plan are on a picture of it. The plan goes from left to right, and the left way of a room is the upper one. It knows no screen. 0, 0 is the upper left corner of the picture and 1, 1 the lower right one, so a game multiplies with the size of its own area.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `LevelPlanMap(LevelPlan plan)` | Counts the rows of a plan. `plan` — The plan. `ArgumentNullException` if `plan` is null. |
| `Vector2 Find(LevelPlanPlace place)` | Gives the middle of a place. `place` — A place of the plan. **Returns** Where it is, with both numbers from 0 to 1. `ArgumentNullException` if `place` is null. |
| `float FindCenter(int level)` | Gives the middle of a level from left to right, such as for its name. `level` — The level, counted from 0. **Returns** A number from 0 to 1. |

Given `LevelPlanMap map, LevelPlanPlace place`.

```csharp
Vector2 point = map.Find(place);
```

## LevelPlanRules

[Source](../../src/Shvlchck.LevelPlans/LevelPlanRules.cs) · [AI guide](../man/AI-Guide.md#rooms-that-are-different-each-time)

`sealed record LevelPlanRules`

What every plan has in common, for data files. A plan is a way through rooms that splits and comes together again.

Create it with `new LevelPlanRules { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required IReadOnlyDictionary<string, LevelPlanKind> Kinds { get; init; }` | Gets the kinds of places, by name. |
| `required LevelPlanWays Ways { get; init; }` | Gets how many ways lead on from a place. |
| `required IReadOnlyList<LevelPlanLevel> Levels { get; init; }` | Gets the levels, from the first to the last. |

## LevelPlanKind

[Source](../../src/Shvlchck.LevelPlans/LevelPlanRules.cs) · [AI guide](../man/AI-Guide.md#rooms-that-are-different-each-time)

`sealed record LevelPlanKind`

A kind of place.

Use `new LevelPlanKind()`.

| Member | What it does |
| --- | --- |
| `bool? MayRepeat { get; init; }` | Gets whether it can be next to itself, or null for no. Without it, there is at most one in a row, and none in the row after it. |

## LevelPlanWays

[Source](../../src/Shvlchck.LevelPlans/LevelPlanRules.cs) · [AI guide](../man/AI-Guide.md#rooms-that-are-different-each-time)

`sealed record LevelPlanWays`

How many ways lead on from a place.

Create it with `new LevelPlanWays { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required int Least { get; init; }` | Gets the least number of ways. In a data file, minimum `1`, maximum `9`. |
| `required int Most { get; init; }` | Gets the greatest number of ways. In a data file, minimum `1`, maximum `9`. |

## LevelPlanLevel

[Source](../../src/Shvlchck.LevelPlans/LevelPlanRules.cs) · [AI guide](../man/AI-Guide.md#rooms-that-are-different-each-time)

`sealed record LevelPlanLevel`

A part of a plan.

Create it with `new LevelPlanLevel { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required IReadOnlyList<LevelPlanRow> Rows { get; init; }` | Gets the rows of places, one after another. |

## LevelPlanRow

[Source](../../src/Shvlchck.LevelPlans/LevelPlanRules.cs) · [AI guide](../man/AI-Guide.md#rooms-that-are-different-each-time)

`sealed record LevelPlanRow`

Places from which the player chooses one.

Create it with `new LevelPlanRow { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required int Places { get; init; }` | Gets how many places there are. In a data file, minimum `1`, maximum `9`. |
| `required IReadOnlyDictionary<string, float> Kinds { get; init; }` | Gets which kinds they can have, and how often. |

## LevelPlanRulesCheck

[Source](../../src/Shvlchck.LevelPlans/LevelPlanRulesCheck.cs) · [AI guide](../man/AI-Guide.md#rooms-that-are-different-each-time)

`static class LevelPlanRulesCheck`

Finds out before the first plan is made whether every number will give one.

Call the methods on `LevelPlanRulesCheck` directly.

| Member | What it does |
| --- | --- |
| `static IEnumerable<string> FindMistakes(LevelPlanRules rules, IReadOnlyList<LevelPlanRoom> rooms)` | Finds what is wrong with the rules, or with the rooms for them. Each text is a whole sentence for whoever wrote the files. `rules` — The rules. `rooms` — The rooms. **Returns** The mistakes, or nothing. `ArgumentNullException` if `rules` is null. `ArgumentNullException` if `rooms` is null. |
| `static void ThrowIfWrong(GameData data, string fileName, string path, LevelPlanRules rules, IReadOnlyList<LevelPlanRoom> rooms)` | Checks the rules in a data file, and names the line of each mistake. `data` — The game's data. `fileName` — The file, which was read before, such as `levels.json`. `path` — The name of the value in it that has the rules, such as `plan`. `rules` — What was read from it. `rooms` — The rooms. `ShvlchckException` — Thrown when there are mistakes. The message lists them with their lines and columns. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `rules` is null. `ArgumentNullException` if `rooms` is null. |

Given `LevelPlanRules rules, IReadOnlyList<LevelPlanRoom> rooms`.

```csharp
var problems = LevelPlanRulesCheck.FindMistakes(rules, rooms).ToList();
```

***

❰ [Back to the API reference](README.md)
