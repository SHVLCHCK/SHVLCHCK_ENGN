❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Battles</h1>

</div>

Runs battles in turns on a grid. A game can preview a command before it lets a fighter move or attack. It uses [Shvlchck.Core](Shvlchck.Core.md), [Shvlchck.Grids](Shvlchck.Grids.md), [Shvlchck.TurnPlanning](Shvlchck.TurnPlanning.md).

| Type | What it does |
| --- | --- |
| [Battle](#battle) | A battle in turns on a grid. |
| [BattlePlace](#battleplace) | A tile where a fighter can go. |
| [BattleAction](#battleaction) | Something that a fighter can do to somebody in a battle, for data files. |
| [ActionWay](#actionway) | How an action gets to its target, for data files. |
| [ActionTarget](#actiontarget) | Who an action is for, for data files. |
| [BattleCondition](#battlecondition) | Something that lasts for some turns, such as being dazed, for data files. |
| [BattleChooser](#battlechooser) | Lets a player choose who does what in a battle, with the mouse, the keys or a gamepad. |
| [BattleChooserInput](#battlechooserinput) | What the player does in one step to choose in a battle, for `BattleChooser.Step`. |
| [BattleCommand](#battlecommand) | Something that one side of a battle wants to do. |
| [BattleCommandKind](#battlecommandkind) | What a `BattleCommand` does. |
| [BattleEnd](#battleend) | Why a battle is over. |
| [BattleEvent](#battleevent) | Something that happened in a battle, for pictures and sounds. |
| [BattleEventKind](#battleeventkind) | What a `BattleEvent` is about. |
| [BattleFighter](#battlefighter) | Somebody who takes part in a battle. |
| [LastingCondition](#lastingcondition) | A condition that a fighter has. |
| [BattleFile](#battlefile) | One battle: its map, who stands where, who comes later, and what it is about. |
| [BattleAim](#battleaim) | What a battle is about, for data files. |
| [AimKind](#aimkind) | What the heroes have to do in a battle, for data files. |
| [BattleTile](#battletile) | What one character in the drawing of a battle is, for data files. |
| [BattleArrival](#battlearrival) | Somebody who comes later into a battle, for data files. |
| [BattleForecast](#battleforecast) | What commands would do, or why they are not allowed. |
| [BattleEffect](#battleeffect) | What would be different for a fighter. |
| [BattleOpponent](#battleopponent) | Plays a side of a battle. |
| [BattleRefusal](#battlerefusal) | Why something is not allowed in a battle. |
| [BattleSide](#battleside) | One of the two sides of a battle, for data files. |
| [BattleLevel](#battlelevel) | How hard a battle is, for data files. |
| [BattleTurns](#battleturns) | Lets a player and the computer take turns in a battle. |
| [FightersFile](#fightersfile) | Everybody who can fight in the battles of a game: how much they can take, how far they go, and what they can do. |
| [BattleFighterKind](#battlefighterkind) | One kind of fighter, for data files. |
| [OpponentSettings](#opponentsettings) | How the computer plays, for data files. |
| [ThinkingSettings](#thinkingsettings) | How far the computer looks, and how careful it is, for data files. |
| [BattleWorth](#battleworth) | What is good for a side, as numbers that the computer adds up, for data files. |
| [SavedBattle](#savedbattle) | A battle that was written down in the middle, for a saved game. |
| [SavedFighter](#savedfighter) | A fighter in a `SavedBattle`. |

## Battle

[Source](../../src/Shvlchck.Battles/Battle.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`sealed class Battle`

A battle in turns on a grid. It knows the rules and draws nothing: the game asks what is possible and what would come of it, gives a `BattleCommand`, and shows the events that come back. Within a turn, the fighters of a side act in any order. Each of them can go once and then do one action. When nobody of a side can do anything more, the turn passes by itself. There is no chance, so everything happens exactly as `Foresee` says.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `Battle(FightersFile fighters, BattleFile battle, BattleLevel level = BattleLevel.Normal)` | Begins a battle. `fighters` — Who can fight, from `FightersFile.Load`. `battle` — The battle, from `BattleFile.Load` with the same fighters. `level` — How hard it is. `ArgumentNullException` if `fighters` is null. `ArgumentNullException` if `battle` is null. |
| `BattleLevel Level { get; }` | Gets how hard the battle is. |
| `BattleAim Aim { get; }` | Gets what the battle is about. |
| `int Columns { get; }` | Gets how many tiles the map is wide. |
| `int Rows { get; }` | Gets how many tiles the map is high. |
| `int Round { get; }` | Gets the number of the round, from 1 to the last one. |
| `BattleSide Turn { get; }` | Gets the side whose turn it is. |
| `BattleEnd End { get; }` | Gets why the battle is over, or `BattleEnd.None` while it goes on. |
| `BattleSide? Winner { get; }` | Gets who has won, or null while the battle goes on. |
| `IReadOnlyList<BattleFighter> Fighters { get; }` | Gets everybody who takes part on this level, also those who are out or come later. The place in the list is the number of the fighter. |
| `static Battle Continue(FightersFile fighters, BattleFile battle, SavedBattle saved)` | Goes on with a battle that was written down. `fighters` — The same fighters as before. `battle` — The same battle as before. `saved` — What `Save` gave. `ShvlchckException` — Thrown when what was written down does not fit this battle any more. The message says why. **Returns** The battle. `ArgumentNullException` if `saved` is null. |
| `SavedBattle Save()` | Writes the battle down, so that it can go on later. It can be a part of a saved game. **Returns** Everything that can change in the battle. |
| `BattleRefusal Check(BattleCommand command)` | Says whether a command is allowed now. `command` — The command. **Returns** The reason why not, or `BattleRefusal.None`. |
| `BattleForecast Foresee(params ReadOnlySpan<BattleCommand> commands)` | Says exactly what some commands would do, one after the other, without doing them. It stops before the turn passes to the other side, unless one of them ends the turn. `commands` — The commands, such as going somewhere and doing an action there. **Returns** What would happen, or why it is not allowed. |
| `IReadOnlyList<BattleEvent> Do(BattleCommand command)` | Does something. When nobody of the side can do anything more, the other side begins its turn. `command` — The command. `Check` must allow it. `InvalidOperationException` — Thrown when the command is not allowed. Nothing has changed then. **Returns** What happened, in its order. |
| `IReadOnlyList<BattleCommand> ListCommands()` | Lists every command that is allowed now, always in the same order. **Returns** The commands. The list is empty when the battle is over. |
| `void ListPlaces(int fighter, List<BattlePlace> found)` | Lists where a fighter can go now, the nearest first. `fighter` — The number of the fighter. `found` — The list. What was in it is gone. It stays empty when the fighter cannot go. `ArgumentNullException` if `found` is null. |
| `void CopyWay(int fighter, GridPlace place, List<GridPlace> way)` | Finds the way that a fighter takes to a place. `fighter` — The number of the fighter. `place` — One of the places of `ListPlaces`. `way` — The list for the way, from where the fighter stands to the place, with both. What was in it is gone. |
| `BattleFighter? FindFighterAt(GridPlace tile)` | Finds who stands on a tile. `tile` — Any tile, also one outside the map. **Returns** The fighter, or null when nobody stands there. |
| `BattleTile GetTile(GridPlace tile)` | Says what the file has for a tile. `tile` — A tile of the map. `ArgumentException` — Thrown when the tile is outside the map. **Returns** What the legend says about it. |
| `void ReportState(GameState state)` | Writes the whole battle into the state of a game, for somebody who cannot see the picture. `state` — The state, or a group of it. `ArgumentNullException` if `state` is null. |

Given `GameData data`.

```csharp
var fighters = FightersFile.Load(data, "fighters.json");
var rules = BattleFile.Load(data, "battle.json", fighters);
var battle = new Battle(fighters, rules);
```

## BattlePlace

[Source](../../src/Shvlchck.Battles/Battle.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`readonly record struct BattlePlace(GridPlace Place, bool IsRun)`

A tile where a fighter can go. `Place` — The tile. `IsRun` — Whether the fighter has to run there, and can do nothing else in this turn.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## BattleAction

[Source](../../src/Shvlchck.Battles/BattleAction.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`sealed record BattleAction`

Something that a fighter can do to somebody in a battle, for data files.

Create it with `new BattleAction { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required ActionWay Way { get; init; }` | Gets how it gets to its target. |
| `ActionTarget? For { get; init; }` | Gets who it is for, or null for the others. Leave it out for the other side. With 'self' it is always left out. |
| `int? Reach { get; init; }` | Gets how many tiles a throw or a charge reaches, or null when it needs none. In a data file, minimum `1`, maximum `100`. |
| `int? Damage { get; init; }` | Gets how much health it takes, or null for none. In a data file, minimum `1`, maximum `9999`. |
| `int? MoreDamageTogether { get; init; }` | Gets how much more it takes when another one of the same kind is beside the target, or null for no more. In a data file, minimum `1`, maximum `9999`. |
| `int? Heals { get; init; }` | Gets how much health it gives, or null for none. In a data file, minimum `1`, maximum `9999`. |
| `int? PushTiles { get; init; }` | Gets how far it pushes the target away, or null when it does not push. In a data file, minimum `1`, maximum `100`. |
| `int? DamageWhenPushedAgainst { get; init; }` | Gets how much more health it takes when the target is pushed against something, or null for none. In a data file, minimum `1`, maximum `9999`. |
| `string? Condition { get; init; }` | Gets the name of the condition that the target gets, or null for none. |
| `string? ConditionAtWall { get; init; }` | Gets the name of the condition that a charge against a wall brings, or null when nobody charges against one. Without it, a charge that would end at a wall is not allowed. |
| `int? Uses { get; init; }` | Gets how often each fighter can do it in a battle, or null for always. Leave it out for always. In a data file, minimum `1`, maximum `99`. |

## ActionWay

[Source](../../src/Shvlchck.Battles/BattleAction.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`enum ActionWay`

How an action gets to its target, for data files.

Use `ActionWay.Beside` or another value below.

| Value | What it does |
| --- | --- |
| `Beside = 0` | The target is on the next tile, and not slanting. |
| `Throw = 1` | It flies along a free line. |
| `Charge = 2` | Whoever does it runs straight at the target, and stays there. |
| `Self = 3` | It is for whoever does it. |

## ActionTarget

[Source](../../src/Shvlchck.Battles/BattleAction.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`enum ActionTarget`

Who an action is for, for data files.

Use `ActionTarget.Others` or another value below.

| Value | What it does |
| --- | --- |
| `Others = 0` | The other side. |
| `Friends = 1` | The own side, but not whoever does it. |

## BattleCondition

[Source](../../src/Shvlchck.Battles/BattleAction.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`sealed record BattleCondition`

Something that lasts for some turns, such as being dazed, for data files. A turn counts for a fighter who could still do something in it. So whoever is dazed by the other side misses the next turn, and whoever does something for themselves has it until the end of their next turn. Getting the same condition again does not add up: the longer one counts.

Create it with `new BattleCondition { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required int Turns { get; init; }` | Gets for how many turns of the fighter it lasts. In a data file, minimum `1`, maximum `99`. |
| `bool? MissesTurn { get; init; }` | Gets whether the fighter can do nothing at all. |
| `bool? CannotGo { get; init; }` | Gets whether the fighter cannot go. |
| `int? MoreSteps { get; init; }` | Gets how many more steps the fighter has, or null for no change. In a data file, minimum `-100`, maximum `100`. |
| `int? MoreDamage { get; init; }` | Gets how much more health the fighter takes with each action, or null for no change. In a data file, minimum `-9999`, maximum `9999`. |
| `int? MoreDamageTaken { get; init; }` | Gets how much more health the fighter loses by each action, or null for no change. In a data file, minimum `-9999`, maximum `9999`. |

## BattleChooser

[Source](../../src/Shvlchck.Battles/BattleChooser.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`sealed class BattleChooser`

Lets a player choose who does what in a battle, with the mouse, the keys or a gamepad. It says all the time what a confirmation would do now, so that a game can show it before. It draws nothing and changes nothing in the battle. `Step` gives the commands that the player confirmed, and the game does them with `Battle.Do`. Pointing means: at a free tile: go there at somebody whom the action is for: do it, and go to the nearest tile for it first when that is needed at the fighter: do the action that is only for themselves, or do nothing more in this turn at a friend whom the action is not for, or who needs nothing: choose that friend

Use the constructor below.

| Member | What it does |
| --- | --- |
| `BattleChooser(Battle battle, GridPointerSettings settings, BattleSide side = BattleSide.Heroes)` | Creates a chooser. `battle` — The battle. `settings` — How the pointer moves while a direction is held. `side` — The side of the player. `ArgumentNullException` if `battle` is null. |
| `BattleSide Side { get; }` | Gets the side of the player. |
| `bool IsTurn { get; }` | Gets whether it is the turn of the player. |
| `GridPlace? Tile { get; }` | Gets the tile that the player points at, or null when the mouse is not over the map. |
| `bool IsLedByMouse { get; }` | Gets whether the mouse was used last, and not the keys or a gamepad. |
| `BattleFighter? Fighter { get; }` | Gets the chosen fighter, or null. |
| `string? Action { get; }` | Gets the name of the chosen action, or null when nobody is chosen who has one. |
| `IReadOnlyList<BattlePlace> Places { get; }` | Gets where the chosen fighter can go, the nearest first. |
| `IReadOnlyList<int> Targets { get; }` | Gets the numbers of those whom the chosen action can get at in this turn, also after going. |
| `IReadOnlyList<BattleCommand> Commands { get; }` | Gets what a confirmation would do now. Going and acting are two commands. It is empty when it would do nothing. |
| `IReadOnlyList<GridPlace> Way { get; }` | Gets the way that the fighter would take, with both ends, or nothing. |
| `BattleForecast? Forecast { get; }` | Gets exactly what `Commands` would do, or null when there are none. |
| `BattleRefusal Refusal { get; }` | Gets why a confirmation would do nothing, or `BattleRefusal.None` when it would or when nothing was asked for. |
| `BattleFighter? FriendToChoose { get; }` | Gets the friend whom a confirmation would choose, or null. |
| `IReadOnlyList<BattleCommand> Step(in BattleChooserInput input, float stepSeconds)` | Lets the player choose. Call it once in every step, also while the other side has its turn. `input` — What the player does. `stepSeconds` — How long the step is. **Returns** What the game has to do now, one after the other, or nothing. |
| `bool ChooseFighter(int fighter)` | Chooses a fighter, such as when their picture beside the map was clicked. `fighter` — The number of the fighter. **Returns** Whether it is somebody of the player who can do something now. Otherwise nothing changes. |
| `bool ChooseAction(string action)` | Chooses an action of the chosen fighter, such as when its button was clicked. `action` — The name of the action. **Returns** Whether the fighter has it. Otherwise nothing changes. |

Given `BattleChooser chooser, BattleChooserInput input, float stepSeconds`.

```csharp
chooser.Step(input, stepSeconds);
var preview = chooser.Forecast;
```

## BattleChooserInput

[Source](../../src/Shvlchck.Battles/BattleChooserInput.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`readonly record struct BattleChooserInput`

What the player does in one step to choose in a battle, for `BattleChooser.Step`.

Use `new BattleChooserInput()`.

| Member | What it does |
| --- | --- |
| `GridPointerInput Pointer { get; init; }` | Gets how the player points at a tile. |
| `bool IsConfirmed { get; init; }` | Gets whether the player confirms, with a click or a button. |
| `bool IsCancelled { get; init; }` | Gets whether the player wants to go back: to take back a way, or to let go of the fighter. |
| `int StepsToAction { get; init; }` | Gets 1 for the next action of the fighter, -1 for the one before, and 0 for neither. |
| `int StepsToFighter { get; init; }` | Gets 1 for the next fighter who can still do something, -1 for the one before, and 0 for neither. |
| `bool EndsTurn { get; init; }` | Gets whether the player ends the turn. |

## BattleCommand

[Source](../../src/Shvlchck.Battles/BattleCommand.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`readonly record struct BattleCommand`

Something that one side of a battle wants to do. Make one with the methods of this type.

Create it with `new BattleCommand { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required BattleCommandKind Kind { get; init; }` | Gets what it is. |
| `int Fighter { get; init; }` | Gets the number of the fighter who does it. It means nothing for the end of a turn. |
| `GridPlace Place { get; init; }` | Gets where the fighter goes. It means something only for going. |
| `string? Action { get; init; }` | Gets the name of the action, or null when it is no action. |
| `int Target { get; init; }` | Gets the number of the fighter to whom the action is done. It means something only for an action. |
| `static BattleCommand Go(int fighter, GridPlace place)` | Lets a fighter go somewhere. They can go once in a turn, before their action. `fighter` — The number of the fighter. `place` — The tile. Somebody large stands there with the lower left tile. **Returns** The command. |
| `static BattleCommand Act(int fighter, string action, int target)` | Lets a fighter do an action. After it, they are finished in this turn. `fighter` — The number of the fighter. `action` — The name of the action. `target` — The number of the fighter to whom it is done. For 'self' it is the fighter's own number. **Returns** The command. |
| `static BattleCommand Finish(int fighter)` | Lets a fighter do nothing more in this turn. `fighter` — The number of the fighter. **Returns** The command. |
| `static BattleCommand TakeBack(int fighter)` | Puts a fighter back to where they were before they went in this turn. `fighter` — The number of the fighter. **Returns** The command. |
| `static BattleCommand EndTurn()` | Ends the turn of the side, whoever could still do something. **Returns** The command. |

Given `Battle battle, int fighter, GridPlace tile`.

```csharp
var move = BattleCommand.Go(fighter, tile);
var preview = battle.Foresee(move);
```

## BattleCommandKind

[Source](../../src/Shvlchck.Battles/BattleCommand.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`enum BattleCommandKind`

What a `BattleCommand` does.

Use `BattleCommandKind.Go` or another value below.

| Value | What it does |
| --- | --- |
| `Go = 0` | A fighter goes. |
| `Act = 1` | A fighter does an action. |
| `Finish = 2` | A fighter does nothing more in this turn. |
| `TakeBack = 3` | A fighter goes back to where they were. |
| `EndTurn = 4` | The turn is over. |

## BattleEnd

[Source](../../src/Shvlchck.Battles/BattleEnd.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`enum BattleEnd`

Why a battle is over.

Use `BattleEnd.None` or another value below.

| Value | What it does |
| --- | --- |
| `None = 0` | It goes on. |
| `EnemiesAreOut = 1` | No enemy is left, and none comes later. The heroes win. |
| `HeldOut = 2` | The heroes held out until the last round was over. They win. |
| `HeroesAreOut = 3` | No hero is left, and none comes later. The enemies win. |
| `ProtectedIsOut = 4` | Whoever had to be kept safe is out. The enemies win. |
| `RoundsRanOut = 5` | The last round was over before all enemies were out. The enemies win. |

## BattleEvent

[Source](../../src/Shvlchck.Battles/BattleEvent.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`readonly record struct BattleEvent`

Something that happened in a battle, for pictures and sounds. They come in the order in which they happened.

Create it with `new BattleEvent { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `const int Nobody = BattleState.Nobody` | The number that `Fighter` has when it is about nobody. |
| `required BattleEventKind Kind { get; init; }` | Gets what happened. It says which of the others mean something. |
| `required int Fighter { get; init; }` | Gets the number of the fighter whom it happened to, or `Nobody`. |
| `int Target { get; init; }` | Gets the number of the fighter who is the target of an action. |
| `int Health { get; init; }` | Gets how much health it was. |
| `GridPlace From { get; init; }` | Gets where the fighter was before. |
| `GridPlace To { get; init; }` | Gets where the fighter is now. |
| `string? Name { get; init; }` | Gets the name of the action or of the condition, or null. |
| `BattleSide Side { get; init; }` | Gets the side whose turn begins, or that has won. |

## BattleEventKind

[Source](../../src/Shvlchck.Battles/BattleEvent.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`enum BattleEventKind`

What a `BattleEvent` is about.

Use `BattleEventKind.Went` or another value below.

| Value | What it does |
| --- | --- |
| `Went = 0` | The fighter went from `BattleEvent.From` to `BattleEvent.To`. |
| `WentBack = 1` | The fighter took back where they went, and is at `BattleEvent.To` again. |
| `Acted = 2` | The fighter does the action `BattleEvent.Name` to `BattleEvent.Target`. What comes of it follows. |
| `Charged = 3` | The fighter ran from `BattleEvent.From` to `BattleEvent.To` as a part of their action. |
| `HitWall = 4` | The fighter ran against a wall, and the action ends there. |
| `LostHealth = 5` | The fighter lost `BattleEvent.Health`. |
| `GotHealth = 6` | The fighter got `BattleEvent.Health` back. |
| `WasPushed = 7` | The fighter was pushed from `BattleEvent.From` to `BattleEvent.To`. |
| `WasPushedAgainst = 8` | The fighter was pushed against a wall or somebody. Whatever health that took follows. |
| `ConditionBegan = 9` | The condition `BattleEvent.Name` began, or lasts longer now. |
| `ConditionEnded = 10` | The condition `BattleEvent.Name` is over. |
| `WentOut = 11` | The fighter has no health left, and is off the map. |
| `Arrived = 12` | The fighter came into the battle at `BattleEvent.To`. |
| `TurnBegan = 13` | The turn of `BattleEvent.Side` began. |
| `Ended = 14` | The battle is over, and `BattleEvent.Side` has won. |

## BattleFighter

[Source](../../src/Shvlchck.Battles/BattleFighter.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`sealed class BattleFighter`

Somebody who takes part in a battle. It always says how things are now.

Get it from `Battle.Fighters`.

| Member | What it does |
| --- | --- |
| `int Number { get; }` | Gets the number, which is the place in `Battle.Fighters`. |
| `string Name { get; }` | Gets the name of the kind of fighter, from the file. |
| `BattleFighterKind Kind { get; }` | Gets the settings of the kind of fighter. |
| `BattleSide Side { get; }` | Gets the side. |
| `int Health { get; }` | Gets how much health is left. |
| `GridArea Area { get; }` | Gets the tiles where the fighter stands. It means nothing while `IsHere` is false. |
| `bool IsHere { get; }` | Gets whether the fighter is on the map. |
| `bool IsOut { get; }` | Gets whether the fighter has no health left. |
| `int ComesInRound { get; }` | Gets the round in which a fighter comes who is not here yet. It can be later when somebody stands in the way. |
| `bool HasGone { get; }` | Gets whether the fighter went already in this turn. |
| `bool CanAct { get; }` | Gets whether the fighter can still do something in this turn. |
| `int Steps { get; }` | Gets how many steps the fighter can go in a turn before an action, with all conditions. |
| `IReadOnlyList<LastingCondition> Conditions { get; }` | Gets the conditions of the fighter, with the turns that are left. |
| `int? GetUsesLeft(string action)` | Says how often the fighter can still do an action in this battle. `action` — The name of the action. `ArgumentException` — Thrown when the fighter does not have this action. **Returns** The number, or null when there is no limit. |

## LastingCondition

[Source](../../src/Shvlchck.Battles/BattleFighter.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`readonly record struct LastingCondition(string Name, int TurnsLeft)`

A condition that a fighter has. `Name` — Its name, from the file. `TurnsLeft` — How many ends of the fighter's own turns it still lasts.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## BattleFile

[Source](../../src/Shvlchck.Battles/BattleFile.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`sealed record BattleFile`

One battle: its map, who stands where, who comes later, and what it is about. It comes from a file in the game's data, such as `battle.json`. The format is `schemas/battle.schema.json`. Who the fighters are is in a `FightersFile`, so that several battles can share them.

Load it with `BattleFile.Load`.

| Member | What it does |
| --- | --- |
| `required BattleAim Aim { get; init; }` | Gets what the battle is about. |
| `required IReadOnlyDictionary<string, BattleTile> Legend { get; init; }` | Gets what each character of `Rows` is. |
| `required IReadOnlyList<string> Rows { get; init; }` | Gets the map as a drawing made of text, with one text for each row of tiles, from the top to the bottom. |
| `IReadOnlyList<BattleArrival>? Arrivals { get; init; }` | Gets who comes later, or null for nobody. Leave it out when everybody is there from the beginning. |
| `static BattleFile Load(GameData data, string fileName, FightersFile fighters)` | Reads the file, and finds everything that cannot work, also together with the fighters. `data` — The game's data. `fileName` — The file, such as `battle.json`. `fighters` — Who can fight. `ShvlchckException` — Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how to correct them. **Returns** The battle, for the constructor of `Battle`. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `fighters` is null. |

## BattleAim

[Source](../../src/Shvlchck.Battles/BattleFile.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`sealed record BattleAim`

What a battle is about, for data files. Whatever it is about, the heroes win when nobody of the others is left, and lose when nobody of theirs is. Whoever has not arrived yet counts as somebody.

Create it with `new BattleAim { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required AimKind Kind { get; init; }` | Gets what the heroes have to do. |
| `required int LastRound { get; init; }` | Gets the last round. In a data file, minimum `1`, maximum `999`. |
| `string? Fighter { get; init; }` | Gets the name of the kind of fighter that has to be kept safe, or null. |

## AimKind

[Source](../../src/Shvlchck.Battles/BattleFile.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`enum AimKind`

What the heroes have to do in a battle, for data files.

Use `AimKind.DriveOff` or another value below.

| Value | What it does |
| --- | --- |
| `DriveOff = 0` | Beat everybody before the last round is over. |
| `HoldOut = 1` | Still have somebody when the last round is over. |
| `KeepSafe = 2` | The same as `HoldOut`, but one fighter must not go out. |

## BattleTile

[Source](../../src/Shvlchck.Battles/BattleFile.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`sealed record BattleTile`

What one character in the drawing of a battle is, for data files.

Use `new BattleTile()`.

| Member | What it does |
| --- | --- |
| `int? Steps { get; init; }` | Gets how many steps it takes to enter the tile, or null for one. Leave it out for 1. In a data file, minimum `1`, maximum `100`. |
| `bool? IsClosed { get; init; }` | Gets whether nobody can enter the tile. |
| `bool? StopsThrows { get; init; }` | Gets whether nothing can be thrown over the tile. |
| `string? Fighter { get; init; }` | Gets the name of the kind of fighter that begins here, or null for nobody. |
| `BattleSide? Side { get; init; }` | Gets the side of the fighter, or null for the heroes. Leave it out for the heroes. |
| `string? Mark { get; init; }` | Gets a name for the tile, or null. |

## BattleArrival

[Source](../../src/Shvlchck.Battles/BattleFile.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`sealed record BattleArrival`

Somebody who comes later into a battle, for data files.

Create it with `new BattleArrival { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required int Round { get; init; }` | Gets the round in which they come. In a data file, minimum `1`, maximum `999`. |
| `required string Mark { get; init; }` | Gets the mark of the map where they come. |
| `required string Fighter { get; init; }` | Gets the name of the kind of fighter. |
| `BattleSide? Side { get; init; }` | Gets their side, or null for the enemies. Leave it out for the enemies. |
| `IReadOnlyList<BattleLevel>? Levels { get; init; }` | Gets the levels on which they come, or null for all. Leave it out for all levels. |

## BattleForecast

[Source](../../src/Shvlchck.Battles/BattleForecast.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`sealed class BattleForecast`

What commands would do, or why they are not allowed.

Get it from `Battle.Foresee`.

| Member | What it does |
| --- | --- |
| `BattleRefusal Refusal { get; }` | Gets why it is not allowed, or `BattleRefusal.None`. |
| `bool IsAllowed { get; }` | Gets whether it is allowed. |
| `IReadOnlyList<BattleEvent> Events { get; }` | Gets what would happen, in its order. It is empty when it is not allowed. |
| `IReadOnlyList<BattleEffect> Effects { get; }` | Gets what would be different afterwards, for each fighter to whom something happens. |

## BattleEffect

[Source](../../src/Shvlchck.Battles/BattleForecast.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`sealed record BattleEffect(int Fighter, int HealthBefore, int HealthAfter, GridPlace From, GridPlace To, IReadOnlyList<string> NewConditions)`

What would be different for a fighter. `Fighter` — The number of the fighter. `HealthBefore` — How much health the fighter has now. `HealthAfter` — How much it would be. With 0, the fighter would be out. `From` — Where the fighter stands now. `To` — Where the fighter would stand. `NewConditions` — The names of the conditions that would begin or last longer.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

| Member | What it does |
| --- | --- |
| `bool IsOut { get; }` | Gets whether the fighter would be out. |

## BattleOpponent

[Source](../../src/Shvlchck.Battles/BattleOpponent.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`sealed class BattleOpponent`

Plays a side of a battle. It thinks a little in each step of the game, so that the picture never stops, and then has the commands for the whole turn. It counts situations and not time. So the same battle and the same random numbers give the same commands on every computer. How far it looks and how careful it is comes from `FightersFile.Opponent`, or from the usual numbers.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `const int UsualSituationsPerStep = 500` | How many situations it looks at in one step when the game does not say another number. |
| `BattleOpponent(Battle battle, RandomNumbers random, BattleLevel? level = null)` | Creates somebody who can play any side of a battle. `battle` — The battle. `random` — Chooses between plans that are almost equally good. `level` — How well it plays, or null for the level of the battle. `ArgumentNullException` if `battle` is null. `ArgumentNullException` if `random` is null. |
| `bool IsReady { get; }` | Gets whether it has finished thinking. Then `Commands` has its turn. |
| `IReadOnlyList<BattleCommand> Commands { get; }` | Gets everything that it does in its turn, in the right order. Give them to `Battle.Do` one after the other. Reading this before `IsReady` throws `InvalidOperationException`. |
| `int SituationCount { get; }` | Gets how many situations it has looked at in this turn. |
| `void Begin()` | Begins to think about the turn of the side whose turn it is. Nothing may be done in the battle until it is ready. `InvalidOperationException` — Thrown when the battle is over. |
| `void Step(int mostSituations = UsualSituationsPerStep)` | Goes on thinking. Call it once in each step of the game until `IsReady` is true. `mostSituations` — How many situations it may look at now. More is done sooner, but each step takes longer. `InvalidOperationException` — Thrown when `Begin` was not called before. |

Given `BattleOpponent opponent`.

```csharp
opponent.Begin();
opponent.Step();
```

## BattleRefusal

[Source](../../src/Shvlchck.Battles/BattleRefusal.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`enum BattleRefusal`

Why something is not allowed in a battle. The game shows its own words for it.

Use `BattleRefusal.None` or another value below.

| Value | What it does |
| --- | --- |
| `None = 0` | It is allowed. |
| `BattleIsOver = 1` | The battle is over. |
| `NobodyThere = 2` | There is no fighter with this number. |
| `NotTheirTurn = 3` | The other side has the turn. |
| `IsOut = 4` | The fighter, or the target, is out. |
| `IsNotHereYet = 5` | The fighter, or the target, comes later. |
| `MissesTurn = 6` | A condition such as being dazed lets the fighter do nothing. |
| `IsFinished = 7` | The fighter has done everything in this turn. |
| `HasGone = 8` | The fighter went already in this turn. |
| `HasNotGone = 9` | The fighter did not go in this turn, so there is nothing to take back. |
| `HasRun = 10` | The fighter ran, and can do nothing else in this turn. |
| `CannotGo = 11` | A condition such as being held lets the fighter not go. |
| `StandsThere = 12` | The fighter stands there already. |
| `OutOfReach = 13` | The place is too far away, or no way leads there. |
| `PlaceIsTaken = 14` | Somebody else is there. |
| `DoesNotHaveAction = 15` | The fighter does not have this action. |
| `NoUsesLeft = 16` | The action was used as often as it can be. |
| `TargetIsSelf = 17` | The action is not for whoever does it. |
| `TargetIsNotSelf = 18` | The action is only for whoever does it. |
| `TargetIsFriend = 19` | The action is for the other side. |
| `TargetIsNoFriend = 20` | The action is for friends. |
| `TargetNeedsNothing = 21` | The action would change nothing, such as healing somebody who has all of their health. |
| `TargetIsNotBeside = 22` | The target is not on the next tile. |
| `TargetIsTooFar = 23` | The target is beyond the reach of the action. |
| `TargetIsNotStraightAhead = 24` | A charge goes only straight ahead. |
| `SomethingIsInTheWay = 25` | A wall stops the throw, or somebody or a wall is in the way of the charge. |

## BattleSide

[Source](../../src/Shvlchck.Battles/BattleSide.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`enum BattleSide`

One of the two sides of a battle, for data files.

Use `BattleSide.Heroes` or another value below.

| Value | What it does |
| --- | --- |
| `Heroes = 0` | The side that has the first turn, and that the aim of the battle is about. |
| `Enemies = 1` | The other side. |

## BattleLevel

[Source](../../src/Shvlchck.Battles/BattleSide.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`enum BattleLevel`

How hard a battle is, for data files.

Use `BattleLevel.Easy` or another value below.

| Value | What it does |
| --- | --- |
| `Easy = 0` | For the first try. |
| `Normal = 1` | For most people. |
| `Hard = 2` | For those who want to think. |

## BattleTurns

[Source](../../src/Shvlchck.Battles/BattleTurns.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`sealed class BattleTurns`

Lets a player and the computer take turns in a battle. It does one command after the other, and waits while the picture still shows the one before.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `BattleTurns(Battle battle, GridPointerSettings pointing, RandomNumbers random)` | Begins to play a battle. `battle` — The battle. `pointing` — How the tile moves that is pointed at. `random` — Decides what the computer does when several things are equally good. `ArgumentNullException` if `battle` is null. |
| `Battle Battle { get; }` | Gets the battle. |
| `BattleChooser Chooser { get; }` | Gets what the player chooses. |
| `bool AreOver { get; }` | Gets whether the battle has ended and nothing is left to do. |
| `bool IsThinking { get; }` | Gets whether the computer thinks. The game goes on meanwhile. |
| `int DoneCount { get; }` | Gets how many commands were done, so that others notice a change. |
| `IReadOnlyList<BattleEvent> Events { get; } = []` | Gets what happened in the last step, in its order. |
| `IReadOnlyList<GridPlace> Way { get; }` | Gets the way of whoever went in the last step, with both ends. |
| `void Step(in BattleChooserInput input, float stepSeconds, bool isShowing)` | Goes on by one step. `input` — What the player does. `stepSeconds` — How long the step is. `isShowing` — Whether the picture still shows what happened before. Then nothing new happens. |
| `void Point(in BattleChooserInput input, float stepSeconds)` | Only moves what is pointed at, such as while the player chooses a level. A button counts only when it is seen what it does. `input` — What the player does. `stepSeconds` — How long the step is. |

Given `BattleTurns turns, BattleChooserInput input, BattlePicture picture, float stepSeconds`.

```csharp
turns.Step(input, stepSeconds, picture.Show.IsShowing);
picture.Step(turns.Events, turns.Way);
```

## FightersFile

[Source](../../src/Shvlchck.Battles/FightersFile.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`sealed record FightersFile`

Everybody who can fight in the battles of a game: how much they can take, how far they go, and what they can do. It comes from a file in the game's data, such as `fighters.json`, and serves every battle of the game. The format is `schemas/fighters.schema.json`. Where they stand and what a battle is about is in a `BattleFile`. What only the game knows, such as pictures, sounds and names to show, belongs into a file of the game, under the same names.

Load it with `FightersFile.Load`.

| Member | What it does |
| --- | --- |
| `required IReadOnlyDictionary<string, BattleFighterKind> Fighters { get; init; }` | Gets the kinds of fighters by their names. |
| `required IReadOnlyDictionary<string, BattleAction> Actions { get; init; }` | Gets what fighters can do by its names. |
| `IReadOnlyDictionary<string, BattleCondition>? Conditions { get; init; }` | Gets the conditions by their names, or null for none. Leave it out when there is nothing like that. |
| `OpponentSettings? Opponent { get; init; }` | Gets how the computer plays, or null for the usual way. Leave it out for the usual way, which is good enough to begin with. |
| `static FightersFile Load(GameData data, string fileName)` | Reads the file, and finds everything that cannot work. `data` — The game's data. `fileName` — The file, such as `fighters.json`. `ShvlchckException` — Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how to correct them. **Returns** The fighters. `ArgumentNullException` if `data` is null. |
| `BattleFighterKind GetFighter(string name)` | Gives the settings of a kind of fighter. `name` — Its name. `ArgumentException` — Thrown when there is no such fighter. The message lists those that there are. **Returns** The settings. `ArgumentNullException` if `name` is null. |
| `BattleAction GetAction(string name)` | Gives the settings of an action. `name` — Its name. `ArgumentException` — Thrown when there is no such action. The message lists those that there are. **Returns** The settings. `ArgumentNullException` if `name` is null. |

## BattleFighterKind

[Source](../../src/Shvlchck.Battles/FightersFile.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`sealed record BattleFighterKind`

One kind of fighter, for data files.

Create it with `new BattleFighterKind { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required int Health { get; init; }` | Gets how much they can take. In a data file, minimum `1`, maximum `9999`. |
| `required int Steps { get; init; }` | Gets how far they go in a turn. In a data file, minimum `0`, maximum `100`. |
| `int? RunSteps { get; init; }` | Gets how far they go in a turn in which they do nothing else, or null for as far as otherwise. Leave it out when running is not faster. In a data file, minimum `1`, maximum `100`. |
| `int? Size { get; init; }` | Gets how many tiles they are wide and high, or null for one. Leave it out for one tile. In a data file, minimum `1`, maximum `5`. |
| `required IReadOnlyList<string> Actions { get; init; }` | Gets the names of what they can do. |
| `int? ImportancePercent { get; init; }` | Gets how important they are to the computer, in percent, or null for as much as everybody. Leave it out for 100. In a data file, minimum `0`, maximum `1000`. |

## OpponentSettings

[Source](../../src/Shvlchck.Battles/OpponentSettings.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`sealed record OpponentSettings`

How the computer plays, for data files. Whatever is left out has its usual value.

Use `new OpponentSettings()`.

| Member | What it does |
| --- | --- |
| `BattleWorth? Worth { get; init; }` | Gets what is good for a side, or null for the usual numbers. Leave it out for the usual numbers. |
| `ThinkingSettings? Easy { get; init; }` | Gets how it thinks on the easy level, or null for the usual way. Leave it out for the usual way. |
| `ThinkingSettings? Normal { get; init; }` | Gets how it thinks on the normal level, or null for the usual way. Leave it out for the usual way. |
| `ThinkingSettings? Hard { get; init; }` | Gets how it thinks on the hard level, or null for the usual way. Leave it out for the usual way. |

## ThinkingSettings

[Source](../../src/Shvlchck.Battles/OpponentSettings.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`sealed record ThinkingSettings`

How far the computer looks, and how careful it is, for data files.

Create it with `new ThinkingSettings { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required TurnPlannerSettings Planning { get; init; }` | Gets how much it compares. |
| `required int CautionPercent { get; init; }` | Gets how much it cares about what the others could do to its own fighters, in percent. In a data file, minimum `0`, maximum `100`. |

## BattleWorth

[Source](../../src/Shvlchck.Battles/OpponentSettings.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`sealed record BattleWorth`

What is good for a side, as numbers that the computer adds up, for data files. Only how they compare with each other matters.

Create it with `new BattleWorth { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required int Fighter { get; init; }` | Gets what a fighter who is not out is worth, whatever their health. In a data file, minimum `0`, maximum `10000`. |
| `required int Health { get; init; }` | Gets what all the health of a fighter is worth together. In a data file, minimum `0`, maximum `10000`. |
| `required int Turn { get; init; }` | Gets what a turn is worth in which a fighter can do something. In a data file, minimum `0`, maximum `10000`. |
| `required int Step { get; init; }` | Gets what a step toward a target is worth. In a data file, minimum `0`, maximum `10000`. |
| `required int FriendNear { get; init; }` | Gets what it is worth to have a friend near. In a data file, minimum `0`, maximum `10000`. |
| `required int TheirsPercent { get; init; }` | Gets how much a loss of the others counts compared with an own one, in percent. In a data file, minimum `0`, maximum `1000`. |
| `required int ProtectedPercent { get; init; }` | Gets how much the fighter counts who has to be kept safe, in percent. In a data file, minimum `0`, maximum `1000`. |

## SavedBattle

[Source](../../src/Shvlchck.Battles/SavedBattle.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`sealed record SavedBattle`

A battle that was written down in the middle, for a saved game. A game can use it as a part of the record that it saves. The map and the settings of the fighters are not in it, because they come from the files.

Create it with `new SavedBattle { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required BattleLevel Level { get; init; }` | Gets how hard the battle is. |
| `required int Round { get; init; }` | Gets the number of the round. In a data file, minimum `1`, maximum `1000`. |
| `required BattleSide Turn { get; init; }` | Gets whose turn it is. |
| `required IReadOnlyList<SavedFighter> Fighters { get; init; }` | Gets everybody who takes part, in the order of their numbers. |

## SavedFighter

[Source](../../src/Shvlchck.Battles/SavedBattle.cs) · [AI guide](../man/AI-Guide.md#battles-in-turns)

`sealed record SavedFighter`

A fighter in a `SavedBattle`.

Create it with `new SavedFighter { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Name { get; init; }` | Gets the name of the kind. |
| `required int Health { get; init; }` | Gets how much health is left. In a data file, minimum `0`, maximum `9999`. |
| `required bool IsWaiting { get; init; }` | Gets whether the fighter comes later. |
| `required int Column { get; init; }` | Gets the column of the lower left tile. In a data file, minimum `0`, maximum `1000`. |
| `required int Row { get; init; }` | Gets the row of the lower left tile. In a data file, minimum `0`, maximum `1000`. |
| `required int ColumnBefore { get; init; }` | Gets the column where the fighter was before going in this turn. In a data file, minimum `0`, maximum `1000`. |
| `required int RowBefore { get; init; }` | Gets the row where the fighter was before going in this turn. In a data file, minimum `0`, maximum `1000`. |
| `required bool HasGone { get; init; }` | Gets whether the fighter went in this turn. |
| `required bool HasRun { get; init; }` | Gets whether the fighter ran in this turn, and can do nothing else. |
| `required bool IsFinished { get; init; }` | Gets whether the fighter has done everything in this turn. |
| `required IReadOnlyDictionary<string, int> Conditions { get; init; }` | Gets how many turns each condition lasts, by its name. |
| `required IReadOnlyDictionary<string, int> UsesLeft { get; init; }` | Gets how often each action with a limit is still possible, by its name. |

***

❰ [Back to the API reference](README.md)
