# The yard

A battle in turns on a map with tiles: the heroine, the beekeeper and the baker against rats, boars and a toad, on easy, normal or hard. The baker has to be safe until round 8 is over. Before each action, the ground, the squares above the heads and the text show what it will do.

It shows the library `Shvlchck.Battles`: [the guide](../../../../docs/man/AI-Guide.md#battles-in-turns) explains it.

| File | What it does |
|---|---|
| [YardField.cs](YardField.cs) | The rules: who has the turn, and when the computer thinks. This is the file to read first |
| [YardPicture.cs](YardPicture.cs) | Draws the yard, everybody in it, and what the choice of the player would do |
| [YardCorner.cs](YardCorner.cs) | Connects the rules to the mouse, the keys, the gamepad and the sounds |
| [YardFiles.cs](YardFiles.cs) | What is in the file with the look |
| [data/yard/](../data/yard) | The fighters with their actions, the battle with its map, and the look |

To use it in a game of your own, copy this folder, `data/yard/`, the folder [Shared/Drawing](../Shared/Drawing) with `data/figures/` and `data/ground/`, and from [Shared](../Shared) the files `BattleShow.cs`, which shows what happened one after the other, `BattleWords.cs`, which puts a choice into words, `HeartsPicture.cs` with `data/hearts.json`, and `HelpText.cs`. For the music, also take `CornerMusic.cs` with `data/music.json` and `data/songs/`.

Start the game right here:

```sh
dotnet run --project games/CommonGround/src -- yard
```
