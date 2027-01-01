<div align="center">

  <img src="img/CommonGround-Cartridge.png" alt="Common Ground" width="346">

</div>

> [The new Common Ground](../Spaces/docs/man/README.md) has taken the place of this one. This one stays for now, because the command `new` with `--like` starts games from its corners.

A game with a corner for each kind of enemy, move or fight that the engine has. On the green, waves of enemies come from all sides. The hillside is for running, jumping and throwing. In the yard, you and the computer take turns. The lane has a story with a quest, a chest, a key and a gate, which leads through these three. The cellar is in 3D, with rooms that change, a bag and a chest.

It is made to be copied from with the command below. Everything that a corner does with fights, enemies, quests or music comes from the engine, so what you copy stays small. The other games are older, and some still have systems of their own. This makes a new game that starts from the green, with only what the green needs:

```sh
dotnet run --project tools/Shvlchck.Cli -- new StarCatch "C:/Games/Star Catch" --like green
```

`hillside`, `yard`, `lane` and `cellar` work too. [The page about the commands](../../docs/man/Command-Line.md#start-from-a-corner-of-the-old-common-ground) says what each one gives you.

There is no download. This starts it:

```sh
dotnet run --project games/CommonGround/src
```

- [Manual](docs/man/README.md)
- [Source code](src)
- What is in each corner: [the green](src/Green/README.md), [the hillside](src/Hillside/README.md), [the yard](src/Yard/README.md), [the lane](src/Lane/README.md) and [the cellar](src/Cellar/README.md)
