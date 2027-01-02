❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>The engine design</h1>

</div>

This page says what SHVLCHCK is and which decisions hold for all of it, and it leads to one short page for each system. What comes next is in [the plan](Plan.md).

| CONTENTS |
|---|
| [What we are building](#what-we-are-building) |
| [The systems](#the-systems) |
| [Decisions](#decisions) |
| [Where things are](#where-things-are) |
| [Where to look for what](#where-to-look-for-what) |
| [The history of the steps](#the-history-of-the-steps) |

***

## What we are building

SHVLCHCK is an open source game engine for Windows and macOS desktops. It is a set of C# libraries, closer to MonoGame than to Unity or Godot, and it has no editor for whole games. An AI model writes most of the games made with it.

| Goal | How the design meets it |
|---|---|
| Code first | Games are ordinary C# programs that use the engine's libraries |
| AI first | Runs without a window, repeatable results, screenshots, exact error messages, and a guide written for AI |
| Windows and Apple Silicon Macs | SDL3 underneath, with our own layer over it. Nobody has tried a real Mac yet |
| 2D first, with real 3D | Sprites and models share one world, one camera and one depth buffer |
| Many genres | Each game brings a new system, which then moves into the engine |
| Modular | Many small libraries that depend on each other in one direction. A game names the ones it wants |
| Information kept outside the engine | Settings, levels, art and text are in data folders and JSON |
| Games start as "GameName", in one file | Each game is exported as its own program with its data inside |

**Not planned:** Linux, phones, consoles and browsers, networking, C# mods for exported games, and an editor for whole games.

***

## The systems

Each page has the same parts: what the system does, its libraries, its public names, the decisions that hold, and what is still weak.

| System | What it is for |
|---|---|
| [Moving](systems/Moving.md) | Walking, running and jumping, finding a way, going between areas |
| [Fights](systems/Fights.md) | Heroes, enemies, waves and bosses, and battles in turns |
| [The crowd](systems/The-Crowd.md) | Everything at once: what was measured, and what gets slow first |
| [Quests and things](systems/Quests-and-Things.md) | Quests, chests, doors and keys, a bag, numbers and upgrades |
| [Story](systems/Story.md) | Conversations, stories in scenes, painted places, and first-time tips |
| [Cards](systems/Cards.md) | Decks, hands and piles, what each side may see, matches with turns, fights and abilities, the texts of cards, a computer opponent, building decks, moving cards, dragging, and soft movements |
| [Racing](systems/Racing.md) | Cars, the camera behind them, roads and what stands beside them, races, and a clock with checkpoints |
| [Physics](systems/Physics.md) | Balls, bodies, platforms, and things that float |
| [Levels](systems/Levels.md) | Maps from tiles, rooms in 3D, levels that change, traps |
| [Light and weather](systems/Light-and-Weather.md) | Lamps, shadows, sky, water, materials, wind, rain and snow |
| [Effects](systems/Effects.md) | Fire, blasts, spells, hits, rewards and particles |
| [Figures](systems/Figures.md) | Small moving pictures, large people, and figures with joints |
| [Sound](systems/Sound.md) | Sounds, music, voices, and rooms that echo |
| [The computer's turn](systems/Computer-Turn.md) | A grid, what can be seen, what each side has seen, and a computer opponent |
| [Menus](systems/Menus.md) | Menus, settings, keys, saved games, results, and buttons for editors |

What belongs to all of them, or to none:

| Page | What it is for |
|---|---|
| [The base of the engine](systems/Engine-Base.md) | The window, the loop, input, data files, the player's files, runs without a window |
| [Drawing](systems/Drawing.md) | Sprites, 3D shapes, cameras, texts, pixel art, large pictures that load when they are needed, and painted pictures that live |
| [New games](systems/New-Games.md) | The nearly empty game, the places that it takes from Common Ground, and the stand-ins for pictures and sounds |
| [Exporting](systems/Exporting.md) | The commands, one program from a game, manuals, the intro, portable games |
| [The editors](systems/Editors.md) | SFXEDTR, IMGEDTR and the shelf |

***

## Decisions

These hold for the whole engine. Each system's page has its own.

| Decision | Reason |
|---|---|
| Apache 2.0 license. It may still change | Easiest to change before other people contribute code |
| .NET 11 and C# 15 | Both are from November 2026 |
| Not built on MonoGame | We build most of the technology ourselves |
| SDL3 for windows, input, sound output and graphics access | One interface for Windows and macOS. We can replace it, because games never see it |
| Any system that a game uses belongs in the engine | [AGENTS.md](../../AGENTS.md#systems-belong-in-the-engine) has csb's rule. A new game proves a system, and its last step moves it |
| Game logic is C#, and JSON holds only data | JSON must not turn into a second programming language |
| Everything that changes how a game plays or looks is in data files, where possible | csb wants to tune games without touching code |
| Exported games read their packed data in place. A player's changed files come first | A new version never runs with old data |
| No C# mods in exported games | They are native code, which cannot load new C# |
| Everything new works only when a game asks for it | Finished games never change by accident. We compare their pictures and recorded runs before and after a change |
| What makes no sense is refused where it comes in | The message says what to do, so an AI model can repair it alone |
| "Open Anyway" on Macs and a warning on Windows are fine | Signing costs money every year |
| Code names use `Shvlchck` | The engine's name is SHVLCHCK. In a program it comes from one place |
| We take ideas from other projects, never code | [The inspirations](Inspiration.md) name each one |
| Games can be made outside the engine's folder | Other people and AI models can use the engine without changing it |
| Editors live in `editors/`, command line programs in `tools/` | Each editor makes one kind of thing |

***

## Where things are

```text
src/          the engine's libraries, and src/Shared with a few lines that several compile into themselves
tools/        the commands (Shvlchck.Cli), and programs that measure, draw pixel art or make references for tests
build/        build settings for every program made with the engine, also outside this repository
games/        Common Ground in games/Spaces, the one that a new game copies in games/Blank, Starter in games/Starter, and our newest game in games/prototypes
editors/      SFXEDTR, IMGEDTR and the shelf
schemas/      descriptions of the engine's data files, made from the code
tests/        a test project for each library, game and editor
docs/man/     manuals, and docs/html/ with their web pages
docs/api/     the reference of all public names
docs/dev/     how the engine is made: this page, the plan, the systems, and what was done
```

A game has `src/` with its project, its code and `data/`, and `docs/man/` with its manual. The commands accept its folder, such as `games/Spaces`.

`Core` depends on nothing. `Platform` and `Audio` depend on `Core`, `Graphics` on `Core` and `Platform`, and `Engine` on all of these. A game always has them, and names every other library in its project. The system pages say what each one depends on.

***

## Where to look for what

| Question | Page |
|---|---|
| How do I use a system in a game? | [The guide for AI models](../man/AI-Guide.md) |
| Does the engine have a system for this, and what are its limits? | [The engine's systems](../man/Engine-Systems.md) |
| Why is it built like this? | The page of the system, above |
| Which rules must I keep when I change it? | The specialist file that [AGENTS.md](../../AGENTS.md#route-the-task) names |
| How do I build, test, add a file format or change a shader? | [Development](DEVELOPMENT.md) |
| What comes next? | [The plan](Plan.md), and later [the roadmap](../ROADMAP.md) |
| What was done in a version? | [The making-of files](makingof), and [the changelog](../CHANGELOG.md) |
| What is known not to work? | [Known issues](../KNOWN-ISSUES.md) |
| Where did an idea come from? | [The inspirations](Inspiration.md), and [the reference catalog](Reference-Catalog.md) |

***

## The history of the steps

Until 2026-12-31 this page had the plans of all games, the prompts of 127 steps and what each of them settled, in more than 13,000 lines. All of it is in [documents-2026-12-31.zip](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/documents/documents-2026-12-31.zip) in our archive. Click the download button there, unpack it, and open `docs/dev/Engine-Design.md` in it.

Search in it for `### What step 47 settled`, with the number that you need. Each step also has a heading that begins like `### Step 47:`, with its prompt.

The foundation round came after that. [Its plan as it was on 2027-01-01](https://github.com/SHVLCHCK/SHVLCHCK_ENGN/blob/066c0736/docs/dev/Plan.md#the-foundation-round) has what each step settled and what csb decided, and [the making-of files](makingof/README.md#2027-the-foundation-round) have the whole story. Since then, each game or editor counts its own steps in [the plan](Plan.md#steps).

| Steps | What they built |
|---|---|
| 1 to 11 | The window, drawing, data, sound, export, Breakout and Paddle Duel |
| 12 to 20 | Marble Run: physics, light and smooth edges |
| 21 to 24 | The jukebox: songs of the Soundtrack Editor |
| 25 to 33 | Spadework: tile maps, animations and pixel art |
| 34 to 46 | Deep Sett: walking, conversations and saved games. 38b: games outside the repository |
| 47 to 53 | Roadworks: cars and roads |
| 54 to 63 | Turned Earth: the grid and the computer opponent. 60b and 60c: 2D light and particles |
| 64 to 70 | Call a Spade: dragging |
| 71 to 77 | Well, Spoken: voices, scenes and large people |
| 78 to 102 | SFXEDTR and its effects, light, water and weather. 101 and 102: settings and manuals |
| 103 to 113 | Enemies and fights. 113: the intro |
| 114 to 125 | ActionRoguelite. The plan also calls these steps A to K |
| 126 to 151 | The foundation round. The plan also called these steps F1 to F24: the archive, the new Common Ground, races, cards and painted places, one word for one thing, a new way to start a game, and IMGEDTR |

***

❰ [Back to repository main page](../../README.md)
