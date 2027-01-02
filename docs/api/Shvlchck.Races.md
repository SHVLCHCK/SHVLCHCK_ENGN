❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Races</h1>

</div>

Runs races with computer drivers and tracks laps. A track run follows a single car through checkpoints. It uses [Shvlchck.Cars](Shvlchck.Cars.md), [Shvlchck.Core](Shvlchck.Core.md), [Shvlchck.Courses](Shvlchck.Courses.md), [Shvlchck.Physics](Shvlchck.Physics.md), [Shvlchck.Roads](Shvlchck.Roads.md).

| Type | What it does |
| --- | --- |
| [CatchUpSettings](#catchupsettings) | Keeps the computer drivers closer to the player, for data files. |
| [DriverHabits](#driverhabits) | What all computer drivers have in common, for data files. |
| [DriverLevel](#driverlevel) | How good the computer drivers of a race are, for data files. |
| [Race](#race) | A race of a player against computer drivers: the countdown, the places and the finish. |
| [RaceDriver](#racedriver) | A computer driver of a race, for data files. |
| [RaceRules](#racerules) | The rules of a race, for data files. |
| [RaceSettings](#racesettings) | The rules of a race and its computer drivers. |
| [RaceState](#racestate) | Where a race is between its countdown and its end. |
| [RaceTrack](#racetrack) | A road to drive laps on, with its start line and its checkpoints. |
| [Racer](#racer) | A car in a `Race`, with whoever drives it. |
| [TrackRun](#trackrun) | Follows one car around a track: its laps and times, how far it has come, missed checkpoints, and driving the wrong way. |
| [TrackSettings](#tracksettings) | What turns a road into a track, for data files. |

## CatchUpSettings

[Source](../../src/Shvlchck.Races/CatchUpSettings.cs) · [AI guide](../man/AI-Guide.md#a-race-against-computer-drivers)

`sealed record CatchUpSettings`

Keeps the computer drivers closer to the player, for data files. It is a part of `RaceSettings`, and a race without it is fair.

Create it with `new CatchUpSettings { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float FullDistance { get; init; }` | Gets how far from the player the change is complete. In a data file, minimum `1`, maximum `10000`. |
| `required float Slower { get; init; }` | Gets how much slower a driver ahead of the player gets. In a data file, minimum `0`, maximum `0.5`. |
| `required float Faster { get; init; }` | Gets how much faster a driver behind the player gets. In a data file, minimum `0`, maximum `0.5`. |

## DriverHabits

[Source](../../src/Shvlchck.Races/DriverHabits.cs) · [AI guide](../man/AI-Guide.md#a-race-against-computer-drivers)

`sealed record DriverHabits`

What all computer drivers have in common, for data files. It is a part of `RaceSettings`. One unit is one meter.

Create it with `new DriverHabits { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float LookAhead { get; init; }` | Gets how far ahead a driver looks when the car stands. In a data file, minimum `1`, maximum `100`. |
| `required float LookAheadSeconds { get; init; }` | Gets how much farther a driver looks for each meter per second. In a data file, minimum `0`, maximum `5`. |
| `required float SteeringStrength { get; init; }` | Gets how strongly a driver steers. In a data file, minimum `0.1`, maximum `20`. |
| `required float RoadMargin { get; init; }` | Gets how far a driver stays from the edge of the road. In a data file, minimum `0`, maximum `30`. |
| `required float SideGap { get; init; }` | Gets how far apart the middles of two cars must be to drive beside each other. In a data file, minimum `0.5`, maximum `30`. |
| `required float FollowGap { get; init; }` | Gets how far a driver stays behind a car that cannot be passed. In a data file, minimum `1`, maximum `100`. |
| `required float AvoidSeconds { get; init; }` | Gets how long before reaching a slower car a driver goes to another side. In a data file, minimum `0.1`, maximum `30`. |
| `required float SideSpeed { get; init; }` | Gets how fast a driver goes to another side. In a data file, minimum `0.1`, maximum `50`. |
| `required float StuckSeconds { get; init; }` | Gets how long a car stands before its driver backs up. In a data file, minimum `0.1`, maximum `30`. |
| `required float BackSeconds { get; init; }` | Gets how long a driver backs up. In a data file, minimum `0.1`, maximum `30`. |
| `required float GiveUpSeconds { get; init; }` | Gets how long a driver tries to get on before the car is put back. In a data file, minimum `1`, maximum `120`. |
| `required float SpeedAfterFinish { get; init; }` | Gets how fast a driver goes after the finish. In a data file, minimum `0.1`, maximum `1`. |

## DriverLevel

[Source](../../src/Shvlchck.Races/DriverLevel.cs) · [AI guide](../man/AI-Guide.md#a-race-against-computer-drivers)

`sealed record DriverLevel`

How good the computer drivers of a race are, for data files. It is a part of `RaceSettings`.

Create it with `new DriverLevel { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Name { get; init; }` | Gets its name, with which the game chooses it. |
| `required float Cornering { get; init; }` | Gets how hard a driver lets the tires push to the side in a corner. In a data file, minimum `0.5`, maximum `100`. |
| `required float Braking { get; init; }` | Gets how hard a driver brakes before a corner. In a data file, minimum `0.5`, maximum `100`. |
| `required float TopSpeed { get; init; }` | Gets the highest speed of a driver. In a data file, minimum `1`, maximum `500`. |
| `required float Variation { get; init; }` | Gets how much faster or slower a driver is from lap to lap. In a data file, minimum `0`, maximum `0.5`. |
| `required float StartDelay { get; init; }` | Gets how long a driver waits after the start. In a data file, minimum `0`, maximum `10`. |

## Race

[Source](../../src/Shvlchck.Races/Race.cs) · [AI guide](../man/AI-Guide.md#a-race-against-computer-drivers)

`sealed class Race`

A race of a player against computer drivers: the countdown, the places and the finish. Put the ground and the walls into a physics world, create the race, and call `Step` once in each step of the game. It moves all cars and the world. The same settings, seed and controls give the same race. It draws nothing and plays no sound.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `Race(RaceSettings settings, string level, RaceTrack track, CarSettings car, PhysicsWorld world, RandomNumbers random)` | Creates a race, and puts its cars at the start. `settings` — The rules and the drivers, such as from `RaceSettings.Load`. `level` — The name of one of the `RaceSettings.Levels`. `track` — The track. `car` — How the cars drive. All have the same one. `world` — The world with the ground, the walls and the gravity. The race moves it. `random` — Where the small differences between the laps of a driver come from. `ArgumentException` — Thrown when there is no such level, or a value makes no sense. `ArgumentNullException` if `settings` is null. `ArgumentNullException` if `level` is null. `ArgumentNullException` if `track` is null. `ArgumentNullException` if `world` is null. `ArgumentNullException` if `random` is null. |
| `RaceTrack Track { get; }` | Gets the track. |
| `IReadOnlyList<Racer> Racers { get; }` | Gets all racers: the player, and then the drivers in the order of the data file. |
| `Racer Player { get; }` | Gets the player's car. |
| `IReadOnlyList<Racer> Order { get; }` | Gets the racers from the first place to the last. |
| `int LapCount { get; }` | Gets how many laps the race has. |
| `float SecondsUntilStart { get; }` | Gets how long the countdown still takes. Below 0, it says how long ago the start was. |
| `RaceState State { get; }` | Gets where the race is between its countdown and its end. |
| `bool IsPlayerDrivenByComputer { get; set; }` | Gets or sets whether a computer drives the player's car too, such as for a demonstration or a test. After the finish it always does. |
| `int GetPlaceOf(Racer racer)` | Gives the place of a racer, from 1 for the first. `racer` — One of the `Racers`. |
| `void Step(in CarControls playerControls, float stepSeconds)` | Goes on by one step of the game: the drivers decide, the cars and the world move, and the places change. `playerControls` — What the player does. In the countdown, only the steering wheel moves. `stepSeconds` — How long the step is. `ArgumentOutOfRangeException` unless `stepSeconds` is finite and positive. |
| `void PutBack(Racer racer)` | Puts a car back on the road where it left it, such as when the player asks for it. When another car is there, it goes farther back. The clock goes on. In the countdown, nothing happens. `racer` — One of the `Racers`. `ArgumentNullException` if `racer` is null. |
| `bool TryContinueFrom(Race other)` | Goes on where another race is now. Use it to try out changed settings while the game runs. `other` — The race to go on from. **Returns** Whether it could. It needs the same road, checkpoints and names of racers, and otherwise this race begins at its start. `ArgumentNullException` if `other` is null. |
| `void ReportState(GameState state)` | Writes down where everybody is, for the state report of the game. `state` — The group to write into, such as `state.AddGroup("race")`. `ArgumentNullException` if `state` is null. |

Given `Race race, CarControls controls, float stepSeconds`.

```csharp
race.Step(controls, stepSeconds);
int place = race.GetPlaceOf(race.Player);
```

## RaceDriver

[Source](../../src/Shvlchck.Races/RaceDriver.cs) · [AI guide](../man/AI-Guide.md#a-race-against-computer-drivers)

`sealed record RaceDriver`

A computer driver of a race, for data files. It is a part of `RaceSettings`.

Create it with `new RaceDriver { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Name { get; init; }` | Gets the name in the order of the race. |
| `required float Side { get; init; }` | Gets where on the road the driver likes to be. In a data file, minimum `-30`, maximum `30`. |
| `required float Pace { get; init; }` | Gets how fast the driver is, compared with the level. In a data file, minimum `0.5`, maximum `1.5`. |

## RaceRules

[Source](../../src/Shvlchck.Races/RaceRules.cs) · [AI guide](../man/AI-Guide.md#a-race-against-computer-drivers)

`sealed record RaceRules`

The rules of a race, for data files. It is a part of `RaceSettings`. One unit is one meter.

Create it with `new RaceRules { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required int Laps { get; init; }` | Gets how many laps the race has. In a data file, minimum `1`, maximum `1000`. |
| `required float CountdownSeconds { get; init; }` | Gets how long the countdown is. In a data file, minimum `0`, maximum `60`. |
| `float? SecondsAfterWinner { get; init; }` | Gets how long the race still goes on after the first car is at the finish, or null until all are. Left out, it goes on until all are at the finish. In a data file, minimum `0`, maximum `3600`. |
| `required string PlayerName { get; init; }` | Gets the name of the player's car in the order of the race. |
| `required int PlayerStartPlace { get; init; }` | Gets the place of the player at the start, from 1 for the first. In a data file, minimum `1`, maximum `100`. |
| `required float StartDistance { get; init; }` | Gets how far before the start line the first car stands. In a data file, minimum `1`, maximum `100`. |
| `required float StartGap { get; init; }` | Gets how far each car stands behind the one before it. In a data file, minimum `0`, maximum `100`. |
| `required float StartSide { get; init; }` | Gets how far to the side of the middle the cars stand. In a data file, minimum `0`, maximum `30`. |
| `required float PutBackGap { get; init; }` | Gets how far from every other car one is put back on the road. In a data file, minimum `1`, maximum `100`. |
| `required float FallDepth { get; init; }` | Gets how far below the lowest ground a car has fallen out of the world. In a data file, minimum `0`, maximum `1000`. |
| `required int SmallSteps { get; init; }` | Gets how many small steps the physics makes in each step of the game. In a data file, minimum `1`, maximum `16`. |

## RaceSettings

[Source](../../src/Shvlchck.Races/RaceSettings.cs) · [AI guide](../man/AI-Guide.md#a-race-against-computer-drivers)

`sealed record RaceSettings`

The rules of a race and its computer drivers. It comes from a file in the game's data, such as `race.json`. The format of the file is `schemas/race.schema.json`.

Load it with `RaceSettings.Load`.

| Member | What it does |
| --- | --- |
| `required RaceRules Rules { get; init; }` | Gets the rules of the race. |
| `required IReadOnlyList<DriverLevel> Levels { get; init; }` | Gets the levels that the game can choose from, such as easy and hard. |
| `required IReadOnlyList<RaceDriver> Drivers { get; init; }` | Gets the computer drivers. Without any, the player drives alone. |
| `required DriverHabits Habits { get; init; }` | Gets what all computer drivers have in common. |
| `CatchUpSettings? CatchUp { get; init; }` | Gets what keeps the computer drivers closer to the player, or null for a race that is fair. Left out, the race is fair. |
| `static RaceSettings Load(GameData data, string fileName)` | Reads a race from a file, and finds what does not fit together. `data` — The game's data. `fileName` — The file, such as `race.json`. `ShvlchckException` — Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how to correct them. `ArgumentNullException` if `data` is null. |

Given `GameData data, string fileName`.

```csharp
var settings = RaceSettings.Load(data, fileName);
```

## RaceState

[Source](../../src/Shvlchck.Races/RaceState.cs) · [AI guide](../man/AI-Guide.md#a-race-against-computer-drivers)

`enum RaceState`

Where a race is between its countdown and its end.

Use `RaceState.Countdown` or another value below.

| Value | What it does |
| --- | --- |
| `Countdown = 0` | The cars stand and wait for the start. |
| `Running = 1` | The cars drive. Some may be at the finish already. |
| `Over = 2` | All cars are at the finish, or the time after the winner is over. The places do not change anymore. |

## RaceTrack

[Source](../../src/Shvlchck.Races/RaceTrack.cs) · [AI guide](../man/AI-Guide.md#a-race-against-computer-drivers)

`sealed class RaceTrack`

A road to drive laps on, with its start line and its checkpoints.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `RaceTrack(Land land, TrackSettings settings, Func<string, float> getFriction)` | Puts a start line and checkpoints on a road. `land` — The road with the land beside it, from `RoadBuilder.Build`. `settings` — Where the start line is, and how many checkpoints there are. `getFriction` — Gives how well tires hold on a surface, from its name. Computer drivers need it to know how fast a corner can be. Give the same number that the physics gets. `ShvlchckException` — Thrown when the road has no point with the name of `TrackSettings.StartPoint`. `ArgumentException` — Thrown when a number is outside of its range. `ArgumentNullException` if `land` is null. `ArgumentNullException` if `settings` is null. `ArgumentNullException` if `getFriction` is null. |
| `Land Land { get; }` | Gets the road with the land beside it. |
| `RoadLine Line { get; }` | Gets the middle line of the road. |
| `float LineDistance { get; }` | Gets how far along the road the start line is. |
| `IReadOnlyList<RoadGate> Checkpoints { get; }` | Gets the checkpoints in the direction of driving. The first one is the start line. |
| `StandingPlace GetStandingPlace(float distance, float toRight = 0f)` | Gives a place on the road where a car can stand, in the direction of driving. `distance` — How far it is along the road. `toRight` — How far it is to the right of the middle of the road. Below 0, it is to the left. |

## Racer

[Source](../../src/Shvlchck.Races/Racer.cs) · [AI guide](../man/AI-Guide.md#a-race-against-computer-drivers)

`sealed class Racer`

A car in a `Race`, with whoever drives it.

Get it from `Race.Racers`.

| Member | What it does |
| --- | --- |
| `string Name { get; }` | Gets the name from the data file. |
| `bool IsPlayer { get; }` | Gets whether it is the player's car. |
| `Car Car { get; }` | Gets the car. |
| `TrackRun Laps { get; }` | Gets the laps of this race, with their times, the checkpoints, and whether the car drives the wrong way. They end at the finish. |
| `RoadPosition PlaceOnRoad { get; }` | Gets where the car is, compared with the road, also after the finish. |
| `CarControls Controls { get; }` | Gets what the driver did in the last step. |
| `HardestHits Hits { get; } = new()` | Gets what the car hit in the last step. |
| `double? FinishSeconds { get; }` | Gets how long the car took for the whole race, or null when it did not reach the finish. |
| `bool HasFinished { get; }` | Gets whether the car was at the finish before the race was over. |
| `int PutBackCount { get; }` | Gets how often the car was put back on the road. |

## TrackRun

[Source](../../src/Shvlchck.Races/TrackRun.cs) · [AI guide](../man/AI-Guide.md#a-race-against-computer-drivers)

`sealed class TrackRun`

Follows one car around a track: its laps and times, how far it has come, missed checkpoints, and driving the wrong way. A `Race` has one for each car. Use it alone for a game in which somebody drives against the clock. It only looks at where something is, so it does not have to be a car.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `TrackRun(RaceTrack track, int? laps = null)` | Creates a run that waits at the start. `track` — The track. `laps` — How many laps lead to the finish, or null for laps without an end. `ArgumentNullException` if `track` is null. |
| `CourseClock Clock { get; }` | Gets the laps, the times and the checkpoints. |
| `RoadPosition Place { get; }` | Gets where the car is, compared with the road. |
| `float Progress { get; }` | Gets how far the car has come since it first drove over the start line, in meters along the road. Before the line, it is below 0. It grows only on the road, and not after a checkpoint was left out. So no shortcut brings a car ahead of others. |
| `bool IsWrongWay { get; }` | Gets whether the car has been driving against the direction of the road for a while. |
| `float? ReturnDistance { get; }` | Gets how far along the road a car goes on after it left the road, or null when it has not reached the start line. It is the last place up to which it left nothing out. |
| `void Step(Vector3 before, Vector3 after, Vector3 forward, float stepSeconds)` | Looks at one step of the car. The first step starts the clock. `before` — Where the car was before the step. `after` — Where it is now. `forward` — Which way the car points. `stepSeconds` — How long the step is. |
| `void Restart(Vector3 position)` | Forgets all laps, and waits for the start again. `position` — Where the car is now. |
| `void MoveTo(Vector3 position)` | Says that the car was put somewhere else, such as back on the road. This is no step, so it goes through no checkpoint. `position` — Where the car is now. |

Given `TrackRun run, Vector3 before, Vector3 after, Vector3 forward, float stepSeconds`.

```csharp
run.Step(before, after, forward, stepSeconds);
```

## TrackSettings

[Source](../../src/Shvlchck.Races/TrackSettings.cs) · [AI guide](../man/AI-Guide.md#a-race-against-computer-drivers)

`sealed record TrackSettings`

What turns a road into a track, for data files. Put it beside the road in the file of the track.

Create it with `new TrackSettings { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string StartPoint { get; init; }` | Gets the name of the point of the road before the start line. |
| `required float StartMeters { get; init; }` | Gets how far the start line is after that point. In a data file, minimum `0`, maximum `10000`. |
| `required int Checkpoints { get; init; }` | Gets how many checkpoints there are, together with the start line. In a data file, minimum `3`, maximum `100`. |
| `required float CheckpointReach { get; init; }` | Gets how far a checkpoint reaches beyond the road on each side. In a data file, minimum `0`, maximum `100`. |
| `required float WrongWaySpeed { get; init; }` | Gets how fast a car has to drive back to count as driving the wrong way. In a data file, minimum `0.1`, maximum `100`. |
| `required float WrongWaySeconds { get; init; }` | Gets how long it has to do so. In a data file, minimum `0`, maximum `60`. |

***

❰ [Back to the API reference](README.md)
