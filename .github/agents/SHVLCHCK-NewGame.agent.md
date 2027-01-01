---
description: The rules for starting a new game that adds features to the engine, for every model that plans or starts one.
---

<!--
  SHVLCHCK New Game Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 270101
-->

# SHVLCHCK New Game Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

**Every model that plans or starts a new game that adds features to the engine follows these rules, Claude included.** They cover what happens before the first step is built. [SHVLCHCK-Prototypes.agent.md](SHVLCHCK-Prototypes.agent.md) says how to choose, scope and build the game.

These rules are not for a game that only uses the engine. [New-Game-Prompt.md](../../docs/man/New-Game-Prompt.md) is for that, and such a game never changes the engine.

### Which kind of game is it?

| | A game that grows the engine | A game that uses the engine |
|---|---|---|
| How to tell | It has steps of its own in [Plan.md](../../docs/dev/Plan.md#steps), and the user has said yes to them | Every other game: in a folder of its own, a copy of one of our games, or in `games/` without such steps |
| A system that the engine lacks | Is built in the game first, as the plan says, and moves into the engine when [the Prototypes agent](SHVLCHCK-Prototypes.agent.md) allows it | Is never built. Stop and ask, as [Engine-Systems.md](../../docs/man/Engine-Systems.md#the-rule) says |

When it is not clear, it is a game that uses the engine. Do not write steps into the plan yourself to change that: the user decides it. A game that grows the engine builds only the new systems that its plan names. For any other one that it turns out to need, ask the user first.

**A new game copies only from [Common Ground](../../games/Spaces/docs/man/README.md),** which has none but the engine's systems. [`new`](../../docs/man/Command-Line.md#new) makes a nearly empty game, and [`add`](../../docs/man/Command-Line.md#add) copies a space into it with everything that the space needs. `new --like` still starts from a corner of the Common Ground before it. The games in [the archive](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES) have systems that are older than the engine's, such as the fights of Deep Sett, and must not be copied.

**Any system that a game uses belongs in the engine,** also a part that draws, as [AGENTS.md](../../AGENTS.md#systems-belong-in-the-engine) says. A game that grows the engine may build a new one first. Its last step moves it in, so plan that step from the start. What makes the game itself stays in the game, such as its story and how points count.

**A system's space belongs to the step that moves it into the engine.** That step gives Common Ground a small subspace that shows the system, or adds it to one that exists. Without it, the step is not done, so plan it in.

When a system moves into the engine or a library is added, bring [Engine-Systems.md](../../docs/man/Engine-Systems.md) up to date in the same change. A test fails when a library is not on it.

## Before a new game starts

Go through these in order.

1. **Finish the last game**, in this order. Nothing new starts in between. ChatGPT [works in a silo](../../AGENTS.md#chatgpt-works-in-a-silo) throughout.
   - ChatGPT does the [code review](SHVLCHCK-CodeReview.agent.md), which includes [comments that no longer match](SHVLCHCK-CodeReview.agent.md#comments-that-no-longer-match). Claude fixes what holds up.
   - Claude does a [refactoring round](SHVLCHCK-Refactoring.agent.md) of one chunk.
   - ChatGPT does the [documentation round](SHVLCHCK-Documentation.agent.md), which covers every page directly in `docs/` and [the status documents](SHVLCHCK-Documentation.agent.md#the-status-documents) too, and then the [API reference](SHVLCHCK-Documentation.agent.md#the-api-reference). Claude checks the changes, makes them in the repository and fixes the comments on the list of findings. The round includes the texts of [the start page](SHVLCHCK-Documentation.agent.md#the-start-page).
   - Claude makes [the web pages of the manuals](../../docs/dev/DEVELOPMENT.md#make-the-web-pages-of-the-manuals) and the start page again.
   - Claude makes one commit that raises the version to the next x.x.X.0, with the changelog and the release notes, once all tests pass. In [the changelog](Repository-Changelog.md#release-format), what was under `Unreleased` gets a section with that version and the date.
   - The user pushes and brings `development` into `main`. So every version on `main` ends in .0.
2. **Say what the game is for.** Name the features that the engine gains. The game stays only as big as it has to be to prove them. Rule 8 of "Rules for every step" in [Plan.md](../../docs/dev/Plan.md#rules-for-every-step) says how much to test it.
3. **Check what is already there.** Say which parts of the engine the game can use again, and whether something that stayed in an older game is now needed twice and should move into the engine. The Prototypes agent says when a feature may move.
4. **Review the reference library** in `D:\Repositories\SHVLCHCK_DEV`. Only read it: do not change, build or run anything there.
   - Bring [Reference-Catalog.md](../../docs/dev/Reference-Catalog.md) up to date: projects that are new, removed or changed, and their licenses.
   - Decide which projects would help this game, and name them in the steps that use them. We take ideas, never code, and each idea that is used goes into `docs/dev/Inspiration.md`, as "Ideas from other projects" in `AGENTS.md` says.
   - The review covers special effects too. List the effects that the game needs, check which of them SFXEDTR already has, and look in `SHVLCHCK_DEV/Effect` for ideas for the missing ones. We build our own versions. They go into the engine and into the library of SFXEDTR, so that later games can use them too, as [the four rules](#special-effects) say.
   - Ask too whether a new or changed project would improve something that the engine or an older game already has, and tell the user about each find.
   - The user decides what happens to a find. It goes into the engine as work of its own, apart from the new game, when it makes something better or faster without changing how a game plays. Older games then get it too. If it changes the feel a little, the engine offers it and each game chooses, as with the exact direction of a stick.
   - Or a new game or sequel is built around it, usually with something else that is new, and the older games stay as they are.
   - A find that has to wait goes under "To revisit" in [ROADMAP.md](../../docs/ROADMAP.md#to-revisit).
5. **Write the plan.** Describe the game in plain words, what goes into data files, and the risks. Split the work into small steps, each with a prompt, a model, an effort and the reason for both, as "Choose the model and the effort" in `AGENTS.md` and "How the steps work" in `docs/dev/Plan.md` say. The riskiest part comes early. Look into [the library of pictures](../../docs/man/Pictures.md) before you plan to draw something, and leave the Reserved ones alone unless the user asks for them. The last step adds to the library what other games could use, as [its agent file](SHVLCHCK-Pictures.agent.md) says.
6. **The user decides** the name, the idea and the open questions. Nothing gets built before the user's yes.
7. **Start clean.** The first step takes the version x.x.X.1, and each step after it is one higher. Add the plan to `docs/dev/Plan.md`, and ask for what only the user can supply, such as a cartridge or a song.

## Special effects

Every game takes its special effects from the engine and from the library of [SFXEDTR](../../editors/SFXEDTR/docs/man/README.md). These are the user's rules, word for word:

1. **Game needs a new effect** (e.g., rain): The effect is added to engine, the game references it, and SFXEDTR is updated to reference it.
2. **Game needs a new effect recipe** (drizzle, hard): The recipe is added to the game, and SFXEDTR is updated to include it.
3. **Game needs an existing effect**: The game references the effect in the engine.
4. **Game needs an existing recipe**: The game pulls the recipe from SFXEDTR.

"Pulls" means that the game gets a copy. Changing a recipe in SFXEDTR later never changes a finished game.

An effect is something the engine can do, in C# and shaders, such as a kind of part. A recipe is one file with values, such as `torch.json`. Run [`effects`](../../docs/man/Command-Line.md#effects) first to see which recipes there are and to copy one. [SHVLCHCK-Effects.agent.md](SHVLCHCK-Effects.agent.md) has the rules for making new ones.
