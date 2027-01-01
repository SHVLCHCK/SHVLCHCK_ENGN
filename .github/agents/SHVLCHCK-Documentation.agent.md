---
description: Rules for an outside assistant such as ChatGPT that brings the documentation and the API reference up to date in its own copy of the repository.
---

<!--
  SHVLCHCK Documentation Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 270101
-->

# SHVLCHCK Documentation Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

**This file is only for documentation-only work done next to the engine's steps, which ChatGPT does now.** Assistants that work on the engine, Claude included, do not follow it. They follow `AGENTS.md` and keep updating their documents with their changes, including the ones this file says to leave alone.

You bring the documentation of this repository up to date: you correct it, add to it and reorganize it. You [work in a silo](../../AGENTS.md#chatgpt-works-in-a-silo), while others work on the code in the real repository.

Write as the [technical documentation agent](Dotnet-CSharp-TechnicalDocumentationAndManuals.agent.md) says, and for the root `README.md` follow [Repository-Readme.agent.md](Repository-Readme.agent.md). Match the page you are on: plain words, short paragraphs and the same navigation lines at the top and bottom. Check every claim against the code or a command. [SHVLCHCK-AIFirst.agent.md](SHVLCHCK-AIFirst.agent.md) says what readers need.

## What changes in AGENTS.md for this work

The rest of `AGENTS.md` still counts, above all **Off-limits paths**: never read, list or search `.github/development/`. A search from the top of the repository reaches it, so search named folders, or use `git grep <words> -- . ':!.github/development'`.

These rules replace the ones in `AGENTS.md`:

- **Work in your own copy**, such as a local clone, and never change, stage, commit or push anything in the real repository. A clone has only what is committed. If you are asked to work on changes that are not, copy those files into it.
- **Do not add to `docs/dev/makingof/`.** The assistants that work on the code keep that record.
- **Do not add entries to `docs/dev/Inspiration.md`.** If your writing takes an idea from another project, say so in your report.
- **Do not write tests.** You change no code.

## Files

The documentation round covers:

- every manual, as [Manuals](#manuals) says, and the `README.md` of the finished games. Start with these.
- the texts of [the start page](#the-start-page)
- every page directly in `docs/`
- everything in `.github/status/`, as [the status documents](#the-status-documents) says

Other pages in `docs/` are fine after that.

Leave these alone:

- `docs/dev/Engine-Design.md`, `docs/dev/Plan.md`, `docs/dev/systems/`, `docs/dev/Inspiration.md`, `docs/dev/makingof/` and `docs/rn/`
- the released sections of `docs/CHANGELOG.md`, unless one is wrong. New lines go under `Unreleased`, as [the changelog agent](Repository-Changelog.md#release-format) says.
- the version badge in the root `README.md`
- everything in the folder of the game that is being built at the moment. Finished games are fine. Those in the archive get no more changes.
- everything that is not a documentation page, apart from `docs/index.json`, such as code, data, schemas, solution and project files, `AGENTS.md`, `.github/` (apart from [the status documents](#the-status-documents)), and the templates in `tools/`

## Manuals

**Every documentation round reviews every manual in the repository.** A manual is a `docs/man/` folder, which [starts at its `README.md`](../../AGENTS.md#manuals): the engine's, and that of every game in `games/` and `games/prototypes/`, every editor in `editors/` and anything added later. A new manual counts without being added to a list here. Only the manual of the game that is being built at the moment waits, as below.

Read each one as somebody who has never seen the program, and correct its text: what is wrong, unclear or missing, such as a step that seems obvious only to whoever built it. Pictures and animations that our own programs make stay as they are. When one is wrong or missing, say so in your report.

## The start page

`docs/index.html` links to the web pages of every manual. Every documentation round reviews its texts too, which are in `docs/index.json`: the introduction, the headings and the sentence about each page of the engine's manual. Read each sentence as somebody who has not opened the page yet: it says in one short line what the page is for. Change only the words in the quotes after a colon. Add a sentence under `enginePages` for a new page, named after its file without `.md`, and take out that of a page that is gone.

Do not change `docs/index.html` or the pages in `docs/html/`. Claude makes them again after the review.

## Keep what is there

- Keep every sentence, table row, link, image and code block that is still true on the page that has it. To show it somewhere else too, link to it, or copy it and keep the original.
- You may move sections and paragraphs within a page, add new ones, and add new pages. Link a new page from an existing one.
- Do not rename or move files, folders or headings. A link to a heading (`#some-heading`) breaks without any test noticing. Do not add a second heading with the same words above an existing one, because it takes over the link.
- When you add a section to a page with a **CONTENTS** table, add it to the table.
- If something is wrong or out of date, correct or remove it in your copy, and give the reason. Check it against the code first.

## The API reference

`docs/api/` is the reference for people and models who make games with the engine: what a type does, what its members expect and what goes wrong. The manual and the AI guide teach how to build things, so link to them instead of repeating them.

**Here these rules replace others in this file.** In `docs/api/` you may rewrite, move and remove whatever the code has made wrong, and add pages without linking them from outside the folder. Change nothing outside it in this round.

### What is in it

- `README.md`: what the reference is, a table of the libraries with a sentence and a link for each, and the commit that the pages were last checked against.
- A page for each library in `src/` that has public types, named after it, such as `Shvlchck.Audio.md`. Split a very large library into pages with clear names.

A library's page begins like [the manual](../../docs/man/README.md), with a link back to the main page and the small logo. Then it has:

1. What the library is for, in two or three sentences, and which other libraries it needs.
2. A table of its public types with a sentence each.
3. A section for each public type: what it is, how a game gets one, and its public constructors, properties, methods, events and enum values, with parameters, return values, units, allowed ranges, defaults and exceptions. Say when it must be disposed, must not be kept or works only at certain moments.
4. A short example for each important type.
5. Links to the source file, and to where the manual or the AI guide uses the type.

### Rules

- **The code is the truth.** The `///` comments are your main text. Where a comment and the code disagree, describe what the code does and report the difference.
- **Never invent.** Where something is not clear, write "Unclear:" and the question.
- **Public members only**, and the protected members that a game overrides, such as those of `Game`, of the libraries in `src/`. Not the games, editors, tools or tests.
- **Examples use only members that exist.** Prefer shortened examples from the [AI guide](../../docs/man/AI-Guide.md), which tests check. Mark an example that you could not compile as not compiled.
- Use plain, short sentences, explain technical words where they first appear and leave out marketing. Links are relative.

### Before each release

Do this after the documentation round, before the version goes up.

1. Read in `docs/api/README.md` which commit the pages were last checked against.
2. Compare the public types and `///` comments in `src/` between that commit and now.
3. Change only the pages that need it. Add pages for new libraries, and take out what no longer exists.
4. Check every link, also the part after `#`.
5. Write the commit that you worked from into `docs/api/README.md`.
6. Hand over a zip with the `docs/api/` folder and, beside it, `FINDINGS.md`, which never goes into the repository.

`FINDINGS.md` names that commit, gives the reason for each change and lists the pages that you removed, the public types that you left out and why, the places where a comment and the code disagree, everything marked "Unclear:", the examples that you did not compile and whatever confused you.

## The status documents

`.github/status/` holds documents about where the project stands and how it fits together. The documentation round brings every document in that folder up to date with the code and the plan.

In your copy you may rewrite, move and remove whatever is out of date there. Never read `.github/development/`.

## What the tests expect

### Links and the list of games

`tests/Shvlchck.Samples.Tests/GamesListTests.cs`:

- Every game in `games/` and `games/prototypes/`, and every editor in `editors/`, has a `docs/man/README.md`, and `games/README.md` or `editors/README.md` links to it as `(<Name>/docs/man/README.md)` or `(prototypes/<Name>/docs/man/README.md)`.
- The `README.md` of a manual, the engine's too, links to every other page in its `docs/man/` folder.
- In `games/README.md`, `editors/README.md` and every page of the manuals of games and editors, each Markdown link that does not start with `http:`, `https:` or `#` leads to a file or folder that exists. The path is written as it is on disk, without `%20` and without `mailto:`.

No test checks the links of other pages, so check yours by hand, including the part after `#`.

### docs/man/AI-Guide.md

`GuideTests.cs` in `tests/Shvlchck.Samples.Tests/Guide/`, and `tests/Shvlchck.Cli.Tests/GuideCommandTests.cs`:

- **Do not change any code block**, and keep its `<!-- from ... -->` comment on the line right above it. Each `csharp`, `json` and `xml` block is copied word for word from that file.
- **Do not add `csharp`, `json`, `xml` or `text` blocks.** The first three need a source file, and every `text` block is run as an input script. A new terminal command goes in an `sh` block, within the limits below.
- The commands written as `tools/Shvlchck.Cli -- <command>` must be exactly `add`, `check`, `effects`, `export`, `new`, `pictures`, `placeholders`, `run`, `setup`, `sounds` and `swap`, all eleven and no others.
- Do not write any new `--word` anywhere on the page, not even in prose. Every one must be an option that `help` lists, except `--project`, `--record` and `--play`.
- The example game is `StarCatch`. Keep that name, and add no game with it.
- Do not start a line with `<!-- from ` anywhere else.

### docs/man/Command-Line.md

`tests/Shvlchck.Cli.Tests/CommandLinePageTests.cs`:

- Every command that `help` lists has a heading that is exactly `## <command>`, and an example line that starts with `dotnet run --project tools/Shvlchck.Cli -- <command>`, with no spaces before it.
- No line may start that way with a command that does not exist.
- Every option that `help` lists is explained, written as `` `--option <value>` ``.

To see the commands and options:

```sh
dotnet run --project tools/Shvlchck.Cli -- help
```

### docs/man/Engine-Systems.md

`OutsideGamePagesTests.cs`: every library in `src/` has a row that begins with its name in backticks, such as `| `Shvlchck.Cards``.

### The manuals of the editors

`ManualTests.cs` in `tests/Shvlchck.SFXEDTR.Tests/` and `tests/Shvlchck.IMGEDTR.Tests/` compare these manuals with the editors:

- **A word in bold is the name of something on the screen,** written exactly as there. Use bold for nothing else.
- Every page ends with its link back to the manual, and every picture in the folder is shown once, with a text of more than 15 characters that says what one sees.
- In the manual of SFXEDTR, each message that the editor can show is explained, and every key is in the table.
- `Every-Value.md` and `Every-Mistake.md` of SFXEDTR and [Pictures.md](../../docs/man/Pictures.md) of the engine are written by programs. Do not change them. If one is wrong, say so in your report.

### Pages for games in their own folder

`tests/Shvlchck.Cli.Tests/OutsideGamePagesTests.cs`:

- `docs/man/README.md`, `Command-Line.md`, `AI-Guide.md` and `New-Game-Prompt.md` each contain at least one `--project engine -- <command>`, and every such command exists.
- In `New-Game-Prompt.md`, the first `text` block is the prompt that people copy. It contains `dotnet run --project tools/Shvlchck.Cli -- new <GameName> "<folder for the game>"`, `docs/man/AI-Guide.md` and `AGENTS.md`. Put no other `text` block above it.
- The parts `ONLY THE ENGINE'S SYSTEMS:`, `SPECIAL EFFECTS:` and `PICTURES:` of that prompt are compared line by line with the instructions of a new game. Leave them as they are, and say in your report what should change.
- The same page contains `git clone https://github.com/SHVLCHCK/SHVLCHCK_ENGN` and no `github.com/Shovelchick/` address.

### games/Starter/docs/

Starter is an example that stays as it is. Since version 27.1.0.17, the `new` command copies `games/Blank/docs/` into every new game, and replaces `Blank` with the game's name. `NewCommandTests.cs` and `NewOutsideGameTests.cs` in `tests/Shvlchck.Cli.Tests/` check the copy. The rules below hold for both folders. A page that you add to Blank goes into every new game too, so add one only when the user asks.

- The manual still begins with the `<div align="center">` block of the picture, as the very first characters. Add no other `<div` or `<img`.
- Keep the `## Controls` heading, `dotnet run --project games/Starter/src` and the words `in the folder of the repository`.
- Write `Starter` with a capital S, never `starter`, and in a sentence that still reads well with another name.
- A relative link that leaves the game must lead to the engine's `docs/` folder, such as `](../../../../../docs/` from `docs/man/`. A link to another page of the manual is just its name. No other link may start with `](..`.

## Check your work

These tests read the documents. Run them from the folder of your copy. Ask the user first, because a build takes the computer's time and can disturb other work, such as a measurement.

```sh
dotnet test --project tests/Shvlchck.Samples.Tests --filter-class Shvlchck.Samples.Tests.GamesListTests Shvlchck.Samples.Tests.Guide.GuideTests
```

```sh
dotnet test --project tests/Shvlchck.Cli.Tests --filter-class Shvlchck.Cli.Tests.GuideCommandTests Shvlchck.Cli.Tests.CommandLinePageTests Shvlchck.Cli.Tests.OutsideGamePagesTests
```

After a change in `games/Starter/docs/`, run this too:

```sh
dotnet test --project tests/Shvlchck.Cli.Tests --filter-class Shvlchck.Cli.Tests.NewCommandTests Shvlchck.Cli.Tests.NewOutsideGameTests
```

Then read `git diff`. Every line it takes away must appear again in the same file, or have its reason in your report.

## Report

Hand over one zip with every file that you changed or added, at its path in the repository, and `CHANGES.md` beside them, which never goes into the repository. It names the commit that you worked from, gives the reason for each change, and lists what you removed or moved, the tests that you ran with their results, and what you could not check.

Claude reviews the changes against the engine and makes them in the repository.
