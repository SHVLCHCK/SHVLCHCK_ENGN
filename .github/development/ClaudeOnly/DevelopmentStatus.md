# SHVLCHCK: Development status

As of 2026-12-30, about 8 AM New York time. It goes out of date quickly.

## In short

- **Ten games are finished,** up to "Well, Spoken" (step 77), plus Starter and the test programs.
- **SFXEDTR, the settings page, portable games and the manuals are complete.**
- **26.12.9.0 is ready on `development`.** It waits for you to push it and merge it into `main`. `main` holds 26.12.7.9 until then.
- **Next:** enemies and fights in nine steps, then a step that lets players change a game's files, then ActionRoguelite, with the rebuild of the Soundtrack Editor beside it.

```mermaid
flowchart LR
    A["Ten games<br/>✓ done"] --> B["SFXEDTR, settings<br/>and manuals<br/>✓ done"]
    B --> C["Release 26.12.9.0<br/>▶ push and merge"]
    C --> D["Enemies and fights<br/>9 steps"]
    D --> E["Players change<br/>game files<br/>1 step"]
    E --> F["ActionRoguelite"]
```

## The big pieces, in order

| # | Piece | State | How firm |
|---|---|---|---|
| 1 | Engine and ten games, steps 1 to 77 | **Done** | |
| 2 | SFXEDTR, steps 78 to 100 | **Done** | |
| 3 | Settings, portable games and manuals, steps 101 and 102, the start page and the website | **Done** | |
| 4 | Release 26.12.9.0 to `main` | Ready, waits for your push and merge | Decided |
| 5 | [Enemies, fights and more](#enemies-fights-and-more-nine-steps) in the engine | Next | Decided |
| 6 | [Players can change a game's files](#players-can-change-a-games-files-one-step) | Planned | Decided |
| 7 | [The next games](#the-next-games), starting with ActionRoguelite, and the Soundtrack Editor's rebuild beside it | ActionRoguelite has an outline | The first three games are firm |
| 8 | Ideas for later, FixinRunPong among them | Waiting | No date |
## SFXEDTR (complete)

| Round | Steps | What it gave | Versions |
|---|---|---|---|
| 1 | 78 to 82b | The editor and its library, bright light, lamps in 3D, fire and fireworks, and the shelf | 26.12.8.0 to .5 |
| 2 | 83 to 87b | Building effects from parts, hits, magic, breaking, rewards, gamepad vibration and own keys | 26.12.8.6 and .9 to .14 |
| 3 | 88 to 90 | Lakes, rivers and the sea, metal, glass, wood, stone, lava and ground | 26.12.8.15 to .17 |
| 4 | 91 to 95 | Sky, wind, rain and snow, footprints, and water and weather in 2D | 26.12.8.20 to .24 |
| 5 | 96 and 97 | 65 sounds that are made while they play, sounds from a place, and rooms | 26.12.8.25 and .26 |
| 6 | 98 to 100 | A timeline, curves drawn by hand, scenes, a tour and a detailed manual | 26.12.8.27, .29 and .30 |

Also along the way:

| Version | What it brought |
|---|---|
| 26.12.8.7 | The new "Your game" form and the start folders |
| 26.12.8.8 | Games say which version of the engine made them |
| 26.12.8.18 | Five weak looks improved, and the torches renamed |
| 26.12.8.19 | A "Keys and buttons" page in new games, and much smaller Windows exports |
| 26.12.8.28 | Every manual now starts at `docs/man/README.md` |
| 26.12.8.31 | A settings page for new games, portable games, and manuals as web pages |
| 26.12.8.32 | The manual inside new games, SFXEDTR and the shelf |
| 26.12.8.33 | A start page for all the manuals |
| 26.12.8.34 and .35 | The findings of the code review fixed, and the stage of SFXEDTR split into four files |
| 26.12.8.36 | The manuals as a website |
| 26.12.9.0 | The documentation and API reference round, and the release |

**Rule for tests:** an `x.x.x.1` version runs all tests only if it changes something that the games use. An `x.x.1.x` version always runs all tests.
## After the release

### Enemies, fights and more (nine steps)

Enemies and fights move into the engine, together with running and jumping, battles in turns, music that follows the game, high scores and best times, and quests with doors, keys and chests. A small example game, **Common Ground,** grows along with it.

| Step | What you would see |
|---|---|
| A. Raise the crowd | The heroine swinging at 300 rats |
| B. Give them minds | Rats, boars and toads that notice, warn and strike |
| C. Jump and shoot | A level seen from the side |
| D. Call the waves and the boss | A complete round with the badger |
| E. Take turns | A battle on a grid against the computer |
| F. Follow the game | Music that changes with the fight, and high scores |
| G. Open the chest | A quest, a chest, a key and a gate |
| H. Write it down and release | The guide and the finished example |
| I. Let a new AI try | Three small games an AI made from the prompt alone |

The finished games keep their own fighting code.

### Players can change a game's files (one step)

- A game that is not portable uses the values it was exported with. A player can add files to a folder `mods/`, which count before them.
- A portable game puts everything that can be changed into `data/game/`, the story too, beside `data/save` and `data/config`. Only the C# code and the shaders stay inside.
- An update keeps the files that the player really changed and renews the rest. `mods/` counts before `data/`.
- Going back copies saves and settings to their usual place, packs `data/` into an archive beside the game, checks it, and only then deletes `data/`.
- Best scores are the same with and without changed files.

### The next games

| # | Game | What it is | State |
|---|---|---|---|
| 1 | ActionRoguelite (formerly Not Sett in Stone) | Dungeons that change, figures moved at the joints, a true inventory | Firm, has an outline |
| 2 | CarRacing2 | A sequel to Roadworks with realistic 3D models | Firm |
| 3 | Adventure3D | 3D characters that move | Firm |

The **Soundtrack Editor** is rebuilt with SHVLCHCK beside ActionRoguelite. Eight more games follow in the [roadmap](../../../docs/ROADMAP.md#after-that-the-next-games), from a turn-based strategy sequel to a real-time strategy game. That list is looked at again after each game.
## Later, with no date

- **Soon:** graphics quality in low, medium and high.
- Window size, choice of screen, a frame limit, colors for color-blind players, stick sensitivity and languages.
- **FixinRunPong:** Fixin', Marble Run and Paddle Duel in one game. It is on the roadmap's list of things to revisit.
- Re-creating the voice synthesis editor with SHVLCHCK.
- A video intro, realistic engine sounds, and new names for the older prototypes.
- Card hands, painted places, shops, experience levels and a party of heroes, each with the game that needs it.

## What is needed from you

| What | When |
|---|---|
| The list in [ToTest.md](ToTest.md) | In your own time |
| Cartridge picture for Common Ground (346 by 461 pixels) | Before step H of enemies and fights |
| Cartridge picture for ActionRoguelite (346 by 461 pixels) | Before its step K |

## Where the details are

- The steps and their results: [Engine-Design.md](../../../docs/dev/Engine-Design.md)
- What comes next: [ROADMAP.md](../../../docs/ROADMAP.md)
- What each version brought: [CHANGELOG.md](../../../docs/CHANGELOG.md) and [the making-of files](../../../docs/dev/makingof)
- The plans for enemies and fights and for ActionRoguelite are in the project's files, not in the repository.
