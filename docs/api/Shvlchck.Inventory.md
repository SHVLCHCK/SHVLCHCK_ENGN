❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Inventory</h1>

</div>

Stores stacks of things in grids such as bags and chests. The rules decide which square can accept a stack. It uses [Shvlchck.Core](Shvlchck.Core.md).

| Type | What it does |
| --- | --- |
| [GroundThing](#groundthing) | Something that lies on the ground until somebody takes it. |
| [GroundThings](#groundthings) | What lies on the ground of one place. |
| [InventoryFile](#inventoryfile) | The contents of a file such as `inventory.json`: all things, and the grids in which they can be. |
| [InventoryThing](#inventorything) | One thing, for data files. |
| [InventoryGrid](#inventorygrid) | A grid of squares, for data files. |
| [InventoryPlace](#inventoryplace) | A square for certain kinds of things, for data files. |
| [MoveAnswer](#moveanswer) | Whether a move happened, and if not, why. |
| [ThingRule](#thingrule) | What the rules need to know about a thing. |
| [SquareRule](#squarerule) | What one square accepts. |
| [ThingGridRule](#thinggridrule) | A grid of squares, such as a bag, a chest or what somebody wears. |
| [ThingMove](#thingmove) | Something that somebody wants to move from one grid to another, for `ThingGrids.Allows`. |
| [ThingGrids](#thinggrids) | Grids of squares with things in them, and everything that can be done with these. |
| [ThingStack](#thingstack) | What lies in one square: a thing, and how many of it. |
| [SquarePlace](#squareplace) | One square of one grid. |
| [PlacedThing](#placedthing) | What lies where, for a saved game. |

## GroundThing

[Source](../../src/Shvlchck.Inventory/GroundThings.cs) · [AI guide](../man/AI-Guide.md#things-in-a-bag-and-a-chest)

`sealed class GroundThing`

Something that lies on the ground until somebody takes it.

Get it from `GroundThings.All`.

| Member | What it does |
| --- | --- |
| `ThingStack Stack { get; }` | Gets what it is, and how many of it. |
| `Vector2 Place { get; }` | Gets where it lies. |
| `bool WaitsUntilSomebodyLeaves { get; }` | Gets whether somebody has to go away and come back before they can take it, because they have just put it down. |
| `bool IsRefused { get; }` | Gets whether the grid has no room for it, so that a game can say so. |

## GroundThings

[Source](../../src/Shvlchck.Inventory/GroundThings.cs) · [AI guide](../man/AI-Guide.md#things-in-a-bag-and-a-chest)

`sealed class GroundThings`

What lies on the ground of one place. Whoever walks over something takes it, as much of it as fits. What does not fit stays, and nothing disappears. After the lists have grown once, a step makes no garbage.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `GroundThings(ThingGrids grids, int grid, float reach)` | Begins with an empty ground. `grids` — The grids of whoever takes things. `grid` — The number of the grid into which they go, such as a bag. `reach` — How near somebody has to come, in the unit of the places, such as tiles. `ArgumentNullException` if `grids` is null. `ArgumentOutOfRangeException` if `grid` is negative. `ArgumentOutOfRangeException` if `reach` is zero or negative. |
| `IReadOnlyList<GroundThing> All { get; }` | Gets everything that lies there. |
| `IReadOnlyList<ThingStack> Taken { get; }` | Gets what was taken in the last step. |
| `bool WasRefused { get; }` | Gets whether something was refused in the last step that had not been refused before. |
| `void Lay(ThingStack stack, Vector2 place, bool isPutDown = false, bool isRefused = false)` | Lays something down. The same things in the same place become one stack. `stack` — What it is. `place` — Where it lies. `isPutDown` — Whether somebody has just put it down, so that they do not take it again at once. `isRefused` — Whether it lies there because there was no room for it. |
| `void Step(Vector2 center)` | Plays one step, in which somebody takes what is near enough. `center` — Where the one who takes things stands. |

Given `GroundThings things, Vector2 feet`.

```csharp
things.Step(feet);
```

## InventoryFile

[Source](../../src/Shvlchck.Inventory/InventoryFile.cs) · [AI guide](../man/AI-Guide.md#things-in-a-bag-and-a-chest)

`sealed record InventoryFile`

The contents of a file such as `inventory.json`: all things, and the grids in which they can be. A game that needs to know more about its things, such as what boots do, keeps that in a file of its own under the same names. A game can also leave this file out and make `ThingGrids` itself.

Load it with `InventoryFile.Load`.

| Member | What it does |
| --- | --- |
| `static DataFormat<InventoryFile> Format { get; }` | Gets the format. Read the file with `Load`, which finds more mistakes. Format version 2. |
| `required IReadOnlyDictionary<string, InventoryThing> Things { get; init; }` | Gets all things, by name. |
| `required IReadOnlyList<InventoryGrid> Grids { get; init; }` | Gets the grids. |
| `static InventoryFile Load(GameData data, string fileName)` | Reads the file and finds the mistakes that no schema can find. `data` — The game's data. `fileName` — The file, such as `inventory.json`. `ShvlchckException` — Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns. **Returns** The things and grids. `ArgumentNullException` if `data` is null. |
| `int GetGridNumber(string name)` | Gives the number of a grid, for `SquarePlace`. `name` — The name of the grid. `ArgumentException` — Thrown when there is no such grid. The message lists those that there are. **Returns** Its number, counted from 0. |
| `ThingGrids CreateGrids(bool isEmpty = false)` | Makes the grids, with what is in them at the beginning. `isEmpty` — Whether to leave them empty, such as before `ThingGrids.Restore`. **Returns** The grids. |

Given `GameData data`.

```csharp
var inventory = InventoryFile.Load(data, "inventory.json");
var grids = inventory.CreateGrids();
```

## InventoryThing

[Source](../../src/Shvlchck.Inventory/InventoryFile.cs) · [AI guide](../man/AI-Guide.md#things-in-a-bag-and-a-chest)

`sealed record InventoryThing`

One thing, for data files.

Create it with `new InventoryThing { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Name { get; init; }` | Gets what players call it. |
| `string? About { get; init; }` | Gets a sentence about it, or null. Leave it out when the name says it all. |
| `required string Kind { get; init; }` | Gets what it is, which squares can ask for. |
| `string? Picture { get; init; }` | Gets its picture, or null for a game that draws things in another way. Leave it out when the game draws things in another way. |
| `int? MostInSquare { get; init; }` | Gets how many of it fit into one square, or null for one. Leave it out for one. In a data file, minimum `2`, maximum `9999`. |

## InventoryGrid

[Source](../../src/Shvlchck.Inventory/InventoryFile.cs) · [AI guide](../man/AI-Guide.md#things-in-a-bag-and-a-chest)

`sealed record InventoryGrid`

A grid of squares, for data files. It has either a number of squares that accept everything, or places for certain kinds.

Create it with `new InventoryGrid { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Name { get; init; }` | Gets its name. |
| `int? Squares { get; init; }` | Gets how many squares it has that accept everything, or null when it has `Places`. Leave it out for a grid with 'places'. In a data file, minimum `1`, maximum `1000`. |
| `IReadOnlyList<InventoryPlace>? Places { get; init; }` | Gets the squares that are for certain kinds, or null when it has `Squares`. Leave it out for a grid with 'squares'. |
| `IReadOnlyDictionary<string, int>? Begins { get; init; }` | Gets what is in it at the beginning, with how many of each, or null for nothing. Leave it out for nothing. In a data file, minimum `1`, maximum `9999`. |

## InventoryPlace

[Source](../../src/Shvlchck.Inventory/InventoryFile.cs) · [AI guide](../man/AI-Guide.md#things-in-a-bag-and-a-chest)

`sealed record InventoryPlace`

A square for certain kinds of things, for data files.

Create it with `new InventoryPlace { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Word { get; init; }` | Gets the word beside it. |
| `required IReadOnlyList<string> Accepts { get; init; }` | Gets the kinds that it accepts. |
| `bool? IsNeeded { get; init; }` | Gets whether something must always be there, or null for no. Leave it out for no. |

## MoveAnswer

[Source](../../src/Shvlchck.Inventory/MoveAnswer.cs) · [AI guide](../man/AI-Guide.md#things-in-a-bag-and-a-chest)

`enum MoveAnswer`

Whether a move happened, and if not, why. A move that did not happen has changed nothing.

Use `MoveAnswer.Done` or another value below.

| Value | What it does |
| --- | --- |
| `Done = 0` | It happened. |
| `NothingThere = 1` | There is nothing in the square. |
| `SamePlace = 2` | It lies there already. |
| `NotAccepted = 3` | The square, or every square of the grid, is for other things. |
| `CannotChangePlaces = 4` | The two cannot change places, because the other one is not accepted where the first one lies. |
| `SquareIsFull = 5` | The square holds as many of it as fit. |
| `NoRoom = 6` | The grid has no room for all of it. |
| `IsNeeded = 7` | The square must not become empty. |
| `TooFew = 8` | There are too few of it, such as for taking half of one. |
| `CannotBeSorted = 9` | The squares of the grid are for different things, so there is nothing to sort. |
| `NotAllowed = 10` | The game does not allow it now, as `ThingGrids.Allows` says, such as when something costs too much. |

## ThingRule

[Source](../../src/Shvlchck.Inventory/ThingGridRule.cs) · [AI guide](../man/AI-Guide.md#things-in-a-bag-and-a-chest)

`sealed record ThingRule(string Kind, int MostInSquare, int Order)`

What the rules need to know about a thing. `Kind` — What it is, such as `hat`. Squares can accept only some kinds. `MostInSquare` — How many of it fit into one square. `Order` — Where it goes when a grid is sorted. The lowest comes first.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## SquareRule

[Source](../../src/Shvlchck.Inventory/ThingGridRule.cs) · [AI guide](../man/AI-Guide.md#things-in-a-bag-and-a-chest)

`sealed record SquareRule(IReadOnlyList<string>? Accepts = null, bool IsNeeded = false, string? Word = null)`

What one square accepts. `Accepts` — The kinds of things, or null for all of them. `IsNeeded` — Whether it must never become empty, such as a tool in the hands. Something else can take the place of what is in it. `Word` — The word beside it on a page, such as `Head`, or null. The rules do not use it.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## ThingGridRule

[Source](../../src/Shvlchck.Inventory/ThingGridRule.cs) · [AI guide](../man/AI-Guide.md#things-in-a-bag-and-a-chest)

`sealed record ThingGridRule(string Name, IReadOnlyList<SquareRule> Squares)`

A grid of squares, such as a bag, a chest or what somebody wears. `Name` — Its name, which saved games use. `Squares` — What each of its squares accepts.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

| Member | What it does |
| --- | --- |
| `static ThingGridRule CreateOpen(string name, int squares)` | Makes a grid that accepts everything. `name` — Its name. `squares` — How many squares it has. **Returns** The grid. |

```csharp
var bag = ThingGridRule.CreateOpen("bag", 12);
```

## ThingMove

[Source](../../src/Shvlchck.Inventory/ThingGridRule.cs) · [AI guide](../man/AI-Guide.md#things-in-a-bag-and-a-chest)

`readonly record struct ThingMove(ThingStack Stack, int From, int To)`

Something that somebody wants to move from one grid to another, for `ThingGrids.Allows`. `Stack` — What moves, and how many of it. `From` — The number of the grid in which it is. `To` — The number of the grid to which it goes.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## ThingGrids

[Source](../../src/Shvlchck.Inventory/ThingGrids.cs) · [AI guide](../man/AI-Guide.md#things-in-a-bag-and-a-chest)

`sealed class ThingGrids`

Grids of squares with things in them, and everything that can be done with these. It knows no pictures, and not what a thing does. A move happens completely or not at all, and nothing is ever lost or doubled. Only `List`, `Restore` and `Sort` make garbage, so things can be picked up while playing.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `ThingGrids(IReadOnlyDictionary<string, ThingRule> things, IReadOnlyList<ThingGridRule> grids)` | Makes empty grids. `things` — All things that there are, by their names. `grids` — The grids. Each needs a name of its own. `ArgumentException` — Thrown when two grids have the same name. `ArgumentNullException` if `things` is null. `ArgumentNullException` if `grids` is null. |
| `IReadOnlyList<ThingGridRule> Grids { get; }` | Gets the grids, in the order of their numbers. |
| `int ChangeCount { get; }` | Gets a number that goes up with every change, so that others notice when to look again. |
| `Func<ThingMove, bool>? Allows { get; set; }` | Gets or sets a question that the game answers before something goes from one grid to another, such as whether somebody can pay for it in a shop. Null allows everything. It is asked for both things when two change places, and never for a move inside one grid. It only answers. Take the price after a move with the answer `MoveAnswer.Done`. |
| `ThingStack this[SquarePlace place] { get; }` | Gets what lies in a square. Look at `ThingStack.IsEmpty` first. `place` — The square. |
| `ReadOnlySpan<ThingStack> GetSquares(int grid)` | Gives everything in a grid, square by square. Do not keep it beyond the next change. `grid` — The number of the grid. **Returns** Its squares. |
| `ThingRule GetRule(string thing)` | Gives what the rules know about a thing. `thing` — Its name. `ArgumentException` — Thrown when there is no such thing. **Returns** The rule. |
| `int Count(int grid, string thing)` | Counts how many of a thing are in a grid, whatever variant they are. `grid` — The number of the grid. `thing` — The name of the thing. **Returns** How many there are. |
| `SquarePlace? Find(int grid, string thing)` | Finds the first square of a grid with a thing in it, or null. `grid` — The number of the grid. `thing` — The name of the thing. **Returns** The square, or null when the thing is not in the grid. |
| `MoveAnswer CheckMove(SquarePlace from, SquarePlace to)` | Says what `Move` would answer, and changes nothing. `from` — The square from which it goes. `to` — The square to which it goes. **Returns** Whether it happens, or why not. |
| `MoveAnswer Move(SquarePlace from, SquarePlace to)` | Moves everything from one square to another. Two different things change places. Two of the same are put together: the other square gets full, and what does not fit stays where it was. `from` — The square from which it goes. `to` — The square to which it goes. **Returns** Whether it happens, or why not. |
| `MoveAnswer Send(SquarePlace from, int grid)` | Sends everything in a square to another grid: first to others of the same, then into empty squares. Where the squares are for certain kinds and all that would accept it are taken, it changes places with the first of them, such as new boots with old ones. It never sends only a part, which `Move` does. `from` — The square from which it goes. `grid` — The number of the grid to which it goes. **Returns** Whether it happened, or why not. |
| `MoveAnswer Halve(SquarePlace place)` | Puts half of what is in a square into the first empty square of the same grid. Of an odd number, the larger half stays. `place` — The square. **Returns** Whether it happened, or why not. |
| `MoveAnswer Sort(int grid)` | Puts everything in a grid together and in order, with the empty squares at the end. `grid` — The number of the grid. **Returns** Whether it happened, or why not. |
| `MoveAnswer Add(int grid, in ThingStack stack)` | Puts something new into a grid, such as what somebody picks up. `grid` — The number of the grid. `stack` — What to put in, and how many of it. **Returns** Whether it is in now. If not all of it fits, nothing is. |
| `MoveAnswer Take(SquarePlace place, out ThingStack taken)` | Takes everything out of a square, such as to put it on the ground. `place` — The square. `taken` — What was in it, when the answer is that it happened. **Returns** Whether it happened, or why not. |
| `MoveAnswer Remove(int grid, string thing, int count)` | Uses up or pays with things of a grid. The last squares are emptied first. One stays in each square that must not become empty, and cannot be paid with. `grid` — The number of the grid. `thing` — The name of the thing. `count` — How many to take. **Returns** Whether that many could be taken, or why not. If not, nothing changes. `ArgumentOutOfRangeException` if `count` is negative. |
| `int CountRoom(int grid, in ThingStack stack)` | Counts how many of something would still fit into a grid. `grid` — The number of the grid. `stack` — What it is. How many there are does not matter. **Returns** How many. |
| `IReadOnlyList<PlacedThing> List()` | Lists everything, for a saved game. **Returns** What lies in every square that is not empty. |
| `IReadOnlyList<PlacedThing> Restore(IEnumerable<PlacedThing> list)` | Puts everything where it was, in place of what is here now. The rules can have changed since it was saved. What does not fit into its square any more goes into another one of its grid, and then into the other grids, but only into those that accept everything in every square. So nothing is put on by itself, also when the place for it is free. `list` — What `List` gave. **Returns** What does not exist any more, or found no place. It is in no grid now, so decide what happens to it, or it is lost. `ArgumentNullException` if `list` is null. |

Given `ThingGrids grids, SquarePlace from, SquarePlace to`.

```csharp
MoveAnswer answer = grids.Move(from, to);
```

## ThingStack

[Source](../../src/Shvlchck.Inventory/ThingStack.cs) · [AI guide](../man/AI-Guide.md#things-in-a-bag-and-a-chest)

`readonly record struct ThingStack(string Thing, int Count = 1, string? Variant = null)`

What lies in one square: a thing, and how many of it. A square without anything in it has the default of this. `Thing` — The name of the thing. `Count` — How many there are. `Variant` — What makes this one different from others with the same name, such as `plus-3` for a sword that was found with +3. The rules do not know what it means, but they never put two different ones together. Null is the usual one.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

| Member | What it does |
| --- | --- |
| `bool IsEmpty { get; }` | Gets whether nothing is there. |
| `bool IsLike(in ThingStack other)` | Finds out whether both can lie in the same square. `other` — The other one. **Returns** Whether they are the same thing and the same variant. |

## SquarePlace

[Source](../../src/Shvlchck.Inventory/ThingStack.cs) · [AI guide](../man/AI-Guide.md#things-in-a-bag-and-a-chest)

`readonly record struct SquarePlace(int Grid, int Square)`

One square of one grid. `Grid` — The number of the grid, counted from 0. `Square` — The number of the square in it, counted from 0.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## PlacedThing

[Source](../../src/Shvlchck.Inventory/ThingStack.cs) · [AI guide](../man/AI-Guide.md#things-in-a-bag-and-a-chest)

`sealed record PlacedThing(string Grid, int Square, ThingStack Stack)`

What lies where, for a saved game. `Grid` — The name of the grid. `Square` — The number of the square in it, counted from 0. `Stack` — What lies there.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

***

❰ [Back to the API reference](README.md)
