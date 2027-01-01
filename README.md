<div align="center">
  <img src=".github/logo/SHVLCHCK-ENGN-Logo.jpeg" alt="SHVLCHCK engine logo" width="420">

  <br>
  <br>

[![Release 27.1.0.23](https://img.shields.io/badge/Release-27.1.0.23-teal)](docs/CHANGELOG.md)&nbsp;&nbsp;
[![.NET 11](https://img.shields.io/badge/.NET-11-512BD4)](global.json)&nbsp;&nbsp;
[![Apache 2.0 license](https://img.shields.io/badge/License-Apache_2.0-blue)](LICENSE)

---

[Manual](https://shvlchck.github.io/SHVLCHCK_ENGN/) · [AI guide](docs/man/AI-Guide.md) · [Game demos](games/README.md) · [Roadmap](docs/ROADMAP.md) · [Known issues](docs/KNOWN-ISSUES.md)

---

</div>



SHVLCHCK_ENGN is a free, open-source engine for making 2D and 3D games.

**To start without typing a command,** double-click `start/Windows/Shelf.cmd` in the engine's folder, or `start/MacOS/Shelf.command` on a Mac.

There are three ways to create a new game:

## 1. Use the GUI

The shelf is a small program with cartridges. It makes a new game for you and checks that it runs, so you do not type any commands.

1. Get the engine: choose **Code** and then **Download ZIP** above, and unpack it.
2. Install the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0), if you do not have it.
3. Open the engine's folder, then `start` and `Windows`, and double-click **Shelf.cmd**. On a Mac, open `start` and `MacOS`, and double-click **Shelf.command**.
4. Choose the **Starter** cartridge.

The [manual of the shelf](https://shvlchck.github.io/SHVLCHCK_ENGN/editors/Shelf/docs/html/README.html) has pictures and the details ([as Markdown](editors/Shelf/docs/man/README.md)). You need a 64-bit Windows computer with Direct3D 12 graphics, and an internet connection the first time.

## 2. Use the CLI

You can also use the SHVLCHCK_ENGN command line interface to create a new game.

### What you need

- A 64-bit Windows computer with Direct3D 12 graphics
- The [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0)
- [Git](https://git-scm.com), to download the engine
- An internet connection for the first setup

### Make a new game

Type these commands in PowerShell, one line at a time.

**1. Get the engine and set it up.** You only do this once.

```powershell
git clone https://github.com/SHVLCHCK/SHVLCHCK_ENGN
cd SHVLCHCK_ENGN
dotnet run --project tools/Shvlchck.Cli -- setup
```

**2. Make your game.** `StarCatch` is its name and `C:/Games/Star Catch` is its folder. Change both if you like. The name starts with a capital letter and has only letters and digits. The folder must be new or empty, and outside the engine's folder.

```powershell
dotnet run --project tools/Shvlchck.Cli -- new StarCatch "C:/Games/Star Catch"
```

**3. Play it.**

```powershell
cd "C:/Games/Star Catch"
dotnet run --project src
```

You now have a nearly empty game that already works, with a title screen, settings, a manual and a pause menu.

**4. Put a fight into it.** Run this in your game's folder, and play again. The title screen has a new line for it. Without the name at the end, `add` lists everything that you can copy, such as quests, cards and cars.

```powershell
dotnet run --project engine -- add fights/from-above
```

**5. Make it yours.** Open `src/data/fights/from-above/placeholder_fight.json`, make `tilesPerSecond` larger, and play again. You are faster. Your game's code is in `src`, and the [manual](https://shvlchck.github.io/SHVLCHCK_ENGN/docs/html/README.html) explains how to change it ([as Markdown](docs/man/README.md)).

## 3. Use an AI model

An AI agent is a program that can read and change files and run commands on your computer. [This page](docs/man/New-Game-Prompt.md) explains how to let one make your game, even if you have never used one. The shelf fills in the prompt for you.

## Learn more

- [More about SHVLCHCK](OVERVIEW.md): what the engine can do, its sample games, and how to work on the engine itself
- [Common Ground](games/Spaces/docs/man/README.md), a map of what the engine can do, with a small place to try for each part
- [Game demos](games/README.md), and [our older games](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES), which you can download and play
- [SFXEDTR](editors/SFXEDTR/README.md), an editor with a library of special effects for games
- [IMGEDTR](editors/IMGEDTR/docs/man/README.md), which shows a library of pictures for games, changes their colors, tries fences on a small map, takes in pictures of your own and copies pictures into a game
- [The shelf](editors/Shelf/README.md), which starts the editors and makes new games
- [Troubleshooting](docs/TROUBLESHOOTING.md) if something does not work

Copyright © 2026 [Shovelchick Software](https://github.com/Shovelchick). Distributed under the [Apache License, Version 2.0](LICENSE). See [Notices](docs/NOTICES.md) for third-party credits.
