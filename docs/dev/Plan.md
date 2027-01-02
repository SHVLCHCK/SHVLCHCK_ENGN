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
| [Aetherfall 2b](#aetherfall-2b), a card game | Its own repository, `D:\Repositories\SHVLCHCK\Aetherfall2b`, and a branch of this one | Step 1 of 13 is done. About 16 hours are left |
| [The Soundtrack Editor](#the-soundtrack-editor) | A branch of this repository | Planned. Its step S1 is done |
| [Survive This! 3](#survive-this-3), a game against crowds | Its own repository, `D:\Repositories\SHVLCHCK\SurviveThis3`, and a branch of this one | Planned. csb still chooses some of its characters and enemies |

Status is one of Waiting, Next, In progress, Done or Proposal. Times are the working time of the AI model, as estimated.

### Aetherfall 2b

A new version of one of csb's own card games, with all 370 cards, the same rules and new card pictures by csb. The card design, title screen, music and effects are new. csb agreed to the plan on 2027-01-01. It takes the place of CardGame2.

**What the engine gains:** how a card game works (turns, costs, places, combat, reactions), abilities made from building blocks that a data file puts together, tokens and copies, card faces with texts and numbers, a grid of cards with filters, and a computer opponent for card games. No card of Aetherfall is in the engine.

| Step | Status | What csb sees at the end | Model | Effort | Hours |
|---|---|---|---|---|---|
| 1. Set up the game's folder | Done | A program of its own name that starts | Opus 5.6 | high | 0.5 |
| 2. Turns, costs, places, tokens, combat and reactions, in the engine | Next | Tests that play a match with plain cards | Opus 5.6 | high | 1.5 |
| 3. Abilities from building blocks, in the engine | Waiting | A card with a power that is only data | Opus 5.6 | high | 1.5 |
| 4. All cards and decks as data files | Waiting | 370 cards that `check` accepts | Opus 5.6 | high | 0.5 |
| 5. The same matches in the original and the new game, then the mistakes that csb chose to fix | Waiting | A list of matches that agree | Opus 5.6 | high | 1.5 |
| 6. The computer opponent | Waiting | The computer plays a whole match | Opus 5.6 | high | 1 |
| 7. csb's new card pictures and their movement | Waiting | Every card with its picture | Opus 5.6 | high | 1 |
| 8. The card design and the table. **csb looks** | Waiting | Cards that tilt, glow and shine | Opus 5.6 | high | 2 |
| 9. Effects and movements for every faction and keyword. **csb looks** | Waiting | A match with all its effects | Opus 5.6 | high | 2 |
| 10. The card browser and building a deck | Waiting | A deck of one's own | Opus 5.6 | high | 1.5 |
| 11. The title screen and the menus | Waiting | A moving title picture | Opus 5.6 | high | 1 |
| 12. The music and the sounds. **csb listens** | Waiting | Music that follows the match | Opus 5.6 | high | 1 |
| 13. A place in Common Ground, manual, export, trial | Waiting | A download to play | Opus 5.6 | high | 1.5 |

csb chose Opus 5.6 and high effort for every step on 2027-01-01. The original game, which steps 2 and 5 read, is in `D:\Repositories\SHVLCHCK_DEV\Other\Aetherfall-II`. Nothing is changed, built or run there: step 5 works on a copy.

### The Soundtrack Editor

The editor for songs, built again with SHVLCHCK in `editors/SNDTRKEDTR`, looking like SFXEDTR. It can do everything that the old one can, and five things more. A project opens in both, and sounds the same. csb decided this on 2026-12-30. Its first step, `Shvlchck.Composing` and the command `compose`, is in the engine since 27.1.0.14. Thirteen steps are left. [Menus](systems/Menus.md#what-is-still-weak) says what `Shvlchck.Panels` still lacks for it.

### Survive This! 3

A game in the style of Vampire Survivors, on the base of one that csb made. It has 7 characters, 15 kinds of enemies in three sizes each, and 3 environments.

**What the engine gains:** elements that react with each other, a director that sends enemies by how the player is doing, experience and choices between three cards, weapons that take upgrades, kinds of enemies in three versions, and figures for a much larger crowd. It is built in stages, and each one ends with something complete. About 55 hours. csb chose Opus 5.6 and high effort for every step on 2027-01-01.

***

## The next step

### Aetherfall 2b, step 2: Turns, costs, places, tokens, combat and reactions, in the engine

Step 1 is done: the game starts from its own folder, and all 384 pictures of csb fit a card or token by name. 27.1.1.0 is published, so step 2 can start at once.

**Model:** `claude-opus-5-6` · **Effort:** high · **Why:** csb chose both for every step of this game on 2027-01-01. Every card rests on this step, other games will use its public names, and a wrong order of events is hard to find later.

```text
Do step 2 of the card game Aetherfall 2b: build the rules that card games share into the SHVLCHCK engine, with turns, costs, places, tokens, combat and reactions. The plan is agreed, so build and do not plan again. It is for any card game and not only for this one, so no name, card or picture of Aetherfall goes into the engine.

WHERE
- The engine: work only in D:\Repositories\SHVLCHCK\SHVLCHCK_ENGN\.claude\worktrees\Aetherfall2b, a worktree with the branch aetherfall2b. Change nothing in SHVLCHCK_ENGN itself, which has the branch development.
- The game: D:\Repositories\SHVLCHCK\Aetherfall2b, a repository of its own. Its engine-folder.txt names the worktree. This step probably changes only its plan. Never touch its folder card-art.
- The original game: D:\Repositories\SHVLCHCK_DEV\Other\Aetherfall-II. It is only for reading: change, build and run nothing there. Its rules are in src/CardGame.Core/Engine (Game*.cs, Card.cs, Actions.cs, EffectRegistry.cs) and its tests in src/CardGame.Tests/RulesTests.cs. It belongs to csb, but write our own design and code all the same. .github/development/ is off-limits, except ClaudeOnly.

READ FIRST
AGENTS.md, docs/dev/Plan.md ("Aetherfall 2b", "Three jobs at the same time", "Rules for every step"), .github/agents/SHVLCHCK-Cards.agent.md, SHVLCHCK-Development.agent.md and SHVLCHCK-GameData.agent.md, docs/dev/systems/Cards.md and Computer-Turn.md, src/Shvlchck.Cards, and docs/dev/Plan.md of the game.

WHAT THE ENGINE HAS
- Shvlchck.Cards: CardDeck (the cards from a file, never changes, at most 1000), CardTable (each card is in exactly one place, and only moves; Move, Draw, Shuffle, Gather, SetSight, CopyFrom, FillWithGuess), CardPlace (name, sight, owner) and CardView (what one side sees; a hidden card is null). No turns, costs or powers.
- Shvlchck.CardViews: where cards lie, and how they move and turn over. It needs no change in this step, but must still work with tokens.
- Shvlchck.TurnPlanning: a computer player for games with turns. It copies situations often, so the state of a match has to be copied without garbage.
- Shvlchck.Core: RandomNumbers, GameData, DataFormat with its schemas.

WHAT TO BUILD
Put the rules into a new library on top of Shvlchck.Cards, such as Shvlchck.CardRules, so that games with plain cards do not carry it. It draws nothing and plays nothing.

1. The kinds of cards, as data: whether a kind stays on the table or is used up, whether it fights, how many of it one side can have, and what happens when one more comes (refused, or the oldest one leaves). Aetherfall has creatures (7), champions (1, a new one sacrifices the old one, and each counts as a creature too), relics (4, the oldest one leaves), locations (1, the old one leaves), spells and reactions.
2. Turns: who begins, the opening hand, putting it back once, drawing, a limit for the hand, the end by life, by an empty deck or by the number of turns, and a draw.
3. Costs, as one kind of resource that a game can take or leave: cards put down as shards, once per turn.
4. Combat: attackers, a pause in which the defender can play reactions, blockers, and two rounds of damage.
5. Keywords that change combat or damage. Each one is a behavior of the engine with a plain name, and a game gives it its own name in data. The 13 are below.
6. Tokens and copies made during a match, which leave the game when they leave the table.
7. What a side can do now, and why a card cannot be played, as a reason that a game can turn into words.
8. A list of what happened, in its order, such as "this card dealt 3 damage to that one". The picture, the sounds and the text log need it later. What one side gets must not name a card that is hidden from it.
9. A list of all choices of a match, which plays it again.

Triggers, effects, targets, conditions and auras are step 3. Leave a clear place where they come in: a queue, first in and first out, that is worked through after each choice, with the checks of point "After each choice" below before each entry. The computer opponent is step 6.

WHAT EACH GAME CHOOSES, in its data and never in the code of the engine
Life at the start (20), size of a deck (40), copies of one card (3), opening hand (5), hand after putting it back (4), how often it can be put back (1), limit of the hand (10), whether the first player draws in turn 1 (no), what an empty deck does (the player loses), the most turns (120, then the higher life wins, and the same life is a draw), the limits for each kind of card, shards per turn (1), most shards (10), how many shards of the card's own group it needs (a third of the cost, rounded up, and none for cards of no group), whether damage heals at the end of a turn (yes), and which kinds fight.

THE RULES OF THE ORIGINAL, EXACTLY
Step 5 plays the same matches in both games, so the order counts.
- Start: both decks are shuffled, then chance says who begins, then both draw 5. The first player decides first about putting the hand back. That puts the hand into the deck, shuffles it and draws 4.
- Begin of a turn: everything of the active player gets ready, except what is frozen, which only stops being frozen. All shards get ready, but as many as Overload says stay spent. Then the player draws 1, but not in turn 1.
- A card drawn with 10 cards in hand goes to the graveyard. Drawing from an empty deck loses at once.
- Shards: once per turn, in the main phase, a card from the hand. Everybody sees its faction, and the original never shows the opponent which card it is. A card of cost N needs N ready shards, and enough shards of its faction among all shards, spent ones too. A changed cost is at least 1, unless the card itself costs 0. Shards that count for one turn only are spent first.
- A creature can attack when it is ready and not frozen, has more than 0 attack, and did not come this turn, unless it is Swift. One attack per turn, with any number of creatures. Attackers are exhausted.
- After the attack, the defender can play reactions as long as one can be paid for, and is asked only then. Then blockers, also only when one is possible. Each creature blocks once. Any number can block one attacker, and the order in which they were chosen counts. Exhausted creatures cannot block.
- Damage comes in two rounds: first Quick and Fury, then all without Quick, and Fury again. All damage of a round is worked out before any of it is dealt. An attacker gives each blocker, in order, what it needs to die (1 more when that one is Plated, and only 1 when the attacker has Venom), and the last one the rest. With Pierce, the rest goes to the defender. An attacker whose blockers are all gone deals nothing, except with Pierce.
- After each choice, and before each entry of the queue: creatures with no health left, with as much damage as health, or hurt by Venom are destroyed, first those of the active player, again and again until nothing changes. A creature with 0 or less health is sacrificed, so Regrow does not save it. Then the life of both players is checked. Both at 0 is a draw.
- End of a turn: damage, and everything that lasts for one turn, goes away on both sides.
- Destroyed cards go to the graveyard of their owner, also when somebody else controlled them, and forget everything that happened to them. Tokens and copies leave the game.
- The keywords: Swift (attacks at once). Soar (blocked only by Soar or Skyguard). Skyguard (can block Soar). Pierce (the rest hits the player). Lifebond (damage dealt heals its player). Veil (the other side cannot choose it as a target). Venom (any damage destroys). Regrow (once per turn, it survives with full health and is exhausted). Plated (1 less damage each time). Quick (first round). Fury (both rounds). Shade (cannot be blocked). Barrier (the first damage each turn does nothing, and is counted after Plated).
- Healing has no maximum.
Where this text and the code of the original differ, the code is right. Write down what you found.

Build the mistakes of the original too, which the plan of the game lists, each in one place with a name: for this step that is the damage a Venom attacker gives to Plated blockers, and the full board that refuses a champion. Step 5 corrects them, after both games agree.

DECISIONS THAT YOU HAVE TO MAKE, AND WHAT SPEAKS FOR WHAT
- Tokens: CardDeck never changes, and the rule of the Cards agent is that nothing adds or removes a card. I suggest that the table keeps free cards in a place outside the game: a token takes one and gets its kind, and it goes back there later. So a card still is in exactly one place, and nothing makes garbage. Whatever you choose, CopyFrom, FillWithGuess, CardView and the same seed have to stay right, and tables without tokens must work as before.
- Chance: the original has other random numbers than the engine. Step 5 has to give both the same shuffles and choices. So all chance of a match has to go through one place that a test can replace, and a match has to be able to begin with decks in a given order and a given first player.
- Shards: the other side sees the group of a card but not which one it is. CardView has no such thing today. Nothing else about the card may get out.

TESTS
- Plain cards of the tests' own, and a whole match with them: from the opening hand to a win by life, by an empty deck and by the number of turns.
- Each rule above, and each keyword alone and in the pairs that meet, such as Venom and Plated, Quick and Fury, Pierce and two blockers, Regrow and Venom, Barrier and Plated. RulesTests.cs shows which cases the original tests.
- Thousands of random choices in many matches: each card is in exactly one place, no limit is broken, everything that is offered is accepted, and every match ends.
- The same seed and the same choices give the same match. A match that is played again from its list ends the same way.
- Nothing that one side gets names a hidden card: hand, deck, shards, events and the texts of errors.
- A second, very different small game from data alone, such as one without shards and without combat, to show that the choices are real.
- A copy of a match is right and makes no garbage.
- Run tests/Shvlchck.Cards.Tests, Shvlchck.CardViews.Tests, Shvlchck.Engine.Tests (PublicApiTests), Shvlchck.Samples.Tests, Shvlchck.Spaces.Tests and your new ones. Then build the game, run its tests and "check".

A NEW LIBRARY ALSO NEEDS
Lines in Shvlchck.slnx, docs/man/Engine-Systems.md (a test fails without it), docs/man/AI-Guide.md with an example that a test runs, docs/dev/systems/Cards.md, docs/dev/DEVELOPMENT.md ("Change the parts for card games"), the Cards agent, PublicApiTests, and a schema for each new kind of data file. A game outside the engine must get it too, so build the game with it. The place in Common Ground comes in step 13.

WHEN IT IS DONE
- Put the new status and the full prompt of step 3 (abilities from building blocks) into docs/dev/Plan.md in the worktree, in the place of this one.
- Commit, raise the version by one with its making-of file, and bring the branch into development, as "Three jobs at the same time" says. Commit in the repository of the game too when it changed. Never push.
- If the step is too big, finish a part that runs, and say what is left.

Done when tests play a whole match with plain cards, and the game still builds and starts.

Report in a few plain lines: what works, what differs from the text above, what you decided about tokens, chance and shards, and what step 3 has to know.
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
