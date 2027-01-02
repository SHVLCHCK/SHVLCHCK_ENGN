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
| [Aetherfall 2b](#aetherfall-2b), a card game | Its own repository, `D:\Repositories\SHVLCHCK\Aetherfall2b`, and a branch of this one | Steps 1 to 5 of 13 are done. About 11 hours are left |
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
| 6. The computer opponent | Next | The computer plays a whole match | Opus 5.6 | high | 1 |
| 7. csb's new card pictures and their movement | Waiting | Every card with its picture | Opus 5.6 | high | 1 |
| 8. The card design and the table. **csb looks** | Waiting | Cards that tilt, glow and shine | Opus 5.6 | high | 2 |
| 9. Effects and movements for every faction and keyword. **csb looks** | Waiting | A match with all its effects | Opus 5.6 | high | 2 |
| 10. The card browser and building a deck | Waiting | A deck of one's own | Opus 5.6 | high | 1.5 |
| 11. The title screen and the menus | Waiting | A moving title picture | Opus 5.6 | high | 1 |
| 12. The music and the sounds. **csb listens** | Waiting | Music that follows the match | Opus 5.6 | high | 1 |
| 13. A place in Common Ground, manual, export, trial | Waiting | A download to play | Opus 5.6 | high | 1.5 |

csb chose Opus 5.6 and high effort for every step on 2027-01-01. The original game, which steps 2, 5 and 6 read, is in `D:\Repositories\SHVLCHCK_DEV\Other\Aetherfall-II`. Nothing is changed, built or run there: steps 5 and 6 work on a copy.

### The Soundtrack Editor

The editor for songs, built again with SHVLCHCK in `editors/SNDTRKEDTR`, looking like SFXEDTR. It can do everything that the old one can, and five things more. A project opens in both, and sounds the same. csb decided this on 2026-12-30. Its first step, `Shvlchck.Composing` and the command `compose`, is in the engine since 27.1.0.14. Thirteen steps are left. [Menus](systems/Menus.md#what-is-still-weak) says what `Shvlchck.Panels` still lacks for it.

### Survive This! 3

A game in the style of Vampire Survivors, on the base of one that csb made. It has 7 characters, 15 kinds of enemies in three sizes each, and 3 environments.

**What the engine gains:** elements that react with each other, a director that sends enemies by how the player is doing, experience and choices between three cards, weapons that take upgrades, kinds of enemies in three versions, and figures for a much larger crowd. It is built in stages, and each one ends with something complete. About 55 hours. csb chose Opus 5.6 and high effort for every step on 2027-01-01.

***

## The next step

### Aetherfall 2b, step 6: The computer opponent

Step 5 is done: 30,000 matches agreed with the original after every choice, and the four mistakes that csb chose are corrected. [Its making-of](makingof/R27.01.01.05.md) has the numbers, and what csb still decides. Now the game needs somebody to play against.

**Model:** `claude-opus-5-6` · **Effort:** high · **Why:** csb chose both for every step of this game on 2027-01-01. Other card games will use this opponent too, so its public names and its data file have to last.

```text
Do step 6 of the card game Aetherfall 2b: the computer opponent. It is a part of the engine for any card game with Shvlchck.CardMatches, with its numbers in a data file, and with the numbers of Aetherfall it makes the same choices as the opponent of the original. The plan is agreed, so build and do not plan again.

WHERE
- The engine: work only in D:\Repositories\SHVLCHCK\SHVLCHCK_ENGN\.claude\worktrees\Aetherfall2b, a worktree with the branch aetherfall2b. In SHVLCHCK_ENGN itself, which has the branch development, do only the merge at the end. No name, card or text of Aetherfall goes into the engine.
- The game: D:\Repositories\SHVLCHCK\Aetherfall2b, a repository of its own. Never touch its folder card-art.
- The original game: D:\Repositories\SHVLCHCK_DEV\Other\Aetherfall-II. It is only for reading: change, build and run nothing there. Its opponent is src/CardGame.Core/AI/HeuristicAi.cs, about 400 lines. It also uses Engine/TargetPicker.cs. .github/development/ is off-limits, except ClaudeOnly.
- The comparison of step 5 is in C:\Users\cbanw\AppData\Local\Temp\claude\s\043613292755\scratchpad, if the PC has not cleared it: "original" is the copy of the rules, and "compare" the program. Copy both into your own scratch folder. "dotnet run -- 2000" plays 2,000 matches in both games. Pair.cs plays one match in both and translates every choice, Corrected.cs stops where one of the four corrections takes place, and Record.cs wrote the matches for the game's tests. If it is gone, write it again: R27.01.01.05.md and the next part say how.

WHAT STEP 5 FOUND OUT
- CardMatch takes an IMatchChance that asks the Rng of the original with the same seed. Then both shuffle in the same way. The order of each deck has to be the same, from DeckList.ToIds.
- The id of a card in the original is always its serial number in ours plus 1, also for tokens. A card of a deck has its serial as its number. A token does not, because numbers come back. MatchCard has no serial. The original decides ties by id, so find out where that matters.
- The choice of a target by the match itself (TargetChooser) already agrees with TargetPicker in 1.2 million cases, and so does the worth of each card. It is internal. Do not write it a second time.
- The original allows a few choices that ours does not, and the other way round, only because of the four corrections. Its opponent can choose such a one. Stop the match there.
- Nothing about the rules differs. If a match differs in this step, the opponent is the reason.

READ FIRST
AGENTS.md of both repositories, docs/dev/Plan.md of both (in the game "The rules" and "Mistakes of the original"), .github/agents/SHVLCHCK-Cards.agent.md, docs/dev/systems/Cards.md and Computer-Turn.md, the making-of files R27.01.01.02.md to R27.01.01.05.md, "A match with rules" and "A computer opponent" in docs/man/AI-Guide.md, GardenDuel.cs in tests/Shvlchck.Samples.Tests/Guide, and in src/Shvlchck.CardMatches: MatchView, MatchChoice, MatchCard, MatchPermissions, TargetChooser, CardWorthRules and CardDecksFile with its check.

WHAT THE OPPONENT OF THE ORIGINAL DOES
It has one strength. It never looks ahead, and it gives one choice at a time.
- First hand: keeps it with at least 2 cards that cost 3 or less and are no reactions, and at most 2 that cost 5 or more. It puts a hand back only once.
- Shard: puts one down with fewer than 5 shards, with fewer than 7 when it has 3 cards or more, and later only with 7 cards or when every card is too expensive. It takes the card that is worth the least to keep, by rarity, cost, kind, faction and how soon it can be played.
- Turn: gives points to each card that it can play and each ability that it can use, and takes the best one above 3 points. Then it attacks, then it plays again, and then it ends the turn.
- Attack: everybody, when that could win. Otherwise each card alone: one that nobody can block, or that no blocker would kill for nothing, and that is no bad trade while it has to defend itself.
- Block: first good blocks, then weak cards in the way when it would be left with 4 life or less. Never two blockers on one attacker.
- Reactions: the best one above 3.5 points, with 8 points more when the attack could kill.
It reads the other side's life, table and the number of cards in the hand, and nothing that is hidden.

PART 1: THE OPPONENT IN THE ENGINE
1. It gets a MatchView of its own side and gives a MatchChoice. It reads nothing else, so that it cannot peek. Make this certain, such as with a library of its own that sees only the public names of CardMatches, or with a test that hidden cards change no choice. Decide which, and write down why.
2. Everything that is a number of taste is data, with a schema and a check: when to keep a hand, when to put a shard, the limits for playing and reacting, and what each kind of effect is worth. Leave out what would only make the file long. What is the same in every card game stays code, such as whether a fight kills. The worth of cards is in the rules already. Left out values have usual ones, so that a new card game has an opponent with a few lines.
3. Rarity is data of the game, and the engine does not know it. Find a general way, such as a number for how much a card should be kept.
4. It works with any rules: no shards, no fights, other kinds, other limits. Test it with the small games of the tests, and with cards of every building block. It always finds a choice that is allowed, and every match ends.
5. It is calm code: one class for each of the jobs above, and no list of special cards.

PART 2: THE SAME CHOICES AS THE ORIGINAL
Play matches in both games as in step 5, and ask both opponents at every choice, for both sides. Every choice has to be the same, with its target, attackers and blocks, also their order. At the first difference, find the reason in the code of the original. Play at least 2,000 matches, with every pair of the 11 decks in both orders and decks of random cards. Let the match also follow choices by chance, because the opponent then has to answer strange tables.
If a difference comes from a mistake of the original's opponent, keep it like the original and put it into the report. If copying it would make the engine strange for other games, do it in the better way, count how often it matters, and say so.

PART 3: IN THE GAME
- Its numbers in src/data/cards/card-opponent.json, or a better name.
- Write about 10 matches between two opponents into the game's tests, as in tests/Original/matches.json, so that a change of its choices is noticed without the original. Use RecordedMatch.cs.
- A test plays each ready-made deck against each other one, and every match ends.
- The screen of the match comes in step 8. So there is nothing to see yet.
- Measure how long one choice takes. It should be far below 1 ms, so that step 8 can ask between two pictures.

CSB MAY HAVE DECIDED MEANWHILE
Step 5 found more in the original: Mirror Weaver, played alone, copies itself until the table is full. Thorngrowth Elder, played alone, gives itself the bonus for an ally. Ask the coordinator whether csb has answered. If a card may not choose itself any more, make it a rule of the engine with a test, and let the comparison stop there too. None of the 30 recorded matches has such a case. Without an answer, leave it.

TESTS
- In the engine: tests/Shvlchck.CardMatches.Tests and those of a new library, Shvlchck.Engine.Tests (PublicApiTests), Shvlchck.Samples.Tests, Shvlchck.Cli.Tests. Build them first, and then run them at the same time.
- In the game: its tests and "check". A new schema goes into the folder engine/schemas of the game too. Its build copies it.

DOCUMENTS
docs/dev/systems/Cards.md, "A match with rules" in docs/man/AI-Guide.md with an example that a test runs (GardenDuel can use the new opponent in the place of its own), "What the parts for card games cannot do" there, which still says that there is no finished computer player, docs/man/Engine-Systems.md, docs/man/README.md, docs/KNOWN-ISSUES.md, docs/CHANGELOG.md, the Cards agent, and the table in AGENTS.md when a library is new. In the game: docs/dev/Plan.md and README.md.

WHEN IT IS DONE
- Put the new status and the full prompt of step 7 (csb's new card pictures and their movement) into docs/dev/Plan.md in the worktree, in the place of this one. "The card pictures" in the game's plan says what csb wants. The large pictures stay where they are, and are only read.
- Commit in both repositories. Raise the engine's version by one with its making-of file, and bring it into development, as "Three jobs at the same time" says. Never push.
- If the step is too big, finish parts 1 and 2, and say what is left.

Done when the opponent makes the same choices as that of the original in at least 2,000 matches, or the few differences are explained, when it plays with the small games of the engine's tests, and when a test shows that it does not peek.

Report in a few plain lines: how many choices agreed, what differs and why, how long a choice takes, what csb should decide, and what step 7 has to know.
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
