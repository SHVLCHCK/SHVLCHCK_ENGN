❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Numbers</h1>

</div>

Applies changes to game values and explains each result. It also works out which upgrades to offer. It uses [Shvlchck.Core](Shvlchck.Core.md).

| Type | What it does |
| --- | --- |
| [NumberChange](#numberchange) | What one upgrade or one thing does to one number, for data files. |
| [NumberCounter](#numbercounter) | Works out what numbers become. |
| [NumberResult](#numberresult) | What a number has become, and why. |
| [NumberReason](#numberreason) | One step on the way to a number. |
| [NumberStep](#numberstep) | What one more upgrade does to a number. |
| [NumberSettings](#numbersettings) | A number that upgrades and things can change, such as how far somebody reaches, for data files. |
| [NumberSource](#numbersource) | Something that changes numbers, such as boots that somebody wears or an upgrade that they have. |
| [UpgradeOffers](#upgradeoffers) | Finds the upgrades that somebody can choose from, and what each of them would do. |
| [UpgradeSettings](#upgradesettings) | An upgrade that somebody can have several times, for data files. |
| [UpgradesCheck](#upgradescheck) | Finds the mistakes in upgrades that no schema can find, such as one that changes nothing. |

## NumberChange

[Source](../../src/Shvlchck.Numbers/NumberChange.cs) · [AI guide](../man/AI-Guide.md#numbers-that-things-and-upgrades-change)

`sealed record NumberChange`

What one upgrade or one thing does to one number, for data files.

Create it with `new NumberChange { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Number { get; init; }` | Gets the name of the number that it changes. |
| `float? Add { get; init; }` | Gets what it adds, or null when it only multiplies. Leave it out when it only multiplies. |
| `float? Times { get; init; }` | Gets what it multiplies by, or null when it only adds. Leave it out when it only adds. In a data file, minimum `0`. |
| `bool IsIdle { get; }` | Gets whether it does nothing at all, which is always a mistake. |

## NumberCounter

[Source](../../src/Shvlchck.Numbers/NumberCounter.cs) · [AI guide](../man/AI-Guide.md#numbers-that-things-and-upgrades-change)

`static class NumberCounter`

Works out what numbers become. The order is always the same, whatever order the sources come in: group after group, and in each group first everything that is added and then everything that multiplies, each by the names of the sources. The limits come last.

Call the methods on `NumberCounter` directly.

| Member | What it does |
| --- | --- |
| `static IReadOnlyDictionary<string, NumberResult> Count<TNumber>(IReadOnlyDictionary<string, TNumber> numbers, IReadOnlyCollection<NumberSource> sources) where TNumber : NumberSettings` | Works out all numbers. `TNumber` — The settings of the numbers, which can say more than their limits. `numbers` — The numbers, by name. `sources` — Everything that changes them. `ArgumentException` — Thrown when something changes a number that does not exist. **Returns** What each number has become, by the same names. `ArgumentNullException` if `numbers` is null. `ArgumentNullException` if `sources` is null. |

Given `IReadOnlyDictionary<string, NumberSettings> numbers, IReadOnlyCollection<NumberSource> sources`.

```csharp
var results = NumberCounter.Count(numbers, sources);
```

## NumberResult

[Source](../../src/Shvlchck.Numbers/NumberResult.cs) · [AI guide](../man/AI-Guide.md#numbers-that-things-and-upgrades-change)

`sealed record NumberResult(float Start, float Value, IReadOnlyList<NumberReason> Reasons)`

What a number has become, and why. `Start` — What it was before anything changed it. `Value` — What it is now, within its limits. `Reasons` — Every step from the start to the value, in the order in which they count.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## NumberReason

[Source](../../src/Shvlchck.Numbers/NumberResult.cs) · [AI guide](../man/AI-Guide.md#numbers-that-things-and-upgrades-change)

`sealed record NumberReason(string Source, float Before, float After)`

One step on the way to a number. `Source` — The name of what changed it, or `Limit`. `Before` — The number before this step. `After` — The number after this step.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

| Member | What it does |
| --- | --- |
| `const string Limit = "limit"` | The source of the last step when the number would have become too small or too large. |

## NumberStep

[Source](../../src/Shvlchck.Numbers/NumberResult.cs) · [AI guide](../man/AI-Guide.md#numbers-that-things-and-upgrades-change)

`readonly record struct NumberStep(string Number, float Before, float After)`

What one more upgrade does to a number. `Number` — The name of the number. `Before` — What it is now. `After` — What it would be.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## NumberSettings

[Source](../../src/Shvlchck.Numbers/NumberSettings.cs) · [AI guide](../man/AI-Guide.md#numbers-that-things-and-upgrades-change)

`record NumberSettings`

A number that upgrades and things can change, such as how far somebody reaches, for data files. A game makes its own record from it when its files say more about a number, such as the word that a card shows.

Create it with `new NumberSettings { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float Start { get; init; }` | Gets the number while nothing changes it. |
| `required float Least { get; init; }` | Gets the least that it can become. |
| `required float Most { get; init; }` | Gets the most that it can become. |
| `string? FindMistake()` | Finds out whether the three numbers fit together. **Returns** What is wrong, or null. |

## NumberSource

[Source](../../src/Shvlchck.Numbers/NumberSource.cs) · [AI guide](../man/AI-Guide.md#numbers-that-things-and-upgrades-change)

`sealed record NumberSource(string Name, int Group, int Count, IReadOnlyList<NumberChange> Changes)`

Something that changes numbers, such as boots that somebody wears or an upgrade that they have. `Name` — Its name, which the reasons repeat. `Group` — When it counts. Everything of a lower group counts first, such as things that are worn before upgrades. `Count` — How often it counts. `Changes` — What it does.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## UpgradeOffers

[Source](../../src/Shvlchck.Numbers/UpgradeOffers.cs) · [AI guide](../man/AI-Guide.md#numbers-that-things-and-upgrades-change)

`sealed class UpgradeOffers`

Finds the upgrades that somebody can choose from, and what each of them would do. It keeps nothing about the player. The game remembers how often somebody has each upgrade, and hands that in.

Get it from `UpgradeOffers.Create`.

| Member | What it does |
| --- | --- |
| `IReadOnlyDictionary<string, NumberSettings> Numbers { get; }` | Gets the numbers, by name. |
| `IReadOnlyDictionary<string, UpgradeSettings> Upgrades { get; }` | Gets the upgrades, by name. |
| `static UpgradeOffers Create<TNumber, TUpgrade>(IReadOnlyDictionary<string, TNumber> numbers, IReadOnlyDictionary<string, TUpgrade> upgrades, int group = 1) where TNumber : NumberSettings where TUpgrade : UpgradeSettings` | Prepares the offers. `TNumber` — The game's record for a number, or `NumberSettings`. `TUpgrade` — The game's record for an upgrade, or `UpgradeSettings`. `numbers` — The numbers, by name. `upgrades` — The upgrades, by name. `group` — When upgrades count among everything that changes numbers. Things in a lower group count first, as `NumberSource.Group` says. **Returns** The offers. `UpgradesCheck` finds mistakes in them. `ArgumentNullException` if `numbers` is null. `ArgumentNullException` if `upgrades` is null. |
| `IReadOnlyDictionary<string, NumberResult> CountNumbers(IReadOnlyDictionary<string, int> owned, IReadOnlyList<NumberSource>? others = null)` | Works out all numbers, with the reasons for each. `owned` — How often somebody has each upgrade. `others` — Everything else that changes numbers, such as things that are worn, or null for nothing. `KeyNotFoundException` — Thrown when somebody has an upgrade that does not exist. **Returns** What each number has become, by name. `ArgumentNullException` if `owned` is null. |
| `IReadOnlyList<string> Choose(IReadOnlyDictionary<string, int> owned, int count, int seed, Func<string, bool>? fits = null, IReadOnlyList<NumberSource>? others = null)` | Chooses different upgrades that all do something now. Those that somebody has as often as possible, or that would change nothing because a number is at its limit, are never among them. `owned` — How often somebody has each upgrade. `count` — How many to choose. There are fewer when not enough are left. `seed` — The same seed offers the same. `fits` — Says whether an upgrade fits, such as only for the tool that somebody holds. Null when all do. `others` — Everything else that changes numbers, or null for nothing. **Returns** The names of the upgrades. |
| `bool IsUseful(string name, IReadOnlyDictionary<string, int> owned, IReadOnlyList<NumberSource>? others = null)` | Finds out whether one more of an upgrade would do something. `name` — The name of the upgrade. `owned` — How often somebody has each upgrade. `others` — Everything else that changes numbers, or null for nothing. **Returns** Whether it is allowed once more and changes a number. `ArgumentNullException` if `name` is null. `ArgumentNullException` if `owned` is null. |
| `IReadOnlyList<NumberStep> FindSteps(string name, IReadOnlyDictionary<string, int> owned, IReadOnlyList<NumberSource>? others = null)` | Finds what one more of an upgrade would change. `name` — The name of the upgrade. `owned` — How often somebody has each upgrade. `others` — Everything else that changes numbers, or null for nothing. **Returns** Each number that changes, with what it is before and after. |
| `static IReadOnlyDictionary<string, int> AddOne(IReadOnlyDictionary<string, int> owned, string name)` | Gives the upgrades with one more. The ones that it gets stay as they are. `owned` — How often somebody has each upgrade. `name` — The name of the new one. **Returns** The same with one more, in the order of the names. `ArgumentNullException` if `owned` is null. `ArgumentNullException` if `name` is null. |

Given `IReadOnlyDictionary<string, NumberSettings> numbers, IReadOnlyDictionary<string, UpgradeSettings> upgrades`.

```csharp
var offers = UpgradeOffers.Create(numbers, upgrades);
```

## UpgradeSettings

[Source](../../src/Shvlchck.Numbers/UpgradeSettings.cs) · [AI guide](../man/AI-Guide.md#numbers-that-things-and-upgrades-change)

`record UpgradeSettings`

An upgrade that somebody can have several times, for data files. A game makes its own record from it for what only this game says about an upgrade, such as its picture and its sentence.

Create it with `new UpgradeSettings { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required int Most { get; init; }` | Gets how often somebody can have it. In a data file, minimum `1`, maximum `100`. |
| `required IReadOnlyList<NumberChange> Changes { get; init; }` | Gets what it does each time. |

## UpgradesCheck

[Source](../../src/Shvlchck.Numbers/UpgradesCheck.cs) · [AI guide](../man/AI-Guide.md#numbers-that-things-and-upgrades-change)

`static class UpgradesCheck`

Finds the mistakes in upgrades that no schema can find, such as one that changes nothing.

Call the methods on `UpgradesCheck` directly.

| Member | What it does |
| --- | --- |
| `static void ThrowIfWrong(GameData data, string fileName, UpgradeOffers offers)` | Checks the numbers and upgrades of a file. The file needs the groups `numbers` and `upgrades`, each with an entry for every name. `data` — The game's data. `fileName` — The file, which was read before, such as `upgrades.json`. `offers` — What was read from it. `ShvlchckException` — Thrown when there are mistakes. The message lists them with their lines and columns. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `offers` is null. |
| `static string? FindMistake<TNumber>(IReadOnlyDictionary<string, TNumber> numbers, IReadOnlyList<NumberChange> changes) where TNumber : NumberSettings` | Finds what is wrong with the changes of something that is no upgrade, such as boots that somebody wears. `TNumber` — The game's record for a number, or `NumberSettings`. `numbers` — The numbers, by name. `changes` — What the thing does. **Returns** What is wrong, or null. `ArgumentNullException` if `numbers` is null. `ArgumentNullException` if `changes` is null. |

***

❰ [Back to the API reference](README.md)
