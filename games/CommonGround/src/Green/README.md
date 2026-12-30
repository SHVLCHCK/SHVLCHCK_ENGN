# The green

A round of six waves on easy, normal or hard: rats, boars and toads who warn before they attack, hearts to pick up, and a badger with three stages at the end. When it charges into a hole, it is stuck. In place of a round, a crowd of up to 800 rats can be chosen. It goes around walls and trees and through doors, and boars and toads have a home, notice the heroine and give up. She has two moves: a swing with her shovel and a roll.

It shows the libraries `Shvlchck.Fights`, `Shvlchck.Enemies` and `Shvlchck.FightViews`: [the guide](../../../../docs/man/AI-Guide.md#fights-and-crowds) explains them.

| File | What it does |
|---|---|
| [GreenField.cs](GreenField.cs) | The rules. This is the file to read first |
| [GreenPicture.cs](GreenPicture.cs) | Draws everybody |
| [GreenCorner.cs](GreenCorner.cs) | Connects the rules to the keys and the sounds |
| [GreenFiles.cs](GreenFiles.cs) | What is in the data files |
| [data/green/](../data/green) | The moves, the enemies, the waves, the map and the look |

To use it in a game of your own, copy this folder, `data/green/`, the folder [Shared/Drawing](../Shared/Drawing) with `data/figures/` and `data/ground/`, and from [Shared](../Shared) the files `FightSounds.cs`, `HeartsPicture.cs` with `data/hearts.json`, `BossBar.cs` with `data/boss-bar.json`, `HelpText.cs`, `HeroineWalk.cs`, `EnemyCrowd.cs` and `ResidentHomes.cs`. For the music and the list of results, also take `CornerMusic.cs` with `data/music.json` and `data/songs/`, and `ResultsBook.cs` with `data/records.json` and the parts `results` and `resultLists` of `data/menus.json`.

Start the game right here:

```sh
dotnet run --project games/CommonGround/src -- green
```
