# Moving

## What it does

A blue block walks between walls seen from above, runs and jumps seen from the side, and goes from one area to the next. In the view from above, a small green block finds its own way to it, also around walls. The white mark on a block shows where it faces.

![A blue block jumps above a thin ledge and slopes](../../docs/man/img/moving.png)

## Which files to change

Change the data first. Most ideas need nothing else.

| To change | Data | Code | Engine |
|---|---|---|---|
| **From above:** the map, the speed, the block that follows | [placeholder_from-above.json](../data/moving/from-above/placeholder_from-above.json) | [FromAboveSpace.cs](FromAbove/FromAboveSpace.cs) | [Shvlchck.TopDown](../../../../src/Shvlchck.TopDown) |
| **Run and jump:** the map and the view | [placeholder_run-and-jump.json](../data/moving/run-and-jump/placeholder_run-and-jump.json) | [RunAndJumpSpace.cs](RunAndJump/RunAndJumpSpace.cs) | [Shvlchck.TileMaps](../../../../src/Shvlchck.TileMaps) |
| **Run and jump:** how high and how fast | [placeholder_feel.json](../data/moving/run-and-jump/placeholder_feel.json) | The same | [Shvlchck.Platforming](../../../../src/Shvlchck.Platforming) |
| **Between areas:** which areas there are, and the fade | [placeholder_between-areas.json](../data/moving/between-areas/placeholder_between-areas.json) | [BetweenAreasSpace.cs](BetweenAreas/BetweenAreasSpace.cs) | [Shvlchck.Travel](../../../../src/Shvlchck.Travel) |
| **Between areas:** the map and the exits of one area | [placeholder_first-area.json](../data/moving/between-areas/placeholder_first-area.json) | [Area.cs](BetweenAreas/Area.cs) | The same |

The colors of all blocks are in [placeholder_blocks.json](../data/placeholder_blocks.json), and [BlockPainter.cs](../../../../src/Shvlchck.Placeholders/BlockPainter.cs) draws them.

**From blocks to pictures:** in the guide, [Draw a map seen from above](../../../../docs/man/AI-Guide.md#draw-a-map-seen-from-above) and [An animation](../../../../docs/man/AI-Guide.md#an-animation) give the map and the blocks pictures, and [Ground that fits together](../../../../docs/man/AI-Guide.md#ground-that-fits-together) does it for the view from the side.

## What usually goes wrong

- **The first jump does nothing.** The mark `player` was one tile above the ground, so the block was still falling. Put the mark into the row right above the ground.
- **A ledge cannot be reached.** A jump is `tilesHigh` tiles high, here 3.25, and that counts from the ground below. So put a ledge at most three tiles higher than the place to jump from.
- **A block trembles while it stands still.** Between two steps, it is drawn between its last two places. So it needs its step in every step of the game, also with no direction, as `BetweenAreasSpace.cs` does during the fade.
- **A block gets stuck in a gap of one tile.** `WayFinder` is for boxes up to 0.95 tiles. The blocks here have 0.8.
- **A box from above has names, not two numbers.** It is written `new BoxSize { TilesWide = 0.6f, TilesHigh = 0.4f }`.
