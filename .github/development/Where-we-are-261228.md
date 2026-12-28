# Where we are: 2026-12-28

A snapshot from about 1:30 PM New York time. It goes out of date quickly.

## In short

- **Ten games are finished,** up to "Well, Spoken" (step 77), plus Starter and the test programs.
- **We are building SFXEDTR,** the special effects editor. Steps 78 to 81 are done.
- **`main` holds 26.12.7.9. `development` is at 26.12.8.3.**
- **Running now:** all fifteen games and programs are moving to `games/prototypes/`. Step 82 starts by itself after that.
- **Also done today:** games made with the engine may only use systems that the engine has (commit `f0c96ef`).

```mermaid
flowchart LR
    A["Ten games<br/>✓ done"] --> B["SFXEDTR<br/>▶ 4 of 26 steps"]
    B --> C["Closing round<br/>26.12.9.0"]
    C --> D["Enemies and fights<br/>9 steps"]
    D --> E["FixinRunPong"]
    E --> F["Not Sett in Stone<br/>12 steps"]
```

## The big pieces, in order

| # | Piece | State | How firm |
|---|---|---|---|
| 1 | Engine and ten games, steps 1 to 77 | **Done** | |
| 2 | SFXEDTR, steps 78 to 100 | **Running** | Decided |
| 3 | Closing round: code review, refactoring part 3 (2D worlds and pixel art), documentation, version 26.12.9.0 to `main` | Waiting | Decided |
| 4 | Enemies, fights and more in the engine | Planned | Decided, starts when you say |
| 5 | FixinRunPong | No detailed plan yet | Decided |
| 6 | Not Sett in Stone | Outline | Decided, starts when you say |
| 7 | Pinned ideas | Waiting | No date |

## SFXEDTR, step by step

26 steps (78 to 100, plus 82b, 84b and 87b) in six rounds. After each step you try it and may ask for changes. After each round the work stops.

**Round 1: the editor opens**

| Step | What it gives | State |
|---|---|---|
| 78 | Buttons and text fields, and the empty editor | ✓ Done |
| 79 | The library of effects | ✓ Done |
| 80 | Light brighter than white, blur, bending | ✓ Done |
| 81 | Lamps in 3D | ✓ Done |
| **82** | **Fire, blasts and fireworks, and the first version for you (26.12.8.4)** | **Next** |
| 82b | The menu with cartridges, which starts the editor or makes a new game | After 82. Ends round 1 |

*Suggested, not decided:* one full test run on your Mac after round 1. Nobody has tried steps 80 and 81 on a Mac.

**Round 2: hits, magic and rewards** (ends with version 1 of SFXEDTR)

| Step | What it gives |
|---|---|
| 83 | Building an effect from parts |
| 84 | Hits, swings and shots |
| 84b | A gamepad that vibrates |
| 85 | Magic: beams, lightning, shields, portals, ice |
| 86 | Things that break and dissolve, changes of scene |
| 87 | Rewards and signs, and version 1 |
| 87b | Players choose their own keys and buttons |

**Rounds 3 to 6** are outlines. Their full texts are written when the round before is finished.

| Round | Steps | What it gives |
|---|---|---|
| 3 | 88 to 90 | Lakes, rivers and the sea, metal, glass, wood, lava, ground patterns |
| 4 | 91 to 95 | Sky, wind, rain and snow, footprints and fog, water in 2D |
| 5 | 96 and 97 | Sounds of weather, water, fire and steps, and sounds from a place |
| 6 | 98 to 100 | A timeline, the finished editor and a detailed manual |

## After SFXEDTR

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

## What is needed from you, later

| What | When |
|---|---|
| Try each SFXEDTR step and say what to change | After every step |
| Cartridge picture for Common Ground (346 by 461 pixels) | Before step H of enemies and fights |
| Cartridge picture for Not Sett in Stone (346 by 461 pixels) | Before its step K |
| One song for Not Sett in Stone | Before its step J |

## Where the details are

- SFXEDTR: [Engine-Design.md](../../docs/dev/Engine-Design.md) and [ROADMAP.md](../../docs/ROADMAP.md)
- What each version brought: [CHANGELOG.md](../../docs/CHANGELOG.md)
- The plans for enemies and fights and for Not Sett in Stone are newer than the repository. They are in the project's files, and the roadmap does not mention the first one yet.
