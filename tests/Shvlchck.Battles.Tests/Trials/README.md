# Battles on trial

Before the formats of `fighters.json` and `battle.json` were fixed, these battles were written down in them. The first one is from our own Turned Earth. The others stand for well-known kinds of games. They are nobody's exact numbers.

- **`ready/`** can be read and played today. A test plays every battle to its end.
- **`waiting/`** needs parts that the library does not have. A test makes sure that none of them can be read yet.

| File | Stands for | Can be played |
|---|---|---|
| `ready/mill` | The mill of Turned Earth, without its earth and its grain. The raiders were on trial with [the enemies](../../Shvlchck.Enemies.Tests/Trials/README.md) before | Yes. Until 27.1.0.11, a test compared it with Turned Earth itself |
| `ready/squad` | A small squad against troopers, as in XCOM 2, without cover and without chance | Yes |
| `ready/party.fighters` | A party of four and a boss, as in Final Fantasy III | The fighters can be read |
| `waiting/party.battle` | The same party in two rows, without a map | No. It needs a battle without a grid, which waits for a game that wants one |

## What the trial changed

| What did not fit | What the format does now |
|---|---|
| The plan had one file. The same rats come to many battles, and a party has fighters but no map | There are two: `fighters.json` for who there is and what they can do, and `battle.json` for one battle |
| A bite had `moreDamageForEachFriendBeside`. In Turned Earth, a second rat helps, but a third does not help more | It is `moreDamageTogether`, counts once, and only for the same kind |
| `tiles` of a throw could be its way or the size of what it hits | It is `reach` |
| A soldier goes far when they do nothing else | `runSteps` of a fighter |
| Somebody guards themselves | The way `self` |
| A boar that runs against a wall is dazed | `conditionAtWall` of a charge |
| Being held lasts for one turn, and an illness for three | Each condition has its own number of `turns` |
| Medicine and shields are for friends | `for` of an action |

## What does not fit

All of these could come later as fields that a file may leave out, so files from today would stay right.

| What | Where it was missed |
|---|---|
| Something that hits an area, such as a grenade | The squad |
| Shooting in the turn of the others, when somebody goes past | The squad |
| Cover, and hitting only by chance | The squad. Left out on purpose, because then nothing can be foreseen exactly |
| Loading a weapon again. `uses` only counts down | The squad |
| Something that hurts in every turn, such as poison | The party |
| Whoever is quicker comes first, instead of one side after the other. The file on trial has `order` for it | The party |
| Rows in place of a map. The file on trial has `lines` for it | The party |

So the format leaves room for a battle without a grid: all fighters, actions and conditions of the party can be read as they are, with a throw for everything that reaches the other side. Only the file of the battle needs `lines` in place of `rows`.
