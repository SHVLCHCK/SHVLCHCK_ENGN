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
| [Aetherfall 2b](#aetherfall-2b), a card game | Its own repository, `D:\Repositories\SHVLCHCK\Aetherfall2b`, and a branch of this one | Steps 1 to 3 of 13 are done. About 13.5 hours are left |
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
| 4. All cards and decks as data files, and the text of each card | Next | 370 cards that `check` accepts | Opus 5.6 | high | 1 |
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

### Aetherfall 2b, step 4: All cards and decks as data files

Step 3 is done: cards in `Shvlchck.CardMatches` have abilities that are only data. [Its making-of](makingof/R27.01.01.03.md) says what was decided, and [the page about cards](systems/Cards.md) how it is built. All 274 cards with abilities were turned into the new format once, and loaded without a mistake. So no new block should be needed.

**Model:** `claude-opus-5-6` · **Effort:** high · **Why:** csb chose both for every step of this game on 2027-01-01. The names of the cards are in saved decks later, and every step after this one uses these files.

```text
Do step 4 of the card game Aetherfall 2b: bring all 370 cards, the 14 tokens, the rules and the 11 ready-made decks into the new game as data files, and let the engine write the text of each card from its abilities. The plan is agreed, so build and do not plan again.

WHERE
- The engine: work only in D:\Repositories\SHVLCHCK\SHVLCHCK_ENGN\.claude\worktrees\Aetherfall2b, a worktree with the branch aetherfall2b. In SHVLCHCK_ENGN itself, which has the branch development, do only the merge at the end. No name, card or text of Aetherfall goes into the engine.
- The game: D:\Repositories\SHVLCHCK\Aetherfall2b, a repository of its own. Most of this step is there. Never touch its folder card-art.
- The original game: D:\Repositories\SHVLCHCK_DEV\Other\Aetherfall-II. It is only for reading: change, build and run nothing there. The cards are in src/CardGame.Core/Data: seven files *.cards.json, tokens.json and decks.json. Its code is in src/CardGame.Core/Model: CardDatabase.cs, CardDef.cs, AbilityParser.cs, RulesText.cs, DeckList.cs. .github/development/ is off-limits, except ClaudeOnly.

READ FIRST
AGENTS.md of both repositories, docs/dev/Plan.md of both, .github/agents/SHVLCHCK-Cards.agent.md and SHVLCHCK-GameData.agent.md, docs/dev/systems/Cards.md, docs/dev/makingof/R27.01.01.03.md, docs/man/AI-Guide.md ("A match with rules"), and in src/Shvlchck.CardMatches: CardRulesFile.cs, CardSetFile.cs, CardAbility.cs, CardEffect.cs, LastingEffect.cs, EffectTarget.cs, CardCatalog.cs.

WHAT TO BUILD
1. The rules of the game as card-rules.json. 20 life. Decks of 40 with at most 3 copies, and an empty deck loses. 5 cards at the start, put back once for 4, at most 10. One card drawn in each turn, none for the first player in turn 1, damage heals at the end of a turn, last turn 120. One shard in each turn, at most 10, costForEachOfGroup 3. Creatures: at most 7. Champions: count as creatures, at most 1, oldestLeaves. Relics: at most 4, oldestLeaves. Locations: at most 1, oldestLeaves. Spells and reactions are used up. Check these limits against the code. mostTokens needs room for 14 on the table and for some that are just leaving, such as 20. The 13 keywords have the names of the original.
2. worth in the rules, from TargetPicker.cs: forAttack 1.6, forHealth 1.2, forAbility 1.5, forOtherCard 4. Keywords: Soar 2, Skyguard 1, Pierce 1, Lifebond 2, Veil 2, Venom 3, Regrow 2, Plated 1.5, Quick 1.5, Fury 3, Shade 2.5, Swift 0.5, Barrier 0. Kinds: champion 3.
3. The cards, made by a small program from the files of the original, and not by hand. One line of the original is one ability, because the number of abilities counts for the worth of a card. Keep the order of the lines. "ov" is locksShards.
4. What only this game knows belongs in a file of the game under the same names: rarity, subtype, flavor, set, and the old id, which step 5 and the decks need. It gets a schema and a check too.
5. The 11 ready-made decks with title, faction, blurb and cards. Could another game use such a file? Yes, so its format is in the engine, and it is checked with CheckDeck while loading. Players' own decks come in step 10, and may use the same format.
6. The text of an ability, written by the engine from its blocks. The words are data of the game, such as "Deal {amount} damage to {target}", with its own words for each moment, effect, target, count, condition and price, and a way to say one and many. It is a part of Shvlchck.CardMatches, or a small library on top, and draws nothing. A missing word is a mistake that loading reports. The guide shows it, and the example in tests/Shvlchck.Samples.Tests/Guide gets its words.
7. The game loads all of it when it starts, and "check" says when something is wrong.

NAMES OF CARDS
They are in every saved deck, so they cannot change later. A name has lowercase letters, digits and hyphens. I suggest the title, such as "ember-courier", because it can be read, and because csb's pictures have the titles as names too. Titles are all different among the cards. Look whether tokens have the title of a card.

FROM THE OLD FORMAT TO THE NEW ONE
- Heads: OnPlay played, OnDeath dies, StartTurn turnBegins, EndTurn turnEnds, OnAttack attacks, OnDamaged damaged, OnBlock blocks, OnHit hitsPlayer, AllyEnters, AllyDies and EnemyDies the same, OnCast spellPlayed, Resonate shardPut. "Act 2 T Once" is used with shards 2, exhausts, oncePerTurn. Static is always.
- Conditions: Allies>=3 is count allies, atLeast 3. Hand is cardsInHand. MyTurn is isOwnTurn true.
- Effects: Damage damage, Drain damage with healsYou, Heal heal, Buff strengthen, Boost strengthen with thisTurn, Aura strengthen in an ability that always holds, Grant and AuraKw giveKeyword, GrantTurn giveKeyword with thisTurn, Destroy destroy, Sacrifice sacrifice, Bounce returnToHand, Exhaust exhaust, Freeze freeze, Fog leaveFight, Steal takeOver, Copy copy, Fight fight, Summon makeTokens, Draw draw, Discard discard, Mill putAwayFromDeck, Search findInDeck, Recall bringBackToHand, Reanimate bringBackToTable, GainShard addExtraShards, Ramp addShardsFromDeck, CostMod changeCost. Leave out an attack or a health of 0.
- Without a target: Discard and Mill mean the other player, all others the own one.
- Targets: Self thisCard, Owner you, Opponent otherPlayer, Trigger newcomer, AllAlly allAllies, AllyOthers otherAllies, AllEnemy allEnemies, AllOther allOthers, All allCards, RandomEnemy randomEnemy, RandomAlly randomOtherAlly, Any chosenAnybody, EnemyAny chosenEnemyOrPlayer, Enemy chosenEnemy, Ally chosenAlly, AnyCreature chosenCard, Attacking chosenAttacker, Relic chosenEnemyOfKind with targetKinds relic.
- Kinds: Search(Creature) is creature alone. Recall and Reanimate are creature and champion. CostMod Creature is creature and champion, and Spell is spell and reaction. CostMod changes the own cards.
- tests/Shvlchck.CardMatches.Tests/Data/lines.json has the 196 forms that come out of it.

TESTS
- In the game: 370 cards and 14 tokens, as many of each kind and faction as its plan says, every card with its old id, each title once, every deck accepted by CheckDeck, and random matches between the ready-made decks that all end.
- Numbers, keywords and abilities of each card are those of the original. The program that makes the files compares them once more in the other direction: from the new format back to the line. Say in the report how many agreed.
- The text of each card, compared with what RulesText.cs writes. Do not run the original for that: read its rules and write the words so that they say the same. Where ours is better, such as "a" and "an", keep ours and say so. Look through all 289 lines by eye.
- In the engine: each block has its words, a missing word is reported with its place, and one and many are right.
- Each mistake that a file can have is reported with its line and column.
- Run tests/Shvlchck.CardMatches.Tests, Shvlchck.Engine.Tests (PublicApiTests), Shvlchck.Samples.Tests and Shvlchck.Cli.Tests, and in the game its tests and "check".
- Some of these take minutes: build them first, and then run them at the same time.
- A new public name must not be one that another library of the engine has already. The PublicApiTests use all of them at once, and then do not build.

KEEP THE MISTAKES until step 5: the three in KeptMistakes, and that a copy of the own champion takes the place of the original. In the data, Resonate says "a shard from your hand", because csb decided that the text says so.

DOCUMENTS
docs/man/AI-Guide.md (the text of a card, and decks from a file), docs/man/Engine-Systems.md, docs/man/README.md, docs/dev/systems/Cards.md, docs/KNOWN-ISSUES.md (it says that the text is missing), docs/CHANGELOG.md, docs/TROUBLESHOOTING.md for new codes, the Cards agent and the schemas. In the game: its README.md, and docs/dev/Plan.md when a decision is new.

WHEN IT IS DONE
- Put the new status and the full prompt of step 5 (the same matches in both games) into docs/dev/Plan.md in the worktree, in the place of this one. Step 5 works on a copy of the original.
- Commit in both repositories. Raise the engine's version by one with its making-of file, and bring it into development, as "Three jobs at the same time" says. Never push.
- If the step is too big, finish a part that runs, and say what is left.

Done when "check" accepts 370 cards, 14 tokens and 11 decks, and two ready-made decks play a whole match in a test.

Report in a few plain lines: what works, what differs from the text above, and what step 5 has to know.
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
