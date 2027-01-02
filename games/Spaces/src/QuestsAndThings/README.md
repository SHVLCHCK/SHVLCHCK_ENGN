# Quests and things

## What it does

**Quests, keys and chests:** a quest with three steps leads the blue block to a yellow chest with a key, through a brown door, and to a second chest. The top line says what to do next and what the block carries. The quest follows what is open, so nothing in the code tells it that a step is done.

![The blue block stands beside an open chest and carries a key](../../docs/man/img/quests-and-things.png)

**Bag and things to wear:** take boots and a hat from the ground, open the bag and put them on. What you wear makes you faster at once, and shows as a colored line on the block. Beside the chest, you can also move things in and out of it.

![The page with the bag, in which red boots lie](../../docs/man/img/bag-and-things-to-wear.png)

**Upgrades:** every three yellow blocks, choose one of three upgrades. They change how fast you are, how far you reach (the circle) and how much a block counts.

![The blue block has a circle around it that shows its reach](../../docs/man/img/upgrades.png)

## Which files to change

Change the data first. Most ideas need nothing else.

| To change | Data | Code | Engine |
|---|---|---|---|
| **Quests:** the steps and the words | [placeholder_quests.json](../data/quests-and-things/quests-keys-and-chests/placeholder_quests.json) | None | [Shvlchck.Quests](../../../../src/Shvlchck.Quests) |
| **Quests:** the things, what is in a chest, and which key opens what | [placeholder_finds.json](../data/quests-and-things/quests-keys-and-chests/placeholder_finds.json) | None | [Shvlchck.Finds](../../../../src/Shvlchck.Finds) |
| **Quests:** the map, the player, the texts and the sounds | [placeholder_quest-map.json](../data/quests-and-things/quests-keys-and-chests/placeholder_quest-map.json) | [QuestSpace.cs](QuestsKeysAndChests/QuestSpace.cs) | [Shvlchck.TileMaps](../../../../src/Shvlchck.TileMaps) |
| **Bag:** the things, and the squares of the bag, the chest and the body | [placeholder_things.json](../data/quests-and-things/bag-and-things-to-wear/placeholder_things.json) | [BagSpace.cs](BagAndThingsToWear/BagSpace.cs) | [Shvlchck.Inventory](../../../../src/Shvlchck.Inventory) |
| **Bag:** what each thing does when it is worn, its color, and the map | [placeholder_bag-map.json](../data/quests-and-things/bag-and-things-to-wear/placeholder_bag-map.json) | [BagFile.cs](BagAndThingsToWear/BagFile.cs) | [Shvlchck.Numbers](../../../../src/Shvlchck.Numbers) |
| **Bag:** the page, its places, colors and words | [placeholder_bag-page.json](../data/quests-and-things/bag-and-things-to-wear/placeholder_bag-page.json) | The same | [Shvlchck.InventoryViews](../../../../src/Shvlchck.InventoryViews) |
| **Upgrades:** the numbers, the upgrades, the map and the page | [placeholder_upgrades.json](../data/quests-and-things/upgrades/placeholder_upgrades.json) | [UpgradesSpace.cs](Upgrades/UpgradesSpace.cs) | [Shvlchck.Numbers](../../../../src/Shvlchck.Numbers) |

A new chest needs an entry in `placeholder_finds.json`, and a mark with the same name on the map. A new thing for the bag needs an entry in `placeholder_things.json` with a picture, a color in `placeholder_bag-map.json`, and a mark with its name on the map. [The pictures of the things](../../art/pictures.json) are drawn by [a small program](../../docs/man/README.md#the-few-pictures).

**From blocks to pictures:** [Draw a map seen from above](../../../../docs/man/AI-Guide.md#draw-a-map-seen-from-above) in the guide draws chests, doors and things, and [The page with the bag](../../../../docs/man/AI-Guide.md#the-page-with-the-bag) says how the page gets pictures of its own.

## What usually goes wrong

- **The player stands at a chest and cannot open it.** `withinTiles` was 0.9 and too short. It counts from the feet, and from below the block itself is 0.8 tiles high and in the way. It is 1.1 now.
- **A test asks whether the quest is `Done`.** The status of a quest whose steps are all done is `QuestStatus.Finished`, and there is no `Done`.
- **The page with the bag does not close with its button.** Only `Page.Step` knows whether the player leaves. Use what it returns, and not only the key.
- **New boots change nothing until the next start.** A `Walker` keeps its settings. `BagSpace.cs` makes a new one at the same place whenever `ChangeCount` of the grids is a new number.
- **An upgrade is offered that does nothing.** `UpgradesCheck` finds upgrades that can never help, and `IsUseful` leaves out those that are at their limit.

Whether every chest can be opened and the quest can be finished is checked when the space starts, and an error names the file.
