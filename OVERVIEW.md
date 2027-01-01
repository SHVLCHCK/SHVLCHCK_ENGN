❰ [Back to repository main page](README.md)

# More about SHVLCHCK

## About SHVLCHCK

SHVLCHCK is an open-source toolkit for making 2D and 3D computer games, from a simple brick breaker to a timed race through a 3D obstacle course. It handles drawing the game, playing sounds, and reading the controls, so you can focus on the rules, levels, and characters.

You can start with a game that already works, make it your own, and replay the same moves to see what changed. The tools are designed for people who write their games in code, with or without an AI coding assistant.

The engine draws inspiration from [other open-source projects](docs/dev/Inspiration.md).

You can try some of the game [demos](games/README.md) built with the engine. You can also download several of them and play them on Windows.

## Run a game from source

Use a Windows x64 computer with Direct3D 12 graphics, the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0), and an internet connection for initial setup and dependency restore. The repository specifies SDK 11.0.100 in [global.json](global.json).

Clone or download the repository and open a terminal in the directory containing `Shvlchck.slnx`. The first command installs and verifies SDL3. The second starts Common Ground, a map with a small space for each part of the engine.

```powershell
dotnet run --project tools/Shvlchck.Cli -- setup
dotnet run --project games/Spaces/src
```

For a small game to read, see [Starter](games/Starter/src). It has a title screen, a ball to steer until the time is up, and a menu. The `new` command makes a nearly empty game, and [`add`](docs/man/Command-Line.md#add) copies parts of Common Ground into it.

```powershell
dotnet run --project games/Starter/src
```

## Make your own game

Scaffold a small working game in a folder of its own, anywhere outside this repository, and open it. It has a title screen, a ball that you steer until the time is up, a pause menu and a result screen. The game uses the engine from here and never changes it.

```powershell
dotnet run --project tools/Shvlchck.Cli -- new StarCatch "C:/Games/Star Catch"
cd "C:/Games/Star Catch"
dotnet run --project src
```

To let an AI model make the whole game, give it [this prompt](docs/man/New-Game-Prompt.md).

[Starter’s entry point](games/Starter/src/Program.cs) shows how a game hands control to the engine. The game supplies its own resource loading, rules, drawing, and state reports.

```csharp
using Shvlchck.Engine;
using Shvlchck.Games.Starter;

return GameRunner.Run(args, start => new StarterGame(start));
```

Validate the game data, run 120 simulation steps without a window, and run the generated tests. All of these run in the game's folder.

```powershell
dotnet run --project engine -- check .
dotnet run --project engine -- run . --steps 120 --screenshots end
dotnet test
```

The headless run saves a state report and a screenshot in `artifacts/runs/StarCatch/`. To add a game to this repository instead, [leave out the folder](docs/man/README.md#where-a-game-can-be).

To ship a standalone Windows build, follow the [export guide](docs/man/Exporting.md) to set up Visual Studio with **Desktop development with C++**, then run the export command. It writes `release/StarCatch.zip` in the game's folder.

```powershell
dotnet run --project engine -- export .
```

## What the engine provides

| Area | Capabilities |
| --- | --- |
| Game loop and input | Fixed simulation steps, interpolated rendering, seeded randomness, and named keyboard, mouse, and gamepad actions with recording and playback |
| 2D and 3D rendering | Sprites, sprite sheets, basic meshes, bitmap text, orthographic and perspective cameras, directional lighting and shadows, lamps in 2D and 3D, glow and color moods |
| Audio and music | Uncompressed WAV effects and looping music, separate volume controls, sound effects defined in JSON, and optional Soundtrack Editor song playback |
| Game and player data | External assets, JSON schemas and validation, data packs, and separate storage for settings, high scores, and saves |
| Optional libraries | Menus for title, pause, and settings screens, tile maps with 2D collisions, sprite animations, top-down movement with pathfinding, area transitions, saved games, conversations with choices, cars with springs and tires, a camera that follows them, roads built from a few points, paths and lines of sight on a grid, a computer opponent for turn-based games, and 3D physics for rolling balls and for bodies such as cars, with collisions, moving platforms, bumpers, triggers, and line checks |
| Developer tools | Game scaffolding, data checks, headless runs, and standalone export |

### Testing without a game window

Use a fixed seed and scripted or recorded input to repeat a run on the same computer. Inspect JSON state reports, screenshots, and sound events to check what changed. Data validation identifies the files that need attention. These are the same tools an AI coding assistant can use from the command line. Play the game normally to judge how it looks, sounds, and feels. [AI guide](docs/man/AI-Guide.md)

### Platform status

The engine is early in development. Windows x64 has been tested on one development computer. Apple Silicon support is experimental. A sample was built and signed, and rendering and gameplay on real Mac hardware still need verification. See the [platform limitations](docs/KNOWN-ISSUES.md#platforms) and [roadmap](docs/ROADMAP.md) for the current scope.

## Work on the engine

After running setup, build the solution and run its tests from the repository root. Graphics tests that need a suitable platform or device skip when it is unavailable.

```powershell
dotnet build Shvlchck.slnx
dotnet test
```

| Path | What’s inside |
| --- | --- |
| [src/](src/) | Engine runtime, including its platform, graphics, audio, and optional libraries |
| [tools/](tools/) | Command-line tools for working with the engine and its games |
| [games/](games/) | Games: Common Ground, Starter, the nearly empty game that `new` copies, and our newest, in [games/prototypes/](games/prototypes/). The older ones are in [an archive](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES) |
| [editors/](editors/) | Programs for making things that games use, such as [SFXEDTR](editors/SFXEDTR/docs/man/README.md) with its library of special effects |
| [tests/](tests/) | Engine, CLI, and game tests |
| [schemas/](schemas/) | Shared JSON schemas |
| [docs/](docs/) | Manuals, engine design, and release documentation |

- **Build a game** · [Manual](docs/man/README.md) · [CLI reference](docs/man/Command-Line.md) · [AI guide](docs/man/AI-Guide.md) · [Prompt for a new game](docs/man/New-Game-Prompt.md)
- **Work on the engine** · [Development guide](docs/dev/DEVELOPMENT.md) · [Engine design](docs/dev/Engine-Design.md) · [Plan](docs/dev/Plan.md) · [How we add a game](docs/dev/Adding-a-Game.md) · [Repository instructions](AGENTS.md)
- **Follow development** · [Changelog](docs/CHANGELOG.md) · [Release notes](docs/rn/README.md) · [Roadmap](docs/ROADMAP.md)
- **Get help** · [Known issues](docs/KNOWN-ISSUES.md) · [Troubleshooting](docs/TROUBLESHOOTING.md) · [FAQ](docs/FAQ.md) · [Support](docs/SUPPORT.md)

## License

Copyright © 2026 [Shovelchick Software](https://github.com/Shovelchick).

SHVLCHCK is distributed under the [Apache License, Version 2.0](LICENSE). See [Notices](docs/NOTICES.md) for third-party licenses and credits.

***

❰ [Back to repository main page](README.md)
