# Fights and enemies on trial

Before the formats of `moves.json` and `enemies.json` were fixed, these enemies and weapons were written down in them. The first ones are from our own games. The others stand for well-known kinds of games. They are nobody's exact numbers.

- **`ready/`** can be read today. A test loads every file.
- **`deep-sett-badger.json`** has the numbers of the badger from the game itself, which left this repository. A test compares the badger of the trial with them.

The raiders of Turned Earth, who take turns, were here too. They are [on trial with the battles](../../Shvlchck.Battles.Tests/Trials/README.md) now.

| File | Stands for | Can be read from |
|---|---|---|
| `ready/heroine` | The heroine of Deep Sett: swing and roll | Now |
| `ready/crowds` | A rat of Deep Sett without its attack, and a clod for the dungeon game | Now |
| `ready/three-blows` | Three blows that follow each other, and one after a run, as in Streets of Rage | Now |
| `ready/survivor` | Weapons as in Vampire Survivors, one after the other | Now |
| `ready/deep-sett` | Rat, boar and toad | Now |
| `ready/spadework` | Beetle, frog and bee, seen from the side | Now |
| `ready/robot-boss` | A boss as in Mega Man, seen from the side | Now |
| `ready/badger` | The giant honey badger of Deep Sett | Now |
| `ready/landlord` | The last boss in the plan of the dungeon game | Now |
| `ready/survivor.weapons` | The same weapons, firing by themselves and at the same time | Now |

## What the trial changed

| What did not fit | What the format does now, or will do |
|---|---|
| The plan had a slice with `"width": "half"`. A claw, a flame and a swing are open by different angles | A slice has `degrees`, as the warning areas of the effects have |
| Deep Sett's swing also hits a little behind her | A slice has `tilesBehind` |
| A roll gets the heroine out of a swing, but nothing gets her out of a roll | Each part lists in `stopsFor` which moves may cut it short |
| Her swing slows her down, and a weapon that fires by itself does not | Each part has a `speedShare` |
| The third of three blows follows only when the player presses again | A `rest` has a `next` |
| A blow of a fighting game holds the other one long enough for the next blow | A `strike` can have its own `dazedSeconds` |
| The boar runs into its friends | `hitsOwnSide` |
| The boar is stunned by a wall | A dash has `atWall`, which names the move that follows |
| A robot jumps over the player | A part `jump`, which the plan did not have |
| A tall hero shoots over a low beetle | A `shoot` has `tilesUp` |
| Three weapons fire at the same time, while the player walks | A move of a fighter cannot do that, because everybody does one thing at a time. Weapons get a list of their own, and each runs a move beside the fighter's |
| A robot lands where the player stood, however far that is | A `jump` has `landsAtTarget` |
| The badger is stuck in a hole, which only the game knows | `gameBegins` lists the moves that the game begins |
| The raiders take turns | They need nothing of this. Their format is [the one for battles](../../Shvlchck.Battles.Tests/Trials/README.md) |

## Depth and jumping at the same time

In Streets of Rage, people walk to the left, the right, the back and the front, **and** jump. None of our two views can do that. It would add:

- **A height above the ground** for each fighter, beside the place on the ground. Walking, ways and making room would stay as they are, because they only look at the ground.
- **A second test for each blow:** how far apart two are on the ground from front to back, and whether the heights meet. An area would need `tilesDeep`, and a `box` already has a height and a beginning above the feet.
- **Falling and lying on the ground** as something other than being dazed, because nobody can be hit in the same way there.
- **Holding and throwing somebody,** which ties two fighters to each other. Nothing here can do that yet.

So the format stays open for it: a new value for areas, a height in `Fighter`, and the part `jump`, which exists. It is not built, because none of our games needs it. csb pinned it.
