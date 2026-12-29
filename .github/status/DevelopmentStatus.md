# SHVLCHCK: Development status

As of 2026-12-29, about 9 AM New York time. It goes out of date quickly.

## In short

- **Ten games are finished,** up to "Well, Spoken" (step 77), plus Starter and the test programs.
- **We are building SFXEDTR,** the special effects editor. **Rounds 1 to 3 of 6 are finished,** which is 16 of 26 steps.
- **`main` holds 26.12.7.9. The last commit on `development` is 26.12.8.19.**
- **Running now:** round 4. Step 91, the sky (26.12.8.20), is built and in its final tests. It is not committed yet.
- **Next:** steps 92 to 95 follow without a new question to you.

```mermaid
flowchart LR
    A["Ten games<br/>✓ done"] --> B["SFXEDTR<br/>▶ 16 of 26 steps"]
    B --> C["Release<br/>26.12.9.0"]
    C --> D["Enemies and fights<br/>9 steps"]
    D --> E["FixinRunPong"]
    E --> F["Not Sett in Stone<br/>12 steps"]
```

## The big pieces, in order

| # | Piece | State | How firm |
|---|---|---|---|
| 1 | Engine and ten games, steps 1 to 77 | **Done** | |
| 2 | SFXEDTR, steps 78 to 100 | **Running** | Decided |
| 3 | [The release](#the-release): version 26.12.9.0 to `main` | Waiting | Decided |
| 4 | Enemies, fights and more in the engine | Planned | Decided, starts when you say |
| 5 | FixinRunPong | No detailed plan yet | Decided |
| 6 | Not Sett in Stone | Outline | Decided, starts when you say |
| 7 | Pinned ideas | Waiting | No date |

## SFXEDTR, step by step

26 steps (78 to 100, plus 82b, 84b and 87b) in six rounds.

**Rounds 1 to 3 (finished)**

| Step | What it gave | Version |
|---|---|---|
| 78 | Buttons and text fields, and the empty editor | 26.12.8.0 |
| 79 | The library of effects | 26.12.8.1 |
| 80 | Light brighter than white, blur, bending | 26.12.8.2 |
| 81 | Lamps in 3D | 26.12.8.3 |
| 82 | Fire, blasts and fireworks | 26.12.8.4 |
| 82b | The menu with cartridges, called the shelf | 26.12.8.5 |
| 83 | Building an effect from parts, with nine variations | 26.12.8.6 |
| 84 | Hits, swings and shots | 26.12.8.9 |
| 84b | A gamepad that vibrates. You tried the 8BitDo: "Feels perfect" | 26.12.8.10 |
| 85 | Magic: beams, lightning, shields, portals, ice | 26.12.8.11 |
| 86 | Things that break and dissolve, changes of scene | 26.12.8.12 |
| 87 | Rewards and signs, and version 1 of SFXEDTR | 26.12.8.13 |
| 87b | Players choose their own keys and buttons | 26.12.8.14 |
| 88 | Lakes and pools | 26.12.8.15 |
| 89 | Rivers, the sea and waterfalls | 26.12.8.16 |
| 90 | Metal, glass, wood, stone, lava and ground | 26.12.8.17 |

About the water you said "Water looks awesome", and the sounds are good for now.

Also done:

| Version | What it brought |
|---|---|
| 26.12.8.7 | The new "Your game" form and the start folders (`start/Windows` and `start/MacOS`) |
| 26.12.8.8 | Games say which version of the engine made them, and fixes from a check of the API documentation |
| 26.12.8.18 | Five weak looks from step 86 improved, and the torches renamed |
| 26.12.8.19 | Starter and new games have the "Keys and buttons" page. A new Windows game's program went from 31.1 to 12.9 MB |

**Round 4: sky, weather and ground (running)**

| Step | What it gives | State |
|---|---|---|
| **91** | **Sky, sun, moon, stars, clouds, fog, a whole day** | **Built, in its final tests** |
| 92 | Wind | Next |
| 93 | Rain and snow | Planned |
| 94 | Footprints and other marks on the ground | Planned |
| 95 | Water and weather in 2D | Planned |

**Rounds 5 and 6** are outlines.

| Round | Steps | What it gives |
|---|---|---|
| 5 | 96 and 97 | Sounds of weather, water, fire and steps, and sounds from a place |
| 6 | 98 to 100 | A timeline, the finished editor and a detailed manual |

## After SFXEDTR

### The release

The order is decided:

1. ChatGPT reviews the code.
2. Claude fixes what it found and cleans up the code (refactoring part 3, 2D worlds and pixel art).
3. ChatGPT updates the documentation and then the API reference.
4. Claude checks both.
5. The version goes up to 26.12.9.0, and you push and merge it into `main`.

The API documentation in [docs/api](../../docs/api/README.md) is finished, and ChatGPT goes over it again before each release.

**Rule for tests:** an `x.x.x.1` version runs all tests only if it changes something that the games use. An `x.x.1.x` version always runs all tests.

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

Decided: the finished games keep their own fighting code. From then on, Common Ground gets a small corner for every system that moves into the engine.

### FixinRunPong

New versions of Fixin', Marble Run and Paddle Duel in one game, with many of the new effects. The three originals stay as they are. It has no detailed plan yet.

### Not Sett in Stone (12 steps)

A small action game with 2D figures in a 3D world, a dungeon that changes with each run, crowds, upgrades, a village that grows, and a true inventory system. Its steps are A, A2, C, D, E, E2, F, G, H, I, J and K. There is no step B, because the crowd is built before. You judge the look after A and the movement after A2.

## Pinned, with no date

- Roadworks 2, with races and computer drivers in the engine
- A small game in the style of XCOM
- Goals for the engine: games in the style of Mega Man, Final Fantasy III, Streets of Rage, Vampire Survivors, Cult of the Lamb and Armello
- Card hands and piles (with a second card game)
- Painted places (with a second story game)
- Shops, experience levels, a party of heroes, two players with gamepads
- The video intro
- Re-creating the Soundtrack Editor, with SoundFonts

## What is needed from you

| What | When |
|---|---|
| Go through all the effects, including the ones the steps called weak | In your own time |
| Cartridge picture for Common Ground (346 by 461 pixels) | Before step H of enemies and fights |
| Cartridge picture for Not Sett in Stone (346 by 461 pixels) | Before its step K |

The song for Not Sett in Stone is written by Claude, so you don't have to bring one. Only the newest test copy of SFXEDTR is kept.

## Where the details are

- SFXEDTR: [Engine-Design.md](../../docs/dev/Engine-Design.md) and [ROADMAP.md](../../docs/ROADMAP.md)
- What each version brought: [CHANGELOG.md](../../docs/CHANGELOG.md)
- The plans for enemies and fights and for Not Sett in Stone are in the project's files, not in the repository.
