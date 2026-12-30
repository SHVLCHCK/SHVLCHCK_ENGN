# The green

Hundreds of rats who go around walls, trees and through doors, and who make room for each other. The heroine has two moves: a swing with her shovel and a roll.

It shows the libraries `Shvlchck.Fights` and `Shvlchck.Enemies`: [the guide](../../../../docs/man/AI-Guide.md) explains both.

| File | What it does |
|---|---|
| [GreenField.cs](GreenField.cs) | The rules. This is the file to read first |
| [GreenPicture.cs](GreenPicture.cs) | Draws everybody |
| [GreenCorner.cs](GreenCorner.cs) | Connects the rules to the keys and the sounds |
| [GreenFiles.cs](GreenFiles.cs) | What is in the data files |
| [data/green/](../data/green) | The moves, the rats, the map and the look |

To use it in a game of your own, copy this folder, `data/green/`, and the folder [Shared/Drawing](../Shared/Drawing) with `data/figures/` and `data/ground/`.

Start the game right here:

```sh
dotnet run --project games/CommonGround/src -- green
```
