# The computer's turn

## What it does

**Planning:** a small board game against the computer. Both take turns with up to three steps, and whoever takes more yellow blocks wins. The computer tries its possible turns in thought, looks at what you could answer, and chooses the best one. The white line is its plan, and the last line says how many situations it has looked at.

![The red block follows its planned way, which is a white line](../../docs/man/img/planning.png)

## Which files to change

Change the data first. Most ideas need nothing else.

| To change | Data | Code | Engine |
|---|---|---|---|
| The board, and how many steps a turn has | [placeholder_planning.json](../data/the-computers-turn/planning/placeholder_planning.json) | [PlanningSpace.cs](Planning/PlanningSpace.cs) | [Shvlchck.TileMaps](../../../../src/Shvlchck.TileMaps) |
| How well the computer plays: `plansKept`, `plansAnswered`, `answersKept` and `mostSituations` | The same | None | [Shvlchck.TurnPlanning](../../../../src/Shvlchck.TurnPlanning) |
| The rules, and what is good for somebody (`Judge`) | None | [BlockGame.cs](Planning/BlockGame.cs) | The same |

Another game needs another class like `BlockGame.cs`. The engine asks only it, and knows nothing about tiles or blocks.

**From blocks to pictures:** in the guide, [Draw a map seen from above](../../../../docs/man/AI-Guide.md#draw-a-map-seen-from-above) draws a board and who stands on it. [A computer opponent](../../../../docs/man/AI-Guide.md#a-computer-opponent) has more about planning, and [Measure whether a game is fair](../../../../docs/man/AI-Guide.md#measure-whether-a-game-is-fair) lets the computer play against itself.

## What usually goes wrong

- **The picture stops while the computer thinks.** Look at only `situationsPerStep` situations in each step, and go on in the next one.
- **The computer stands still when everything good is far away.** It sees only its own turn and your answer. `Judge` needs something small that says which way is right, here the distance to the next block.
- **The board gets larger and the space stops.** `BlockGame.cs` keeps a bit for each tile in one number, so 64 tiles are the most.
- **Two different situations count as one.** `GetKey` forgot something, such as whose turn it is. Everything that makes a difference has to be in it.
