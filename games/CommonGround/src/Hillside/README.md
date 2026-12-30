# The hillside

Seen from the side: the heroine runs and jumps across a hillside, throws clods of earth and jumps on enemies. Beetles walk to and fro, frogs hop, bees fly, and toads stand still and spit after a warning. Only beetles, frogs and bees hurt when she touches them.

It shows the libraries `Shvlchck.Platforming`, `Shvlchck.Fights`, `Shvlchck.Enemies` and `Shvlchck.FightViews`. The guide explains [running and jumping](../../../../docs/man/AI-Guide.md#run-and-jump) and [fights seen from the side](../../../../docs/man/AI-Guide.md#fights-seen-from-the-side).

| File | What it does |
|---|---|
| [HillsideField.cs](HillsideField.cs) | The rules. This is the file to read first |
| [HillsidePicture.cs](HillsidePicture.cs) | Draws the level and everybody |
| [HillsideCorner.cs](HillsideCorner.cs) | Connects the rules to the keys and the sounds |
| [HillsideFiles.cs](HillsideFiles.cs) | What is in the data files |
| [data/hillside/](../data/hillside) | How she runs and jumps, the moves, the enemies, the level and the look |

To use it in a game of your own, copy this folder, `data/hillside/`, `data/side/`, `data/figures/toad.json` and `toad.png`, from [Shared/Drawing](../Shared/Drawing) the files `SideGround.cs`, `SideFigure.cs`, `AttackPicture.cs` and `DrawLayer.cs`, and from [Shared](../Shared) the files `CornerTools.cs`, `DataMistake.cs`, `FightSounds.cs`, and `HeartsPicture.cs` with `data/hearts.json`.

Start the game right here:

```sh
dotnet run --project games/CommonGround/src -- hillside
```
