❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Enemies</h1>

</div>

Controls groups of enemies, waves and bosses. The group chooses movement and attacks and tracks what defeated enemies leave behind. It uses [Shvlchck.Core](Shvlchck.Core.md), [Shvlchck.Fights](Shvlchck.Fights.md), [Shvlchck.TileMaps](Shvlchck.TileMaps.md), [Shvlchck.TopDown](Shvlchck.TopDown.md).

| Type | What it does |
| --- | --- |
| [BossStage](#bossstage) | One stage of a boss, for data files. |
| [DroppedThing](#droppedthing) | A thing that an enemy left or the game dropped, such as a heart. |
| [EnemySplit](#enemysplit) | What a beaten enemy becomes, for data files. |
| [EnemyLeaves](#enemyleaves) | What a beaten enemy leaves, for data files. |
| [DroppedThingSettings](#droppedthingsettings) | A thing that lies on the ground until the hero comes, for data files. |
| [EnemiesFile](#enemiesfile) | Every kind of enemy in a game: how much it can take, how it gets around, and what it does. |
| [MakingRoom](#makingroom) | How enemies make room for each other, for data files. |
| [EnemyActivity](#enemyactivity) | What an enemy is about. |
| [Enemy](#enemy) | One enemy in a group. |
| [EnemyCrowdSettings](#enemycrowdsettings) | A crowd that always stays as large as the player wants, for data files. |
| [EnemyCrowd](#enemycrowd) | Lets new enemies come while there are too few of a kind, and takes some away while there are too many. |
| [EnemyGroup](#enemygroup) | Any number of enemies. |
| [EnemyHomesSettings](#enemyhomessettings) | Enemies who have a home and are not many, for data files. |
| [EnemyHomes](#enemyhomes) | The homes on a map. |
| [EnemySettings](#enemysettings) | One kind of enemy, for data files. |
| [EnemyMovement](#enemymovement) | How an enemy gets around, for data files. |
| [EnemyWalk](#enemywalk) | Walking in every direction, for a game that is seen from above. |
| [EnemyWaves](#enemywaves) | Brings enemies in waves, as `waves.json` says. |
| [EnemyBefore](#enemybefore) | What an enemy does before it notices anybody, for data files. |
| [StrollBefore](#strollbefore) | It strolls around the place where it was brought into the fight. |
| [StandBefore](#standbefore) | It stands where it was brought into the fight, such as a guard. |
| [EnemyNotices](#enemynotices) | When an enemy notices somebody, and when it gives up, for data files. |
| [EnemyAttack](#enemyattack) | One attack of an enemy, for data files. |
| [SecondsRange](#secondsrange) | A time that is chosen anew each time, for data files. |
| [EnemyPosture](#enemyposture) | What the body of an enemy does in a game that is seen from the side, such as for choosing a picture. |
| [EnemyStand](#enemystand) | Standing in one place, such as a guard or a plant that shoots. |
| [EnemyPatrol](#enemypatrol) | Walking to and fro on the ground, for a game that is seen from the side. |
| [EnemyHop](#enemyhop) | Sitting and hopping, for a game that is seen from the side. |
| [EnemyFly](#enemyfly) | Flying to and fro around its home in waves, for a game that is seen from the side. |
| [WavesFile](#wavesfile) | Who comes when and from where, wave after wave. |
| [WaveDifficulty](#wavedifficulty) | How easy or hard waves are, for data files. |
| [EnemyWave](#enemywave) | One wave, for data files. |
| [WaveBeginning](#wavebeginning) | When a wave begins, for data files. |
| [BeginsAfterSeconds](#beginsafterseconds) | It begins some time after the wave before began. |
| [BeginsWhenBeaten](#beginswhenbeaten) | It begins when everybody of all waves before is beaten. |
| [WaveArrival](#wavearrival) | One kind of enemy in a wave, for data files. |
| [WavePlace](#waveplace) | Where enemies of a wave come from, for data files. |
| [FromMarks](#frommarks) | They come from places that are marked in the map. |
| [FromEdges](#fromedges) | They come from just outside of what the camera shows. |

## BossStage

[Source](../../src/Shvlchck.Enemies/BossStage.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record BossStage`

One stage of a boss, for data files. When its health is used up, the next one begins, and the last one ends the fight.

Create it with `new BossStage { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required int Health { get; init; }` | Gets how much health it has in this stage. In a data file, minimum `1`, maximum `1000000`. |
| `string? BeginsWith { get; init; }` | Gets the move with which the stage begins, or null for none. Leave it out when the stage begins without one. |
| `required IReadOnlyList<string> Moves { get; init; }` | Gets the moves. |
| `bool? PicksByChance { get; init; }` | Gets whether chance picks the moves, or null for no. Leave it out for no. |
| `required float SecondsBetweenMoves { get; init; }` | Gets how long it waits between two moves. In a data file, minimum `0`, maximum `3600`. |
| `float? Tempo { get; init; }` | Gets how fast it is, or null for 1. Leave it out for 1. In a data file, minimum `0.25`, maximum `4`. |

## DroppedThing

[Source](../../src/Shvlchck.Enemies/DroppedThing.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed class DroppedThing`

A thing that an enemy left or the game dropped, such as a heart. It lies on the ground or flies to the hero. The group uses the object again for another thing after this one is gone, so do not keep it beyond the step.

Get it from `EnemyGroup.Things`.

| Member | What it does |
| --- | --- |
| `int Number { get; }` | Gets a number that no other thing of this group ever has. |
| `string Name { get; } = ""` | Gets what it is, which is its name in the file. |
| `DroppedThingSettings Settings { get; } = null!` | Gets what the file says about it. |
| `Vector2 Place { get; }` | Gets its middle, in tiles. |
| `Vector2 PreviousPlace { get; }` | Gets where its middle was before this step, for smooth drawing. |
| `bool IsFlying { get; }` | Gets whether it flies to the hero. |
| `float TimeLeft { get; }` | Gets how much of its time is left, from 1 to 0, such as for blinking at the end. Without an end it is always 1. |

## EnemySplit

[Source](../../src/Shvlchck.Enemies/DroppedThingSettings.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record EnemySplit`

What a beaten enemy becomes, for data files.

Create it with `new EnemySplit { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Enemy { get; init; }` | Gets the kind of enemy that it becomes. |
| `required int Count { get; init; }` | Gets how many of them. In a data file, minimum `1`, maximum `100`. |

## EnemyLeaves

[Source](../../src/Shvlchck.Enemies/DroppedThingSettings.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record EnemyLeaves`

What a beaten enemy leaves, for data files.

Create it with `new EnemyLeaves { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Thing { get; init; }` | Gets the name of the thing. |
| `required float Chance { get; init; }` | Gets how likely it is. In a data file, minimum `0`, maximum `1`. |

## DroppedThingSettings

[Source](../../src/Shvlchck.Enemies/DroppedThingSettings.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record DroppedThingSettings`

A thing that lies on the ground until the hero comes, for data files. What it does then is a rule of the game.

Create it with `new DroppedThingSettings { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float FliesWithinTiles { get; init; }` | Gets from how far away it flies to the hero. In a data file, minimum `0`, maximum `1000`. |
| `required float TilesPerSecond { get; init; }` | Gets how fast it flies. In a data file, minimum `0.1`, maximum `1000`. |
| `float? Seconds { get; init; }` | Gets how long it stays, or null for as long as the fight goes on. Leave it out when it never goes away. In a data file, minimum `0.1`, maximum `3600`. |

## EnemiesFile

[Source](../../src/Shvlchck.Enemies/EnemiesFile.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record EnemiesFile`

Every kind of enemy in a game: how much it can take, how it gets around, and what it does. It comes from a file in the game's data, such as `enemies.json`. The format is `schemas/enemies.schema.json`. What only the game knows, such as pictures, sounds and points, belongs into a file of the game, under the same names.

Load it with `EnemiesFile.Load`.

| Member | What it does |
| --- | --- |
| `MakingRoom? MakesRoom { get; init; }` | Gets how the enemies make room for each other, or null in a view from the side. Leave it out in a game that is seen from the side, where nobody makes room. |
| `int? MostAttackersAtOnce { get; init; }` | Gets how many can attack at the same time, or null for all. Leave it out for all. In a data file, minimum `1`, maximum `10000`. |
| `required IReadOnlyDictionary<string, EnemySettings> Enemies { get; init; }` | Gets the kinds of enemies by their names. |
| `IReadOnlyDictionary<string, DroppedThingSettings>? Things { get; init; }` | Gets the things that enemies leave by their names, or null for none. Leave it out when there are none. |
| `MovesFile? Moves { get; init; }` | Gets the moves of the enemies, or null when none of them attacks. `Load` sets it. |
| `static EnemiesFile Load(GameData data, string fileName, MovesFile? moves = null)` | Reads the file, and finds everything that cannot work, also together with the moves. `data` — The game's data. `fileName` — The file, such as `enemies.json`. `moves` — The moves with which they attack. Null is enough when none of them attacks. `ShvlchckException` — Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how to correct them. **Returns** The kinds of enemies. `ArgumentNullException` if `data` is null. |
| `EnemySettings GetEnemy(string name)` | Gives the settings of a kind of enemy. `name` — Its name. `ArgumentException` — Thrown when there is no such enemy. The message lists those that there are. **Returns** The settings. `ArgumentNullException` if `name` is null. |

Given `GameData data, MovesFile moves`.

```csharp
var enemies = EnemiesFile.Load(data, "enemies.json", moves);
```

## MakingRoom

[Source](../../src/Shvlchck.Enemies/EnemiesFile.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record MakingRoom`

How enemies make room for each other, for data files.

Create it with `new MakingRoom { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float TilesApart { get; init; }` | Gets how much room they like to have between them. In a data file, minimum `0`, maximum `10`. |
| `required float TilesPerSecond { get; init; }` | Gets how fast they step aside at most. In a data file, minimum `0`, maximum `100`. |

## EnemyActivity

[Source](../../src/Shvlchck.Enemies/Enemy.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`enum EnemyActivity`

What an enemy is about.

Use `EnemyActivity.AtHome` or another value below.

| Value | What it does |
| --- | --- |
| `AtHome = 0` | It strolls around its home or stands there, and has not noticed anybody. |
| `Following = 1` | It is after somebody: it follows, waits for its turn, or attacks. |
| `GoingHome = 2` | It has given up and goes back to its home. On the way it can notice somebody again. |

## Enemy

[Source](../../src/Shvlchck.Enemies/Enemy.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed class Enemy`

One enemy in a group. `EnemyGroup.Add` makes one. The group uses the object again for somebody else after the `Fighter` is gone, so do not keep it any longer than that.

Get it from `EnemyGroup.Add`.

| Member | What it does |
| --- | --- |
| `string Name { get; }` | Gets the kind of enemy, which is its name in the file. |
| `EnemySettings Settings { get; }` | Gets what the file says about it. |
| `Fighter Fighter { get; }` | Gets its place in the fight: where it is, how much health it has, and what it does. |
| `Vector2 Velocity { get; }` | Gets how fast it really went in the last step, in tiles per second, such as for choosing a picture. |
| `EnemyPosture Posture { get; }` | Gets what its body does in a game that is seen from the side, such as for choosing a picture. During an attack, look at `Fighter.Part` first. Seen from above, it always stands. |
| `bool FacesRight { get; }` | Gets whether it looks to the right in a game that is seen from the side. Seen from above, `Fighter.Aim` says it. |
| `EnemyActivity Activity { get; } = EnemyActivity.Following` | Gets what it is about. Somebody without `EnemySettings.Notices` follows from the beginning. |
| `bool HasJustNoticed { get; }` | Gets whether it noticed somebody in this step, such as for a sound. |
| `bool HasJustGivenUp { get; }` | Gets whether it gave up in this step. |
| `Vector2 Home { get; }` | Gets where it lives, which is where it was brought into the fight. |

## EnemyCrowdSettings

[Source](../../src/Shvlchck.Enemies/EnemyCrowd.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record EnemyCrowdSettings`

A crowd that always stays as large as the player wants, for data files.

Create it with `new EnemyCrowdSettings { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Enemy { get; init; }` | Gets the kind of enemy. |
| `required IReadOnlyList<int> Sizes { get; init; }` | Gets the numbers that the player can choose, from the smallest to the largest. |
| `required string ArrivesAt { get; init; }` | Gets the mark of the map where new ones come. |
| `required float TilesFromHero { get; init; }` | Gets how far from the hero they appear at least, in tiles. In a data file, minimum `0`, maximum `100`. |
| `required float ArriveInSecond { get; init; }` | Gets how many new ones come in a second at most, while there are too few. In a data file, minimum `1`, maximum `1000`. |

## EnemyCrowd

[Source](../../src/Shvlchck.Enemies/EnemyCrowd.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed class EnemyCrowd`

Lets new enemies come while there are too few of a kind, and takes some away while there are too many.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `EnemyCrowd(EnemyCrowdSettings settings, TileMap map, RandomNumbers random, int stepsPerSecond)` | Finds the places where new ones come. `settings` — What the file says. `map` — The map. `random` — Decides where they appear. `stepsPerSecond` — How many steps make one second. `ArgumentNullException` if `settings` is null. `ArgumentNullException` if `map` is null. `ArgumentNullException` if `random` is null. |
| `bool CanArrive { get; }` | Gets whether the map has a place where they can come. |
| `int Count(EnemyGroup enemies)` | Counts how many of the crowd there are. `enemies` — All enemies. `ArgumentNullException` if `enemies` is null. |
| `void FillAtOnce(EnemyGroup enemies, Vector2 hero, int wanted)` | Puts them everywhere on the map at once, at the beginning of a fight, so that nobody has to wait for them. Nobody comes when no tile is free that is far enough from the hero. `enemies` — All enemies. `hero` — Where the hero is. `wanted` — How many there shall be. `ArgumentNullException` if `enemies` is null. |
| `void Step(Fight fight, EnemyGroup enemies, Vector2 hero, int wanted)` | Keeps the number. Call it in each step, after the fight has begun it. `fight` — The fight. `enemies` — All enemies. `hero` — Where the hero is. `wanted` — How many there shall be. `ArgumentNullException` if `fight` is null. |

Given `EnemyCrowd crowd, Fight fight, EnemyGroup enemies, Vector2 hero, int wanted`.

```csharp
crowd.Step(fight, enemies, hero, wanted);
```

## EnemyGroup

[Source](../../src/Shvlchck.Enemies/EnemyGroup.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed class EnemyGroup`

Any number of enemies. They go around walls, and make room for each other. What else they do is in their file: some always follow, and others notice somebody, wait for their turn, attack, and give up. Call `Step` once in each step of the fight, between `Fight.BeginStep` and `Fight.EndStep`. It moves all of them, also those who are pushed. The same seed and the same steps have the same result on every computer. No step makes garbage once the lists are long enough.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `EnemyGroup(Fight fight, EnemiesFile file, TileMap? map, RandomNumbers random, int stepsPerSecond)` | Creates a group without anybody. `fight` — The fight that they take part in. `file` — The kinds of enemies. `map` — The map with the walls. Seen from above, it must be closed on all sides, so set `TileMap.IsSolidAboveAndBelow` first. Null for open ground, where everybody goes straight. A view from the side always needs a map. `random` — The random numbers of the game. `stepsPerSecond` — How many steps make one second, which is `stepsPerSecond` in `game.json`. `ArgumentException` — Thrown when the fight is seen from the side and the file is for a view from above, or the other way around. `ArgumentNullException` if `fight` is null. `ArgumentNullException` if `file` is null. `ArgumentNullException` if `random` is null. `ArgumentOutOfRangeException` if `stepsPerSecond` is below 1. |
| `ReadOnlySpan<Enemy> All { get; }` | Gets everybody in the group, also those who were beaten and can still be seen. Do not keep it beyond this step. |
| `ReadOnlySpan<DroppedThing> Things { get; }` | Gets all things that lie on the ground or fly to the hero. Do not keep it beyond this step. |
| `ReadOnlySpan<DroppedThing> PickedUp { get; }` | Gets the things that the hero got in the last step, so that the game does what they are for. Do not keep it beyond this step. |
| `float Tempo { get; set; }` | Gets or sets how fast everybody is, for a game that can be easy or hard. With 1.25, warnings, dashes and pauses take 1.25 times less long. No warning gets shorter than 0.4 seconds. The tempo of the stage of a boss is multiplied by it. `ArgumentOutOfRangeException` unless `value` is finite and positive. |
| `bool IsAnyoneFollowing { get; }` | Gets whether anybody is after the hero, such as for the music of a fight. |
| `Enemy? FollowingBoss { get; }` | Gets the boss who is after the hero, such as for the bar with its stages, or null. A boss is somebody with several stages. One who is beaten counts only when no other one is there. |
| `Enemy Add(string name, Vector2 feet)` | Brings an enemy. Where it comes in is its home. `name` — The kind of enemy, which is its name in the file. `feet` — The middle of the lower side of its box, in tiles. There must be room. `ArgumentException` — Thrown when there is no such enemy, or the place is in a wall. **Returns** The enemy. |
| `bool TryMoveTo(Enemy enemy, Vector2 feet)` | Puts an enemy somewhere else at once, for something that only the game knows: one that digs itself in and comes up elsewhere, or a wall that moves and pushes everybody along. What the enemy does goes on. `enemy` — An enemy of this group that is still in the fight. `feet` — The middle of the lower side of its box, in tiles. `ArgumentException` — Thrown when the enemy is not in the group, because it is gone or belongs to another one. **Returns** False when there is no room, such as in a wall. The enemy then stays where it is. `ArgumentNullException` if `enemy` is null. |
| `DroppedThing Drop(string thing, Vector2 place)` | Drops a thing somewhere, such as for a jar that breaks. Beaten enemies with `EnemySettings.Leaves` do it by themselves. `thing` — Its name, which is one of the `EnemiesFile.Things`. `place` — Its middle, in tiles. `ArgumentException` — Thrown when there is no such thing. **Returns** The thing. |
| `void ReportState(GameState state)` | Adds all enemies and things to the state of the game, for a run without a window. Call it from `ReportState` of the game, with a group of its own such as `state.AddGroup("enemies")`. Where everybody is and what they do is in the report of the fight. `state` — The group that gets them. `ArgumentNullException` if `state` is null. |
| `void Step(Fighter goal)` | Moves everybody for one step. `goal` — Whom they follow. `ArgumentNullException` if `goal` is null. |
| `void UpdateAfterMapChange()` | Finds all ways again. Call it after `TileMap.SetShape` opened or closed one, such as with a door. |

Given `EnemyGroup enemies, string kind, Vector2 feet, Fighter hero`.

```csharp
enemies.Add(kind, feet);
enemies.Step(hero);
```

## EnemyHomesSettings

[Source](../../src/Shvlchck.Enemies/EnemyHomes.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record EnemyHomesSettings`

Enemies who have a home and are not many, for data files.

Create it with `new EnemyHomesSettings { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required IReadOnlyList<string> Kinds { get; init; }` | Gets which kinds they are. |
| `required float SecondsUntilNew { get; init; }` | Gets how long a home is empty after somebody was driven off, in seconds. In a data file, minimum `0`, maximum `600`. |
| `required float TilesFromHero { get; init; }` | Gets how far away the hero has to be then, in tiles. In a data file, minimum `0`, maximum `100`. |

## EnemyHomes

[Source](../../src/Shvlchck.Enemies/EnemyHomes.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed class EnemyHomes`

The homes on a map. Somebody new comes to a home some time after its resident was driven off.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `EnemyHomes(EnemyHomesSettings settings, TileMap map, int stepsPerSecond)` | Finds the homes, which are the marks with the names of the kinds. `settings` — What the file says. `map` — The map. `stepsPerSecond` — How many steps the game makes in a second. `ArgumentNullException` if `settings` is null. `ArgumentNullException` if `map` is null. |
| `bool AreComplete { get; }` | Gets whether each kind has a home on the map. |
| `int ResidentCount { get; }` | Gets how many homes have a resident now. |
| `void FillAll(EnemyGroup enemies)` | Fills all homes, at the beginning of a fight. `enemies` — All enemies. `ArgumentNullException` if `enemies` is null. |
| `void Step(EnemyGroup enemies, Vector2 hero)` | Lets new residents come. Call it in each step, after the fight has begun it. `enemies` — All enemies. `hero` — Where the hero is. `ArgumentNullException` if `enemies` is null. |

Given `EnemyHomes homes, EnemyGroup enemies, Vector2 hero`.

```csharp
homes.Step(enemies, hero);
```

## EnemySettings

[Source](../../src/Shvlchck.Enemies/EnemySettings.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record EnemySettings`

One kind of enemy, for data files.

Create it with `new EnemySettings { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `int? Health { get; init; }` | Gets how much health it has, or null for a boss, whose stages have their own. In a data file, minimum `1`, maximum `1000000`. |
| `required BoxSize Box { get; init; }` | Gets the size of its body. |
| `required EnemyMovement Goes { get; init; }` | Gets how it gets around. |
| `EnemyBefore? Before { get; init; }` | Gets what it does before it notices anybody, or null for standing. Leave it out to stand there. |
| `EnemyNotices? Notices { get; init; }` | Gets when it notices somebody, or null when it follows from the beginning. Leave it out for one that follows from the beginning and never gives up. |
| `float? WaitsAtTiles { get; init; }` | Gets at which distance it waits, or null for right beside the hero. Leave it out for one that goes on until it stands beside the hero. In a data file, minimum `0`, maximum `1000`. |
| `IReadOnlyList<EnemyAttack>? Attacks { get; init; }` | Gets its attacks, or null for none. Leave it out for one that does not attack. |
| `IReadOnlyList<BossStage>? Stages { get; init; }` | Gets the stages of a boss, or null for an enemy without them. Leave it out for all others. |
| `IReadOnlyList<string>? GameBegins { get; init; }` | Gets the moves that the game begins, or null for none. Leave it out when there are none. |
| `EnemySplit? SplitsInto { get; init; }` | Gets what it becomes after it was beaten, or null for nothing. Leave it out when it becomes nothing. |
| `EnemyLeaves? Leaves { get; init; }` | Gets what it leaves after it was beaten, or null for nothing. Leave it out when it leaves nothing. |
| `SecondsRange? SecondsBetweenAttacks { get; init; }` | Gets how long it waits between two attacks, or null for not at all. Leave it out for not at all. |
| `int? MostAttackersAtOnce { get; init; }` | Gets how many of its kind can attack at the same time, or null for all. Leave it out for all. In a data file, minimum `1`, maximum `10000`. |
| `bool? OnlyHitWhenOpen { get; init; }` | Gets whether blows count only during a rest that is open, or null for always. Leave it out when blows always count. |
| `FightTouch? Touch { get; init; }` | Gets what touching its body does, or null for nothing. Leave it out when touching it hurts nobody. |
| `bool? CanBeJumpedOn { get; init; }` | Gets whether somebody can jump on top of it, or null for no. Leave it out for no. |
| `required WhenHit WhenHit { get; init; }` | Gets what a hit does to it. |
| `required float BeatenSeconds { get; init; }` | Gets how long it can still be seen after it was beaten. In a data file, minimum `0`, maximum `60`. |

## EnemyMovement

[Source](../../src/Shvlchck.Enemies/EnemySettings.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`abstract record EnemyMovement`

How an enemy gets around, for data files.

Use a concrete type derived from `EnemyMovement`.

## EnemyWalk

[Source](../../src/Shvlchck.Enemies/EnemySettings.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record EnemyWalk : EnemyMovement`

Walking in every direction, for a game that is seen from above. It knows the way around walls.

Create it with `new EnemyWalk { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float TilesPerSecond { get; init; }` | Gets the full speed. In a data file, minimum `0.1`, maximum `100`. |
| `float? Varies { get; init; }` | Gets by how much the speed is different for each of them, or null for not at all. Leave it out for 0. In a data file, minimum `0`, maximum `0.9`. |
| `required float SecondsToFullSpeed { get; init; }` | Gets how long it takes to get from standing to the full speed. In a data file, minimum `0`, maximum `5`. |

## EnemyWaves

[Source](../../src/Shvlchck.Enemies/EnemyWaves.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed class EnemyWaves`

Brings enemies in waves, as `waves.json` says. Call `Step` once in each step of the fight, right before `EnemyGroup.Step`. Enemies that the game adds to the group by itself belong to no wave. Every wave comes to an end. Nobody appears where no way leads to the hero. Whoever loses the way later, such as behind a door that closed, comes again from somewhere else after a few seconds. When there is no place for somebody for ten seconds, they stay away. The same seed and the same steps have the same waves on every computer.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `EnemyWaves(EnemyGroup group, WavesFile file, RandomNumbers random, int stepsPerSecond, string? difficulty = null)` | Creates waves of which none has begun. `group` — The enemies to which they come. `file` — The waves. `random` — The random numbers of the game. They pick the places. `stepsPerSecond` — How many steps make one second, which is `stepsPerSecond` in `game.json`. `difficulty` — One of the `WavesFile.Difficulties`, or null for the waves exactly as they are in the file. It also sets `EnemyGroup.Tempo`. `ArgumentException` — Thrown when an enemy, a mark or the difficulty is missing. `ArgumentNullException` if `group` is null. `ArgumentNullException` if `file` is null. `ArgumentNullException` if `random` is null. `ArgumentOutOfRangeException` if `stepsPerSecond` is below 1. |
| `int Count { get; }` | Gets how many waves there are. |
| `int Number { get; }` | Gets which wave began last, counted from 1. Before the first one it is 0. |
| `bool HasJustBegun { get; }` | Gets whether a wave began in the last step, such as for a sound. |
| `int RemainingCount { get; }` | Gets how many enemies of the waves so far are left: those who are there, and those who still come. Whoever was beaten counts until it can no longer be seen, because others can still come out of it. |
| `bool AreOver { get; }` | Gets whether all waves have come and everybody in them is beaten. |
| `float SecondsUntilNext { get; }` | Gets how long it takes until the next wave, in seconds. It is infinite after the last one, and while somebody has to be beaten first. |
| `float TilesFromHero { get; }` | Gets how far away from the hero everybody appears, in tiles. |
| `void SetView(Vector2 center, Vector2 tiles)` | Says what the camera shows, for enemies that come from the `edges`. Call it whenever the camera moves. Without it, they come from the edges of a view of 20 by 12 tiles around the hero. `center` — The middle of the view, in tiles. `tiles` — How wide and high it is, in tiles. `ArgumentException` if `center` has a nonfinite value. `ArgumentOutOfRangeException` unless `tiles.X` is finite and positive. `ArgumentOutOfRangeException` unless `tiles.Y` is finite and positive. |
| `void Step(Fighter hero)` | Goes on by one step: begins the next wave when its time has come, and brings whoever has to come now. `hero` — Whom they are after. `ArgumentNullException` if `hero` is null. |
| `void ReportState(GameState state)` | Adds the waves to the state of the game, for a run without a window. Call it from `ReportState` of the game, with a group of its own such as `state.AddGroup("waves")`. `state` — The group that gets them. `ArgumentNullException` if `state` is null. |

Given `EnemyWaves waves, Fighter hero`.

```csharp
waves.Step(hero);
```

## EnemyBefore

[Source](../../src/Shvlchck.Enemies/MindSettings.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`abstract record EnemyBefore`

What an enemy does before it notices anybody, for data files.

Use a concrete type derived from `EnemyBefore`.

## StrollBefore

[Source](../../src/Shvlchck.Enemies/MindSettings.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record StrollBefore : EnemyBefore`

It strolls around the place where it was brought into the fight.

Create it with `new StrollBefore { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float Tiles { get; init; }` | Gets how far from its home it strolls. In a data file, minimum `0.1`, maximum `1000`. |
| `required SecondsRange SecondsOfRest { get; init; }` | Gets how long it rests between two ways. |
| `float? SpeedShare { get; init; }` | Gets how much of its speed it uses, or null for 0.4. Leave it out for 0.4, which looks calm. In a data file, minimum `0.05`, maximum `1`. |

## StandBefore

[Source](../../src/Shvlchck.Enemies/MindSettings.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record StandBefore : EnemyBefore`

It stands where it was brought into the fight, such as a guard.

Use `new StandBefore()`.

## EnemyNotices

[Source](../../src/Shvlchck.Enemies/MindSettings.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record EnemyNotices`

When an enemy notices somebody, and when it gives up, for data files.

Create it with `new EnemyNotices { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float WithinTiles { get; init; }` | Gets how far it can see. In a data file, minimum `0.1`, maximum `1000`. |
| `float? GivesUpBeyondTiles { get; init; }` | Gets beyond which distance it gives up, or null for never. Leave it out when it never gives up. In a data file, minimum `0.1`, maximum `10000`. |

## EnemyAttack

[Source](../../src/Shvlchck.Enemies/MindSettings.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record EnemyAttack`

One attack of an enemy, for data files.

Create it with `new EnemyAttack { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Move { get; init; }` | Gets the name of the move. |
| `required float WithinTiles { get; init; }` | Gets from which distance on it can begin. In a data file, minimum `0.1`, maximum `1000`. |
| `bool? ComesWithoutWarning { get; init; }` | Gets whether it is meant that the attack comes without a warning, or null for no. |

## SecondsRange

[Source](../../src/Shvlchck.Enemies/MindSettings.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record SecondsRange`

A time that is chosen anew each time, for data files.

Create it with `new SecondsRange { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float Least { get; init; }` | Gets the shortest time. In a data file, minimum `0`, maximum `3600`. |
| `required float Most { get; init; }` | Gets the longest time. In a data file, minimum `0`, maximum `3600`. |

## EnemyPosture

[Source](../../src/Shvlchck.Enemies/SideMovement.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`enum EnemyPosture`

What the body of an enemy does in a game that is seen from the side, such as for choosing a picture.

Use `EnemyPosture.Standing` or another value below.

| Value | What it does |
| --- | --- |
| `Standing = 0` | It stands or sits. |
| `Walking = 1` | It walks to and fro. |
| `Turning = 2` | It turns around. In the middle of it, it begins to look the other way. |
| `Crouching = 3` | It crouches, because a hop comes next. |
| `Rising = 4` | It is in the air and goes up. |
| `Falling = 5` | It is in the air and comes down. |
| `Landed = 6` | It has just landed, and sits there until the next hop. |
| `Flying = 7` | It flies. |

## EnemyStand

[Source](../../src/Shvlchck.Enemies/SideSettings.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record EnemyStand : EnemyMovement`

Standing in one place, such as a guard or a plant that shoots. It works from above and from the side.

Use `new EnemyStand()`.

## EnemyPatrol

[Source](../../src/Shvlchck.Enemies/SideSettings.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record EnemyPatrol : EnemyMovement`

Walking to and fro on the ground, for a game that is seen from the side. It turns at walls and at edges.

Create it with `new EnemyPatrol { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float TilesPerSecond { get; init; }` | Gets the speed. In a data file, minimum `0.1`, maximum `100`. |
| `required float SecondsToTurn { get; init; }` | Gets how long it stands while it turns around. In a data file, minimum `0`, maximum `10`. |

## EnemyHop

[Source](../../src/Shvlchck.Enemies/SideSettings.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record EnemyHop : EnemyMovement`

Sitting and hopping, for a game that is seen from the side. It never hops into a wall or a pit.

Create it with `new EnemyHop { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float SecondsSitting { get; init; }` | Gets how long it sits between two hops. In a data file, minimum `0`, maximum `60`. |
| `required float SecondsCrouching { get; init; }` | Gets how long it crouches before a hop. In a data file, minimum `0`, maximum `60`. |
| `required float TilesHigh { get; init; }` | Gets how high it hops. In a data file, minimum `0.1`, maximum `50`. |
| `required float TilesFar { get; init; }` | Gets how far it hops on level ground. In a data file, minimum `0`, maximum `50`. |
| `required int HopsOneWay { get; init; }` | Gets how often it hops before it turns around. In a data file, minimum `1`, maximum `1000`. |
| `required float SecondsToTurn { get; init; }` | Gets how long it takes to turn around. In a data file, minimum `0`, maximum `10`. |

## EnemyFly

[Source](../../src/Shvlchck.Enemies/SideSettings.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record EnemyFly : EnemyMovement`

Flying to and fro around its home in waves, for a game that is seen from the side. The level must leave room for the whole way.

Create it with `new EnemyFly { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float TilesToEachSide { get; init; }` | Gets how far it flies to each side. In a data file, minimum `0`, maximum `1000`. |
| `required float SecondsForRound { get; init; }` | Gets how long it takes to fly to both sides and back. In a data file, minimum `0.1`, maximum `600`. |
| `required float TilesUpAndDown { get; init; }` | Gets how high and low its waves go. In a data file, minimum `0`, maximum `50`. |
| `required int WavesInRound { get; init; }` | Gets how many waves it makes in one round. In a data file, minimum `0`, maximum `100`. |
| `required float SecondsToTurn { get; init; }` | Gets how long it takes to turn around. In a data file, minimum `0`, maximum `10`. |

## WavesFile

[Source](../../src/Shvlchck.Enemies/WavesFile.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record WavesFile`

Who comes when and from where, wave after wave. It comes from a file in the game's data, such as `waves.json`. The format is `schemas/waves.schema.json`. The kinds of enemies are those of `enemies.json`. `EnemyWaves` plays it.

Load it with `WavesFile.Load`.

| Member | What it does |
| --- | --- |
| `required float TilesFromHero { get; init; }` | Gets how far away from the hero everybody appears. In a data file, minimum `0`, maximum `1000`. |
| `IReadOnlyDictionary<string, WaveDifficulty>? Difficulties { get; init; }` | Gets how easy or hard the waves can be, or null for only one way. Leave it out when there is only one. |
| `required IReadOnlyList<EnemyWave> Waves { get; init; }` | Gets the waves in their order. |
| `static WavesFile Load(GameData data, string fileName, EnemiesFile enemies, TileMap? map)` | Reads the file, and finds enemies and marks that are not there. `data` — The game's data. `fileName` — The file, such as `waves.json`. `enemies` — The kinds of enemies. `map` — The map with the marks, or null for open ground. `ShvlchckException` — Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how to correct them. **Returns** The waves. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `enemies` is null. |

Given `GameData data, string fileName, EnemiesFile enemies, TileMap map`.

```csharp
var waves = WavesFile.Load(data, fileName, enemies, map);
```

## WaveDifficulty

[Source](../../src/Shvlchck.Enemies/WavesFile.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record WaveDifficulty`

How easy or hard waves are, for data files.

Create it with `new WaveDifficulty { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float HowMany { get; init; }` | Gets how many come, compared with the waves in the file. In a data file, minimum `0.05`, maximum `5`. |
| `required float HowFast { get; init; }` | Gets how fast they come, compared with the waves in the file. In a data file, minimum `0.05`, maximum `5`. |
| `required float Tempo { get; init; }` | Gets how fast the enemies are. In a data file, minimum `0.25`, maximum `4`. |

## EnemyWave

[Source](../../src/Shvlchck.Enemies/WavesFile.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record EnemyWave`

One wave, for data files. It is over when everybody who came in it is beaten.

Create it with `new EnemyWave { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required WaveBeginning Begins { get; init; }` | Gets when it begins. |
| `required IReadOnlyList<WaveArrival> Comes { get; init; }` | Gets who comes. |

## WaveBeginning

[Source](../../src/Shvlchck.Enemies/WavesFile.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`abstract record WaveBeginning`

When a wave begins, for data files.

Use a concrete type derived from `WaveBeginning`.

| Member | What it does |
| --- | --- |
| `required float Seconds { get; init; }` | Gets how long it takes. In a data file, minimum `0`, maximum `3600`. |

## BeginsAfterSeconds

[Source](../../src/Shvlchck.Enemies/WavesFile.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record BeginsAfterSeconds : WaveBeginning`

It begins some time after the wave before began. The first wave counts from the beginning.

Use `new BeginsAfterSeconds()`.

## BeginsWhenBeaten

[Source](../../src/Shvlchck.Enemies/WavesFile.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record BeginsWhenBeaten : WaveBeginning`

It begins when everybody of all waves before is beaten.

Use `new BeginsWhenBeaten()`.

## WaveArrival

[Source](../../src/Shvlchck.Enemies/WavesFile.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record WaveArrival`

One kind of enemy in a wave, for data files.

Create it with `new WaveArrival { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Enemy { get; init; }` | Gets the kind of enemy. |
| `required int Count { get; init; }` | Gets how many come. In a data file, minimum `1`, maximum `1000`. |
| `float? OverSeconds { get; init; }` | Gets how long it takes until all of them are there, or null for all at once. Leave it out when all come at once. In a data file, minimum `0`, maximum `600`. |
| `float? AfterSeconds { get; init; }` | Gets how long after the beginning of the wave the first one comes, or null for at once. Leave it out for at once. In a data file, minimum `0`, maximum `600`. |
| `required WavePlace From { get; init; }` | Gets where they come from. |

## WavePlace

[Source](../../src/Shvlchck.Enemies/WavesFile.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`abstract record WavePlace`

Where enemies of a wave come from, for data files.

Use a concrete type derived from `WavePlace`.

## FromMarks

[Source](../../src/Shvlchck.Enemies/WavesFile.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record FromMarks : WavePlace`

They come from places that are marked in the map.

Create it with `new FromMarks { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Mark { get; init; }` | Gets the name of the mark. |

## FromEdges

[Source](../../src/Shvlchck.Enemies/WavesFile.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record FromEdges : WavePlace`

They come from just outside of what the camera shows.

Use `new FromEdges()`.

***

❰ [Back to the API reference](README.md)
