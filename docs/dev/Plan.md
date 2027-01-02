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
| [Aetherfall 2b](#aetherfall-2b), a card game | Its own repository, `D:\Repositories\SHVLCHCK\Aetherfall2b`, and a branch of this one | Steps 1 and 2 of 13 are done. About 14.5 hours are left |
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
| 3. Abilities from building blocks, in the engine | Next | A card with a power that is only data | Opus 5.6 | high | 1.5 |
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

### Aetherfall 2b, step 3: Abilities from building blocks, in the engine

Step 2 is done: `Shvlchck.CardMatches` plays whole matches with cards that have only numbers and keywords. [Its making-of](makingof/R27.01.01.02.md) says what was decided, and [the page about cards](systems/Cards.md) how it is built.

**Model:** `claude-opus-5-6` · **Effort:** high · **Why:** csb chose both for every step of this game on 2027-01-01. 274 cards rest on the format of the abilities, other games will use it, and a wrong order of events is hard to find later.

```text
Do step 3 of the card game Aetherfall 2b: give the cards of the SHVLCHCK engine abilities that a data file puts together from building blocks. The plan is agreed, so build and do not plan again. It is for any card game and not only for this one, so no name, card or picture of Aetherfall goes into the engine.

WHERE
- The engine: work only in D:\Repositories\SHVLCHCK\SHVLCHCK_ENGN\.claude\worktrees\Aetherfall2b, a worktree with the branch aetherfall2b. Change nothing in SHVLCHCK_ENGN itself, which has the branch development.
- The game: D:\Repositories\SHVLCHCK\Aetherfall2b, a repository of its own. This step probably changes nothing there. Never touch its folder card-art.
- The original game: D:\Repositories\SHVLCHCK_DEV\Other\Aetherfall-II. It is only for reading: change, build and run nothing there. Abilities are in src/CardGame.Core: Model/AbilityParser.cs, Model/CardDef.cs, Model/Enums.cs, Model/RulesText.cs, Engine/Game.Triggers.cs, Engine/EffectRegistry.cs, Engine/TargetPicker.cs, Engine/Game.Stats.cs, Engine/Game.Play.cs, Engine/Game.Primitives.cs, and the cards in Data/*.json. Its tests are in src/CardGame.Tests/RulesTests.cs. It belongs to csb, but write our own design and code all the same. .github/development/ is off-limits, except ClaudeOnly.

READ FIRST
AGENTS.md, docs/dev/Plan.md ("Aetherfall 2b", "Three jobs at the same time", "Rules for every step"), .github/agents/SHVLCHCK-Cards.agent.md, SHVLCHCK-Development.agent.md and SHVLCHCK-GameData.agent.md, docs/dev/systems/Cards.md, docs/dev/makingof/R27.01.01.02.md, docs/man/AI-Guide.md ("A match with rules"), all of src/Shvlchck.CardMatches, and docs/dev/Plan.md of the game.

WHAT STEP 2 LEFT FOR YOU
- IMatchPowers (WaitingPowers.cs) is the one place at which powers come in. Notice says that something happened, and may only put powers into the queue. Resolve does one. MatchTable.Settle works the queue through, first in and first out, and removes the dead before each entry. It is internal. CardMatch has internal constructors that take an IMatchPowers. tests/Shvlchck.CardMatches.Tests/WildPowers.cs shows powers written in code.
- MatchTable has the changes that a power needs: Draw, Shuffle, Enter, MakeToken, MakeCopy, TakeOver, DealDamage, DamagePlayer, HealPlayer, HealCard, Freeze, LeaveFight, Destroy (also as a sacrifice) and ReturnToHand. Every change goes through it, writes its event there, and all chance goes through MatchTable.Choose.
- Still missing there: exhausting without freezing, discarding by chance, putting cards of a deck away, looking for a card in the deck, bringing a card back from the graveyard to the table or the hand, a shard from the deck, and lasting or one-turn changes of numbers and keywords. Extra shards for one turn exist only as a field of SideState. New events need the right CardSight, so that nobody reads what is hidden from them: a card that was looked for goes into the hand unseen by the other side.
- MatchMoment has to grow. Used becomes two: first "this side cast a spell", then "this card was played". Reactions have only the second. Entered becomes "this card was played", also for tokens, copies and cards from the graveyard, and then "an ally enters", only for cards that fight. Leaves becomes "this card dies", then "an ally dies" and "an enemy dies", and the last two only for cards that fight.
- MatchChoice needs a target (a card or a player), and a new kind for using an ability, with the number of the ability. Check, ListChoices, MatchView.Check, the saved list and MatchRefusal follow, and a card needs a mark for "used this turn".
- Auras and changed costs belong into MatchState.GetAttack, GetHealth, GetKeywords and GetCost. All rules ask only those.
- CardKeyword.CannotBeChosen has no effect until there are targets.
- A token that is gone keeps what was printed on it and its home only until its number is used again. A power that waits needs its own copy of both. WaitingPower has CardSerial to compare.

WHAT TO BUILD
1. Abilities in the card file, with a schema. Use fields that the schema can check, and not a little language inside a string: when it happens, a condition, what it costs, and a list of effects, each with its target and its numbers. Step 4 turns the 289 lines of the original into this format with a program, so it has to be able to say all of them. Mistakes such as an unknown token, an effect without a target, an aura on a spell, or a free ability that can be used without end are reported with line and column.
2. Three kinds of abilities: those that begin at a moment, those that a player uses (for shards, by exhausting the card, once per turn), and those that always hold (auras, keywords for others, changed costs).
3. 13 moments: played, dies, begin of turn, end of turn, attacks, damaged, blocks, hits the player, an ally enters, an ally dies, an enemy dies, a spell was cast, a shard was put down.
4. 28 effects. In the cards of the original, with how often: damage 64, tokens 45, draw 36, heal 33, more for one turn 19, more for good 18, auras 14, destroy 13, back to the hand 10, freeze 9, shard from the deck 9, back from the graveyard to the table 8, damage that heals 7, back from the graveyard to the hand 6, discard 6, out of the fight 6, look for a card 5, extra shards 5, keyword for one turn 4, keyword by an aura 4, sacrifice 3, cards of a deck away 3, copy 3, changed cost 3, fight 2, take over 2, exhaust 2, keyword for good 1.
5. Targets. Without a choice: itself, its player, the other player, the card that set it off, all allies, all other allies, all enemies, everybody else, everybody, an enemy by chance, another ally by chance. Chosen: anybody, an enemy or the other player, an enemy, an ally, any card that fights, an enemy's relic (as data: a kind of card), an attacker.
6. Conditions. The cards use only "at least or at most so many allies", "at most so many cards in hand" and "on my turn". The original also knows enemies, shards, life, graveyard, allies of a group and "damaged", and amounts that count something, such as "1 for each ally". No card uses those. Build them only where it costs next to nothing.
7. The choice of a target by the rules, for every ability that a player does not play or use. See below.
8. The text of an ability, written by the program from its blocks, so that text and behavior cannot disagree. Which words it uses is data of the game. RulesText.cs shows what the original writes. If this gets too big, leave it for step 4 and say so.

THE RULES OF THE ORIGINAL, EXACTLY
Step 5 plays the same matches in both games, so the order counts.
- Order in the queue: the card's own abilities in the order of its file. For "an ally enters", "an ally dies" and "an enemy dies", first the cards of the active player, then the others, each side with creatures, then relics, then the location. For begin and end of a turn, for shards and for spells, only the cards of that player. A card that dies together with another one still sees or does not see it by who was removed first.
- The side of a power is the one at the moment when it was put into the queue.
- When its turn comes: a power whose card is not on the table any more does nothing, except for "played" and "dies". The condition is checked only now, and not when it began. So is the target.
- A card that is played with a chosen target: with legal targets, one must be named. Without any, the card can still be played. When its target is not legal any more, only the effects without a chosen target happen. A reaction that needs an attacker cannot be played without one. An ability that is used needs a legal target.
- One choice counts for all effects of an ability.
- The cost of a used ability is not changed by other cards, and needs no shards of a group. A card that has to be exhausted for it must not have come this turn, unless it is Swift.
- Auras: counted anew each time somebody asks. They hold only for cards that fight and are on the table. Attack is never below 0. A cost is never below 1, unless the card itself costs 0. An aura keyword and a given one count like a printed one.
- Extra shards are spent first, and go away at the end of the turn. Cards that add a shard from the deck do not begin "a shard was put down", take the top card, and stop at the most shards.
- Looking for a card: of all that fit, chance takes one, then the deck is shuffled, also when nothing fits. With a full hand it goes to the graveyard. Count how often chance is asked, because step 5 answers in its place.
- Back from the graveyard: the most expensive creature or champion up to a cost, and with the same cost the one with the lower number. Nothing happens with a full row or a full hand.
- Discarding: chance takes one card after the other.
- Cards that a deck loses never end the match. Only drawing from an empty deck does.
- Fighting: both attacks are read first, then the own card hits, then the other one.
- Damage that heals: as much as was really dealt.
- More than 5000 powers after one choice are cut off. Ours needs such an end too, and says so.
- The choice by the rules is in TargetPicker.cs: a value for each creature from its numbers, keywords and number of abilities, then points for each effect, and the lowest number wins when two are the same. Players have numbers too. Step 6 uses the same for the computer opponent. Put it into a class of its own with a plain name. Decide whether its numbers are data of the game, and say why.
Where this text and the code of the original differ, the code is right. Write down what you found.

KEEP THE MISTAKES until step 5 has compared both games: the three in KeptMistakes, and that copying your own champion sacrifices the original. Step 5 corrects them.

DECISIONS THAT YOU HAVE TO MAKE, AND WHAT SPEAKS FOR WHAT
- Where it goes: into Shvlchck.CardMatches, or into a library of its own on top. A game with plain fighting cards carries little, so I suggest the same library, as long as its classes stay small. IMatchPowers can stay internal: a game describes abilities with data, and a new block goes into the engine.
- No garbage: the computer opponent plays thousands of copies. Abilities are read once into arrays, and a target is a number and not an object.
- What the other side may see: an ability of a card on the table is open. What an ability did in a hand or a deck is not.

TESTS
- Each moment, each effect, each target and each condition at least once, with cards of the tests' own, and the cases of RulesTests.cs about abilities.
- The order of the queue: two cards that die together, an ability that begins another one, an aura that goes away and lets others die, a card that changes sides while its power waits, and a token whose number is used again while its power waits.
- Random matches with abilities, as in RandomMatches.cs: every card is in exactly one place, no limit is broken, all that is offered is accepted, every match ends, and the saved list plays it again.
- Nothing that one side gets names a hidden card, also not through the new events, targets and refusals.
- A copy makes no garbage, also with auras and powers that wait.
- Each mistake in a card file has a message that says where it is and what to do.
- Every form of line that the original's card files have can be said in the new format. Write the forms into a test with names of your own.
- Run tests/Shvlchck.CardMatches.Tests, Shvlchck.Cards.Tests, Shvlchck.CardViews.Tests, Shvlchck.Engine.Tests (PublicApiTests), Shvlchck.Samples.Tests, Shvlchck.Spaces.Tests and Shvlchck.Cli.Tests. Then build the game, run its tests and "check".
- Git writes Windows line endings into a fresh folder. When tests that compare files fail there, look at that first.

DOCUMENTS
docs/man/AI-Guide.md (an example with an ability, which a test runs, and the limits), docs/man/Engine-Systems.md (the row of cards with powers), docs/man/README.md, docs/dev/systems/Cards.md, docs/KNOWN-ISSUES.md, docs/CHANGELOG.md, the Cards agent, PublicApiTests and the schemas. The place in Common Ground comes in step 13.

WHEN IT IS DONE
- Put the new status and the full prompt of step 4 (all cards and decks as data files) into docs/dev/Plan.md in the worktree, in the place of this one.
- Commit, and raise the version by one with its making-of file, as "Three jobs at the same time" says. Commit in the repository of the game too when it changed. Never push.
- If the step is too big, finish a part that runs, and say what is left.

Done when a card with a power that is only data works in a whole match, and the game still builds and starts.

Report in a few plain lines: what works, what differs from the text above, what the format of an ability looks like, and what step 4 has to know.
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
