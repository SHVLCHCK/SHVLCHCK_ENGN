❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Fights</h1>

</div>

Runs real-time fights from above or from the side. Fighters can use moves, fire shots and leave harmful clouds. It uses [Shvlchck.Core](Shvlchck.Core.md).

| Type | What it does |
| --- | --- |
| [Cloud](#cloud) | A round place that hurts for a while. |
| [CloudSettings](#cloudsettings) | One kind of cloud, for data files: a round place that hurts for a while, such as stink, fire or a puddle. |
| [Fight](#fight) | A fight in real time, with any number of fighters, seen from above or from the side. |
| [FightArea](#fightarea) | The area that an attack hits. |
| [CircleArea](#circlearea) | Everything around the attacker, such as for a stomp. |
| [SliceArea](#slicearea) | A slice of a circle in front of the attacker, such as for a swing. |
| [StripArea](#striparea) | A straight strip in front of the attacker, such as for a thrust. |
| [BoxArea](#boxarea) | A box to the right or the left of the attacker, for a game that is seen from the side. |
| [BodyArea](#bodyarea) | The body of the attacker, such as for somebody who runs into others. |
| [FightSide](#fightside) | Whom somebody fights for. |
| [FightEventKind](#fighteventkind) | What happened in a fight. |
| [FightEvent](#fightevent) | One thing that happened in the last step of a fight, for sounds, effects and points. |
| [Fighter](#fighter) | Somebody who fights: the heroine, a rat, a boss, or a jar that can break. |
| [FighterSettings](#fightersettings) | What somebody who fights can take, for data files. |
| [FightTouch](#fighttouch) | What touching somebody does, for data files. |
| [JumpOnTop](#jumpontop) | What happens when somebody jumps on top of somebody else, for data files. |
| [WhenHit](#whenhit) | What a hit does to somebody, apart from taking health. |
| [HitAreaShape](#hitareashape) | The shapes in which an attack can be shown on the ground. |
| [HitArea](#hitarea) | An area that an attack hits or will hit, for a warning on the ground. |
| [MovePart](#movepart) | One part of a move. |
| [WindUpPart](#winduppart) | Getting ready. |
| [WarnPart](#warnpart) | Getting ready so that everybody sees it. |
| [StrikePart](#strikepart) | An area that hits, for as long as the part lasts. |
| [BodyPart](#bodypart) | Going somewhere fast with the whole body, which can hurt whoever is in the way. |
| [DashPart](#dashpart) | Going fast in one direction, such as a roll. |
| [JumpPart](#jumppart) | Leaving the ground, in a game that is seen from the side. |
| [ShootPart](#shootpart) | Sending off one shot or several at the beginning of the part. |
| [LeavePart](#leavepart) | Leaving a cloud where the fighter is at the beginning of the part. |
| [CallPart](#callpart) | Bringing other enemies. |
| [OwnPart](#ownpart) | Something that only the game knows, such as pushing the walls together. |
| [RestPart](#restpart) | Coming to rest after an attack. |
| [FightPush](#fightpush) | How far a hit pushes somebody. |
| [MovesFile](#movesfile) | Everything that somebody can do in a fight: the moves of the heroine as well as those of the smallest rat. |
| [Shot](#shot) | Something that somebody sent off, and that flies by itself. |
| [ShotSettings](#shotsettings) | One kind of shot, for data files: something small that flies by itself and hits the first one in its way. |
| [Weapon](#weapon) | A weapon that fires by itself. |
| [WeaponsFile](#weaponsfile) | Weapons that fire by themselves, while the one who has them walks and does something else. |
| [WeaponSettings](#weaponsettings) | One weapon, for data files. |
| [WeaponAim](#weaponaim) | Where a weapon aims that fires by itself. |

## Cloud

[Source](../../src/Shvlchck.Fights/Cloud.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed class Cloud`

A round place that hurts for a while. A `leave` part makes one, or a shot that ends. The fight uses the object again for another cloud after this one is gone, so do not keep it beyond the step.

Get it from `Fight.Clouds`.

| Member | What it does |
| --- | --- |
| `int Number { get; }` | Gets a number that no other cloud of this fight ever has. |
| `string Name { get; } = ""` | Gets the kind of cloud, which is its name in the file. |
| `CloudSettings Settings { get; } = null!` | Gets what the file says about it. |
| `Fighter Owner { get; } = null!` | Gets who left it. |
| `FightSide Side { get; }` | Gets whom it fights for. |
| `string Move { get; } = ""` | Gets the move that left it, or that sent off the shot that left it. |
| `Vector2 Place { get; }` | Gets its middle, in tiles. |
| `float Growth { get; }` | Gets how much of it has grown, from 0 to 1. It hurts only at 1. |
| `float TimeLeft { get; }` | Gets how much of the time in which it hurts is left, from 1 to 0, such as for fading out. |

## CloudSettings

[Source](../../src/Shvlchck.Fights/CloudSettings.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record CloudSettings`

One kind of cloud, for data files: a round place that hurts for a while, such as stink, fire or a puddle. It first grows, which is its warning.

Create it with `new CloudSettings { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float Tiles { get; init; }` | Gets how far it reaches from its middle. In a data file, minimum `0.05`, maximum `FightArea.MostTiles`. |
| `required float SecondsToGrow { get; init; }` | Gets how long it grows. In a data file, minimum `0`, maximum `MovePart.MostSeconds`. |
| `required float Seconds { get; init; }` | Gets how long it hurts. In a data file, minimum `0`, maximum `3600`. |
| `int? MostAtOnce { get; init; }` | Gets how many of them there are at most, or null for 50. Leave it out for 50. In a data file, minimum `1`, maximum `1000`. |
| `required int Damage { get; init; }` | Gets how much health it takes. In a data file, minimum `0`, maximum `1000000`. |
| `float? SecondsBetweenHits { get; init; }` | Gets how long it takes until it hurts the same one again, or null for one second. Leave it out for 1. In a data file, minimum `0.05`, maximum `3600`. |
| `FightPush? Push { get; init; }` | Gets how far a hit pushes, or null for not at all. Leave it out for not at all. |
| `float? DazedSeconds { get; init; }` | Gets how long a hit dazes, or null for as long as the one who is hit says. Leave it out for the 'dazedSeconds' of the one who is hit. In a data file, minimum `0`, maximum `MovePart.MostSeconds`. |
| `bool? HitsOwnSide { get; init; }` | Gets whether it also hits those of the own side, or null for no. Leave it out for no. |

## Fight

[Source](../../src/Shvlchck.Fights/Fight.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed class Fight`

A fight in real time, with any number of fighters, seen from above or from the side. In each step of the game, first say what everybody wants. Then call `BeginStep`. If it says yes, move everybody who walks or is carried, and call `EndStep`, which finds out who was hit. Afterward, `Events` has everything that happened, for sounds, effects and points. The fight knows no walls and no pictures. The same steps have the same result on every computer, and no step makes garbage once the lists are long enough.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `Fight(int stepsPerSecond, Func<Vector2, Vector2, bool>? isLineFree = null, bool isSeenFromTheSide = false)` | Creates a fight without anybody. `stepsPerSecond` — How many steps make one second, which is `stepsPerSecond` in `game.json`. `isLineFree` — Says whether an attack can get from one place to another, so that nobody hits through a wall. For a tile map, give `map.IsLineFree`. Null when there are no walls. `isSeenFromTheSide` — Whether up is up, as in a game in which somebody jumps. Then pushes go to the side and throw somebody up a little, moves can jump, and somebody can fall on top of somebody else. In a view from above, up is only another direction. `ArgumentOutOfRangeException` if `stepsPerSecond` is zero or negative. |
| `bool IsSeenFromTheSide { get; }` | Gets whether the fight is seen from the side, where up is up. Otherwise it is seen from above. |
| `ReadOnlySpan<Fighter> Fighters { get; }` | Gets everybody in the fight, in the order in which they came. Do not keep it beyond this step. |
| `ReadOnlySpan<Shot> Shots { get; }` | Gets all shots that fly, in the order in which they were sent off. Do not keep it beyond this step. |
| `ReadOnlySpan<Cloud> Clouds { get; }` | Gets all clouds, from the oldest to the newest. Do not keep it beyond this step. |
| `ReadOnlySpan<Weapon> Weapons { get; }` | Gets all weapons that fire by themselves, in the order in which they were added. Do not keep it beyond this step. |
| `ReadOnlySpan<FightEvent> Events { get; }` | Gets what happened in the last step, in its order. Do not keep it beyond this step. |
| `bool IsFrozen { get; }` | Gets whether the fight stands still for a moment, because a hit was heavy. |
| `Fighter Add(FightSide side, FighterSettings settings, MovesFile? moves, Vector2 body, Vector2 feet, string? name = null, int? health = null)` | Brings somebody into the fight, who looks down at first, or to the right in a fight that is seen from the side. `side` — Whom they fight for. `settings` — What they can take. `moves` — What they can do, or null for nothing. `body` — How wide and high the body is, in tiles. For somebody who walks, take the box of the walker. `feet` — The middle of the lower side of the body, in tiles. `name` — Who it is, for reports, or null. `health` — How much health is left at the beginning, such as for a hero who comes from another room with fewer hearts. Null is all of it. `ArgumentOutOfRangeException` — Thrown when the health is below 1 or above what the settings say. **Returns** The fighter. `ArgumentNullException` if `settings` is null. Both body dimensions must be finite and positive (`ArgumentOutOfRangeException`). Invalid foot coordinates or side-only moves or settings in a top-down fight throw `ArgumentException`. |
| `void Change(Fighter fighter, FighterSettings settings, MovesFile? moves)` | Gives somebody other settings and other moves, such as a hero who puts on heavy boots. Whoever it is stays where they are. A move that goes on ends as it began, and the next one is one of the new ones. `fighter` — Who changes. `settings` — What they can take from now on. With more health than before, the new part is empty, see `Fighter.Heal`. With less, what is too much is lost. `moves` — What they can do from now on, or null for nothing. It needs the shots and clouds of the move that goes on. `ArgumentException` — Thrown when the settings make no sense, or have stages. A boss with stages goes through its fight with the settings of its beginning. `ArgumentNullException` if `fighter` is null. `ArgumentNullException` if `settings` is null. |
| `void Remove(Fighter fighter)` | Takes somebody out of the fight who was not beaten, such as one who runs away. Nothing can hit them from now on. The next step says `FightEventKind.Gone`. `fighter` — The fighter. `ArgumentNullException` if `fighter` is null. A fighter outside this fight causes `ArgumentException`. |
| `Weapon AddWeapon(Fighter owner, WeaponsFile file, string name)` | Gives somebody a weapon that fires by itself, beside whatever they do. One fighter can have several, and also the same one twice. It goes when its owner does. `owner` — Who gets it. `file` — The file with the weapons. `name` — The name of the weapon in the file. `ArgumentException` — Thrown when there is no such weapon, or a weapon cannot do its move. **Returns** The weapon. `ArgumentNullException` if `owner` is null. `ArgumentNullException` if `file` is null. |
| `void RemoveWeapon(Weapon weapon)` | Takes a weapon away. What it has sent off already flies on. `weapon` — The weapon. `ArgumentNullException` if `weapon` is null. A weapon outside this fight causes `ArgumentException`. |
| `void SendShot(Fighter owner, MovesFile moves, string shot, Vector2 place, Vector2 direction)` | Sends a shot off from any place, without a move. It is for what the game itself lets happen, such as a spark that jumps from somebody who was hit to the next one. Call it between `BeginStep` and `EndStep`. Its events have the name of the shot as their move. Whoever stands where it begins is hit at once, so begin beside them when it should pass them by. `owner` — Whose shot it is. It hits only those of another side, unless its settings say otherwise. `moves` — The file with the shot. `shot` — The name of the shot in the file. `place` — Where it begins, in tiles. `direction` — Where it flies. Its length does not matter, but it cannot be 0. `ArgumentException` — Thrown when there is no such shot, or the direction is 0. `InvalidOperationException` — Thrown when no step has begun. |
| `void LeaveCloud(Fighter owner, MovesFile moves, string cloud, Vector2 place)` | Leaves a cloud at any place, without a move, such as fire behind somebody who rolls. A cloud that grows in no time and stays for a moment is a blow around a place. Call it between `BeginStep` and `EndStep`. Its events have the name of the cloud as their move. `owner` — Whose cloud it is. It hurts only those of another side, unless its settings say otherwise. `moves` — The file with the cloud. `cloud` — The name of the cloud in the file. `place` — Its middle, in tiles. `ArgumentException` — Thrown when there is no such cloud. `InvalidOperationException` — Thrown when no step has begun. |
| `bool BeginStep()` | Begins a step: moves go on or begin, and everybody knows how fast to go. When it says no, the fight stands still for a moment after a heavy hit. Then move nobody, and do not call `EndStep`. What somebody asked for is not forgotten. `InvalidOperationException` — Thrown when the step before has not ended. **Returns** Whether the step takes place. |
| `void EndStep()` | Ends a step: lets shots fly, and finds out who was hit. Everybody who hits at the same moment counts, also two who hit each other. `InvalidOperationException` — Thrown when no step has begun. |
| `void FindWarnedAreas(Fighter fighter, List<HitArea> areas)` | Finds everything that a fighter who warns will hit, with the same numbers that decide who is hit, so that a warning on the ground always shows exactly that. It ends at walls. A shot that follows somebody is shown as if it flew straight. `fighter` — The fighter. `areas` — Gets the areas. It is emptied first, and stays empty when the fighter does not warn. `ArgumentNullException` if `fighter` is null. `ArgumentNullException` if `areas` is null. |
| `static HitArea? FindHitArea(Fighter fighter)` | Gives the area that a fighter hits right now, or null when the fighter hits nobody. `fighter` — The fighter. **Returns** The area of a strike, or the body during a dash that hurts. `ArgumentNullException` if `fighter` is null. |
| `static HitArea? FindHitArea(Weapon weapon)` | Gives the area that a weapon hits right now, or null when it hits nobody. Its shots are in `Shots`. `weapon` — The weapon. **Returns** The area of a strike. `ArgumentNullException` if `weapon` is null. |
| `void ReportState(GameState state)` | Adds all fighters, shots, clouds and weapons to the state of the game, for a run without a window. Call it from `ReportState` of the game, with a group of its own such as `state.AddGroup("fight")`. `state` — The group that gets them. `ArgumentNullException` if `state` is null. |
| `void FindWithin(Vector2 center, float tiles, List<Fighter> found, FightSide? side = null)` | Finds everybody within a circle, quickly also in a large crowd. While a step goes on, it looks at where everybody was at its beginning, so that it does not matter who moves first. Whoever is beaten is not found. `center` — The middle of the circle, in tiles. `tiles` — How far it reaches. Whoever is touched by it is found. `found` — Gets everybody who is found. It is emptied first, so that the same list can be used in each step. `side` — Only those on this side, or null for all. `ArgumentNullException` if `found` is null. `ArgumentException` if `center` has a nonfinite value. `ArgumentOutOfRangeException` unless `tiles` is finite and at least 0. |

Given `Fight fight`.

```csharp
if (fight.BeginStep())
{
    // Move the fighters here.
    fight.EndStep();
}
```

## FightArea

[Source](../../src/Shvlchck.Fights/FightArea.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`abstract record FightArea`

The area that an attack hits. It begins at the middle of the attacker's body and points to where the attacker aims. All sizes are in tiles. The shapes are the same as those of the warning areas in the library of effects.

Use a concrete type derived from `FightArea`.

## CircleArea

[Source](../../src/Shvlchck.Fights/FightArea.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record CircleArea : FightArea`

Everything around the attacker, such as for a stomp.

Create it with `new CircleArea { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float Tiles { get; init; }` | Gets how far it reaches from the middle of the attacker. In a data file, minimum `0.01`, maximum `MostTiles`. |

## SliceArea

[Source](../../src/Shvlchck.Fights/FightArea.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record SliceArea : FightArea`

A slice of a circle in front of the attacker, such as for a swing.

Create it with `new SliceArea { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float Tiles { get; init; }` | Gets how far it reaches from the middle of the attacker. In a data file, minimum `0.01`, maximum `MostTiles`. |
| `required float Degrees { get; init; }` | Gets how far it is open. 180 is half a circle. In a data file, minimum `1`, maximum `360`. |
| `float? TilesBehind { get; init; }` | Gets how far behind the middle of the attacker its tip is, or null for not at all. Leave it out for 0. In a data file, minimum `0`, maximum `MostTiles`. |

## StripArea

[Source](../../src/Shvlchck.Fights/FightArea.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record StripArea : FightArea`

A straight strip in front of the attacker, such as for a thrust. It turns with the aim.

Create it with `new StripArea { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float Tiles { get; init; }` | Gets how far it reaches from the middle of the attacker. In a data file, minimum `0.01`, maximum `MostTiles`. |
| `required float TilesWide { get; init; }` | Gets how wide it is. In a data file, minimum `0.01`, maximum `MostTiles`. |

## BoxArea

[Source](../../src/Shvlchck.Fights/FightArea.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record BoxArea : FightArea`

A box to the right or the left of the attacker, for a game that is seen from the side. It never turns.

Create it with `new BoxArea { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float Tiles { get; init; }` | Gets how far it reaches from the middle of the attacker. In a data file, minimum `0.01`, maximum `MostTiles`. |
| `required float TilesHigh { get; init; }` | Gets how high it is. In a data file, minimum `0.01`, maximum `MostTiles`. |
| `float? TilesUp { get; init; }` | Gets how far above the feet of the attacker it begins, or null for at the feet. Leave it out for 0. In a data file, minimum `-MostTiles`, maximum `MostTiles`. |

## BodyArea

[Source](../../src/Shvlchck.Fights/FightArea.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record BodyArea : FightArea`

The body of the attacker, such as for somebody who runs into others.

Use `new BodyArea()`.

| Member | What it does |
| --- | --- |
| `float? TilesAround { get; init; }` | Gets how far it reaches beyond the body on each side, or null for not at all. Leave it out for 0. In a data file, minimum `0`, maximum `MostTiles`. |

## FightSide

[Source](../../src/Shvlchck.Fights/FightEvent.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`enum FightSide`

Whom somebody fights for. An attack hits everybody who is not on the side of the attacker.

Use `FightSide.Players` or another value below.

| Value | What it does |
| --- | --- |
| `Players = 0` | The players, and whoever helps them. |
| `Enemies = 1` | Whoever is against the players. |
| `Things = 2` | Things that anybody can hit, such as a jar. |

## FightEventKind

[Source](../../src/Shvlchck.Fights/FightEvent.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`enum FightEventKind`

What happened in a fight.

Use `FightEventKind.MoveBegan` or another value below.

| Value | What it does |
| --- | --- |
| `MoveBegan = 0` | Somebody began a move. |
| `PartBegan = 1` | The next part of a move began. The first part has one too, right after `MoveBegan`. |
| `Hit = 2` | An attack hit somebody. |
| `Avoided = 3` | An attack reached somebody who was safe, such as in the middle of a roll. Each attack says it once. |
| `Beaten = 4` | Somebody lost the last health. It comes right after the `Hit`. |
| `Gone = 5` | Somebody who was beaten is taken out of the fight. This is the last moment to look at the fighter, because the fight uses the object again for the next one who comes. |
| `Blocked = 6` | A blow bounced off somebody who can only be hit when open, see `FighterSettings.OnlyHitWhenOpen`. Each attack says it once. |
| `ShotFired = 7` | Somebody sent off a shot. There is one event for each shot. |
| `ShotEnded = 8` | A shot is over, because it hit somebody or a wall, or came as far as it can. |
| `ShotSweptAway = 9` | A strike swept a shot away. `FightEvent.Attacker` is the one who did it. |
| `CloudLeft = 10` | Somebody or a shot left a cloud. It hurts nobody until it has grown. |
| `JumpedOn = 11` | Somebody fell on top of somebody who can be jumped on, and bounces. `FightEvent.Attacker` is the one who jumped. The `Hit` comes right after it, if it counts. |
| `StageBegan = 12` | Somebody with stages lost all health of one of them, and the next one began. It comes right after the `Hit`. |
| `WeaponFired = 13` | A weapon that fires by itself began its move. `FightEvent.Fighter` has it, and `FightEvent.Thing` is its name. |

## FightEvent

[Source](../../src/Shvlchck.Fights/FightEvent.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`readonly record struct FightEvent(FightEventKind Kind, Fighter Fighter, Fighter? Attacker, string? Move, int Damage, Vector2 Place, string? Thing = null)`

One thing that happened in the last step of a fight, for sounds, effects and points. `Kind` — What happened. `Fighter` — Whom it is about: who began, who was hit, who was beaten, or whose shot or cloud it is. `Attacker` — Who hit, or null when nobody did. For a shot or a cloud, this is the one who sent it off or left it. `Move` — The name of the move that began or that hit, or null. A hit without one was a touch, or a jump on top of somebody. `Damage` — How much health it took. `Place` — Where it happened, in tiles. For a hit, this is the place of the body that is nearest to the attacker, the shot or the middle of the cloud. `Thing` — The name of the shot, the cloud or the weapon that did it, or null when a fighter did it. A blow of a weapon has none.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## Fighter

[Source](../../src/Shvlchck.Fights/Fighter.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed class Fighter`

Somebody who fights: the heroine, a rat, a boss, or a jar that can break. `Fight.Add` makes one. In each step, the game says what the fighter wants with `TurnTo` and `Wish`, moves whatever walks, and says with `MoveTo` where it is now. The fight uses the object again for somebody else after the fighter is `IsGone`. `Number` is never used again.

Get it from `Fight.Add`.

| Member | What it does |
| --- | --- |
| `int Number { get; }` | Gets a number that no other fighter of this fight ever has. |
| `string? Name { get; }` | Gets who it is, such as "rat". Only reports use it. Enemies have their name in the file. |
| `FightSide Side { get; }` | Gets whom the fighter fights for. |
| `Vector2 Body { get; }` | Gets how wide and high the body is, in tiles. |
| `Vector2 Feet { get; }` | Gets the middle of the lower side of the body, in tiles. |
| `Vector2 PreviousFeet { get; }` | Gets where the feet were before this step, for smooth drawing. |
| `bool IsOnGround { get; }` | Gets whether the fighter stands on the ground, as `MoveTo` said. It only matters in a fight that is seen from the side. |
| `float BounceTilesHigh { get; }` | Gets how high the fighter bounces after this step, in tiles, or 0. It is above 0 only after an `Fight.EndStep` in which the fighter fell on top of somebody. Then the game throws them up, such as with `PlatformerCharacter.Throw`. |
| `Vector2 Center { get; }` | Gets the middle of the body, in tiles. |
| `Vector2 Aim { get; }` | Gets where the fighter aims, one tile long. During a move it changes only while a `WarnPart` still aims. |
| `int Health { get; }` | Gets how much health is left. |
| `int MostHealth { get; }` | Gets how much health there was at the beginning. For a boss, this is the beginning of the stage. |
| `int Stage { get; }` | Gets in which stage a boss is, counted from 0. For everybody else it is 0. |
| `int StageCount { get; }` | Gets how many stages there are. Without stages it is 1. |
| `float Tempo { get; } = 1f` | Gets how fast the fighter does things. With 1, all times are as in the file. With 2, warnings, dashes and pauses take half as long. No warning gets shorter than 0.4 seconds, or than its own time, and it never stops aiming later. An open rest, a strike and a jump stay as long as they are. It counts from the next part on. |
| `bool IsBeaten { get; }` | Gets whether no health is left. The fighter can still be seen until it is `IsGone`. |
| `float BeatenProgress { get; }` | Gets how much of the time after being beaten is over, from 0 to 1, such as for falling over. |
| `bool IsGone { get; }` | Gets whether the fighter is no longer part of the fight. |
| `bool IsDazed { get; }` | Gets whether the fighter can do nothing after a hit. |
| `bool IsSafe { get; }` | Gets whether nothing can hit the fighter, whatever the reason. For somebody who can only be hit when open, see also `IsClosed`. |
| `bool IsSafeAfterHit { get; }` | Gets whether nothing can hit the fighter because something just did. Games let the picture blink meanwhile. |
| `bool IsClosed { get; }` | Gets whether blows bounce off now, see `FighterSettings.OnlyHitWhenOpen`. |
| `bool IsHidden { get; }` | Gets whether the fighter is hidden, such as below the ground, see `OwnPart.IsHidden`. Nothing can hit them, and `Fight.FindWithin` does not find them. |
| `float SecondsSinceHit { get; }` | Gets how long the last hit was ago, in seconds, or infinity when there was none, such as for a white flash. It stands still while the fight does. |
| `string? Move { get; }` | Gets the name of the move that goes on, or null. |
| `MovePart? Part { get; }` | Gets the part of the move that goes on, or null. |
| `int PartIndex { get; }` | Gets which part of the move goes on, counted from 0. |
| `bool IsAiming { get; }` | Gets whether a warning still turns toward the target. It says no in its last moments, and without a warning. |
| `float PartProgress { get; }` | Gets how much of the part is over at the end of this step, from 0 to 1. |
| `float SecondsInMove { get; }` | Gets how long the move has lasted at the end of this step, in seconds, such as for choosing a picture. |
| `bool IsCarried { get; }` | Gets whether something else than walking moves the fighter in this step: a dash, a jump of a move, or a push. Then move it by `Velocity`, such as with `Walker.Glide` or `PlatformerCharacter.Glide`. |
| `Vector2 Velocity { get; }` | Gets how far a dash, a jump or a push would carry the fighter in one second, in tiles. Without one it is zero. |
| `float SpeedShare { get; }` | Gets how much of the walking speed is left in this step. It is 1 without a move, and 0 for somebody who is dazed. Seen from the side, a move slows nobody down who is in the air, so a jump always gets as far as without it. |
| `bool HurtsByTouching { get; }` | Gets whether touching the body hurts the other side now, see `FighterSettings.Touch`. Whoever is beaten or dazed hurts nobody. |
| `string? WishedMove { get; }` | Gets the move that was asked for and did not begin yet, or null. |
| `void Wish(string move)` | Asks for a move. It begins in the next `Fight.BeginStep`, or as soon as the current move allows it. A press that comes too early is remembered for as long as the settings say. A new wish replaces the one before. `move` — The name of the move. `ArgumentException` — Thrown when the fighter does not know the move. The message lists those that it knows. |
| `void Interrupt(string move)` | Begins a move in the next `Fight.BeginStep`, whatever goes on, for a rule that only the game knows: when the badger dashes over a hole, it is stuck. What goes on is cut short, also a daze. Whoever is beaten does nothing anymore. `move` — The name of the move. `ArgumentException` — Thrown when the fighter does not know the move. The message lists those that it knows. |
| `void Heal(int health)` | Gives health back, such as for a heart that the hero picked up. It never gets more than `MostHealth`, and whoever is beaten stays beaten. `health` — How much. `ArgumentOutOfRangeException` — Thrown when it is less than zero. |
| `void AimAt(Vector2 place)` | Aims at a place, as `TurnTo` does in its direction. A `JumpPart` with `JumpPart.LandsAtTarget` comes down there. `place` — The place, in tiles. Take the middle of whoever is the target. `ArgumentException` if `place` has a nonfinite value. |
| `void TurnTo(Vector2 direction)` | Aims somewhere else. During a move, or while the fighter is dazed, it counts only from the next move on, so that nobody can turn an attack that has begun. Only a `WarnPart` turns with it while it `IsAiming`. `direction` — The direction, with any length. Y points up. With zero, nothing changes. `ArgumentException` if `direction` has a nonfinite value. |
| `void MoveTo(Vector2 feet, bool isOnGround = true)` | Says where the fighter is now. Call it in each step in which the fighter moved, before `Fight.EndStep`. `feet` — The middle of the lower side of the body, in tiles. `isOnGround` — Whether the fighter stands on something. In a fight that is seen from the side, always say it, such as with `PlatformerCharacter.IsOnGround`, because a jump of a move ends on landing. For somebody who flies, say yes. Seen from above, it changes nothing. `ArgumentException` if `feet` has a nonfinite value. |
| `void StopMove()` | Stops the move that goes on, such as when a warning makes no sense anymore. A wish is forgotten too. |

Given `Fighter fighter`.

```csharp
fighter.Heal(1);
```

## FighterSettings

[Source](../../src/Shvlchck.Fights/FighterSettings.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record FighterSettings`

What somebody who fights can take, for data files.

Create it with `new FighterSettings { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required int Health { get; init; }` | Gets how much health there is at the beginning. In a data file, minimum `1`, maximum `1000000`. |
| `required WhenHit WhenHit { get; init; }` | Gets what a hit does. |
| `required float BeatenSeconds { get; init; }` | Gets how long somebody who was beaten stays in the fight. In a data file, minimum `0`, maximum `MovePart.MostSeconds`. |
| `float? RememberSeconds { get; init; }` | Gets how long a press that comes too early still counts, or null for not at all. Leave it out for not at all. In a data file, minimum `0`, maximum `2`. |
| `bool? OnlyHitWhenOpen { get; init; }` | Gets whether blows count only during a rest that is open, or null for always. Leave it out when blows always count. |
| `FightTouch? Touch { get; init; }` | Gets what touching the body does to the other side, or null for nothing. Leave it out when touching hurts nobody. |
| `bool? CanBeJumpedOn { get; init; }` | Gets whether somebody can jump on top of the fighter, or null for no. Leave it out for no. |
| `JumpOnTop? JumpsOn { get; init; }` | Gets what happens when the fighter jumps on somebody who can be jumped on, or null for nothing. Leave it out for nothing. |

## FightTouch

[Source](../../src/Shvlchck.Fights/FighterSettings.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record FightTouch`

What touching somebody does, for data files. It comes without a warning, because everybody can see where the body is.

Create it with `new FightTouch { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required int Damage { get; init; }` | Gets how much health it takes. In a data file, minimum `0`, maximum `1000000`. |
| `FightPush? Push { get; init; }` | Gets how far it pushes, or null for not at all. Leave it out for not at all. |
| `float? DazedSeconds { get; init; }` | Gets how long it dazes, or null for as long as the one who is hit says. Leave it out for the 'dazedSeconds' of the one who is hit. In a data file, minimum `0`, maximum `MovePart.MostSeconds`. |

## JumpOnTop

[Source](../../src/Shvlchck.Fights/FighterSettings.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record JumpOnTop`

What happens when somebody jumps on top of somebody else, for data files.

Create it with `new JumpOnTop { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required int Damage { get; init; }` | Gets how much health it takes. In a data file, minimum `0`, maximum `1000000`. |
| `required float BounceTilesHigh { get; init; }` | Gets how high the one who jumped bounces. In a data file, minimum `0`, maximum `1000`. |

## WhenHit

[Source](../../src/Shvlchck.Fights/FighterSettings.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record WhenHit`

What a hit does to somebody, apart from taking health.

Create it with `new WhenHit { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float DazedSeconds { get; init; }` | Gets how long somebody can do nothing after a hit. In a data file, minimum `0`, maximum `MovePart.MostSeconds`. |
| `required bool StopsMove { get; init; }` | Gets whether a hit stops a move. |
| `float? PushShare { get; init; }` | Gets how much of a push counts, or null for all of it. Leave it out for 1. In a data file, minimum `0`, maximum `10`. |
| `float? SafeSeconds { get; init; }` | Gets how long nothing can hit again, or null for not at all. Leave it out for not at all. In a data file, minimum `0`, maximum `MovePart.MostSeconds`. |

## HitAreaShape

[Source](../../src/Shvlchck.Fights/HitArea.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`enum HitAreaShape`

The shapes in which an attack can be shown on the ground. They are those of the warning areas in the library of effects.

Use `HitAreaShape.Circle` or another value below.

| Value | What it does |
| --- | --- |
| `Circle = 0` | A whole circle around `HitArea.Place`. |
| `Slice = 1` | A slice of a circle with its tip at `HitArea.Place`. |
| `Strip = 2` | A straight strip that begins at `HitArea.Place`. |

## HitArea

[Source](../../src/Shvlchck.Fights/HitArea.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`readonly record struct HitArea(HitAreaShape Shape, Vector2 Place, Vector2 Direction, float Tiles, float TilesWide, float Degrees)`

An area that an attack hits or will hit, for a warning on the ground. `Shape` — Its shape. `Place` — The middle of a circle, the tip of a slice, or the middle of the side at which a strip begins, in tiles. `Direction` — Where it points, one tile long. A circle looks the same in every direction. `Tiles` — How far it reaches from its place. `TilesWide` — How wide a strip is. It is 0 for the others. `Degrees` — How far a slice is open. It is 360 for a circle and 0 for a strip.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

| Member | What it does |
| --- | --- |
| `bool IsWayOfJump { get; init; }` | Gets whether this is only a piece of the way through the air of a jump. The pieces cover each other, and the place where the jump ends comes after them as an area of its own. So a picture is easier to read when it shows the pieces as a row of dots, and only the end as a whole warning. |

## MovePart

[Source](../../src/Shvlchck.Fights/MovePart.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`abstract record MovePart`

One part of a move. The parts follow each other. Times are in seconds, and lengths in tiles.

Use a concrete type derived from `MovePart`.

| Member | What it does |
| --- | --- |
| `required float Seconds { get; init; }` | Gets how long the part lasts. In a data file, minimum `0`, maximum `MostSeconds`. |
| `IReadOnlyList<string>? StopsFor { get; init; }` | Gets the moves that can begin before this part is over, or null for none. The rest of this move is then left out. Without it, every move waits until this one is over. |
| `abstract string KindName { get; }` | Gets the name of its kind as in the file, such as `strike`, or the name of an own part. A figure can use it to find the moment of its movement in which the part begins. |

## WindUpPart

[Source](../../src/Shvlchck.Fights/MovePart.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record WindUpPart : MovePart`

Getting ready. Nothing hits yet.

Use `new WindUpPart()`.

| Member | What it does |
| --- | --- |
| `override string KindName { get; }` | The name in the file is `"windUp"`. |
| `float? SpeedShare { get; init; }` | Gets how much of the walking speed is left, or null for nothing. Leave it out to stand still. In a data file, minimum `0`, maximum `1`. |

## WarnPart

[Source](../../src/Shvlchck.Fights/MovePart.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record WarnPart : MovePart`

Getting ready so that everybody sees it. The attack goes on turning toward its target for a while, and `Fight.FindWarnedAreas` says what it will hit.

Use `new WarnPart()`.

| Member | What it does |
| --- | --- |
| `override string KindName { get; }` | The name in the file is `"warn"`. |
| `float? SpeedShare { get; init; }` | Gets how much of the walking speed is left, or null for nothing. Leave it out to stand still. In a data file, minimum `0`, maximum `1`. |
| `float? StopsAimingBefore { get; init; }` | Gets how long before the end the aim stays as it is, or null for not at all. Leave it out to aim until the end. In a data file, minimum `0`, maximum `MostSeconds`. |

## StrikePart

[Source](../../src/Shvlchck.Fights/MovePart.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record StrikePart : MovePart`

An area that hits, for as long as the part lasts. It hits each fighter at most once.

Create it with `new StrikePart { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `override string KindName { get; }` | The name in the file is `"strike"`. |
| `float? SpeedShare { get; init; }` | Gets how much of the walking speed is left, or null for nothing. Leave it out to stand still. In a data file, minimum `0`, maximum `1`. |
| `required FightArea Area { get; init; }` | Gets the area. |
| `required int Damage { get; init; }` | Gets how much health a hit takes. In a data file, minimum `0`, maximum `1000000`. |
| `FightPush? Push { get; init; }` | Gets how far a hit pushes, or null for not at all. Leave it out for not at all. |
| `float? DazedSeconds { get; init; }` | Gets how long a hit dazes, or null for as long as the one who is hit says. Leave it out for the 'dazedSeconds' of the one who is hit. In a data file, minimum `0`, maximum `MostSeconds`. |
| `float? FreezeSeconds { get; init; }` | Gets how long the whole fight stands still when it hits, or null for not at all. Leave it out for not at all. In a data file, minimum `0`, maximum `1`. |
| `bool? HitsOwnSide { get; init; }` | Gets whether it also hits those of the own side, or null for no. Leave it out for no. |

## BodyPart

[Source](../../src/Shvlchck.Fights/MovePart.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`abstract record BodyPart : MovePart`

Going somewhere fast with the whole body, which can hurt whoever is in the way. It is a dash or a jump.

Use a concrete type derived from `BodyPart`.

| Member | What it does |
| --- | --- |
| `int? Damage { get; init; }` | Gets how much health it takes from whoever is in the way, or null when it hurts nobody. Leave it out when it hurts nobody. In a data file, minimum `0`, maximum `1000000`. |
| `float? TilesAround { get; init; }` | Gets how far beyond the body it hits, or null for not at all. Leave it out for 0. In a data file, minimum `0`, maximum `1000`. |
| `FightPush? Push { get; init; }` | Gets how far a hit pushes, or null for not at all. Leave it out for not at all. |
| `float? DazedSeconds { get; init; }` | Gets how long a hit dazes, or null for as long as the one who is hit says. Leave it out for the 'dazedSeconds' of the one who is hit. In a data file, minimum `0`, maximum `MostSeconds`. |
| `float? FreezeSeconds { get; init; }` | Gets how long the whole fight stands still when it hits, or null for not at all. Leave it out for not at all. In a data file, minimum `0`, maximum `1`. |
| `bool? HitsOwnSide { get; init; }` | Gets whether it also hits those of the own side, or null for no. Leave it out for no. |

## DashPart

[Source](../../src/Shvlchck.Fights/MovePart.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record DashPart : BodyPart`

Going fast in one direction, such as a roll. It can hurt whoever is in the way.

Create it with `new DashPart { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `override string KindName { get; }` | The name in the file is `"dash"`. |
| `required float Tiles { get; init; }` | Gets how far it goes when nothing is in the way. In a data file, minimum `0`, maximum `1000`. |
| `float? EndSpeedShare { get; init; }` | Gets how much of the first speed is left at the end, or null for all of it. Leave it out for 1, which is always equally fast. In a data file, minimum `0`, maximum `1`. |
| `float? SafeSeconds { get; init; }` | Gets how long nothing can hit meanwhile, or null for not at all. Leave it out for not at all. In a data file, minimum `0`, maximum `MostSeconds`. |
| `string? AtWall { get; init; }` | Gets the move that follows when it runs into a wall, or null when it goes on against the wall. The rest of this move is then left out. Leave it out when a wall only holds it up. |

## JumpPart

[Source](../../src/Shvlchck.Fights/MovePart.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record JumpPart : BodyPart`

Leaving the ground, in a game that is seen from the side. The next part begins when the fighter lands, or after the seconds of this one. The fight says in `Fighter.Velocity` how to go through the air, up and down again within the seconds. Whoever is still in the air afterward falls as the game lets everybody fall.

Create it with `new JumpPart { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `override string KindName { get; }` | The name in the file is `"jump"`. |
| `required float TilesHigh { get; init; }` | Gets how high the feet get. In a data file, minimum `0.1`, maximum `1000`. |
| `float? Tiles { get; init; }` | Gets how far it goes to the side to which the fighter aims, or null for straight up. Leave it out for straight up, or for any distance with 'landsAtTarget'. In a data file, minimum `0`, maximum `1000`. |
| `bool? LandsAtTarget { get; init; }` | Gets whether it comes down where the target was, or null for no. Leave it out for no. |

## ShootPart

[Source](../../src/Shvlchck.Fights/MovePart.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record ShootPart : MovePart`

Sending off one shot or several at the beginning of the part. They fly on by themselves.

Create it with `new ShootPart { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `override string KindName { get; }` | The name in the file is `"shoot"`. |
| `required string Shot { get; init; }` | Gets the name of the shot. |
| `int? Count { get; init; }` | Gets how many shots there are, or null for one. Leave it out for 1. In a data file, minimum `1`, maximum `MostShots`. |
| `float? Degrees { get; init; }` | Gets how far the shots are spread, or null when there is only one. In a data file, minimum `1`, maximum `360`. |
| `float? TilesUp { get; init; }` | Gets how high above the feet the shots begin, or null for the middle of the body. Leave it out for the middle of the body. In a data file, minimum `0`, maximum `100`. |
| `float? SpeedShare { get; init; }` | Gets how much of the walking speed is left, or null for nothing. Leave it out to stand still. In a data file, minimum `0`, maximum `1`. |

## LeavePart

[Source](../../src/Shvlchck.Fights/MovePart.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record LeavePart : MovePart`

Leaving a cloud where the fighter is at the beginning of the part.

Create it with `new LeavePart { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `override string KindName { get; }` | The name in the file is `"leave"`. |
| `required string Cloud { get; init; }` | Gets the name of the cloud. |
| `float? SpeedShare { get; init; }` | Gets how much of the walking speed is left, or null for nothing. Leave it out to stand still. In a data file, minimum `0`, maximum `1`. |

## CallPart

[Source](../../src/Shvlchck.Fights/MovePart.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record CallPart : MovePart`

Bringing other enemies. The fight only says that the part began, and `EnemyGroup` brings them.

Create it with `new CallPart { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `override string KindName { get; }` | The name in the file is `"call"`. |
| `required string Enemy { get; init; }` | Gets the name of the enemy. |
| `required int Count { get; init; }` | Gets how many come. In a data file, minimum `1`, maximum `1000`. |
| `required int MostAlive { get; init; }` | Gets how many of this kind there can be at the same time. In a data file, minimum `1`, maximum `10000`. |
| `float? SpeedShare { get; init; }` | Gets how much of the walking speed is left, or null for nothing. Leave it out to stand still. In a data file, minimum `0`, maximum `1`. |

## OwnPart

[Source](../../src/Shvlchck.Fights/MovePart.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record OwnPart : MovePart`

Something that only the game knows, such as pushing the walls together. The fight says with `FightEventKind.PartBegan` that it began, and with `Fighter.PartProgress` how much of it is over.

Create it with `new OwnPart { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `override string KindName { get; }` | Uses the value of `Name`. |
| `required string Name { get; init; }` | Gets what the game calls it. |
| `bool? IsHidden { get; init; }` | Gets whether nobody can meet the fighter meanwhile, or null for no. Leave it out for no. |
| `float? SpeedShare { get; init; }` | Gets how much of the walking speed is left, or null for nothing. Leave it out to stand still. In a data file, minimum `0`, maximum `10`. |

## RestPart

[Source](../../src/Shvlchck.Fights/MovePart.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record RestPart : MovePart`

Coming to rest after an attack. Whoever rests can be hit, and does not attack.

Use `new RestPart()`.

| Member | What it does |
| --- | --- |
| `override string KindName { get; }` | The name in the file is `"rest"`. |
| `float? SpeedShare { get; init; }` | Gets how much of the walking speed is left, or null for nothing. Leave it out to stand still. In a data file, minimum `0`, maximum `1`. |
| `string? Next { get; init; }` | Gets the move that follows when the player asks for the same move again meanwhile, or null. Leave it out when a second press begins the same move again after the rest. |
| `bool? IsOpen { get; init; }` | Gets whether blows count now against somebody who can only be hit when open, or null for no. Leave it out for no. |

## FightPush

[Source](../../src/Shvlchck.Fights/MovePart.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record FightPush`

How far a hit pushes somebody.

Create it with `new FightPush { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float Tiles { get; init; }` | Gets how far. In a data file, minimum `0`, maximum `1000`. |
| `required float Seconds { get; init; }` | Gets how long it takes. In a data file, minimum `0.01`, maximum `MovePart.MostSeconds`. |
| `float? TilesHigh { get; init; }` | Gets how high it throws somebody in a fight that is seen from the side, or null for a third of the way. Leave it out for a third of 'tiles'. In a data file, minimum `0`, maximum `1000`. |

## MovesFile

[Source](../../src/Shvlchck.Fights/MovesFile.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record MovesFile`

Everything that somebody can do in a fight: the moves of the heroine as well as those of the smallest rat. It comes from a file in the game's data, such as `moves.json`. The format is `schemas/moves.schema.json`. A move is a row of parts, one after the other, such as `warn`, `strike` and `rest`. What flies or stays behind is described beside them, under `shots` and `clouds`. A game can also change a move while it runs, such as for a longer reach: copy the file with `with`, and give the copy to those who come from then on.

Load it with `MovesFile.Load`.

| Member | What it does |
| --- | --- |
| `required IReadOnlyDictionary<string, IReadOnlyList<MovePart>> Moves { get; init; }` | Gets the moves by their names. |
| `IReadOnlyDictionary<string, ShotSettings>? Shots { get; init; }` | Gets the shots by their names, or null for none. Leave it out when nobody shoots. |
| `IReadOnlyDictionary<string, CloudSettings>? Clouds { get; init; }` | Gets the clouds by their names, or null for none. Leave it out when there are none. |
| `static MovesFile Load(GameData data, string fileName)` | Reads the file, and finds moves without a part and names that are not there. `data` — The game's data. `fileName` — The file, such as `moves.json`. `ShvlchckException` — Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how to correct them. **Returns** The moves. `ArgumentNullException` if `data` is null. |
| `IReadOnlyList<MovePart> GetMove(string name)` | Gives the parts of a move. `name` — The name of the move. `ArgumentException` — Thrown when there is no such move. The message lists those that there are. **Returns** Its parts. `ArgumentNullException` if `name` is null. |
| `float GetSeconds(string name)` | Says how long a move takes, from its first part to the end of its last one. `name` — The name of the move. `ArgumentException` — Thrown when there is no such move. The message lists those that there are. **Returns** The time in seconds. |

Given `GameData data, string name`.

```csharp
var moves = MovesFile.Load(data, "moves.json");
var move = moves.GetMove(name);
```

## Shot

[Source](../../src/Shvlchck.Fights/Shot.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed class Shot`

Something that somebody sent off, and that flies by itself. A `shoot` part makes one. The fight uses the object again for another shot after this one has ended, so do not keep it beyond the step.

Get it from `Fight.Shots`.

| Member | What it does |
| --- | --- |
| `int Number { get; }` | Gets a number that no other shot of this fight ever has. |
| `string Name { get; } = ""` | Gets the kind of shot, which is its name in the file. |
| `ShotSettings Settings { get; } = null!` | Gets what the file says about it. |
| `Fighter Owner { get; } = null!` | Gets who sent it off. |
| `FightSide Side { get; }` | Gets whom it fights for. |
| `string Move { get; } = ""` | Gets the move that sent it off. |
| `Vector2 Place { get; }` | Gets its middle, in tiles. |
| `Vector2 PreviousPlace { get; }` | Gets where its middle was before this step, for smooth drawing. |
| `Vector2 Direction { get; }` | Gets where it flies, one tile long. |

## ShotSettings

[Source](../../src/Shvlchck.Fights/ShotSettings.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`sealed record ShotSettings`

One kind of shot, for data files: something small that flies by itself and hits the first one in its way.

Create it with `new ShotSettings { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float TilesPerSecond { get; init; }` | Gets how fast it flies. In a data file, minimum `0.1`, maximum `200`. |
| `required float Tiles { get; init; }` | Gets how far it flies. In a data file, minimum `0.1`, maximum `FightArea.MostTiles`. |
| `required float Size { get; init; }` | Gets how wide it is. In a data file, minimum `0.05`, maximum `20`. |
| `required int Damage { get; init; }` | Gets how much health a hit takes. In a data file, minimum `0`, maximum `1000000`. |
| `FightPush? Push { get; init; }` | Gets how far a hit pushes, or null for not at all. Leave it out for not at all. |
| `float? DazedSeconds { get; init; }` | Gets how long a hit dazes, or null for as long as the one who is hit says. Leave it out for the 'dazedSeconds' of the one who is hit. In a data file, minimum `0`, maximum `MovePart.MostSeconds`. |
| `bool? HitsOwnSide { get; init; }` | Gets whether it also hits those of the own side, or null for no. Leave it out for no. |
| `bool? CanBeSweptAway { get; init; }` | Gets whether a strike of the other side sweeps it away, or null for no. Leave it out for no. |
| `float? TurnsDegreesPerSecond { get; init; }` | Gets how fast it turns toward somebody, or null when it flies straight. Leave it out for a shot that flies straight. In a data file, minimum `1`, maximum `3600`. |
| `string? Leaves { get; init; }` | Gets the cloud that it leaves where it ends, or null for none. Leave it out for none. |

## Weapon

[Source](../../src/Shvlchck.Fights/Weapon.cs) · [AI guide](../man/AI-Guide.md#weapons-that-fire-by-themselves)

`sealed class Weapon`

A weapon that fires by itself. `Fight.AddWeapon` makes one. It runs its move beside whatever the fighter does, so it neither slows the fighter down nor waits for a swing. It goes on while the fighter is dazed, and stops when the fighter is beaten.

Get it from `Fight.AddWeapon`.

| Member | What it does |
| --- | --- |
| `string Name { get; }` | Gets the kind of weapon, which is its name in the file. |
| `WeaponSettings Settings { get; }` | Gets what the file says about it. |
| `Fighter Owner { get; }` | Gets who has it. |
| `Vector2 Aim { get; }` | Gets where it aims, one tile long. |
| `bool IsFiring { get; }` | Gets whether its move goes on now. |
| `MovePart? Part { get; }` | Gets the part of the move that goes on, or null between two attacks. |
| `int PartIndex { get; }` | Gets which part of the move goes on, counted from 0. |
| `float PartProgress { get; }` | Gets how much of the part is over at the end of this step, from 0 to 1. |

## WeaponsFile

[Source](../../src/Shvlchck.Fights/WeaponsFile.cs) · [AI guide](../man/AI-Guide.md#weapons-that-fire-by-themselves)

`sealed record WeaponsFile`

Weapons that fire by themselves, while the one who has them walks and does something else. It comes from a file in the game's data, such as `weapons.json`. The format is `schemas/weapons.schema.json`. What a weapon does is a move of `moves.json`. `Fight.AddWeapon` gives one of them to somebody.

Load it with `WeaponsFile.Load`.

| Member | What it does |
| --- | --- |
| `required IReadOnlyDictionary<string, WeaponSettings> Weapons { get; init; }` | Gets the weapons by their names. |
| `MovesFile? Moves { get; init; }` | Gets the moves of the weapons. `Load` sets it. |
| `static WeaponsFile Load(GameData data, string fileName, MovesFile moves)` | Reads the file, and finds moves that are not there or that no weapon can do. `data` — The game's data. `fileName` — The file, such as `weapons.json`. `moves` — The moves that the weapons run. `ShvlchckException` — Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how to correct them. **Returns** The weapons. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `moves` is null. |
| `WeaponSettings GetWeapon(string name)` | Gives what the file says about a weapon. `name` — Its name. `ArgumentException` — Thrown when there is no such weapon. The message lists those that there are. **Returns** The settings. `ArgumentNullException` if `name` is null. |

Given `GameData data, string fileName, MovesFile moves`.

```csharp
var weapons = WeaponsFile.Load(data, fileName, moves);
```

## WeaponSettings

[Source](../../src/Shvlchck.Fights/WeaponsFile.cs) · [AI guide](../man/AI-Guide.md#weapons-that-fire-by-themselves)

`sealed record WeaponSettings`

One weapon, for data files.

Create it with `new WeaponSettings { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Move { get; init; }` | Gets the name of the move that it runs. |
| `required float SecondsBetweenAttacks { get; init; }` | Gets how long it takes from one beginning to the next. In a data file, minimum `0`, maximum `3600`. |
| `required WeaponAim Aims { get; init; }` | Gets where it aims. |

## WeaponAim

[Source](../../src/Shvlchck.Fights/WeaponsFile.cs) · [AI guide](../man/AI-Guide.md#fights-and-enemies)

`enum WeaponAim`

Where a weapon aims that fires by itself.

Use `WeaponAim.Nearest` or another value below.

| Value | What it does |
| --- | --- |
| `Nearest = 0` | At the nearest one of another side. Without anybody, the weapon waits. |
| `Ahead = 1` | Where the fighter aims who has it. |
| `Nowhere = 2` | In no direction, because it reaches equally far on all sides. |

***

❰ [Back to the API reference](README.md)
