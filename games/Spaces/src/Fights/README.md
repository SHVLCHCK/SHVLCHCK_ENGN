# Fights

## What it does

A blue block fights red blocks seen from above, with a sword, an arrow, a fireball and lightning. The arrow flies, the fireball explodes where it ends, and lightning hits everything on its line at once. A red block notices the blue one, comes closer, shows where it will strike, and then strikes.

![A fireball flies from the blue block to a red one](../../docs/man/img/fights.png)

## Which files to change

Change the data first. Most ideas need nothing else.

| To change | Data | Code | Engine |
|---|---|---|---|
| Every attack: how long, how far, how much it hurts | [placeholder_moves.json](../data/fights/from-above/placeholder_moves.json) | [FightFromAboveSpace.cs](FromAbove/FightFromAboveSpace.cs) has the names of the player's attacks | [Shvlchck.Fights](../../../../src/Shvlchck.Fights) |
| The red blocks: health, speed, when they notice and attack | [placeholder_enemies.json](../data/fights/from-above/placeholder_enemies.json) | The same | [Shvlchck.Enemies](../../../../src/Shvlchck.Enemies) |
| The map, the player, the sounds, when new red blocks come | [placeholder_fight.json](../data/fights/from-above/placeholder_fight.json) | [FightFromAboveFile.cs](FromAbove/FightFromAboveFile.cs) | The same |
| How attacks look | [placeholder_blocks.json](../data/placeholder_blocks.json) | [FightPainter.cs](FromAbove/FightPainter.cs) | [Shvlchck.FightViews](../../../../src/Shvlchck.FightViews) |

A new attack needs a move in `placeholder_moves.json`, an action with the same name in [input.json](../data/input.json) and [menus.json](../data/menus.json), and its name in the list at the top of `FightFromAboveSpace.cs`.

## What usually goes wrong

- **"No step has begun."** A new fight was made between `BeginStep` and `EndStep`. Make it before `BeginStep`, as `FightFromAboveSpace.cs` does when the player is beaten.
- **An arrow flies past a red block.** A shot is only as wide as its `size`, and a block beside the line is not hit. The red block that waits below the player is in the same column for this reason.
- **A test finds no lost health after a fireball.** The red block was beaten, and the fight had already removed it. Count who is beaten as well.
- **A beaten red block does not come back.** It comes only when the player is at least `tilesFromHero` tiles away from its home, so that nobody appears beside the player.
- **A game of its own cannot take `[0]` of its marks.** `FindMarks("bat")` of a tile map gives a list to go through, not one to index. Go through it with `foreach`, or take `First()`.
