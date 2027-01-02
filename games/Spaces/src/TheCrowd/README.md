# The crowd

## What it does

Hundreds of small red blocks walk around on a large map at the same time, notice you and come after you. Beat them with your sword, a fireball or lightning, and new ones come. One key changes how many there are: 300, 600 or 1,000.

The line at the bottom says how many thousandths of a second the computer needs for the rules of one step and for handing one picture to the graphics card. Both together have to stay well below 16.7, because there are 60 steps and pictures in a second.

![A blue block between many small red blocks](../../docs/man/img/the-crowd.png)

## Which files to change

| To change | Data | Code | Engine |
|---|---|---|---|
| The map, how many blocks there are, and how fast new ones come | [placeholder_crowd.json](../data/the-crowd/placeholder_crowd.json) | [CrowdSpace.cs](CrowdSpace.cs) | [Shvlchck.Enemies](../../../../src/Shvlchck.Enemies) |
| How the red blocks walk, notice you and attack | [placeholder_enemies.json](../data/the-crowd/placeholder_enemies.json) | The same | The same |
| The attacks | [placeholder_moves.json](../data/the-crowd/placeholder_moves.json) | The same | [Shvlchck.Fights](../../../../src/Shvlchck.Fights) |
| How the times are measured | | [FrameClock.cs](FrameClock.cs) | |

**From blocks to pictures:** the guide shows how to draw fighters with pictures and how to keep a large crowd fast, in [A crowd, and enemies with a home](../../../../docs/man/AI-Guide.md#a-crowd-and-enemies-with-a-home).

## What usually goes wrong

- **The times are much higher than expected.** `dotnet run` builds the game for finding mistakes. Add `-c Release` to see how fast an exported game is.
- **The crowd grows and the game gets slower and slower.** Never make a new list or text for each block in each step. Measure again after every change.
- **All blocks attack at once.** `mostAttackersAtOnce` says how many may. The others wait around you.
- **New blocks appear beside the player.** `tilesFromHero` says how far away they have to come.
- **A test with a time fails now and then.** A busy computer is slower. Let such a test try several times, take the best one, and fail only when it is many times too slow.
