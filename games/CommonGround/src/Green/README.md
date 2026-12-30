# The green

Rats, boars and toads who warn before they attack. Up to 800 rats go around walls and trees and through doors, and make room for each other. Boars and toads have a home, notice the heroine and give up. She has two moves: a swing with her shovel and a roll.

It shows the libraries `Shvlchck.Fights`, `Shvlchck.Enemies` and `Shvlchck.FightViews`: [the guide](../../../../docs/man/AI-Guide.md#fights-and-crowds) explains them.

| File | What it does |
|---|---|
| [GreenField.cs](GreenField.cs) | The rules. This is the file to read first |
| [GreenPicture.cs](GreenPicture.cs) | Draws everybody |
| [GreenCorner.cs](GreenCorner.cs) | Connects the rules to the keys and the sounds |
| [GreenFiles.cs](GreenFiles.cs) | What is in the data files |
| [data/green/](../data/green) | The moves, the enemies, the map and the look |

To use it in a game of your own, copy this folder, `data/green/`, the folder [Shared/Drawing](../Shared/Drawing) with `data/figures/` and `data/ground/`, and from [Shared](../Shared) the files `FightSounds.cs`, `HeartsPicture.cs` with `data/hearts.json`, and `ResidentHomes.cs`.

Start the game right here:

```sh
dotnet run --project games/CommonGround/src -- green
```
