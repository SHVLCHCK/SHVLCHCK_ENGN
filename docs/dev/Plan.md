❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>The plan</h1>

</div>

This page says what we build next: the steps to come, the prompt of the next one, and the rules for every step. [The engine design](Engine-Design.md) says what the engine has today. Finished steps are not here. [The history of the steps](Engine-Design.md#the-history-of-the-steps) says where they went.

| CONTENTS |
|---|
| [The steps to come](#steps) |
| [The next step](#the-next-step) |
| [Three jobs at the same time](#three-jobs-at-the-same-time) |
| [How the steps work](#how-the-steps-work) |
| [Rules for every step](#rules-for-every-step) |
| [Not in a step yet](#not-in-a-step-yet) |
| [Risks](#risks) |

***

## Steps

The foundation round, steps 126 to 151, ended with version 27.1.1.0. Now three jobs run at the same time, as csb decided on 2027-01-01. Each counts its own steps. The game CarRacing2 comes after them, and [the roadmap](../ROADMAP.md) has everything later.

| Job | Where | State |
|---|---|---|
| [Aetherfall 2b](#aetherfall-2b), a card game | Its own repository, `D:\Repositories\SHVLCHCK\Aetherfall2b`, and a branch of this one | Steps 1 to 12 of 13 are done. About 1.5 hours are left |
| [The Soundtrack Editor](#the-soundtrack-editor) | A branch of this repository | Planned. Its step S1 is done |
| [Survive This! 3](#survive-this-3), a game against crowds | Its own repository, `D:\Repositories\SHVLCHCK\SurviveThis3`, and a branch of this one | Planned. csb still chooses some of its characters and enemies |

Status is one of Waiting, Next, In progress, Done or Proposal. Times are the working time of the AI model, as estimated.

### Aetherfall 2b

A new version of one of csb's own card games, with all 370 cards, the same rules and new card pictures by csb. The card design, title screen, music and effects are new. csb agreed to the plan on 2027-01-01. It takes the place of CardGame2.

**What the engine gains:** how a card game works (turns, costs, places, combat, reactions), abilities made from building blocks that a data file puts together, tokens and copies, card faces with texts and numbers, a grid of cards with filters, and a computer opponent for card games. No card of Aetherfall is in the engine.

| Step | Status | What csb sees at the end | Model | Effort | Hours |
|---|---|---|---|---|---|
| 1. Set up the game's folder | Done | A program of its own name that starts | Opus 5.6 | high | 0.5 |
| 2. Turns, costs, places, tokens, combat and reactions, in the engine | Done | Tests that play a match with plain cards | Opus 5.6 | high | 1.5 |
| 3. Abilities from building blocks, in the engine | Done | A card with a power that is only data | Opus 5.6 | high | 1.5 |
| 4. All cards and decks as data files, and the text of each card | Done | 370 cards that `check` accepts | Opus 5.6 | high | 1 |
| 5. The same matches in the original and the new game, then the mistakes that csb chose to fix | Done | A list of matches that agree | Opus 5.6 | high | 1.5 |
| 6. The computer opponent | Done | The computer plays a whole match | Opus 5.6 | high | 1 |
| 7. csb's new card pictures and their movement | Done | Every card with its picture | Opus 5.6 | high | 1 |
| 8. The card design and the table. **csb looks** | Done | Cards that tilt, glow and shine | Opus 5.6 | high | 2 |
| 9. Effects and movements for every faction and keyword. **csb looks** | Done | A match with all its effects | Opus 5.6 | high | 2 |
| 10. The card browser and building a deck | Done | A deck of one's own | Opus 5.6 | high | 1.5 |
| 11. The title screen and the menus | Done | A moving title picture | Opus 5.6 | high | 1 |
| 12. The music and the sounds. **csb listens** | Done | Music that follows the match | Opus 5.6 | high | 1 |
| 13. The table into the engine, a place in Common Ground, manual, export, trial | Next | A download to play | Opus 5.6 | high | 1.5 |

csb chose Opus 5.6 and high effort for every step on 2027-01-01. The original game, which steps 2, 5, 6 and 7 read, is in `D:\Repositories\SHVLCHCK_DEV\Other\Aetherfall-II`. Nothing is changed, built or run there: steps 5 and 6 work on a copy.

### The Soundtrack Editor

The editor for songs, built again with SHVLCHCK in `editors/SNDTRKEDTR`, looking like SFXEDTR. It can do everything that the old one can, and five things more. A project opens in both, and sounds the same. csb decided this on 2026-12-30. Its first step, `Shvlchck.Composing` and the command `compose`, is in the engine since 27.1.0.14. Thirteen steps are left. [Menus](systems/Menus.md#what-is-still-weak) says what `Shvlchck.Panels` still lacks for it.

### Survive This! 3

A game in the style of Vampire Survivors, on the base of one that csb made. It has 7 characters, 15 kinds of enemies in three sizes each, and 3 environments.

**What the engine gains:** elements that react with each other, a director that sends enemies by how the player is doing, experience and choices between three cards, weapons that take upgrades, kinds of enemies in three versions, and figures for a much larger crowd. It is built in stages, and each one ends with something complete. About 55 hours. csb chose Opus 5.6 and high effort for every step on 2027-01-01.

***

## The next step

### Aetherfall 2b, step 13: The table into the engine, a place in Common Ground, and a download

Step 12 is done: the game has music that follows the match, and everything that one sees can be heard. [Its making-of](makingof/R27.01.01.12.md) has the numbers. This is the last step of the game. What any card game needs for its table moves into the engine, Common Ground shows it, and the game becomes a download.

**Model:** `claude-opus-5-6` · **Effort:** high · **Why:** csb chose both for every step of this game on 2027-01-01. The table gets public names on which other card games will rely.

```text
Do step 13, the last one, of the card game Aetherfall 2b: the table of a match moves into the engine, Common Ground gets a place with a small card match, and the game gets its final manual, an export and a trial. The plan is agreed, so build and do not plan again.

WHERE
- The engine: work only in D:\Repositories\SHVLCHCK\SHVLCHCK_ENGN\.claude\worktrees\Aetherfall2b, a worktree with the branch aetherfall2b. In SHVLCHCK_ENGN itself, which has the branch development, do only the merge at the end. No name, card, text, picture, song or sound of Aetherfall goes into the engine, also not into its tests or into Common Ground.
- The game: D:\Repositories\SHVLCHCK\Aetherfall2b, a repository of its own.
- csb's pictures: the folder card-art of the game. ONLY READ IT. Never change, move, rename or delete a file there, and never commit it. Maybe no other copy exists.
- The original game: D:\Repositories\SHVLCHCK_DEV\Other\Aetherfall-II. It is only for reading: change, build and run nothing there. This step should not need it.
- .github/development/ is off-limits, except ClaudeOnly. Downloads: none.

WHAT IS THERE
- The table is in src/Play of the game, about 3,000 lines. TableControl says what a press or a drag does and why something is refused, SpotPointer and ButtonMap join mouse, keys and gamepad, TableSpot and SpotList name everything that can be pressed, TableMap and TableFile say where everything lies, TablePainter, ButtonPainter and LargeCardPainter draw it, TableWriter with PlayWords has the texts, MatchTable tells the effects where everything is, MatchRun lets a player and the opponent take turns, CardTilt tilts cards, and DeckChoice chooses two decks. PlaySpace leads them all. The page with cards in src/Collection uses SpotPointer, ButtonMap and ButtonPainter too.
- The numbers, places, colors and texts of the table are in src/data/play/play.json with a schema. It names the kinds creature, relic, location and champion, and the factions. An engine part gets kinds and groups from the rules of the game instead.
- The engine has the rest: CardMatches (rules), CardOpponents, CardCollections, CardViews (movement, CardGrid), CardFaces (what a card looks like), CardMatchViews (effects and, since step 12, sounds: MatchSounds reads "sounds" and "plays" from the file of the effects), Dragging and Menus. docs/dev/systems/Cards.md has the decisions and what is still weak.
- Music and sounds of pages are still in the game, on purpose: src/Play/MatchMusic.cs (77 lines) tells GameMusic what the match is like, from the picture and not from the rules, and src/Shared/PageSounds.cs plays the most important sound of a page once in a step. Look whether the table needs them when it moves. MatchMusic is a candidate: its moods (over, last stand, low life, fight, tense, won, lost) fit any card match, and its two limits are data.
- SpotPointer.PointAt is for the player and is heard, LeadTo is for the page and is silent.
- Common Ground has the dashed place "cards/cards-with-powers" in games/Spaces/src/SpaceList.cs. The example GardenShow in tests/Shvlchck.Samples.Tests/Guide plays a small match with effects and sounds, without a player.
- MenuSounds of MenuFlow now covers the page with settings too, so every game with it is heard there.

WHAT TO BUILD
1. The table in the engine, as a library of its own or in parts where they fit, with the smallest public surface that works. A game gives it its rules, faces, effects, sounds and a data file, and gets a match that can be played by mouse, keys and gamepad, with refusals, targets, blocks, reactions, the choice of the first hand, graveyards and the large card. Say in a few words why each part is where it is. What is only Aetherfall's stays in the game.
2. The game uses it. It looks, feels and sounds the same afterward: its saved pictures, its recorded matches and all its tests stay as they are. csb has to notice nothing.
3. The place "Cards with powers" in Common Ground: a small match against the computer with plain blocks and lines, about 12 cards of its own, a few keywords and abilities, effects, and sounds from the engine's own. It uses only the engine, has its README and its tests, and the command "add" can copy it into a game.
4. The manual of the game, read once from start to end and tried line by line, with pictures of the table, the page with decks and the title. Say in it what the music tells.
5. An export for Windows with its icon, name, licenses and manual. Look at its size: the card pictures are 68 MB, the title about 10 and the sounds 4. Start the exported program once without a window or ask csb first when it needs the screen.
6. The trial: play whole matches with each of the 11 decks through the exported data, by mouse, keys and the actions of a gamepad. Somebody who never saw the game must get from the title into a match and to its end with the manual alone.
7. The cartridge, the list of games and the shelf, as the Prototypes agent says for a finished game in a repository of its own.

CSB MAY HAVE DECIDED MEANWHILE
Ask the coordinator what csb said about the cards, the table, the effects, the page with decks, the title, and the music and sounds, and do that first. Nobody had listened to the music and the sounds when this was written. Claude only measured them. Decided on 2027-01-02, so do not ask again: Mirror Weaver never copies itself, the opponent stays better than the original one, and the title stays built around the original's painting. Thorngrowth Elder may still give itself its bonus.

TESTS
- In the engine: those of every library that changes, Shvlchck.Engine.Tests (PublicApiTests), Shvlchck.Samples.Tests, Shvlchck.Cli.Tests and Shvlchck.Spaces.Tests. Build them first, and then run them at the same time.
- In the game: its tests and "check". They take about 5 minutes. Filters such as --filter-class "*MusicTests" take one class.
- New ones: a whole match on the table of the engine by mouse, keys and gamepad, with other kinds of cards than Aetherfall's; the place in Common Ground; the exported game has every file that it needs.
- Measure the table again: a full table took 1.5 ms at 1920 x 1080 and 5.5 ms in 4K, and mixing the sound of a fight 0.5 ms for each picture.

DOCUMENTS
docs/dev/systems/Cards.md, the guide docs/man/AI-Guide.md with an example that a test runs, docs/man/Engine-Systems.md (also its table of what is missing), docs/KNOWN-ISSUES.md, docs/CHANGELOG.md, docs/dev/Inspiration.md when an idea came from another project, the Cards agent, the table in AGENTS.md when a library is new, and the README of Common Ground. In the game: docs/dev/Plan.md, README.md and docs/man/README.md.

WHEN IT IS DONE
- Put the new status into docs/dev/Plan.md in the worktree, and in the place of this prompt what comes next: the three things before every release, and then the release 27.1.2.0 with Aetherfall 2b.
- Commit in both repositories. Raise the engine's version by one with its making-of file, and bring it into development, as "Three jobs at the same time" says. Never push. Before the commit in the game, look at the list of its files: nothing from card-art may be in it.
- If the step is too big, finish the table in the engine and the export, and say what is still missing.

Done when csb can download the game, play it without a word from us, and a new card game needs only data, pictures and a few lines of code for its table.

Report in a few plain lines: where the download is and how to start it, how to see the place in Common Ground, what csb should try first, and what is left before the release.
```

***

## Three jobs at the same time

csb asked on 2027-01-01 to work on several games at once. How it is done is Claude's proposal, and csb can change it.

| Job | Folder of the engine work | Branch |
|---|---|---|
| Aetherfall 2b | `D:\Repositories\SHVLCHCK\SHVLCHCK_ENGN\.claude\worktrees\Aetherfall2b` | `aetherfall2b` |
| The Soundtrack Editor | `D:\Repositories\SHVLCHCK\SHVLCHCK_ENGN-SoundtrackEditor` | `soundtrack-editor` |
| Survive This! 3 | `D:\Repositories\SHVLCHCK\SHVLCHCK_ENGN-SurviveThis3` | `survivethis3` |

Each folder is a [worktree](https://git-scm.com/docs/git-worktree): a second folder of the same repository, with another branch in it. So no job sees the half-finished work of another. The one of Aetherfall 2b is inside the engine's folder, because Claude makes folders on csb's PC only there unless csb asks for another place. Git leaves `.claude/worktrees/` out on this PC, through `.git/info/exclude`. The other two can get theirs there too.

1. **Work only in your own worktree,** and in the folder of your game. Nobody works in `SHVLCHCK_ENGN` itself, which stays on `development`.
2. **Bring in a step when it is done,** not several at once:
   - In the worktree, merge `development` into your branch and solve what clashes. Keep both sides in lists such as `SpaceList.cs`, `Shvlchck.slnx`, the guide and the changelog.
   - Now raise the version by one, and write its making-of file with its line. Before that, no branch has a version of its own, because two would have the same.
   - Leave files out of your commits that have changes in `SHVLCHCK_ENGN` which are not committed, such as `ToTest.md`. Git would refuse to bring them in. Put the text for them into your report.
   - Build, and run the tests of what you changed and of what came in. Commit.
   - In `SHVLCHCK_ENGN`, run `git merge --ff-only <your branch>`. When Git refuses, another job was faster: begin again with the first point.
3. **A change to what two jobs use,** such as `Shvlchck.Music`, `Shvlchck.Graphics` or a public name, is brought in at once and alone, so that the others get it early.
4. **Only one job at a time runs all tests, the walk or a measurement.** They need the whole PC, and some tests fail when it is busy.
5. **csb pushes `development`.** The branches stay on the PC. When a job is finished, its worktree is removed with `git worktree remove`, after csb has said yes.
6. **The release with Aetherfall 2b is 27.1.2.0.** [Before every release](#before-every-release) says what comes before it. The other two jobs go on beside it, but bring nothing into `development` from the code review until the release is published.

***

## How the steps work

When a step is finished, csb says **"Start the next step on a new thread"** in the project chat. The new thread gets the model, the effort and the prompt from this page. Starting a step gives permission for the downloads that its prompt names.

[AGENTS.md](../../AGENTS.md#choose-the-model-and-the-effort) has csb's rules for models and effort. For steps they mean:

- Start from Claude Sonnet 5.6 (`claude-sonnet-5-6`) and low effort. Use Claude Opus 5.6 (`claude-opus-5-6`), medium and high wherever there is a reason. Saving effort is never worth doing a step again.
- Ask csb before Claude Fable 5.2 (`claude-fable-5-2`), which is an option when a step fails twice on Opus, and before an effort above high.
- Each step says why it has its model and its effort.

### Before every release

From 27.1.2.0 on, the release with Aetherfall 2b, each release has these three, in this order (csb, 2027-01-01):

1. **ChatGPT's code review** of everything since the last release. Claude checks each find, and corrects what is true.
2. **Claude's refactoring** of one chunk, as [the Refactoring agent](../../.github/agents/SHVLCHCK-Refactoring.agent.md) says.
3. **ChatGPT's documentation round**, with the status documents and the API reference. Claude checks it against the code.

Then comes [the release](DEVELOPMENT.md#publish-a-release).

***

## Rules for every step

1. Read `AGENTS.md`, this plan, [the pages](Engine-Design.md#the-systems) of the systems that you touch, and the specialist files that `AGENTS.md` lists for the task. `.github/development/` is off-limits.
2. Do only the step you were given. If it turns out to be too big, finish a part that runs, then say what is left.
3. Stage the files you changed, by name, and only those. Never push. csb allows one commit after each step (2026-12-27), once the tests that [Which tests to run](../../AGENTS.md#which-tests-to-run) asks for pass. Another thread may be working in the same folder, so leave its changes alone. While three jobs run at once, [each has a folder of its own](#three-jobs-at-the-same-time).
4. Study the projects in [the reference catalog](Reference-Catalog.md) for ideas, but write our own code. Record each idea in [the inspirations](Inspiration.md).
5. Check your work: follow the "Code rules" in `AGENTS.md`, build without warnings, run the tests, then run the program. Test without a window where possible. csb uses the PC during tests, so tell them first when a check needs the screen, mouse or keyboard. If something could not be checked, say so. A sound, or how a game feels, needs csb.
6. Read the current file in `docs/dev/makingof/` again just before adding your work to it.
7. **Bring the documents up to date:**
   - **The page of the system** gets what the step changed: new public names, decisions that hold, and what is still weak. Take out what is no longer true, so that the page stays short.
   - **This plan** gets the new status, and the full prompt of the next step in the place of the old one. What a later step has to know goes into its prompt or its row. If a later step has to change, change it here and put the new text into your report, because the project's memory has a copy.
   - **The making-of file** gets the whole story: what was tried, measured and thrown away.
   - **Other pages** that say something else now: `README.md`, `docs/man/README.md`, `docs/ROADMAP.md`, `docs/KNOWN-ISSUES.md`.
   - When the engine gains something, see whether an example on [the page about AI agents](../man/New-Game-Prompt.md#example-a-mini-golf-game) can use it.
8. Test thoroughly whatever concerns the engine or several games. A single game gets tests for its rules, such as that nobody knows what is hidden, that every game ends and that the same number gives the same game, and one quick look at whether it can be played. Do not balance it with large simulations (csb, 2026-12-27). That is for a game that is meant for the public, and csb says when that is so.
9. Finish with a short report in plain words: what works now, the exact command to see it, what csb should look at, and anything that csb must decide.

***

## Not in a step yet

| Work | When |
|---|---|
| Move to SDL 3.6 | On its own and not within another step, so that a new problem has only one possible cause. Wait for the first bug-fix release of 3.6. The reason to move is that 3.4 probably stops getting fixes then. Afterward try a real gamepad, because 3.6 can read them through Microsoft GameInput. Try the setting `SDL_JOYSTICK_ASYNC` too: with a search for gamepads on a thread of its own, the engine could stop [leaving out DirectInput](systems/Engine-Base.md). The move needs both checksums, the tests of the structure layouts, and an export on Windows and on a real Mac |
| Graphics quality: low, medium and high | Without a date. Water, grass and weather were never tried on a weak graphics card |
| More for the settings page: window size, choice of screen, a limit for pictures per second, colors for color-blind players, stick sensitivity, languages | Later, without a date |
| An arrow or a mark above the next goal | With the next game that needs one. Two of the three games of [the trial](systems/New-Games.md#the-trial) drew it themselves |
| An engine sound for cars | With CarRacing2. [The roadmap](../ROADMAP.md#to-revisit) has an idea for it |
| The map of Common Ground in two levels | When the map gets too full, because it is made for the 44 places of today. First it shows only Common Ground and its spaces, without subspaces. A click on a space lets it glide to the middle, and its subspaces open around it. Escape goes back out. csb likes the idea (2026-12-31) |
| The five places of Common Ground that are still dashed | Each comes with a game that needs it: climbing and swimming, turns without a map, shops, turning obstacles, and cards with powers, which Aetherfall 2b brings |
| ActionRoguelite moves to the archive | When the next game is finished. [The Prototypes agent](../../.github/agents/SHVLCHCK-Prototypes.agent.md#when-a-finished-game-leaves) says how |
| Effects that need a new part of the engine, such as cloth, ropes and breaking waves | [Adding effects](Adding-Effects.md#later-and-not-for-us) has the list |

***

## Risks

What could go wrong in the long run, whatever we build.

| Risk | What we do about it |
|---|---|
| Nobody has started an exported game on a real Mac | csb builds and tries them, with low priority. If SDL3 inside the program causes trouble, the `.app` can carry it as a separate library |
| Mac problems go unnoticed, because all work happens on Windows | Run `dotnet test` and the export on a real Mac from time to time. [Look at it again](../ROADMAP.md#to-revisit) |
| The Metal shaders have never drawn anything, and tests that draw are skipped on GitHub's Mac | Save pictures on a real Mac and look at them, above all with light and shadows |
| "General purpose" grows without end | Nothing enters the engine unless a game needs it |
| Graphics cards draw slightly differently, so saved pictures may not match on another one | The comparison allows small differences. It was only tried on an NVIDIA card |
| The file of the Soundtrack Editor or the voice editor changes | The reader names the format number that it knows, and says so when a file is newer |
| SDL_shadercross has no published release | The `shaders` command pins exact commits and checks them, and the converted shaders are in the repository |
| Windows and macOS warn players about unsigned programs | Accepted for now, and mentioned in the notes that ship with a game |
| `.gitignore` skips `x64/`, `artifacts/`, `Release/`, `*.obj`, `*.cache` and `*.meta` | Avoid these names for files that we want to keep |

***

❰ [Back to repository main page](../../README.md)
