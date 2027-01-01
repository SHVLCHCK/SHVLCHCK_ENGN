❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>The plan</h1>

</div>

This page says what we build next: the steps that are still to come, the rules for every step, and the foundation round, which we are in. [The engine design](Engine-Design.md) says what the engine has today. Finished steps are not here. [The history of the steps](Engine-Design.md#the-history-of-the-steps) says where they went.

| CONTENTS |
|---|
| [The steps to come](#steps) |
| [The next step](#the-next-step) |
| [Where we stand after F11](#where-we-stand-after-f11), with what csb answered |
| [How the steps work](#how-the-steps-work) |
| [Rules for every step](#rules-for-every-step) |
| [Not in a step yet](#not-in-a-step-yet) |
| [What the last steps settled](#what-the-last-steps-settled) |
| [The foundation round](#the-foundation-round) |
| [Risks](#risks) |

***

## Steps

| Step | Status | What you can see at the end | Model | Effort |
|---|---|---|---|---|
| [126. Fill the archive](#what-step-126-settled) | Done | A shelf of all our games, each with a download | Sonnet 5.6 | high |
| [127. Shrink the documents](#what-step-127-settled) | Done | Short pages that you can read | Opus 5.6 | high |
| [128. Draw the map and the first spaces](#what-step-128-settled) | Done | A map to click through, and a fight with a red block | Opus 5.6 | high |
| [129. Try the new way once](#what-step-129-settled) | Done | A short table that says which way was better | Sonnet 5.6 | medium |
| [130. Add fights, quests and talking](#what-step-130-settled) | Done | Many more places light up on the map | Opus 5.6 | medium |
| [131. Add the worlds in 3D](#what-step-131-settled) | Done | A block car to drive and a block boat that floats | Opus 5.6 | medium |
| [132. Add sound, menus and the crowd](#what-step-132-settled) | Done | The whole map, with dashed places for what is missing | Opus 5.6 | medium |
| [133. Rescue the races](#what-step-133-settled) | Done | A race of red block cars | Opus 5.6 | high |
| [134. Rescue the cards](#what-step-134-settled) | Done | Plain cards to draw and play, and a tiny game of 21 | Opus 5.6 | high |
| [135. Rescue three smaller parts](#what-step-135-settled) | Done | Three more places on the map | Opus 5.6 | medium |
| [136. Collect the images](#what-step-136-settled) | Done | A page with every image we have | Opus 5.6 | high |
| [137. Let the games go](#what-step-137-settled) | Done | A smaller repository, with a list that links to the archive | Opus 5.6 | high |
| [138. Copy an image into a game](#what-step-138-settled) | Done | A command puts a house, a villager and a fence into a game | Opus 5.6 | high |
| [139. Use the same names everywhere](#what-step-139-settled) | Done | Games play as before | Opus 5.6 | high |
| [140. Keep one of each](#what-step-140-settled) | Done | Games play as before | Opus 5.6 | high |
| [141. Test like a person plays](#what-step-141-settled) | Done | A page with pictures of every space | Opus 5.6 | medium |
| [142. Start a new game the new way](#what-step-142-settled) | Done | A game with two spaces and real pictures | Opus 5.6 | high |
| [143. Open IMGEDTR](#what-step-143-settled) | Done | All images, to look through | Opus 5.6 | medium |
| [144. Copy with a button](#what-step-144-settled) | Done | A click puts an image into a game | Sonnet 5.6 | medium |
| [145. Change colors](#what-step-145-settled) | Done | A red house turns blue | Opus 5.6 | high |
| [146. Fill the gaps of the library](#what-step-146-settled) | Done | Cartoon houses, fences and walls | Opus 5.6 | high |
| [147. Make sets and draw the map](#what-step-147-settled) | Done | A fenced yard with a gate | Opus 5.6 | medium |
| [148. Add images of your own](#what-step-148-settled) | Done | Your own image in the library | Sonnet 5.6 | medium |
| [149. Finish IMGEDTR](#what-step-149-settled) | Done | IMGEDTR stands on the shelf | Opus 5.6 | medium |
| [150. Let fresh AIs make three games](#what-step-150-settled) | Done | Three small games that do not look alike | Opus 5.6 | medium |
| [151. Close the round and release](#the-next-step) | Next | A release on main | Opus 5.6 | high |

Status is one of Waiting, Next, In progress, Done or Proposal. The plan of the round calls these steps F1 to F24, so step 128 is F3. Since csb changed the order on 2027-01-01, step 138 is the first half of F18, step 139 is F13, and step 146 is F19b, which is new. Steps 1 to 125 were finished before this round.

After the round comes this, in the order that csb chose on 2027-01-01: the card game [Aetherfall 2b](#not-in-a-step-yet), then [the Soundtrack Editor](#not-in-a-step-yet), perhaps other old experiments of csb's, and then the game CarRacing2. [The roadmap](../ROADMAP.md) has everything after that.

***

## The next step

### Step 151: Close the round and release

Step F24 of [the foundation round](#part-5-image-editor-and-release), the last one. It ends with version 27.1.1.0 on `main`.

**Model:** `claude-opus-5-6` · **Effort:** high · **Why:** the review covers everything since 27.1.0.0, and its finds have to be checked against the engine, because some will be wrong. What goes to `main` is what others build on, and a missing download breaks links for everybody. ChatGPT does the review and the documents with its own model.

```text
Do step 151 of the SHVLCHCK game engine, which is step F24 and the last one of the foundation round: the closing round and the release. It ends with version 27.1.1.0, ready for csb to push to main and to publish.

The engine is in D:\Repositories\SHVLCHCK\SHVLCHCK_ENGN. Work on the branch development. Before you start, read AGENTS.md and docs/dev/Plan.md: "Rules for every step", "What step 150 settled", "What step 149 settled", part 5 of the round with the lines below its table, "The engine's downloads" in chapter 4 and "Publish downloads" in chapter 6. Then read .github/agents/SHVLCHCK-CodeReview.agent.md, SHVLCHCK-Refactoring.agent.md, SHVLCHCK-Documentation.agent.md, SHVLCHCK-Export.agent.md and SHVLCHCK-NewGame.agent.md, and docs/dev/DEVELOPMENT.md about the web pages, the walk and the zips. .github/development/ is off-limits, except ClaudeOnly, also for searches over the whole repository. Search with "git grep" and name the folders, and never name .github as a whole.

ChatGPT works in a silo, and csb carries its zips. So this step has three parts with a wait between them. End your turn at each wait with what csb has to do, in a few plain lines, and go on when the zip is there. If csb wants to leave out the review or the documents this time, do the rest.

PART 1: THE REVIEW
1. Write the prompt with which csb starts ChatGPT's code review: everything since version 27.1.0.0, with the commit it starts from, the agent file, and the areas that matter most: the new engine libraries (Races, RaceViews, Courses, Roadsides, Cards, CardViews, PaintedPlaces, Tips, Composing, Placeholders), the commands new, add, placeholders, swap, pictures and compose, and IMGEDTR. Wait for the report.
2. Check every find against the code. Correct what is true, with a test for each, and say why the others are not.
3. Do a short refactoring of what is new since step 140, as the refactoring agent says. Do not change public names without a good reason. Look at what step 150 found too: when a correction is small, make it. A new system, such as an arrow to a goal, is not part of this step.

PART 2: THE DOCUMENTS
1. Write the prompts for ChatGPT's documentation round: the manuals, the status documents in .github/status, and the API reference in docs/api, which must be written again because many names have changed. They also cover what had no documentation round yet: the nine fight steps, the intro and ActionRoguelite. Wait for the zip.
2. Check what it says against the code before you take it over. Never take over a change to code.

PART 3: THE RELEASE
1. Raise the version to 27.1.1.0 in Directory.Build.props and the badge. Close the "Unreleased" part of the changelog, and bring the release notes page, the making-of file with its line in docs/dev/makingof/README.md, the roadmap, the known issues and the pages of the systems up to date.
2. Make the web pages again with the command "manual", for the engine and for each editor. A test compares them for a version that ends with 0.
3. Export all four programs that have a download, fresh and from this version: SFXEDTR, IMGEDTR, Starter and ActionRoguelite, into artifacts/for-release/27.1.1.0. The links lead to "latest", so none may be missing, and the names stay the same. Start each one once from a folder outside the engine.
4. Replace "comes with the next release" by the link https://github.com/SHVLCHCK/SHVLCHCK_ENGN/releases/latest/download/IMGEDTR.zip in the manual of IMGEDTR, editors/README.md, the roadmap and the release notes. It works when the release is out.
5. Run all tests, in parts that run at the same time, and then the whole walk through the games.
6. No zip is added to the repository.
7. Give csb the clicks for pushing, merging and publishing, with the text for the release. When csb says that it is published, open every download link.

Put the plan in order: the round is done, so move what still holds to the pages of the systems, and keep this page short. After the round comes, in the order that csb chose on 2027-01-01: the card game Aetherfall 2b, which gets its own folder and repository, D:\Repositories\SHVLCHCK\Aetherfall2b, then the Soundtrack Editor, perhaps other old experiments of csb's, and CarRacing2. Write the prompt of the first step of Aetherfall 2b, which plans it together with csb, with its model, its effort and the reasons. Never open csb's folders TheOriginalExperiments, TheOldExperiments and TheNewExperiments, wherever they are, unless csb gives you one for this.

Commit as "Rules for every step" says, one commit for each part. Never push, and do not publish anything yourself. Add what csb should look at to .github/development/ClaudeOnly/ToTest.md, without committing it and without changing csb's ticks or notes.

Done when development holds 27.1.1.0 with all tests passing, the four zips are ready, and csb knows what to click.

Report in a few plain lines: what the review found and what changed, what csb has to click, and what csb should judge. Attach a copy of the new Plan.md.
```

***

## Where we stand after F11

Written for the talk with csb on 2027-01-01, and answered by csb on the same day. "I" is Claude and "you" is csb. The tables are from before the answers.

**What csb answered**

| Question | Answer | What follows |
|---|---|---|
| 1. May the old games leave? | Yes | Step 137 (F12) removed them. csb did not say whether the downloads of the archive were played |
| 2. Does the order change as in the table below? | Yes | The command that copies pictures comes right after F12. F14, F16, F18 and F20 are changed as the table says, and filling the gaps of the library is a step of its own (F19b) |
| 3. Are the right pictures Reserved? | Those for now | The heroine, the honey badger and the Landlord stay Reserved |
| 4. Which style comes first when more is drawn? | Cartoons | F19b draws cartoons first |
| 5. When does a new version go to `main`? | With the Image Editor | There is no version on `main` after F16. The next one comes at the end of the round |

**What we have now**

| Part | How it looks |
|---|---|
| The archive | All ten games, the five test programs and the first Common Ground, with source, manuals and downloads. No box for the sixteen downloads was ticked in `ToTest.md` then |
| The new Common Ground | 39 of 44 places. The other 5 wait for later games. Nobody has played most of them with real keys, a gamepad or sound |
| The rescued systems | Races, cards, painted places, what each side has seen, and tips. They are eight new libraries and a part of a ninth, and each has a place on the map. Nothing on the rescue list is missing |
| The pictures | 161 in one library, each with a card, and all but 8 with a recipe. [This page](../man/Pictures.md) shows them |

**What F4 and F11 taught us**

- **Blocks alone do not win.** In the trial of F4, the old way of starting a game looked better, because it brings finished pictures, music and best times. The code of the new way was a third shorter. So the new way needs pictures before it is tried again.
- **The library is uneven.** It has 65 things, but two houses, one fence and no cartoon that is seen from above. A village in pixel art is possible today. A cartoon village on a flat map is not.
- **Recipes work.** Each picture could be taken out of its game with only its own colors and shapes, and is the same to the last pixel. So changing colors (F19) is less risky than I thought.
- **The steps are faster than planned.** F6 to F10 took between about 30 and 60 minutes each, and the plan says 75 to 90. The 20½ hours for F12 to F24 are probably too many.

**What I would change in F12 to F24**

| Step | Change | Why |
|---|---|---|
| F12. Let the games go | Keep it next. It is a little smaller now | SFXEDTR no longer builds with files of Marble Run, and the drawing code and the recipes are out of the games. Starter, the tests that read files of old games, and the recorded runs still have to move first |
| F18. Copy into a game | Do the command half right after F12, before F16 | Then a new game can begin with real pictures, which is what F4 missed. It does not need the editor |
| F14. One of each | Add the two halves of `PixelArt` | From above and from the side each have their own files for figures, people and movements, which do nearly the same |
| F16. Starting a new game | Let it offer music, best times and a few pictures, and not only blocks | The same reason |
| F20. Sets and the map | Draw two or three more sets first, or move it behind F21 | With one fence, there is little to try on the map |
| A new step | Fill the gaps of the library once, as a theme overnight: houses, fences, walls and cartoons from above | It helps every later game more than the page for your own pictures (F21) |
| F23. The large trial | Keep it, and do not remove `--like` before it | It shows whether the changes above were enough |

***

## How the steps work

When a step is finished, csb says **"Start the next step on a new thread"** in the project chat. The new thread gets the model, the effort and the prompt from this page. Starting a step gives permission for the downloads that its prompt names.

[AGENTS.md](../../AGENTS.md#choose-the-model-and-the-effort) has csb's rules for models and effort. For steps they mean:

- Start from Claude Sonnet 5.6 (`claude-sonnet-5-6`) and low effort. Use Claude Opus 5.6 (`claude-opus-5-6`), medium and high wherever there is a reason. Saving effort is never worth doing a step again.
- Ask csb before Claude Fable 5.2 (`claude-fable-5-2`), which is an option when a step fails twice on Opus, and before an effort above high.
- Each step says why it has its model and its effort.

***

## Rules for every step

1. Read `AGENTS.md`, this plan, [the pages](Engine-Design.md#the-systems) of the systems that you touch, and the specialist files that `AGENTS.md` lists for the task. `.github/development/` is off-limits.
2. Do only the step you were given. If it turns out to be too big, finish a part that runs, then say what is left.
3. Stage the files you changed, by name, and only those. Never push. csb allows one commit after each step (2026-12-27), once the tests that [Which tests to run](../../AGENTS.md#which-tests-to-run) asks for pass. Another thread may be working in the same folder, so leave its changes alone.
4. Study the projects in [the reference catalog](Reference-Catalog.md) for ideas, but write our own code. Record each idea in [the inspirations](Inspiration.md).
5. Check your work: follow the "Code rules" in `AGENTS.md`, build without warnings, run the tests, then run the program. Test without a window where possible. csb uses the PC during tests, so tell them first when a check needs the screen, mouse or keyboard. If something could not be checked, say so. A sound, or how a game feels, needs csb.
6. Read the current file in `docs/dev/makingof/` again just before adding your work to it.
7. **Bring the documents up to date:**
   - **The page of the system** gets what the step changed: new public names, decisions that hold, and what is still weak. Take out what is no longer true, so that the page stays short.
   - **This plan** gets the new status, a short "What step N settled", and the full prompt of the next step in the place of the old one. If a later step has to change, change it here and put the new text into your report, because the project's memory has a copy.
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
| Aetherfall 2b, a card game with one of csb's old experiments as its model | Right after this round, before the Soundtrack Editor (csb, 2027-01-01). It gets its own folder, `D:\Repositories\SHVLCHCK\Aetherfall2b`, and a repository of its own. Rules that any card game can use go into the engine, and everything about Aetherfall stays with the game. It has no steps yet |
| Rebuild the Soundtrack Editor with SHVLCHCK | After Aetherfall 2b. Its first step is done: `Shvlchck.Composing` and the command `compose` are in the engine since 27.1.0.14. The editor itself will live in `editors/`. [Menus](systems/Menus.md) says what `Shvlchck.Panels` still lacks for it |
| The map of the new Common Ground in two levels | When the map gets too full, because it is made for the 44 places of today. First it shows only Common Ground and its spaces, without subspaces. A click on a space lets it glide to the middle, and its subspaces open around it. Escape goes back out. csb likes the idea (2026-12-31) |
| Effects that need a new part of the engine, such as cloth, ropes and breaking waves | [Adding effects](Adding-Effects.md#later-and-not-for-us) has the list |

***

## What the last steps settled

### What step 126 settled

Step F1 filled [the archive](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES) on 2026-12-31, as version 27.1.0.1. It has all ten games, the five test programs and the first Common Ground, with their source, manuals, cartridges and songs.

- **The engine copy is commit `10b9726c`,** without the old downloads. In the copy, the manuals of the old programs link to the archive, because `export` stops at a link to a missing file.
- **Both releases are published** since 2026-12-31: `prototypes-1` in the archive, and `27.1.0.0` with its tag in the engine's repository.
- **SFXEDTR's and Starter's zips left the engine's repository.** Their links lead to `releases/latest/download/`.
- **csb's folders `TheOriginalExperiments` and `TheNewExperiments`** in the archive are never opened, listed, searched, changed or staged.
- **Still weak:** it is not known whether anybody has played the sixteen downloads. Nothing was tried on a Mac. The source in the archive is for reading, and only the engine copy builds. Building after the makers of SDL3 have removed their downloads was not tried.

### What step 127 settled

Step F2 split the old design document on 2026-12-31, as version 27.1.0.2.

- **Each of the 15 systems has one page** in `docs/dev/systems/`, with the same parts: what it does, its libraries, its public names, the decisions that hold, and what is still weak.
- **Four more pages** hold what belongs to no space: [the base](systems/Engine-Base.md), [drawing](systems/Drawing.md), [exporting](systems/Exporting.md) and [the editors](systems/Editors.md).
- **A test keeps the pages complete.** Every library in `src/` must be on one of them, and every public name on a page must exist.
- **This plan has only what comes next.** Its rule 7 says what a finished step leaves behind, and where.
- **The history is in [the documents zip](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/blob/main/documents/documents-2026-12-31.zip)** of the archive. Links in old making-of files that led to a section of the old document lead to [a short page part](Engine-Design.md#the-history-of-the-steps) that says how to find it.
- **PCTREDTR is now IMGEDTR,** the Image Editor. [Its plan](IMGEDTR-Plan.md) is in the repository, so that a new AI can find it.
- **Two fresh AIs (Claude Sonnet 5.6) got the same five questions,** one with the old documents and one with the new. The new ones took 27 seconds and 4 calls, with all five answers sure. The old ones took 35 seconds and 7 calls, and one answer was put together from tables and not sure. Each was asked once, so the times say little. The clearer answers count more.

### What step 150 settled

Step F23 let three fresh AIs (Claude Sonnet 5.6, medium effort) each make a game in the new way on 2027-01-01, as version 27.1.0.25. [The making-of file](makingof/R27.01.00.25.md) has how it was done. **It went well, so the old way left.**

| | Honey Run | Lantern Tricks | Parcel Run |
|---|---|---|---|
| The sentence | A beekeeper collects honey from five hives while wasps chase them, and brings it to the baker | Cards against the computer, at night in a painted room, where the higher card wins the trick | A little truck in 3D brings three parcels to houses before the time runs out |
| Minutes | 12.0 | 9.9 | 10.1 |
| Tool calls | 67 | 48 | 45 |
| Tokens | 323,359 | 269,300 | 261,032 |
| Builds and test runs that failed | 7 | 5 | 7 |
| Builds without warnings, `check` finds nothing, and its own tests pass | Yes, 29 of 29 | Yes, 30 of 30 | Yes, 37 of 37 |
| Everything in the sentence, and played to the end | Yes | Yes | Yes |
| Lines of C# without comments and empty lines | 1,256 | 1,460, with its art program | 1,227 |
| Files of C#, without tests | 17 | 19 | 17 |
| Stand-ins left | None | 2 sounds of the menu | 2 sounds of the menu, and 18 lines that draw blocks |
| Looks | Drawn people and houses, hearts, a talking baker, music, best times | A painted room with lamps, drawn cards, music | Blocks on a green land with houses and a road |

- **All four conditions are met.** No AI built a system that the engine has, the three look different, and Honey Run looks at least as finished as a game from a corner of the old Common Ground.
- **How sure:** there is one run for each sentence. The three ran at the same time, so their minutes cannot be compared with step 129. The games of step 129 were gone, so Honey Run was compared with a fresh game from `--like green` and with the notes. Each AI was also given the instructions of the real repository, as in step 129.
- **`--like`, its corners, `games/CommonGround` and its tests are gone.** The archive has that game. Checks that only it had moved to `tests/Shvlchck.Spaces.Tests`.
- **The guide has no code that nothing builds.** What was from the old game is in `games/Spaces` or `games/Blank`, or in new small examples: `RatGame`, `RidgePicture`, `BarnGame` and `GiftStory` in `tests/Shvlchck.Samples.Tests/Guide`.
- **Corrected after the trial:** a new game's instructions and the guide name the libraries of pictures and effects, and the guide says how to make the title screen one's own.
- **Found, and not done:** an arrow or a mark above a goal, which two games drew themselves, an engine sound for cars, enemies that fly over fences, and cards on a painted place without own drawing. [Known issues](../KNOWN-ISSUES.md) has the rest.
- **Still weak:** nobody has heard the games, and only their start was tried in a real window. The title screens look alike. The wasps look like bees and may be too easy. No AI used the library of effects.

### What step 149 settled

Step F22 finished IMGEDTR on 2027-01-01, as version 27.1.0.24. [The making-of file](makingof/R27.01.00.24.md) has what was tried, and [The editors](systems/Editors.md) the decisions that hold.

- **The cartridge is on the shelf,** second from the left. A program draws it from pictures of the library.
- **The download for Windows works** outside the engine's folder: search, copy, put in the place of a stand-in, change colors, and the map.
- **What would change the packed library is a sentence** in the place of the button, the same everywhere. Saving other colors, adding, sorting, the command and the folder need the source.
- **The manual has a page for each task** and seven pictures made by a program. F1 opens the page about what is on the screen.
- **The download is not published.** Step 151 exports it again and adds the link.
- **Still weak:** csb has not tried it, and it ran on one PC only.

### What step 148 settled

Step F21 let csb add pictures of their own on 2027-01-01, as version 27.1.0.23. [The making-of file](makingof/R27.01.00.23.md) has what was tried, and [The editors](systems/Editors.md) the decisions that hold.

- **A PNG dragged onto IMGEDTR** opens a page where the card is filled in, and one button adds it. The file is only read.
- **No pieces for a map.** A house of one's own cannot stand on the map, because that needs a tile size and a footprint, which are two questions more.
- **`isNew`** on a card marks a new picture. The **New** tab has them, with Keep, Redo and Remove, and Remove can be taken back until the editor closes.
- **The words of Redo are in `"redo"`** on `card.json`, which [the picture agent](../../.github/agents/SHVLCHCK-Pictures.agent.md) tells the next AI to look for.
- **Still weak:** csb has not tried it.

### What step 147 settled

Step F20 gave IMGEDTR a map on 2027-01-01, as version 27.1.0.22. [The making-of file](makingof/R27.01.00.22.md) has what was tried and thrown away, and [The editors](systems/Editors.md) the decisions that hold.

- **"Try it on a map"** is below every fence, hedge, wall and ground seen from above. The page begins with a yard, a gate and a person. One draws with the left mouse button and takes away with the right one, and the keyboard can do both.
- **The right piece comes from `MapGround`,** as in a game. `SetMark` is new there: it changes one tile while a game runs.
- **All seven sets and all seven grounds** can be tried, each in its own style. A drawing stays when the set or the ground changes.
- **Nothing of it is saved,** and it is gone when the editor closes.
- **The cartoon bee beats its wings,** from a new kind of recipe, `cartoonMotions`, for cartoons that move without joints. A game shows it as an animation with `TextureFilter.Smooth`.
- **An open gate in a fence that goes up and down** lost a part of its door in every map. That is corrected in `MapViews`.
- **For step F21:** `ChosenPanel` shows a button only when it applies, and a picture of csb without a recipe or pieces already gets the right sentences there.
- **Still weak:** csb has not tried it. The map shows only its middle and cannot be scrolled, and it takes one set at a time. Houses and trees cannot be put on it.


### What step 146 settled

Step F19b drew a village for the library on 2027-01-01, as version 27.1.0.21. [The making-of file](makingof/R27.01.00.21.md) has the list of pictures and what was tried, and [The editors](systems/Editors.md) the decisions that hold.

- **26 new pictures, 187 together.** 20 are cartoons, the first ones for a flat map: four houses, a fence with gates, a hedge, two walls, four plants, seven things and a ground. Six are pixel art.
- **All cartoons from above have one scale, one view and one light.** No recipe can choose another.
- **A game shows them with `"pixelsPerTile": 96, "isSmooth": true`** in `ground.json`. Maps without `isSmooth` look exactly as before.
- **Seven sets have all sixteen pieces,** and tests compare the edges of all that can be neighbors.
- **The village is a test** with a saved picture, and a new cartoon for a map has to be in it.
- **For step F20:** drawing on a map in the editor can use the same `MapGround`. Cartoons and pixel art cannot be on one map.
- **Still weak:** csb has not judged the look. There are no cartoon people or animals for a flat map, so the village has nobody in it. The water has one picture and does not move. Only the wooden fences and the high wall have gates.

### What step 145 settled

Step F19 let IMGEDTR change colors on 2027-01-01, as version 27.1.0.20. [The making-of file](makingof/R27.01.00.20.md) has what was measured, and [The editors](systems/Editors.md) the decisions that hold.

- **"Change colors" opens a page** with the picture, a person beside it, and one field for each material, with a plain name. One field moves all four tones, and "Tones" shows each alone.
- **Undo, redo and "Back to the first colors"** work, and movements and pieces show the new colors.
- **"Save as a new picture" makes a new folder** in the library with card, recipe and drawn files, or nothing at all when something goes wrong. The first picture never changes. The new one is there at once and can be copied into a game.
- **Every kind of recipe works,** 153 of 161 pictures. The eight that code draws say why not.
- **The card of a picture in new colors names the first one,** as `recoloredFrom`, and it is Reserved exactly when the first one is.
- **The art program makes the web pages too,** and the editor shows its command when the page with all pictures is old.
- **For step F21:** `NewPicture` in `tools/Shvlchck.PictureLibrary/Coloring` finds a free name, writes all files or none, and the editor takes the new library over without a restart.
- **Still weak:** csb has not tried it. Figures with many movements take 4 to 18 seconds after each change. Some names are general, such as Cloth 1. The tea in the cup of the cartoon grandmother has no field. Colors that were not saved are gone when the editor closes.

### What step 144 settled

Step F18b put the copy into IMGEDTR on 2027-01-01, as version 27.1.0.19. [The making-of file](makingof/R27.01.00.19.md) has what was decided, and [The editors](systems/Editors.md) the decisions that hold.

- **Copy into a game** is below the large picture: a game, "Copy" and "Another folder", which is remembered. It asks before it replaces a file that differs, and before it copies a main character.
- **It shows the line that puts the picture into the game,** with a button that copies it.
- **A stand-in that is a picture can be swapped with one button,** with the same code as `swap`. Blocks that code draws are listed with their lines.
- **The code of `swap` is in `tools/Shvlchck.PictureLibrary` now,** for the commands and the editor. What the commands print did not change.
- **Choosing a game is shared** with SFXEDTR, in `Shvlchck.Panels`.
- **The command stays,** at the end of the right side, and names the chosen game.
- **Still weak:** csb has not tried it. At large sizes, the picture and the button are not in sight together. A game needs a few lines of code or data to show a copied picture.

### What step 143 settled

Step F17 opened IMGEDTR, the Image Editor, on 2027-01-01, as version 27.1.0.18. [The making-of file](makingof/R27.01.00.18.md) has what was measured and thrown away, and [The editors](systems/Editors.md) the decisions.

- **One command, `dotnet run --project editors/IMGEDTR/src`,** or a double-click on `start/Windows/IMGEDTR.cmd`, opens it. It shows all 161 pictures and changes nothing.
- **Kinds, filters and the search work together,** and the heroine is only in the Reserved tab. New is still empty.
- **Figures move** under the mouse, and every movement, side and piece can be seen large, with a person beside it for the scale.
- **It opens in about a second,** and no picture that is read stops the scrolling.
- **The bar at the top and the cards are shared** with SFXEDTR, in `Shvlchck.Panels`.
- **A new picture in the library shows by itself** after the next start.
- **Still weak:** nobody has judged the look yet. Names of movements are those of the files. Cartoons have no person beside them, because their files do not say how large they are. It was not tried in a real window or on a Mac.

### What step 142 settled

Step F16 gave new games a new beginning on 2027-01-01, as version 27.1.0.17. [The making-of file](makingof/R27.01.00.17.md) has what each place needs and how the program finds it, and [New games](systems/New-Games.md) the decisions.

- **`new` makes a nearly empty game** from `games/Blank`: a title screen, settings, a manual, a pause menu and one empty screen. `--with music,best-times,pictures` adds what makes a game look finished.
- **`add fights/from-above` copies a place of Common Ground** with its code, data, sounds, keys and tests, all or nothing. Each of the 39 places works alone in an empty game, and all 39 work together in one.
- **`placeholders` lists the stand-ins, and `swap` takes a picture or a sound instead.** `export` warns when some are left.
- **The painters of blocks are an engine library now,** `Shvlchck.Placeholders`. Common Ground looks as before.
- **A block becomes a person** with `WalkingPicture` and about 15 lines of code. [The guide](../man/AI-Guide.md#a-picture-instead-of-a-block) has the recipe.
- **A new place is tested by itself,** alone and together with all others.
- **Starter and `--like` stayed** until the trial of step 150. Then `--like` left.
- **Still weak:** a place is an example and not half a game, so joining two of them is work in the code. Walls, doors and enemies need a few lines each before they have pictures. No fresh AI has tried it yet.

### What step 141 settled

Step F15 built a walk that plays like a person on 2027-01-01, as version 27.1.0.16. [The making-of file](makingof/R27.01.00.16.md) has what SDL allows, and what the walk can and cannot find.

- **One command, `dotnet run --project tools/Shvlchck.Walk`,** opens Common Ground and Starter in a real window, goes into every space, presses its buttons and compares everything with the last good walk. It takes about four minutes. [Development](DEVELOPMENT.md#walk-through-the-games-like-a-person) explains it.
- **csb can go on working.** The window stays behind the others and has no sound, and the PC's own mouse and keyboard are never used.
- **It finds a broken button, a changed picture and a space that stops.** With one press left out at a time, it noticed 169 of 179. The others do nothing at that moment.
- **New spaces are found by themselves.** When a space changes on purpose, look at the page and save the new picture with `--accept`.
- **It runs before every release** and after a change to the window, the input or the game loop, and never with the usual tests.
- **Nothing was broken** in Common Ground or Starter.
- **Still weak:** it hears nothing, drags nothing, opens no bag, and was tried with one graphics card only.

### What step 140 settled

Step F14 made one of what was there twice on 2027-01-01, as version 27.1.0.15. [The making-of file](makingof/R27.01.00.15.md) has the whole list, with the reason for each pair.

- **Menus:** `MenuFlow`, `GameMenus` and `PlayerPages` lead from one menu to the next and make the pages for settings, keys and the manual. All four games had their own copy of that. Which screen comes next stays in the game.
- **One way to load:** whatever is given the name of a file has a static `Load`. [The rules for work on the engine](../../.github/agents/SHVLCHCK-Development.agent.md) say why.
- **One of each:** the size of a box, the choice of voices, the error for a mistake in a game's own file, and one white pixel, which belongs to the graphics device.
- **Parts that are shared now:** how the two kinds of heroes blink, and how the two halves of `Shvlchck.PixelArt` read, check and play movements.
- **What looks alike and stays:** `Fights` and `Battles`, the ways of warning about an attack, the two ways to find a path, the four cameras, `Conversations` and `Scenes`, `Finds` and `Inventory`, and the small libraries `StoryMaps` and `Travel`. Do not look at them again without a new reason.
- **No data file, saved game or picture changed.** The recorded runs are the same.
- **Still in every game:** the few lines that open a web page, close the window and set the volumes, because no library knows the menus and also the window and the sound. Since F16, a new game has them from the start.

### What step 139 settled

Step F13 gave one word to one thing on 2027-01-01, as version 27.1.0.14. Before it, in a commit of its own, came the first step of the Soundtrack Editor: the library `Shvlchck.Composing` and the command `compose`.

- **[The words in names](../../.github/agents/SHVLCHCK-Development.agent.md#words-in-names)** say what `File`, `Settings`, `Load`, `Read`, `Center`, `Seed` and others mean. Look there before naming something new.
- **About 80 types, methods and values changed their names,** in the code, the tests, the manuals, the system pages and the agent files. [The changelog](../CHANGELOG.md#old-and-new-names) lists them for games of other people.
- **Two kinds of data files have format version 2:** `box` instead of `size` for running and jumping, and `about` instead of `sentence` in an inventory. An older file gets a message that names the change, with the new `AdviceForOlder` of `DataFormat`. No file of a player changed.
- **Three traps take the steps per second now,** like everything else.
- **What looks alike and stays,** such as the four cameras and the two ways to find a path, is in [the making-of file](makingof/R27.01.00.14.md#alike-and-it-stays) with the reasons, and so is the list for F14.
- **Not changed:** `docs/api`, the status documents and the web pages of the manuals, which are made again for a release, and the archive.

### What step 138 settled

The first half of step F18 added the command that copies a picture of the library into a game on 2027-01-01, as version 27.1.0.13.

- **`pictures <picture> <program>`** works like the command for effects. It copies all files or none, replaces nothing without `--replace`, and copies a main character only with `--reserved`. Then it says how the game shows the picture.
- **The engine reads the pieces now.** `PicturePieces` is in `Shvlchck.Graphics`, and the maps of `Shvlchck.MapViews` take grounds, houses and fences by the name of their file, from above and from the side. No library was added. [Levels](systems/Levels.md) and [the editors](systems/Editors.md) have the decisions.
- **All 161 pictures can be copied,** and `check` finds nothing wrong. Three small games in the tests show one of each kind, and [the guide](../man/AI-Guide.md#pictures-from-the-library) uses them as its examples.
- **The prompt for new games** tells an AI to look into the library before it draws.
- **Common Ground did not change,** because its pictures are placeholders and no place there draws a map with pictures.
- **Still weak:** the water of the library does not move on a map, a way stops at a gate, and nobody has made a whole game with the command yet.
- **For F16:** [the making-of file](makingof/R27.01.00.13.md#what-f16-should-know) lists what it can use.

### What step 137 settled

Step F12 let the finished games go on 2027-01-01, as version 27.1.0.12. The ten games and five test programs are only in [the archive](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES) now. ActionRoguelite stays until the next game is finished, and then leaves in the same way.

- **The downloads were checked first.** All 15 were loaded from the archive, are the same files that we made for it, and start. Nobody played them in this step.
- **The removal is a commit of its own,** after everything that depended on the games had moved. `git revert` of that one commit brings them back.
- **Starter is in `games/Starter`,** and `new` copies it from there. Tests and GitHub's check export it instead of Breakout.
- **The tests have their own copies** of the few files that they read from old games: songs, voices, pictures, conversations and an area of Deep Sett.
- **Eight recorded runs in `tests/Shvlchck.Spaces.Tests`** now notice when physics, floating, cars, races, walking, jumping or fights change by accident. [Development](DEVELOPMENT.md#the-recorded-runs-of-common-ground) says how to use them. `DuelTests` in the tests of the enemies took over from `SameEnemiesTests`.
- **Links to old games lead to the archive,** also in old notes. The examples in the manuals use Starter, Common Ground and ActionRoguelite.
- **A full run has 12,631 tests and took 20 minutes.** Before it were 14,713 tests and 24 to 25 minutes.
- **What we lost:** the exact comparison of how the computer plays, which used the balance program of Turned Earth, the lists of what the music of six games did, and the tests that read results from before version 26.12.9.6.
- **Found for the next step:** 58 of the 161 pictures have a file with their pieces that no library of the engine can read. So step 138 is larger than F18 was in the plan, and has Opus 5.6 instead of Sonnet 5.6.

### What step 136 settled

Step F11 collected the pictures of our games on 2027-01-01, as version 27.1.0.11. [This page](../man/Pictures.md) shows all 161, and the command `pictures` lists them.

- **The library is in `editors/IMGEDTR/src/data/pictures`,** the data of the editor that will show it. Each picture is a folder with a card, the picture and its recipe. [The editors](systems/Editors.md) has the decisions.
- **The drawing code is out of the games:** `tools/Shvlchck.PixelArt` draws pixel art from above and from the side, `tools/Shvlchck.CartoonArt` draws cartoons, and `tools/Shvlchck.PictureLibrary` has the cards, the recipes and the page. All art programs still draw the same files. The code for the large people and places of Call a Spade and Well, Spoken, and for the shapes of Roadworks, stayed in those games, because their pictures are not in the library.
- **Nothing was rebuilt,** because the code already has our way of working: text files with schemas, and tests. Where old code was missing something for a single picture, such as a seed of its own, it got an option.
- **Every recipe was compared with the picture in its game,** pixel by pixel. Tests draw the whole library again.
- **Six pictures are Reserved,** and there is [an agent file](../../.github/agents/SHVLCHCK-Pictures.agent.md) for the library, also with what a new game adds at its end.
- **Still weak:** nothing copies a picture into a game yet. [Where we stand](#where-we-stand-after-f11) says what the library lacks.

### What step 135 settled

Step F10 rebuilt three smaller parts in the engine on 2027-01-01, as version 27.1.0.10. `story/painted-places`, `story/first-time-tips` and `the-computers-turn/what-each-side-has-seen` in Common Ground show them. Now 39 of the 44 places are built, and the other 5 wait for later games.

- **Two new libraries:** `Shvlchck.PaintedPlaces` has places from painted layers with a light, things and air, and the soft way from one to the next. `Shvlchck.Tips` shows each tip once. [Story](systems/Story.md) has the decisions.
- **`SideView` is in `Shvlchck.Grids`,** because it needs nothing but the sight there. [The computer's turn](systems/Computer-Turn.md) has the decisions.
- **A view says nothing about what is hidden,** also when only hidden things change.
- **Changed on purpose:** it gets dark before another picture comes, and not only bright after it. A tip counts as read only when it was closed or was there long enough, and what was read belongs to the player and not to a saved game. Jars, sounds and music of a place, and digging, holes, the badger and the stink cloud stayed in the old games.
- **Still weak:** nobody has played the three places with real keys or a gamepad. A painted place does not scroll through a wide picture. `Battles` does not use `SideView` yet, so TurnBasedStrategy2 will have to connect them.

### What step 134 settled

Step F9 rebuilt the cards of Call a Spade in the engine on 2027-01-01, as version 27.1.0.9, and `cards/deck-and-hand` and `cards/counting-cards` in Common Ground show them. Now 36 of the 44 places are built.

- **Two new libraries:** `Shvlchck.Cards` has the deck, hands and piles, and what each side may see. `Shvlchck.CardViews` deals, moves and turns over the cards. [Cards](systems/Cards.md) has the decisions.
- **One library shows flat cards and cards in 3D.** Common Ground has flat ones, and the example in the guide is a table in 3D.
- **A hidden card has no name** in anything that a side gets, not even in where it came from.
- **Changed on purpose:** the table has any places that a game names, and each card has a sight of its own. The holes, the guests, the room and the card that the computer holds up before it plays stayed in Call a Spade.
- **Dragging did not change,** and there is [an agent file](../../.github/agents/SHVLCHCK-Cards.agent.md) for cards.
- **Still weak:** nobody has dragged a card with a real mouse or a gamepad. The sounds of the cards are those of the menus. Cards with powers wait for CardGame2.

### What step 133 settled

Step F8 rebuilt the races of Roadworks in the engine on 2027-01-01, as version 27.1.0.8, and `racing/a-race` in Common Ground shows them. Now 34 of the 44 places are built.

- **Four new libraries:** `Shvlchck.Courses` is one clock with laps and checkpoints, made from the three of Roadworks, Marble Run and Spadework. `Shvlchck.Races` has the race and its computer drivers. `Shvlchck.RaceViews` draws the map, the dial and the words. `Shvlchck.Roadsides` finds places for things beside the road. [Racing](systems/Racing.md) has the decisions.
- **Changed on purpose:** a level now says how good all drivers are, a race ends some time after the winner, and the race moves the cars and the physics itself. The country outside of the fence, the arch over the start line and the grass stayed in Roadworks, because they are its look.
- **The guide has a small race as an example,** on the road of its driving game.
- **Both racing spaces share `RoadWorld`** in `src/Shared`, which draws the ground and the block cars.
- **Still weak:** nobody has raced by hand, so the levels are a guess. A driver behind a car that stands still can get stuck, and is put back on the road. The cars make no engine sound.

### What step 132 settled

Step F7 built eight more places of the new Common Ground on 2027-01-01, as version 27.1.0.7, and made it the Common Ground that people start. Now 33 of the 44 places are built. The other 11 wait for steps 133 to 135 and for later games.

- **New:** music, sounds from a place, voices, effects, settings and keys, saving and best results, buttons for editors, and a crowd of up to 1,000 blocks.
- **Nothing in the engine changed,** and nothing that these places needed was missing.
- **The page "Try the controls" is in `menus/buttons-for-editors`,** and SFXEDTR has none anymore.
- **Red places work.** The tests of `games/Spaces` write `artifacts/spaces/failing-tests.json`, and a place is red when a test that uses it fails. A new space gets this by itself.
- **`ISpace` grew:** `Rest` runs while a menu is open, and `KeepsAllKeys` keeps Escape for the space while somebody types.
- **The README files, the guide, the shelf and the agent files lead to `games/Spaces`.** The old Common Ground stays in `games/CommonGround` until F23. Only what explains `new --like`, examples from its files, and notes about finished work still lead there.
- **Still weak:** nobody has heard the sounds, music and voices, or used these places with real keys or a gamepad.

### What step 131 settled

Step F6 built the seven places in 3D of the new Common Ground on 2026-12-31, as version 27.1.0.6. Now 25 of the 44 places are built.

- **New:** a block car on a road. Balls with a moving platform, and a boat on waves. Lamps at night in 3D and on a flat map, a day with rain and snow, a lake beside a river, and a row of materials.
- **Nothing in the engine changed,** and nothing that these places needed was missing. `racing/a-race` waits for step 133, and `physics/turning-obstacles` for a later game.
- **Shared code grew** in `src/Shared`: `WorldPainter` with `placeholder_worlds.json` draws blocks, balls and daylight in open worlds. `BlockWorld` makes a world with somebody who walks in it from a map. `StillCamera` is a camera in a data file.
- **Skies, weathers, waters and materials are files from the library of SFXEDTR,** copied with `placeholder_` in their names. Their sounds were left out, because the sound of rain or a river belongs to step 132.
- **One key more:** `change` (C, or the top button) goes to the next weather or water, and changes what you see.
- **Still weak:** nobody has driven, rolled or floated here with real keys or a gamepad. On the flat map, the lamps light a wide area evenly, so the map looks plain. The car makes no sound.

### What step 130 settled

Step F5 built thirteen more places of the new Common Ground on 2026-12-31, as version 27.1.0.5. With the five from before, 18 of the 44 places are built.

- **New:** fights from the side, on a grid and in a 3D room. A bag with things to wear, and upgrades. Talking and large people. Maps from tiles, rooms in 3D and levels that change. Figures of finished pictures and with joints. A board game against a computer that plans.
- **Nothing in the engine changed,** and nothing that these places needed was missing.
- **Shared code grew** in `src/Shared`: `FightPainter` for all fights that move, `RoomPainter` with `placeholder_rooms.json` for all rooms in 3D, `SpaceTexts` for numbers in texts, and cameras that stand still in `SpaceMaps`. Two places were longer than 300 lines at first, and became shorter when what they share moved there.
- **The few pictures are rows of letters** in `games/Spaces/art/pictures.json`. A small program draws them, and a test compares them.
- **Each page names the sections of the guide** that turn its blocks into pictures, as the trial of step 129 asked.
- **Still weak:** nobody has played these places with real keys or a gamepad, and nobody has heard them. In the rooms in 3D, the ground before the front wall is an empty dark area. Both grids, the fight and the board game, draw their tiles in their own way.

### What step 129 settled

Step F4 tried the new way once on 2026-12-31, as version 27.1.0.4. Four fresh AIs (Claude Sonnet 5.6, medium effort) each made a game from the same sentence: "Make a small game seen from above in which a miner walks through a cave, fights off three bats and opens a chest with a key." Two started from a corner of Common Ground (`green`), and two from nothing, with a text that said what to copy by hand.

| | Old way, first | Old way, second | New way, first | New way, second |
|---|---|---|---|---|
| Minutes | 9.6 | 16.0 | 9.7 | 11.3 |
| Tool calls | 66 | 73 | 56 | 51 |
| Tokens | 309,588 | 355,252 | 317,304 | 290,247 |
| Builds and test runs that failed | 4 | 4 | 7 | 4 |
| Starts, and its own tests pass | Yes, 25 of 25 | Yes, 22 of 22 | Yes, 23 of 23 | Yes, 27 of 27 |
| Everything in the sentence | Yes | Yes | Yes | Yes |
| Lines of C# without comments and empty lines | 1,302 | 1,341 | 877 | 933 |
| Files of C# | 17 | 16 | 7 | 6 |
| Left over from the example | A corner to choose, a "heroine" who is the miner, a boss bar that nothing uses | A corner to choose, the example's hero with a shovel | Nothing that matters | Nothing that matters |
| Looks | Rich: drawn pictures, music, best times | Rich: drawn pictures, music, best times, effects | Plain pictures of its own, no music | Plain pictures of its own, no music |

- **The new way is not better on the whole.** Its code is about a third shorter and free of what the example brought along. The games of the old way look and feel more finished to a player. Time and tokens are about the same.
- **How sure:** not very. There are two runs for each way, one sentence, and one that suits the three spaces there are.
- **One thing was not clean.** Every AI was also given the instructions of the real repository, which point to the corners. Each was told that only those of its copy count, and none read the real repository. If this had an effect, it helped the old way.
- **No new-way AI copied a space's files.** They read the pages and the code, and wrote their own.
- **All four used the same parts of the engine,** and none built a system of its own.
- **Why the old way looks better:** a corner brings finished pictures, music and best times. A space brings blocks, on purpose. F11 and IMGEDTR give pictures that can be taken without a corner, and `--like` stays until F23.

### What step 128 settled

Step F3 built the map and the first three spaces of the new Common Ground on 2026-12-31, as version 27.1.0.3. It is in `games/Spaces`, and [its manual](../../games/Spaces/docs/man/README.md) says how to use it and how to add a space. The old Common Ground did not change.

- **The list is `src/SpaceList.cs`.** It names all 15 spaces and their subspaces, and the map draws itself from it. A place with a class in the list is built, and all others are dashed.
- **Three spaces with five subspaces are built:** Moving (from above, run and jump, between areas), Fights (from above), and Quests and things (quests, keys and chests). They have between 111 and 369 lines each with comments and empty lines, and all are below 300 lines of code.
- **A subspace is a folder for its code and one for its data,** both with its name, and no subspace uses another one. What all share is in `src/Shared`. One page beside the code covers a space with all its subspaces. `SpaceRulesTests` checks all of this for every place that is built, without a change to the test.
- **Red places are ready.** `SpaceMap` takes the names of the places whose tests fail. Step F7 only has to read them from the small file.
- **A space without a subspace of its own name opens its first built one.** The middle of the map, and Escape on it, open a small menu with the settings, the manual and the licenses.
- **Nothing in the engine changed.** The five subspaces needed nothing that it does not have.
- **Still weak:** the code that draws blocks and lines, `BlockPainter`, is in the game and is copied with a space. Step F16 decides whether it moves into the engine. `new` begins with the round of Starter, so about ten files had to be deleted before the first space could be built. F16 should know that too. No person has played it, and nobody has heard its sounds. The map is made for these 44 places, and its test says when another one no longer fits.

***

## The foundation round

csb agreed to this plan on 2026-12-31. After F11, csb and Claude looked at it again, and [csb's answers](#where-we-stand-after-f11) changed the order of the steps after F12. This chapter has the new order. In this chapter, "I" is Claude and "you" is csb.

**What changed after the plan was written:**

- The release of ActionRoguelite has the version 27.1.0.0, because of the new year. The steps count on from 27.1.0.1.
- One of csb's own folders in the archive is called `TheOriginalExperiments`.
- F7 also moved the page "Try the controls" out of SFXEDTR (csb, 2026-12-31).
- What F1 and F2 had to do has left this chapter, because both are done.
- The command that copies pictures is the first half of F18 and comes right after F12. F19b fills the gaps of the library. There is no version on `main` before the end of the round (csb, 2027-01-01).

### The plan on one page

**What it is.** After ActionRoguelite is released, we make the ground under our games solid before we build the next one. At the end there are four clear parts:

| Part | What it is for |
|---|---|
| **Engine** | The logic that any game can use |
| **Editors** | The effects, sounds, images and later soundtracks that any game can use |
| **Prototypes** | Games where we invent and prove new systems, which then move into the engine |
| **Common Ground** | One simple space for each system, made of blocks and lines, where everything is shown and tested together |

**The order.** It is 26 steps and about 39 hours of my work (30 to 45), one step after the other.

| Part | Steps | Hours | What you have afterward |
|---|---|---|---|
| 1. Save everything | F1, F2 | 3 | Every finished game and the old documents are safe in `SHVLCHCK_PROTOTYPES`. The big design document is split into short pages |
| 2. The new Common Ground | F3 to F7 | 7 | A map you can click, with a space for each system |
| 3. Rescue, then let go | F8 to F12, F18a | 9½ | Races, cards and painted places are in the engine. The ten old games leave the main repository, and a command copies pictures into new ones |
| 4. Make it good | F13 to F16 | 5¾ | Tidy names, no duplicates, a test that plays like a person, and a new way to start a game |
| 5. Image Editor and release | F17 to F24, with F19b | 14 | IMGEDTR works, the old way of copying is gone, and one release closes the round |

The card game Aetherfall 2b comes right after that, and then the soundtrack editor.

**What I found out.**

- We have **14,397 tests**. Yes, we still run the attack tests of Spadework and the others: about 480 tests check fighting rules that only old games use.
- The ten finished games have **2,679 tests, which is 19%**. Freezing them saves about a fifth. The larger gain is that 29% of our code no longer has to be repaired each time the engine changes.
- Of the engine's 41 libraries, **14 don't appear in Common Ground at all**, such as physics, cars, water and effects.
- Three large systems exist only in old games and must be rescued: **racing, cards and painted places**. I found two small ones as well: what each side has seen (needed for the strategy games) and first-time tips.
- The old games can't simply be deleted. The engine's tests, SFXEDTR and the automatic check on GitHub use some of their files. Step F12 takes care of that first.

**What you do.** Push after the steps, as you do now. Look at the new Common Ground after F3. Do ChatGPT's rounds at the end, and publish the downloads once more then. [Chapter 6](#6-what-csb-does-click-by-click) has the clicks.

**What you decided on December 31.**

| Question | Your answer |
|---|---|
| 1. Which systems do we rescue? | **Racing, cards, painted places, what each side has seen, and first-time tips.** Everything else stays in the archive |
| 2. When are the Mac versions built? | **You take care of them, with low priority.** F1 keeps everything they need, so they can still be built after the old games leave |
| 3. How far do I build without stopping? | **Up to and including F11. Then we stop and look at the plan again together.** We did so on 2027-01-01 |
| 4. How do we take over old code? | **We bring it up to date with what we've learned since.** We check whether the engine can do it already, then rebuild it today's way (the rule is in chapter 1) |
| 5. Where do the downloads go? | **On GitHub's Releases page,** for the engine and for the archive. The repositories only link to them, so they stop growing with every new version |
| 6. What happens between ActionRoguelite and this round? | **Only ChatGPT's code review, my fixes and the release.** Refactoring and the documentation are part of this round (F13, F14, F24) |

### 1. The systems, and where each one stands

A system isn't finished until it has its own space. A space gets subspaces only when the logic is really different, and only one level deep.

**Signs:** ✔ Common Ground shows it today (it gets rebuilt from blocks). ○ The engine has it, but it has no space. **K** ActionRoguelite has it, and its last step (K, step 125) moves it into the engine. **R** Only an old prototype has it, so it must be rescued. – Doesn't exist yet. It appears dashed on the map and comes with a later game.

There are 15 spaces with 44 places in them: 13 ✔, 14 ○, 6 K, 6 R and 5 –.

| Space | Subspaces | Libraries or source |
|---|---|---|
| 1. Moving | From above ✔, Run and jump ✔, Between areas ○, Climb and swim – | TopDown, Platforming, Travel |
| 2. Fights | From above ✔, From the side ✔, On a grid ✔, In a 3D room **K**, In turns without a map – | Fights, FightViews, Enemies, Battles, BattleViews |
| 3. The crowd | One busy space with everything at once ○ | All of them. It shows when something gets slow |
| 4. Quests and things | Quests, keys and chests ✔, Bag and things to wear **K**, Upgrades **K**, Shops – | Quests, Finds, ActionRoguelite |
| 5. Story | Talking ✔, Large people ○, Painted places **R**, First-time tips **R** | Conversations, Scenes, Well, Spoken, Call a Spade |
| 6. Cards | Deck and hand **R**, Counting cards **R**, Cards with powers – (CardGame2) | Call a Spade, Dragging |
| 7. Racing | Driving ○, A race **R** | Cars, ChaseCameras, Roads, Roadworks |
| 8. Physics | Balls and platforms ○, Floating ○, Turning obstacles – | Physics, Floating |
| 9. Levels | Maps from tiles ✔, Rooms in 3D **K**, Levels that change **K** | TileMaps, MapViews, StoryMaps, ActionRoguelite |
| 10. Light and weather | Lamps and night ○, Sky and weather ○, Water ○, Materials ○ | Graphics |
| 11. Effects | One space ○ | Effects, Particles |
| 12. Figures | Finished pictures ✔, With joints **K** | Animation, Figures, ActionRoguelite |
| 13. Sound | Music ✔, Sounds from a place ○, Voices ○ | Music, Audio, SoundMaking, Voices |
| 14. The computer's turn | Planning ✔, What each side has seen **R** | TurnPlanning, Grids, Turned Earth |
| 15. Menus | Settings and keys ✔, Saving and best results ✔, Buttons for editors ○ | Menus, SavedGames, Records, Panels |

- **Not in Common Ground at all today (14 of 41 libraries):** Cars, ChaseCameras, Dragging, Effects, Figures, Floating, Panels, Particles, Physics, Roads, Scenes, SoundMaking, Travel, Voices.
- **Used only through other libraries (9), with no space needed of their own:** Animation, Audio, Core, Graphics, Grids, Manuals, Platform, TurnPlanning, Videos. The ones that a player can see are shown inside the spaces above.
- Our five test programs (Controls, Voices, MixedScene, ManySprites, Window) do the same job as spaces. They are archived with the games, and spaces replace them.

#### How a space is built

- The player is a blue block and an enemy is a red block, with a mark that shows where each one faces. A sword is a line. An arrow, a fireball and lightning are lines from A to B.
- **The behavior is real:** an arrow flies, lightning hits at once, a fireball explodes.
- The code of a space is short and contains only what the system needs. Anything longer belongs in the engine. Suggested limit: 300 lines for each subspace (a corner may have 700 today).
- Names of pictures, sounds, effects and data start with `placeholder_`. Code never does.
- Every space has its own tests and its own page (chapter 5).
- The menu is a map that draws itself from the list of spaces: Common Ground in the middle, spaces around it, subspaces outside. Dashed means missing and red means its tests fail. A click goes in, and Escape goes back.
- The last test results are written into a small file that the map reads. If there is no file, no place is red.

#### The rule for old code

Old code is a description of what worked. It isn't something to paste in. This holds for the systems rescued in this round and for everything we take from the archive later (csb, December 31):

1. **Look in the engine first.** Can it already do this, or most of it? Then use or extend that.
2. **Read the old code for what it knows:** the rules, the numbers that felt right, and the mistakes that were already solved.
3. **Rebuild it the way we would today,** with what we have learned since: today's names, values in data files, and the engine's newer parts.
4. **Finish it like any system:** with its own tests, its own space and its own page.
5. **Write down what changed and why** in the making-of file, in a few lines.

Good numbers and data, such as how a car handles, may be taken over as they are. Old code is only kept when a look at it shows that we would write it the same way today.

#### What gets rescued

| System | From | What to read and rebuild | Who needs it next |
|---|---|---|---|
| **Racing** | Roadworks | `src/Racing` (792 lines: races, computer drivers), `src/Tracks` (377: laps, checkpoints), `src/Drawing/Instruments` (track map, speed dial), scenery beside the road (about 760) | CarRacing2 |
| **Cards** | Call a Spade | Deck, shuffling, hand, piles, turning over and moving cards, from `Showing` (1,249) and `Drawing` (1,641, which includes the room) | CardGame2 |
| **Painted places** | Well, Spoken | `PlaceShow` and `PlacePainter`, from `Showing` (753) and `Drawing` (544) | The next story game |
| **What each side has seen** | Turned Earth | `SideMemory`, `SideView` | TurnBasedStrategy2, RealTimeStrategy |
| **First-time tips** | Call a Spade | `Lessons` (171 lines) | Every game |
| **Drawing programs** | The `art/` folders of seven games | Well, Spoken 5,195 lines, Spadework 3,821, Call a Spade 2,563, Roadworks 2,324, Marble Run 522, also Turned Earth and Deep Sett | IMGEDTR, step F11 |

Clock, laps and checkpoints also exist separately in Marble Run and Spadework. Build **one** shared part from the three.

**These stay only in the archive.** Their source stays readable there, so nothing is lost:

- Digging. Four games do it in four different ways, and EndlessWorld2D will need a new one.
- Ball, paddle and bricks (Breakout, Pong), and marble courses built from pieces (Marble Run).
- Deep Sett's own inventory, quests and fights. The engine has newer ones, or gets them in step K.
- Turned Earth's battle rules, the card table's guests, the jars, and Roadworks' engine sound (CarRacing2 makes a better one).

**A suggestion for ActionRoguelite's step K:** build its new part of Common Ground from plain blocks with `placeholder_` names from the start, so that F5 doesn't have to do it again.

### 2. The tests

These are exact counts, read from a build of version 26.12.9.20: 14,397 tests in 58 test projects.

| Leaves | Tests | | Stays | Tests |
|---|---|---|---|---|
| Turned Earth | 628 | | Engine libraries | 7,640 |
| Deep Sett | 545 | | SFXEDTR | 2,577 |
| Spadework | 388 | | Commands (`new`, `export` and so on) | 502 |
| Roadworks | 290 | | ActionRoguelite | 470 |
| Call a Spade | 272 | | Samples and the guide's examples | 205 |
| Marble Run | 207 | | Shelf | 185 |
| Well, Spoken | 167 | | Common Ground | 93 |
| Breakout (Fixin') | 101 | | Starter | 27 |
| Jukebox | 59 | | Measuring | 19 |
| Pong (Paddle Duel) | 22 | | | |
| **Together** | **2,679** | | **Together** | **11,718** |

- **Time.** A full run took about 20 minutes on csb's PC on December 30, when we had 12,817 tests. I couldn't measure the time per game properly: my cloud computer has no graphics card, so its times don't count. Before F12, a full run had 14,713 tests and took 24 to 25 minutes (2026-12-31). [What step 137 settled](#what-step-137-settled) has the time after it.
- **The larger gain.** The old games, the five test programs and the games' tests are about 134,600 of our 467,800 lines of code (29%). All of them must be repaired today whenever the engine changes.
- **Size.** 1,882 of 7,353 files leave, which is 152 of 342 MB. The download of the repository gets that much smaller. A *clone* doesn't, because Git keeps the full history (408 MB). The history stays as it is, since rewriting it is risky and gains little. About 275 MB of it are game downloads, so putting them on the Releases page stops most of the growth. In F1, another 50 MB leave the folder: the downloads of SFXEDTR and Starter.
- **Honest note.** SFXEDTR and the Effects library have 4,227 tests together, more than all the old games. F14 looks for tests there that check the same thing twice, but doesn't delete any just to have fewer.
- **The rule afterward.** We test the engine, Common Ground, the editors and the newest prototype. When the next game is finished, ActionRoguelite leaves the same way.

### 3. The steps

These are [steps 126 to 151](#steps). The times are my own working time, estimated from how long the ActionRoguelite steps took (60 to 95 minutes each).

**No new `.zip` is committed.** Exports for a release go into `artifacts/for-release/<version>/`.

#### Part 1: Save everything

| Step | What happened | Status |
|---|---|---|
| **F1. Fill the archive** | [What step 126 settled](#what-step-126-settled) | Done in 27.1.0.1 |
| **F2. Shrink the documents** | [What step 127 settled](#what-step-127-settled) | Done in 27.1.0.2 |

#### Part 2: The new Common Ground

| Step | What happens | What you see or try | Model, effort | Hours |
|---|---|---|---|---|
| **F3. The map and the first spaces** | [What step 128 settled](#what-step-128-settled). Done in 27.1.0.3 | Click around on the map and fight a red block. **You judge the look** | Opus 5.6, high | 1.5 |
| **F4. A small trial** | [What step 129 settled](#what-step-129-settled). Done in 27.1.0.4 | A short table that says which way was better | Sonnet 5.6, medium | 1 |
| **F5. Fights, quests, talking** | [What step 130 settled](#what-step-130-settled). Done in 27.1.0.5 | Many more places light up on the map | Opus 5.6, medium | 1.5 |
| **F6. Worlds in 3D** | [What step 131 settled](#what-step-131-settled). Done in 27.1.0.6 | Drive a block car, let a block boat float | Opus 5.6, medium | 1.5 |
| **F7. Sound, menus, the crowd** | [What step 132 settled](#what-step-132-settled). Done in 27.1.0.7 | The whole map, with dashed places for what is missing | Opus 5.6, medium | 1.5 |

- The new Common Ground was built beside the old one, and F7 switched over. `new --like` keeps working with the old one until F23.
- Each space gets its page in the same step (chapter 5).
- F4 did not show that the new way is better on the whole. csb still said yes to F5 and everything up to F11 (2026-12-31).
- The crowd space writes down how long a frame takes. Its test fails only for a large slowdown, so that a busy PC doesn't turn it red.

#### Part 3: Rescue, then let go

| Step | What happens | What you see or try | Model, effort | Hours |
|---|---|---|---|---|
| **F8. Racing** | [What step 133 settled](#what-step-133-settled). Done in 27.1.0.8 | Race three red block cars | Opus 5.6, high | 1.5 |
| **F9. Cards** | [What step 134 settled](#what-step-134-settled). Done in 27.1.0.9 | Draw, hold and play plain cards, and a tiny game of 21 | Opus 5.6, high | 1.5 |
| **F10. Three smaller ones** | [What step 135 settled](#what-step-135-settled). Done in 27.1.0.10 | Three more places on the map | Opus 5.6, medium | 1.25 |
| **F11. Collect the images** | [What step 136 settled](#what-step-136-settled). Done in 27.1.0.11 | A page with every image we have | Opus 5.6, high | 2 |
| **F12. Let the games go** | [What step 137 settled](#what-step-137-settled). Done in 27.1.0.12 | A smaller repository, and `games/README.md` with a link to the archive | Opus 5.6, high | 2 |
| **F18a. Copy into a game, the command** | [What step 138 settled](#what-step-138-settled). Done in 27.1.0.13 | A house, a villager and a fence in a game | Opus 5.6, high | 1.25 |

- F8 to F10 follow **the rule for old code** in chapter 1. Each step starts with a short list: what the engine can already do, what gets rebuilt, and what we do differently today.
- F8 to F10: the old games aren't changed to use the new version. They stay as they are and serve as the comparison: the new space has to do everything that the old game's system did, except where the list says that we changed it on purpose.
- **After F11 we stopped,** and [csb answered](#where-we-stand-after-f11) how it goes on.
- **F12 removed the games in one commit of their own,** so that it can be undone with one click.
- **F18a came right after F12,** so that a new game can begin with real pictures, which is what the trial of F4 missed. It did not need the editor.

#### Part 4: Make it good

| Step | What happens | What you see or try | Model, effort | Hours |
|---|---|---|---|---|
| **F13. The same names everywhere** | [What step 139 settled](#what-step-139-settled). Done in 27.1.0.14 | Nothing new. Games play as before | Opus 5.6, high | 1.5 |
| **F14. One of each** | [What step 140 settled](#what-step-140-settled). Done in 27.1.0.15 | Nothing new. Games play as before | Opus 5.6, high | 1.5 |
| **F15. A test that plays like a person** | [What step 141 settled](#what-step-141-settled). Done in 27.1.0.16 | A page with pictures of every space | Opus 5.6, medium | 1.25 |
| **F16. Starting a new game** | [What step 142 settled](#what-step-142-settled). Done in 27.1.0.17 | Make a game with two spaces and turn the blue block into a real picture | Opus 5.6, high | 1.5 |

**F15: how**

- It uses SDL's own events and a virtual gamepad, so it doesn't take over the mouse or keyboard. csb can keep working.
- It walks through the map, enters every space, presses its buttons and compares the picture with the last good one.
- It runs before releases, or when csb says that the PC is free, and not with every test run. It takes pictures **of its own window only**, never of the screen.

**F16: the commands**, as they were planned. [The page about the commands](../man/Command-Line.md) has them as they are

| Command | What it does |
|---|---|
| `new MyGame` | Makes a nearly empty game: a window, a title screen, settings |
| `add fights/from-above` | Copies that space's code and its placeholders into the game |
| `swap placeholder_Arrow MagicArrow` | Puts the real resource in and changes the name everywhere |
| `placeholders` | Lists what is still a stand-in |

`export` gives a warning when placeholders are left. `AGENTS.md`, the prompt for new games, `Engine-Systems.md` and `AI-Guide.md` change to the new way here.

**After F16 there is a full test run,** but no version on `main`. The next one comes with the Image Editor, at the end of the round (csb, 2027-01-01).

#### Part 5: Image Editor and release

| Step | What happens | What you see or try | Model, effort | Hours |
|---|---|---|---|---|
| **F17. IMGEDTR opens** | [What step 143 settled](#what-step-143-settled). Done in 27.1.0.18. The library with cards, tags, search and the Reserved tab | Look through all images. **You judge the look** | Opus 5.6, medium | 1.5 |
| **F18b. Copy into a game, the button** | [What step 144 settled](#what-step-144-settled). Done in 27.1.0.19. The editor does what the command of F18a does, and can also swap a placeholder, with the code of the command `swap` | A click puts an image into a game | Sonnet 5.6, medium | 0.5 |
| **F19. Change colors** | [What step 145 settled](#what-step-145-settled). Done in 27.1.0.20. Recolor an image and save it as a new one | Make a red house blue | Opus 5.6, high | 2 |
| **F19b. Fill the gaps of the library** | [What step 146 settled](#what-step-146-settled). Done in 27.1.0.21. 26 pictures that were missing, drawn as one theme: houses, fences and walls. **Cartoons seen from above first,** then pixel art | A cartoon village on a flat map | Opus 5.6, high | 1.75 |
| **F20. Sets and the map** | [What step 147 settled](#what-step-147-settled). Done in 27.1.0.22. Pieces that belong together, such as fences. The cartoon bee also gets beating wings, because it is one picture without movements (csb, 2027-01-01) | Draw a fenced yard with a gate, and see the cartoon bee fly | Opus 5.6, medium | 1.5 |
| **F21. Your own images** | [What step 148 settled](#what-step-148-settled). Done in 27.1.0.23. Drop in a file. The New tab with Keep, Redo and Remove | Add an image of your own | Sonnet 5.6, medium | 1.25 |
| **F22. Finish IMGEDTR** | [What step 149 settled](#what-step-149-settled). Done in 27.1.0.24. Manual, cartridge, the export for Windows, website. The download is published with F24's release | It stands on the shelf | Opus 5.6, medium | 1.5 |
| **F23. The large trial** | [What step 150 settled](#what-step-150-settled). Done in 27.1.0.25. Fresh AIs make three different games in the new way. Then the old copying (`--like`) is removed | Three small games that don't look alike | Opus 5.6, medium | 1.5 |
| **F24. Closing round** | [The next step](#the-next-step). Fixes from ChatGPT's review, the full documentation, status, version, downloads, release | A release on `main` | Opus 5.6, high | 2.5 |

- F17 to F22 are steps 2 to 7 of [the IMGEDTR plan](IMGEDTR-Plan.md), which has their details. F18a is the command of its step 3.
- F19b comes before F20, because with one fence there is little to try on the map. The heroine, the honey badger and the Landlord stay Reserved for now.
- F24: when the release is out, the manual of IMGEDTR, `editors/README.md` and the release notes get the link `https://github.com/SHVLCHCK/SHVLCHCK_ENGN/releases/latest/download/IMGEDTR.zip`. Until then they say that the download comes with the next release.
- F24 follows our usual order: ChatGPT's review, Claude's fixes, a short refactoring of what is new since F14, ChatGPT's documentation, Claude's check, version, csb's push and release. The engine reference in `docs/api` (41 pages) must be written again, because many names have changed.
- F24's documentation also covers what had no documentation round before this one: the nine fight steps, the intro and ActionRoguelite.
- F24's downloads are fresh exports of **every** program that has a download: SFXEDTR, IMGEDTR, Starter and ActionRoguelite. Chapter 4 says why none may be missing.
- **One closing round for the whole foundation round**, as with ActionRoguelite.

**Afterward,** in the order that csb chose on 2027-01-01: the card game Aetherfall 2b, which is the first to start in the new way and has its own folder and repository. Then the soundtrack editor (step S1 is done, 13 steps left), perhaps other old experiments of csb's, and CarRacing2.

### 4. The archive and the downloads

#### The archive: `SHVLCHCK_PROTOTYPES`

**In the repository:**

```
README.md                 A shelf with all cartridges. A click opens a game
games/<Name>/
  README.md               Cartridge, one sentence, engine version, download link
  manual/  source/  song/
engine/
  How-to-build.md         How to open an old game again, and how to build it on a Mac
documents/
  documents-<date>.zip    The documents as they were before F2
```

**On its Releases page,** in one release called `prototypes-1`:

| File | What it is |
|---|---|
| `<Name>.zip` | The finished game for Windows, 16 files: the ten games, the five test programs and the old Common Ground |
| `<Name>-macOS.zip` | Added by csb later, one at a time |
| `engine-27.1.0.0.zip` | The engine that all these games build with |
| `engine-tools.zip` | SDL3 and the video decoders for Windows and Mac, with their licenses |

**csb's own folders.** `TheOriginalExperiments` and `TheNewExperiments` hold test games that csb made outside of our work (csb, December 31). Every step that works in this repository ignores them, wherever they are in it:

- Don't open, search, change, move or delete anything in them, and leave them out when you list or search the repository.
- Stage only the files that you added or changed yourself, by name, and never with `git add .` or `git add -A`. csb may have work of their own there that isn't committed yet.
- Don't list them in the archive's README, unless csb asks for it.
- Get the newest version from GitHub before starting, because csb adds to the repository too. If `README.md` or another file is already there, build on it and don't replace it.

**About the rest:**

- Visitors can still see and play everything we have made, as csb wants.
- A download link looks like this: `https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/releases/download/prototypes-1/DeepSett.zip`. It never changes, because this release stays as it is, apart from Mac versions being added.
- The old Common Ground goes in as a game too, with its nice pictures and its story.
- **How a prototype leaves** becomes a short checklist in the archive's README: export, copy, publish, play, rescue, move the proofs, remove, correct the links. ActionRoguelite uses it next and gets the release `prototypes-2`.

#### The engine's downloads

Each version that csb releases gets one release on the engine's Releases page. Its tag is the version, such as `27.1.0.0`, and it holds the download of every program that we still offer.

- **The links always lead to the newest version:** `https://github.com/SHVLCHCK/SHVLCHCK_ENGN/releases/latest/download/SFXEDTR.zip`. No README has to change for a new version.
- **So every release needs all downloads, with the same names.** If one is missing, its link leads nowhere. Claude puts the complete set into `artifacts/for-release/<version>/` and opens every link after csb has published.
- **Other releases must never be "latest".** This is important for `video-decoders-1`, which holds the video decoders. Its instructions already say to take that tick away.
- Mac versions are added to the same release. The READMEs link to the Releases page for them, because a direct link would lead nowhere until csb has built one.

### 5. What could go wrong

F12 took care of the first three parts of this chapter. They stay here as the list for ActionRoguelite, the next game to leave.

#### Links and lists that break when the games leave

| Place | What happens to it | Fixed in |
|---|---|---|
| `games/README.md` (82 mentions) | Becomes a shelf that links to the archive, so older links from outside still lead somewhere useful | F12 |
| Website: `docs/index.html` (16 links, made from `docs/index.json`) and the pages in `docs/html` | Links go to the archive, and the pages are made again | F12 |
| Manuals: `docs/man/README.md` (24 links), Command-Line (13), Reading-a-Run (5), Voices (4), Exporting (3) | Examples use Starter or Common Ground instead | F12 |
| `ROADMAP.md` (68), `KNOWN-ISSUES.md` (20), `DEVELOPMENT.md` (50), `AI-Guide.md` (72), `OVERVIEW.md` (4), `Inspiration.md` (11), `TROUBLESHOOTING.md`, `docs/dev/systems` | Corrected. Issues of old games move to the archive | F12 |
| `.github/status/ProjectStructure.md` (1,925 mentions) | Written again | F12 |
| `CHANGELOG.md`, release notes, making-of files | History stays as it is. Only real links change | F12 |
| The agent files (Documentation, Refactoring, Voices, Prototypes, NewGame, Fights) | "Keep earlier games building" and "copy from Common Ground" are replaced by the new rules | F12, F16 |
| `README.md` | Has no direct links to old games. Add one to the archive | F12 |
| The shelf (`editors/Shelf`) | Shows only SFXEDTR, Starter and Common Ground, so no old game disappears from it. It needs the new path of Starter's cartridge | F12 |

#### Things that still need the old games' files

Move all of these **before** removing anything in F12:

- **Starter** is in `games/prototypes`, and `new` copies it from there (`StarterCopy.StarterFolder`, which also has a rule for the deeper folder). It is no prototype, so it moves to `games/Starter`.
- **SFXEDTR**'s fighters use descriptions from `TurnedEarth/art/schemas`. The same ones are in `editors/IMGEDTR/src/schemas/from-above`. `EffectLibrary.cs` searches `games/prototypes`.
- **Engine tests** read files from Well, Spoken (Figures, Samples), Deep Sett (Enemies, Quests), Jukebox (Samples), and the Voices and MixedScene programs. The Menus, Conversations and Scenes tests use Starter's fonts. The tests of the commands export Breakout. `Shvlchck.Physics.csproj` names Marble Run's tests.
- **GitHub's automatic check** (`.github/workflows/build.yml`) exports Breakout and keeps Marble Run's recorded runs. It switches to Starter and Common Ground.
- `Shvlchck.slnx` has 27 lines for the prototypes.

#### Proof that we would lose

The recorded runs of Marble Run, Deep Sett, Spadework, Roadworks, Breakout and Pong, and `SameEnemiesTests` in Deep Sett, notice when physics, cars, jumping or enemies change by accident. The useful ones move into the tests of the matching spaces **before** the games leave. Otherwise the engine would be less safe than today.

#### Other risks

| What | What we do about it |
|---|---|
| An archived game doesn't start later | In F12, each download of the ten games and five test programs was started once from the archive, and the engine copy is unpacked, built and tried in F1 |
| A game doesn't work on the Mac | No game has been started on a real Mac so far, so this can happen. The tag `27.1.0.0` and the engine copy from F1 let us fix it later, even after the games have left |
| Renaming breaks csb's own small games | They use their own engine folder for each version, so older ones keep working |
| The new way of starting games isn't better for AIs | F4 finds that out early, and `--like` stays until F23 |
| Blocks and lines get copied into finished games | The `placeholders` list, and the warning in `export` |
| Something private gets into the public archive | `.github/development/` is left out, and every zip's file list is checked |
| A download link leads nowhere | Each release holds the complete set of downloads, and every link is opened after publishing |
| The round gets too long | After F16, everything but IMGEDTR is done and tested. csb wants the next version on `main` only with IMGEDTR, and can still change that then |

#### The page for each space

One page, always with the same three parts, stored beside the space's code:

1. **What it does,** in three sentences and one picture.
2. **Which files to change:** the data file first, then the code, then the engine library behind it.
3. **What usually goes wrong,** taken from mistakes that really happened, in our making-of files and in the trials.

A test checks that every space has its page and that the files named in it exist.

### 6. What csb does, click by click

- **After F3:** open Common Ground, click around and tell me whether you like it. Ten minutes are enough.
- **Whenever you like:** play the games of the archive for a few minutes. The list is in `ToTest.md`, so you can tick them off.
- **Whenever you like:** build the Mac versions. The steps are in the archive's `How-to-build.md`, and no step waits for them. To add one, open the release, click the pencil, drag the `-macOS.zip` into the box and click *Update release*.
- **After F17:** tell me whether you like the look of IMGEDTR.
- **After F22:** start IMGEDTR from the shelf, and tell me whether you like the cartridge that I drew.
- **F24:** ChatGPT's review and documentation, then push, merge and publish the release.

**Publish downloads,** in F24 and whenever csb wants a release:

1. Push first, and merge to `main`.
2. Open [the page for a new release](https://github.com/SHVLCHCK/SHVLCHCK_ENGN/releases/new). In the list of tags, type the version and choose *Create new tag*. The target is `main`.
3. Type the same text as the title. I give you a short description to paste.
4. Open the folder `artifacts\for-release\` with the version in File Explorer, select all files, and drag them into the box for files. Wait until all are uploaded.
5. Leave the tick at *Set as the latest release*.
6. Click *Publish release*, and tell me. I then try every link.

### 7. Settled without asking

These follow from what we agreed. Say so if you want one of them changed.

- Starter moves to `games/Starter`.
- The old Common Ground is archived like a game.
- The five test programs are archived, and spaces take over their job.
- Git's history isn't rewritten.
- The documents zip is a normal file in the archive, because it is small and never changes. Everything larger is a download on the Releases page.
- `Where-is-the-MacOS-version.md` goes away together with the committed downloads. One line in each README says the same.
- There is one release at the end, together with IMGEDTR (csb, 2027-01-01).
- The steps run one after the other, because they all change the same engine folder.

***

## Risks

These are the ones that stay after this round. [What could go wrong](#5-what-could-go-wrong) has those of the round.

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
