# Fights

## What it does

A blue block fights red blocks with a sword, an arrow, a fireball and lightning. The arrow flies, the fireball explodes where it ends, and lightning hits everything on its line at once. A red block notices the blue one, comes closer, shows where it will strike, and then strikes.

**From above** is the plainest one.

![A fireball flies from the blue block to a red one](../../docs/man/img/fights.png)

**From the side** has the same attacks while you run and jump. Some red blocks walk, and those on top throw something at you.

![Seen from the side, a fireball flies to a red block](../../docs/man/img/fights-from-the-side.png)

**In a 3D room** has the same rules as from above. Only the picture is different: the walls, the pillars and the light come from the same kind of map.

![A room in 3D, in which the sword has just hit a red block](../../docs/man/img/fights-in-a-3d-room.png)

**On a grid** is a battle in turns. Two blue blocks, one with a sword and one with a bow, have ten rounds to beat three red ones. Blue tiles show where the chosen block can go, and orange ones whom it can reach. The computer plays the red side.

![A battle on a grid, with blue tiles around the chosen block](../../docs/man/img/fights-on-a-grid.png)

## Which files to change

Change the data first. Most ideas need nothing else.

| To change | Data | Code | Engine |
|---|---|---|---|
| **From above:** every attack, how long, how far, how much it hurts | [placeholder_moves.json](../data/fights/from-above/placeholder_moves.json) | [FightFromAboveSpace.cs](FromAbove/FightFromAboveSpace.cs) has the names of the player's attacks | [Shvlchck.Fights](../../../../src/Shvlchck.Fights) |
| **From above:** the red blocks, their health and speed, when they notice and attack | [placeholder_enemies.json](../data/fights/from-above/placeholder_enemies.json) | The same | [Shvlchck.Enemies](../../../../src/Shvlchck.Enemies) |
| **From above:** the map, the player, the sounds, when new red blocks come | [placeholder_fight.json](../data/fights/from-above/placeholder_fight.json) | [FightFromAboveFile.cs](FromAbove/FightFromAboveFile.cs) | The same |
| **From the side:** attacks and red blocks | [placeholder_moves.json](../data/fights/from-the-side/placeholder_moves.json), [placeholder_enemies.json](../data/fights/from-the-side/placeholder_enemies.json) | [FightFromTheSideSpace.cs](FromTheSide/FightFromTheSideSpace.cs) | The same two |
| **From the side:** the map, and how high and fast you jump | [placeholder_side-fight.json](../data/fights/from-the-side/placeholder_side-fight.json), [placeholder_feel.json](../data/fights/from-the-side/placeholder_feel.json) | The same | [Shvlchck.Platforming](../../../../src/Shvlchck.Platforming) |
| **In a 3D room:** attacks, red blocks and the map | [placeholder_moves.json](../data/fights/in-a-3d-room/placeholder_moves.json), [placeholder_enemies.json](../data/fights/in-a-3d-room/placeholder_enemies.json), [placeholder_room-fight.json](../data/fights/in-a-3d-room/placeholder_room-fight.json) | [RoomFightSpace.cs](InA3dRoom/RoomFightSpace.cs), and [RoomFightPainter.cs](InA3dRoom/RoomFightPainter.cs) for the picture | [Shvlchck.MapRooms](../../../../src/Shvlchck.MapRooms) |
| **On a grid:** the fighters, their health, steps and attacks | [placeholder_fighters.json](../data/fights/on-a-grid/placeholder_fighters.json) | [GridFightSpace.cs](OnAGrid/GridFightSpace.cs) | [Shvlchck.Battles](../../../../src/Shvlchck.Battles) |
| **On a grid:** the map, who stands where, and the goal | [placeholder_battle.json](../data/fights/on-a-grid/placeholder_battle.json) | The same | The same |
| **On a grid:** the words, the sounds and how fast it is shown | [placeholder_grid-fight.json](../data/fights/on-a-grid/placeholder_grid-fight.json) | [GridFightPainter.cs](OnAGrid/GridFightPainter.cs) | The same |
| How attacks look | [placeholder_blocks.json](../data/placeholder_blocks.json) | [FightPainter.cs](../../../../src/Shvlchck.Placeholders/FightPainter.cs) | [Shvlchck.FightViews](../../../../src/Shvlchck.FightViews) |

A new attack needs a move in `placeholder_moves.json`, an action with the same name in [input.json](../data/input.json) and [menus.json](../data/menus.json), and its name in the list at the top of the space's class.

**From blocks to pictures:** the guide has a section for each of them.

- From above: [Draw heroes, enemies and hearts](../../../../docs/man/AI-Guide.md#draw-heroes-enemies-and-hearts) and [Draw a map seen from above](../../../../docs/man/AI-Guide.md#draw-a-map-seen-from-above)
- From the side: [Fights seen from the side](../../../../docs/man/AI-Guide.md#fights-seen-from-the-side)
- In a 3D room: [A room from a map](../../../../docs/man/AI-Guide.md#a-room-from-a-map) and [Somebody with joints](../../../../docs/man/AI-Guide.md#somebody-with-joints)
- On a grid: [Battles in turns](../../../../docs/man/AI-Guide.md#battles-in-turns)

## What usually goes wrong

- **"No step has begun."** A new fight was made between `BeginStep` and `EndStep`. Make it before `BeginStep`, as `FightFromAboveSpace.cs` does when the player is beaten.
- **An arrow flies past a red block.** A shot is only as wide as its `size`, and a block beside the line is not hit. The red block that waits below the player is in the same column for this reason.
- **A test finds no lost health after a fireball.** The red block was beaten, and the fight had already removed it. Count who is beaten as well.
- **A beaten red block does not come back.** It comes only when the player is at least `tilesFromHero` tiles away from its home, so that nobody appears beside the player.
- **Space jumps and strikes at the same time.** From the side, one key can mean both. `FightFromTheSideSpace.cs` strikes only when the same press is not a jump.
- **On a grid, everything has already happened.** The rules do a command at once. `GridFightSpace.cs` shows it afterward and lets the next one wait, so a test has to wait for `IsShowing` too.
- **A game of its own cannot take `[0]` of its marks.** `FindMarks("bat")` of a tile map gives a list to go through, not one to index. Go through it with `foreach`, or take `First()`.
