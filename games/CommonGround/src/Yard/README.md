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

To use it in a game of your own, make one that starts from it: `dotnet run --project tools/Shvlchck.Cli -- new <Name> <folder> --like yard`. Such a game has this corner and everything that it needs, and nothing of the others. For a game that you have already, make one beside it and take the parts that you want from there.

Start the game right here:

```sh
dotnet run --project games/CommonGround/src -- yard
```
