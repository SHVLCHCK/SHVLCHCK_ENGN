❰ [Back to the engine design](../Engine-Design.md)

<div align="center">

  <img src="../../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Fights</h1>

</div>

Two systems are here. **Fights while everybody moves** have heroes, enemies, waves and bosses, seen from above, from the side or in 3D. **Battles in turns** have two sides on a grid. They share no code, because one knows places and time and the other one tiles and commands.

## Libraries

| Library | What it does | Uses |
|---|---|---|
| `Shvlchck.Fights` | Health, moves, hits, shots, clouds and pushes | `Core` |
| `Shvlchck.Enemies` | What enemies do: notice, follow, attack, wait their turn. Waves and bosses | `Core`, `Fights`, `TileMaps`, `TopDown` |
| `Shvlchck.FightViews` | Draws fighters, signs of a warning, shots, hearts and the bar of a boss, and plays their sounds | `Audio`, `Core`, `Enemies`, `Fights`, `Graphics`, `MapViews`, `TileMaps` |
| `Shvlchck.Battles` | The rules of a battle in turns, and the computer that plays one side | `Core`, `Grids`, `TurnPlanning` |
| `Shvlchck.BattleViews` | Shows a battle, one command after the other | `Audio`, `Battles`, `Core`, `Graphics`, `Grids`, `MapViews`, `TileMaps` |

## Public names

| Group | The names to read first | Also there |
|---|---|---|
| A fight | `Fight`, `Fighter`, `FighterSettings`, `FightSide`, `FightEvent` | `FightTouch`, `FightPush`, `FightArea`, `BodyArea`, `Shot`, `Cloud`, `JumpOnTop` |
| A move | `MovesFile`, `MovePart` | One type for each part, such as `WindUpPart`, `StrikePart` and `ShootPart`. One for each shape, such as `CircleArea`, `SliceArea` and `BoxArea` |
| Weapons | `WeaponsFile`, `Weapon`, `WeaponAim` | `WeaponSettings` |
| Enemies | `EnemiesFile`, `EnemyGroup`, `Enemy`, `EnemySettings` | One type for each habit, such as `EnemyPatrol`, `EnemyFly` and `EnemySplit`. `EnemyHomes` for enemies with a home |
| Waves and bosses | `WavesFile`, `EnemyWaves`, `EnemyWave`, `BossStage` | `WaveDifficulty`, `WaveArrival`, `WavePlace` |
| Drawing fights | `FightView`, `FightPicture`, `AttackPicture`, `AttackSigns`, `BossBar`, `HeartsPicture`, `FightSounds` | `HeroPicture`, `SideHeroPicture`, `EnemyPictures`, `SideEnemyPictures`, and the types that end in `Look` or `File` |
| A battle | `BattleFile`, `FightersFile`, `Battle`, `BattleCommand`, `BattleForecast`, `BattleTurns`, `BattleOpponent`, `BattleChooser` | `SavedBattle`, and the parts of the files, which begin with `Battle` |
| Drawing battles | `BattleShow`, `BattlePicture`, `BattleWords`, `BattleSounds` | `TileSigns`, `ShownFighter`, and the types that end in `Look`, `Texts` or `Colors` |

The files are `moves.json`, `enemies.json`, `waves.json`, `weapons.json`, `battle.json` and `fighters.json`.

## Decisions that hold: fights while everybody moves

**One idea carries it: a move is a row of parts.** The parts are `windUp`, `warn`, `strike`, `dash`, `shoot`, `leave`, `call`, `rest`, `jump` and `own`. A hero, a rat and a boss use the same ones.

- **The game moves everybody between `BeginStep` and `EndStep`.** The library never moves a hero by itself. While `IsCarried` is true, a push or a dash moves the fighter.
- **The fight owns the short freeze after a hit.** `BeginStep` then returns false.
- **An attack hits each person once,** also when it was dodged.
- **A blow needs a free line.** Walls stop it, and the drawn warning ends at the same place, because it is computed from the blow itself.
- **What a file leaves out does not happen.** An enemy without an attack only follows.
- **The engine knows only the name of a dropped thing.** The game decides what `PickedUp` means.

**What makes a fight fair**

- **Every attack is announced and stops aiming shortly before it hits.** A warning is never shorter than 0.4 seconds, also when a wave makes everything faster.
- **Few attack at once** (`mostAttackersAtOnce`). A turn is taken when the warning begins.
- **An early press still counts.** The hero always has room and is never held in a corner.
- **A boss has open moments in every stage.** A stage without one is a mistake in the file, and the open rest never gets shorter.
- **Touching hurts only where the file says so,** and at most every half second.
- **Waves always end.** No wave waits for an enemy that cannot come.

**A crowd** goes around walls with one count of the ways for all, as [The crowd](The-Crowd.md) says.

**Seen from the side** is said once, with `isSeenFromTheSide`. Slowness does not count in the air, and a push throws up by a third.

## Decisions that hold: battles in turns

- **Going and acting are separate commands.** The same code foresees a blow and does it, on a copy.
- **No chance, no cover and nothing hidden.** What the preview shows is what happens.
- **Every goal has a last round,** so a battle always ends.
- **`BattleTurns` lets the picture finish** before the next command.
- **The format was tried with several kinds of games,** and [the trials](../../../tests/Shvlchck.Battles.Tests/Trials/README.md) say which.

**The archived games have their own fights.** Deep Sett, Spadework and Turned Earth are older than these libraries. Do not copy from them.

## What is still weak

- Enemies follow one goal. A party of heroes in rows, and two players with a gamepad each, are missing.
- No cover, chance or critical hits. Battles have two sides, one after the other.
- A dash along a wall slides beside the shown area, and a shot that follows somebody is announced as a straight one.
- Something that only hurts, such as fire on the ground, needs an enemy or a cloud. There is no field for it.
- A game cannot simply take health away by its own word, or move a `PlatformerCharacter` to another place.
- `HeroPicture` knows two moves. A game plays the wishes of an effect itself.
- The computer on hard may be too hard.
- `Fights` and `Battles` each have their own health and pushes, and that stays. One fighter moves in tiles and seconds, the other is a row of whole numbers that the computer copies thousands of times while it thinks.

## Read next

- [The space Fights](../../../games/Spaces/src/Fights/README.md) in Common Ground, to see fights from above, from the side, in a 3D room and on a grid with plain blocks and lines
- [Fights and enemies](../../man/AI-Guide.md#fights-and-enemies) and [Battles in turns](../../man/AI-Guide.md#battles-in-turns) in the guide
- [The rules for changing fights](../../../.github/agents/SHVLCHCK-Fights.agent.md) and [for changing battles](../../../.github/agents/SHVLCHCK-Turns.agent.md)
- To see the areas of every blow while developing, start a fight with `--show-boxes`

**History:** steps 103 to 112, 107, 121, 125 (K), in [the old design document](../Engine-Design.md#the-history-of-the-steps).

***

❰ [Back to the engine design](../Engine-Design.md)
