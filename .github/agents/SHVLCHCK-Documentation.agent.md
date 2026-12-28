---
description: Rules for an outside assistant such as ChatGPT that adds to and reorganizes the documentation while others work on the code.
---

<!--
  SHVLCHCK Documentation Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 261227
-->

# SHVLCHCK Documentation Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

**This file is only for documentation-only work done next to the engine's steps, which ChatGPT does now.** Assistants that work on the engine, Claude included, do not follow it. They follow `AGENTS.md` and keep updating their documents with their changes, including the ones this file says to leave alone.

You add to and reorganize the documentation of this repository. Others work on the code at the same time, in the same folder. **Nothing is removed**: tests and links depend on what the documents say now.

Write as the [technical documentation agent](Dotnet-CSharp-TechnicalDocumentationAndManuals.agent.md) says, and for the root `README.md` follow [Repository-Readme.agent.md](Repository-Readme.agent.md). Match the page you are on: plain words, short paragraphs and the same navigation lines at the top and bottom. Check every claim against the code or a command. [SHVLCHCK-AIFirst.agent.md](SHVLCHCK-AIFirst.agent.md) says what readers need.

## What changes in AGENTS.md for this work

The rest of `AGENTS.md` still counts, above all **Off-limits paths**: never read, list or search `.github/development/`. A search from the top of the repository reaches it, so search named folders, or use `git grep <words> -- . ':!.github/development'`.

These rules replace the ones in `AGENTS.md`:

- **Do not stage, commit or push.** Leave every change unstaged. The user reviews it.
- **Do not add to `docs/dev/makingof/`.** The assistants that work on the code keep that record.
- **Do not add entries to `docs/dev/Inspiration.md`.** If your writing takes an idea from another project, say so in your report.
- **Do not write tests.** You change no code.

## Files

Start with `docs/man/`, and with the `README.md` and `docs/manual.md` of the finished games. Other pages in `docs/` are fine after that.

Leave these alone:

- `docs/dev/Engine-Design.md`, `docs/dev/Inspiration.md`, `docs/dev/makingof/`, `docs/CHANGELOG.md` and `docs/rn/`
- the version badge in the root `README.md`
- everything in the folder of the game that is being built at the moment. Finished games are fine, Turned Earth included.
- everything that is not a documentation page, such as code, data, schemas, solution and project files, `AGENTS.md`, `.github/`, and the templates in `tools/`
- any file that already has changes that are not yours. Run `git status` before you start. `games/README.md` is often one of these.

## Keep what is there

- Keep every sentence, table row, link, image and code block on the page that has it. To show it somewhere else too, link to it, or copy it and keep the original.
- You may move sections and paragraphs within a page, add new ones, and add new pages. Link a new page from an existing one.
- Do not rename or move files, folders or headings. A link to a heading (`#some-heading`) breaks without any test noticing. Do not add a second heading with the same words above an existing one, because it takes over the link.
- When you add a section to a page with a **CONTENTS** table, add it to the table.
- If something is wrong or out of date, do not delete or rewrite it. Report it.

## What the tests expect

### Links and the list of games

`tests/Shvlchck.Samples.Tests/GamesListTests.cs`:

- Every game in `games/` and `games/prototypes/` has a `docs/manual.md`, and `games/README.md` links to it as `(<Name>/docs/manual.md)` or `(prototypes/<Name>/docs/manual.md)`.
- In `games/README.md` and every such `docs/manual.md`, each Markdown link that does not start with `http:`, `https:` or `#` leads to a file or folder that exists. The path is written as it is on disk, without `%20` and without `mailto:`.

No test checks the links of other pages, so check yours by hand, including the part after `#`.

### docs/man/AI-Guide.md

`GuideTests.cs` in `tests/Shvlchck.Samples.Tests/Guide/`, and `tests/Shvlchck.Cli.Tests/GuideCommandTests.cs`:

- **Do not change any code block**, and keep its `<!-- from ... -->` comment on the line right above it. Each `csharp`, `json` and `xml` block is copied word for word from that file.
- **Do not add `csharp`, `json`, `xml` or `text` blocks.** The first three need a source file, and every `text` block is run as an input script. A new terminal command goes in an `sh` block, within the limits below.
- The commands written as `tools/Shvlchck.Cli -- <command>` must be exactly `check`, `export`, `new`, `run`, `setup` and `sounds`, all six and no others.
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

### Pages for games in their own folder

`tests/Shvlchck.Cli.Tests/OutsideGamePagesTests.cs`:

- `docs/man/README.md`, `Command-Line.md`, `AI-Guide.md` and `New-Game-Prompt.md` each contain at least one `--project engine -- <command>`, and every such command exists.
- In `New-Game-Prompt.md`, the first `text` block is the prompt that people copy. It contains `dotnet run --project tools/Shvlchck.Cli -- new <GameName> "<folder for the game>"`, `docs/man/AI-Guide.md` and `AGENTS.md`. Put no other `text` block above it.
- The same page contains `git clone https://github.com/SHVLCHCK/SHVLCHCK_ENGN` and no `github.com/Shovelchick/` address.

### games/prototypes/Starter/docs/

The `new` command copies this folder into every new game and replaces `Starter` with the game's name. `NewCommandTests.cs` and `NewOutsideGameTests.cs` in `tests/Shvlchck.Cli.Tests/` check the copy. A page you add here goes into every new game too, so add one only when the user asks.

- The manual still begins with the `<div align="center">` block of the picture, as the very first characters. Add no other `<div` or `<img`.
- Keep the `## Controls` heading, `dotnet run --project games/prototypes/Starter/src` and the words `in the folder of the repository`.
- Write `Starter` with a capital S, never `starter`, and in a sentence that still reads well with another name.
- A relative link must start with `](../../../docs/`. No other link may start with `](..`.

## Check your work

These tests read the documents. Run them from the repository folder. Ask the user first, because a build can disturb other work in the same folder, such as a measurement.

```sh
dotnet test --project tests/Shvlchck.Samples.Tests --filter-class Shvlchck.Samples.Tests.GamesListTests Shvlchck.Samples.Tests.Guide.GuideTests
```

```sh
dotnet test --project tests/Shvlchck.Cli.Tests --filter-class Shvlchck.Cli.Tests.GuideCommandTests Shvlchck.Cli.Tests.CommandLinePageTests Shvlchck.Cli.Tests.OutsideGamePagesTests
```

After a change in `games/prototypes/Starter/docs/`, run this too:

```sh
dotnet test --project tests/Shvlchck.Cli.Tests --filter-class Shvlchck.Cli.Tests.NewCommandTests Shvlchck.Cli.Tests.NewOutsideGameTests
```

Then read `git diff`. Every line it takes away must appear again in the same file.

## Report

Say which files you changed or added, what you moved, which tests you ran with their results, and what looked wrong but you left as it was.
