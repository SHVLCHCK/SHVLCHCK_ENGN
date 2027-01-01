❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>How we add a game</h1>

</div>

This page tells how a new game joins the engine's repository, from the first idea to the push. It is about the games that we add to grow the engine, which we call prototypes, in `games/prototypes/`. The finished ones move into [an archive](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES) later. To make your own game with the engine, use [the prompt for AI models](../man/New-Game-Prompt.md) or [the manual](../man/README.md) instead.

**Only these games may build systems that the engine does not have.** That is what they are for: a new system grows in the game first and moves into the engine later. A game counts as one of them only when it has steps of its own in [the plan](Plan.md#steps) and csb has said yes to them. Every other game uses [what the engine has](../man/Engine-Systems.md), and stops and asks when a system is missing. That also holds for a copy of one of our games, and for a game that somebody puts into `games/` without such a plan.

"We" are csb, who runs the project, and an AI model, so far mostly Claude. The examples are from [Turned Earth](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES/tree/main/games/TurnedEarth), a turn-based strategy game. It was started before all of this was written down.

| CONTENTS |
|---|
| [Why we add games](#why-we-add-games) |
| [Before we start](#before-we-start) |
| [Choosing and planning](#choosing-and-planning) |
| [Building it in steps](#building-it-in-steps) |
| [Finishing](#finishing) |
| [Review, documentation and push](#review-documentation-and-push) |

***

## Why we add games

Every game gives the engine something new. It is only as big as it has to be to prove that the new part works, and what other games can use moves into the engine. Turned Earth brings turns, a grid and a computer opponent that plans ahead.

## Before we start

The last game is finished, reviewed and pushed. We name what the engine will gain, check which of its parts the new game can use again, and look through our reference library of other projects for ideas. We take ideas, never code, and write them down in [Inspiration.md](Inspiration.md).

The exact rules for this are in [the rules for a new game](../../.github/agents/SHVLCHCK-NewGame.agent.md).

## Choosing and planning

csb chooses the game. The AI model writes a plan: the game in plain words, what goes into data files, the risks, and a list of small steps. Each step has its prompt, a model and an effort. The riskiest part comes early. Nothing is built until csb says yes.

The plan of the game goes into [our plan](Plan.md). The chapter "The strategy game" in [the old design document](Engine-Design.md#the-history-of-the-steps) shows the whole one of Turned Earth, with what csb decided and what the AI model proposed. The first step takes the next free number, which is x.x.X.1 after a version that ends in .0, and each step after it is one higher. csb supplies what only a person can, such as a cartridge picture.

## Building it in steps

Each step is small and ends with a game that runs. It usually gets a thread of its own, so that the model starts fresh and reads what it needs. [How the steps work](Plan.md#how-the-steps-work) says which model and effort to use, and [the rules for every step](Plan.md#rules-for-every-step) say what each step must do. In short:

- The new code comes with tests, the build has no warnings, all tests pass, and the program is run.
- What was done goes into [the making-of notes](makingof), one file for each version, and the documents that the step makes out of date are brought up to date.
- The step is committed once all tests pass. csb pushes.
- csb tries what cannot be tested without a person, such as how the game feels and sounds, and says what to change.

Turned Earth was planned as steps 54 to 63. It began as a small battle in which one person led both sides, and got digging, a computer opponent and the giant honey badger one step at a time. Pictures, story, menus and music come in later steps than the rules.

## Finishing

The game is listed in [the list of games](../../games/README.md) with its manual, and later with a download. Parts that another game would use move into the engine, and the game switches to them. In the same step, [Common Ground](../../games/Spaces/docs/man/README.md) gets a small subspace that shows the new system. It is the one game that others copy from, so it has to know everything that the engine can do. [The Prototypes agent](../../.github/agents/SHVLCHCK-Prototypes.agent.md) says when a part is ready to move.

## Review, documentation and push

Before the next game starts, the work goes through three rounds. ChatGPT [works in a silo](../../AGENTS.md#chatgpt-works-in-a-silo) in all of them: on its own copy of the repository, handing over a zip with its changes and the reasons, which Claude checks and makes in the repository.

1. A [code review](../../.github/agents/SHVLCHCK-CodeReview.agent.md) by another AI model, so far ChatGPT. It reports what it found, and Claude checks each finding and fixes what holds up.
2. A [refactoring round](../../.github/agents/SHVLCHCK-Refactoring.agent.md), which cleans up one chunk of the repository without changing anything for a player. Claude or ChatGPT can do it.
3. A [documentation round](../../.github/agents/SHVLCHCK-Documentation.agent.md) by ChatGPT, which brings the documentation up to date, including every page directly in `docs/` and the [status documents](../../.github/agents/SHVLCHCK-Documentation.agent.md#the-status-documents) in `.github/status/`. It comes after the cleanup, so that the documents describe the cleaned-up code. ChatGPT then brings the [API reference](../../.github/agents/SHVLCHCK-Documentation.agent.md#the-api-reference) up to date. After the documentation round, Claude makes [the web pages of the manuals](DEVELOPMENT.md#make-the-web-pages-of-the-manuals) and the start page again.

Then one commit raises the version to the next x.x.X.0, with the changelog and the release notes. In [the changelog](../CHANGELOG.md), what was under `Unreleased` gets a section with that version and the date, as [its rules](../../.github/agents/Repository-Changelog.md#release-format) say. csb pushes and brings `development` into `main`, and the next game or editor starts with x.x.X.1. So every version on `main` ends in .0. csb decided this on 2026-12-28.

***

❰ [Back to repository main page](../../README.md)
