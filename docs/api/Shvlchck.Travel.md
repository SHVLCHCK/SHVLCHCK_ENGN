❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Travel</h1>

</div>

This library notices when the player enters an exit and counts the stages of a fade between areas. It checks that exits lead to real areas and arrival points. It depends on [Shvlchck.Core](../../src/Shvlchck.Core/) for data, colors and file diagnostics.

| Type | What it does |
| --- | --- |
| [AreaExit](#areaexit) | Names a destination area and an arrival point. |
| [AreaJourney](#areajourney) | Tracks the fade and tells the game when to change areas. |
| [AreaLinks](#arealinks) | Gathers one area’s exits and arrival points for checking. |
| [ExitCheck](#exitcheck) | Checks that exits lead to known areas and places. |
| [ExitWatcher](#exitwatcher) | Detects entry into a marked exit. |
| [FadeSettings](#fadesettings) | Sets the cover color and fade times. |

## AreaExit

[Source](../../src/Shvlchck.Travel/AreaExit.cs) · [AI guide](../man/AI-Guide.md#go-from-one-area-to-another)

Read this record as a value in an area’s exit dictionary or construct it with an object initializer. Both properties are required and have no defaults.

| Property | Meaning |
| --- | --- |
| `string LeadsTo { get; init; }` | Destination path relative to game data, such as `areas/forest.json`. Game data expects the `.json` extension. |
| `string Place { get; init; }` | Name of an arrival point in that area. |

*Not compiled.*

```csharp
AreaExit exit = new() { LeadsTo = "areas/forest.json", Place = "gate" };
```

## AreaJourney

[Source](../../src/Shvlchck.Travel/AreaJourney.cs) · [AI guide](../man/AI-Guide.md#go-from-one-area-to-another)

Create one when an exit is entered. Advance it once per game step until it is over. The game changes the area when requested and draws the cover at the reported opacity.

`AreaJourney(AreaExit exit, FadeSettings fade, int stepsPerSecond)` takes the destination, fade settings and a positive game step rate. It throws `ArgumentNullException` for a null exit or fade and `ArgumentOutOfRangeException` for a step rate below 1. It rounds each duration times the step rate to the nearest integer, with halves rounded to the even integer. The fully covered stage lasts at least one step.

| Member | Meaning |
| --- | --- |
| `AreaExit Exit { get; }` | The destination from the constructor. |
| `bool IsTimeToChangeArea { get; }` | True at exactly one step, the first fully covered step after covering. |
| `bool IsOver { get; }` | True once the step count exceeds the sum of the three stage counts. |
| `float Cover { get; }` | Opacity of the cover, from 0 for clear to 1 for covered with valid timings. Starts at 0. |
| `void Step()` | Advances the counter by one. |

*Not compiled.*

```csharp
AreaJourney journey = new(exit, fade, stepsPerSecond);
// In each update while travelling.
journey.Step();
if (journey.IsTimeToChangeArea)
{
    changeArea(journey.Exit);
}
```

## AreaLinks

[Source](../../src/Shvlchck.Travel/AreaLinks.cs) · [AI guide](../man/AI-Guide.md#go-from-one-area-to-another)

Create one per area for `ExitCheck`. The constructor is `AreaLinks(string FileName, IReadOnlyDictionary<string, AreaExit> Exits, IReadOnlyCollection<string> Places)`. Its arguments become init-only properties of the same names. `FileName` is the area path relative to game data. `Exits` maps exit names to destinations and `Places` contains the arrival names. The constructor stores the supplied values. The generated `Deconstruct` returns those three values in constructor order.

*Not compiled.*

```csharp
AreaLinks links = new("areas/village.json", exits, arrivalNames);
```

## ExitCheck

[Source](../../src/Shvlchck.Travel/ExitCheck.cs) · [AI guide](../man/AI-Guide.md#go-from-one-area-to-another)

Use this static class at startup to catch bad destinations before they are needed.

`static void ThrowIfWrong(GameData data, IEnumerable<AreaLinks> areas, string exitsPath = "exits")` takes game data for locating errors and all the areas to check. Give each area a unique file name; two with one name throw `ArgumentException`. For nested exit data, join the property names in `exitsPath` with dots.

The method throws `ArgumentNullException` for null arguments and `ArgumentException` for an empty path or duplicate area file names. An exit with an unknown destination file or arrival name gives `ShvlchckException` with code `SHV10001` and the reported locations. Reading the files for those locations can also propagate data and file read errors.

*Not compiled.*

```csharp
ExitCheck.ThrowIfWrong(data, areas);
```

## ExitWatcher

[Source](../../src/Shvlchck.Travel/ExitWatcher.cs) · [AI guide](../man/AI-Guide.md#go-from-one-area-to-another)

Create one on arrival in an area and recreate it when the player is placed somewhere else. The constructor `ExitWatcher(IReadOnlyDictionary<string, AreaExit> exits, string? markAtStart)` takes exits keyed by tile mark and the initial mark, or `null` for an unmarked tile. A tile mark is a name attached to a tile. Null exits throw `ArgumentNullException`.

`AreaExit? Step(string? mark)` remembers the current tile mark. It returns the corresponding exit only when the mark changes to a non-null key in the exit dictionary. Otherwise it returns `null`. Consecutive tiles with the same mark count as one entry.

*Not compiled.*

```csharp
ExitWatcher watcher = new(exits, arrivalMark);
AreaExit? entered = watcher.Step(currentMark);
```

## FadeSettings

[Source](../../src/Shvlchck.Travel/FadeSettings.cs) · [AI guide](../man/AI-Guide.md#go-from-one-area-to-another)

Read this record from game data or construct it with an object initializer. All properties are required and have no defaults. The time ranges are checked for game data. An initializer and the journey constructor accept timings without applying those range checks.

| Property | Meaning |
| --- | --- |
| `Color Color { get; init; }` | Color of the cover. |
| `float SecondsToCover { get; init; }` | Time from clear to covered, 0 to 5 seconds. |
| `float SecondsCovered { get; init; }` | Time the display stays covered, 0 to 5 seconds. |
| `float SecondsToUncover { get; init; }` | Time for the next area to appear, 0 to 5 seconds. |

***

❰ [Back to the API reference](README.md)
