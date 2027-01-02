# The computer's turn

## What it does

**Planning:** a small board game against the computer. Both take turns with up to three steps, and whoever takes more yellow blocks wins. The computer tries its possible turns in thought, looks at what you could answer, and chooses the best one. The white line is its plan, and the last line says how many situations it has looked at.

![The red block follows its planned way, which is a white line](../../docs/man/img/planning.png)

**What each side has seen:** you and the computer look for yellow blocks in a house with walls and doors. Each turn has four steps, and opening a door takes one. Bright tiles are in your sight. Dark ones you have seen before, and they stay as they were then, so a block there may be gone. What you have never seen is black. The computer plays by the same rule and gets only its own view. One key shows you what it knows.

![Bright tiles around the blue block, dark ones that it has seen before, and black where it never was](../../docs/man/img/what-each-side-has-seen.png)

## Which files to change

Change the data first. Most ideas need nothing else.

| To change | Data | Code | Engine |
|---|---|---|---|
| **Planning:** the board, and how many steps a turn has | [placeholder_planning.json](../data/the-computers-turn/planning/placeholder_planning.json) | [PlanningSpace.cs](Planning/PlanningSpace.cs) | [Shvlchck.TileMaps](../../../../src/Shvlchck.TileMaps) |
| **Planning:** how well the computer plays: `plansKept`, `plansAnswered`, `answersKept` and `mostSituations` | The same | None | [Shvlchck.TurnPlanning](../../../../src/Shvlchck.TurnPlanning) |
| **Planning:** the rules, and what is good for somebody (`Judge`) | None | [BlockGame.cs](Planning/BlockGame.cs) | The same |
| **What each side has seen:** the board, how far somebody sees, the steps of a turn and the words | [placeholder_what-each-side-has-seen.json](../data/the-computers-turn/what-each-side-has-seen/placeholder_what-each-side-has-seen.json) | [HiddenGameFile.cs](WhatEachSideHasSeen/HiddenGameFile.cs) | [Shvlchck.TileMaps](../../../../src/Shvlchck.TileMaps) |
| **What each side has seen:** the rules, and what a side may know about somebody (`Describe`) | None | [HiddenGame.cs](WhatEachSideHasSeen/HiddenGame.cs) | [Shvlchck.Grids](../../../../src/Shvlchck.Grids) |
| **What each side has seen:** where the computer goes | None | [StepFinder.cs](WhatEachSideHasSeen/StepFinder.cs) | The same |
| **What each side has seen:** the picture and the keys | The same | [HiddenGameSpace.cs](WhatEachSideHasSeen/HiddenGameSpace.cs) | The same |

To plan for another game, you need another class like `BlockGame.cs`. The engine asks only it, and knows nothing about tiles or blocks.

**From blocks to pictures:** in the guide, [Draw a map seen from above](../../../../docs/man/AI-Guide.md#draw-a-map-seen-from-above) draws a board and who stands on it. [A computer opponent](../../../../docs/man/AI-Guide.md#a-computer-opponent) has more about planning, and [Measure whether a game is fair](../../../../docs/man/AI-Guide.md#measure-whether-a-game-is-fair) lets the computer play against itself.

## What usually goes wrong

- **The picture stops while the computer thinks.** Look at only `situationsPerStep` situations in each step, and go on in the next one.
- **The computer stands still when everything good is far away.** It sees only its own turn and your answer. `Judge` needs something small that says which way is right, here the distance to the next block.
- **The board gets larger and the space stops.** `BlockGame.cs` keeps a bit for each tile in one number, so 64 tiles are the most.
- **Two different situations count as one.** `GetKey` forgot something, such as whose turn it is. Everything that makes a difference has to be in it.
- **The player finds out something that is hidden.** Draw, count, report and plan only from the `SideView`. A sound gives a secret away too, so `HiddenGameSpace.cs` plays none for what you do not see.
- **The computer runs to a block that is long gone.** That is right, because it remembers it. Once it sees the empty tile, it looks for another one.
- **Somebody sees through a door that was just closed.** Every side has to `Look` again after each change, and not only after a step of its own.
