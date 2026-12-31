# Quests and things

## What it does

A quest with three steps leads the blue block to a yellow chest with a key, through a brown door, and to a second chest. The top line says what to do next and what the block carries. The quest follows what is open, so nothing in the code tells it that a step is done.

![The blue block stands beside an open chest and carries a key](../../docs/man/img/quests-and-things.png)

## Which files to change

Change the data first. Most ideas need nothing else.

| To change | Data | Code | Engine |
|---|---|---|---|
| The quest: its steps and its words | [placeholder_quests.json](../data/quests-and-things/quests-keys-and-chests/placeholder_quests.json) | None | [Shvlchck.Quests](../../../../src/Shvlchck.Quests) |
| The things, what is in a chest, and which key opens what | [placeholder_finds.json](../data/quests-and-things/quests-keys-and-chests/placeholder_finds.json) | None | [Shvlchck.Finds](../../../../src/Shvlchck.Finds) |
| The map, the player, the texts and the sounds | [placeholder_quest-map.json](../data/quests-and-things/quests-keys-and-chests/placeholder_quest-map.json) | [QuestSpace.cs](QuestsKeysAndChests/QuestSpace.cs) | [Shvlchck.TileMaps](../../../../src/Shvlchck.TileMaps) |

A new chest needs an entry in `placeholder_finds.json`, and a mark with the same name on the map.

## What usually goes wrong

- **The player stands at a chest and cannot open it.** `withinTiles` was 0.9 and too short. It counts from the feet, and from below the block itself is 0.8 tiles high and in the way. It is 1.1 now.
- **A test asks whether the quest is `Done`.** The status of a quest whose steps are all done is `QuestStatus.Finished`, and there is no `Done`.

Whether every chest can be opened and the quest can be finished is checked when the space starts, and an error names the file.
