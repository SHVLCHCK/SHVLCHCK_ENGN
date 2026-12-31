---
description: Guides changes to the libraries for games seen from above, which are walking and finding a way, going between areas, saved games and conversations.
---

<!--
  SHVLCHCK Seen From Above Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 261230
-->

# SHVLCHCK Seen From Above Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

Own `src/Shvlchck.TopDown`, `src/Shvlchck.Travel`, `src/Shvlchck.SavedGames`, `src/Shvlchck.Conversations`, `src/Shvlchck.MapViews` and `src/Shvlchck.StoryMaps`, and the test project of each. Use this file with the [Development agent](SHVLCHCK-Development.agent.md), which has the rules for all of the engine, and with the [Game Data agent](SHVLCHCK-GameData.agent.md) for the formats of files. A game that only uses these libraries needs [the guide](../../docs/man/AI-Guide.md#games-seen-from-above) and not this file.

Deep Sett proved them. [What step 35 settled](../../docs/dev/Engine-Design.md#what-step-35-settled) has the reasons for how somebody walks, [step 37](../../docs/dev/Engine-Design.md#what-step-37-settled) for the way finder, [step 39](../../docs/dev/Engine-Design.md#what-step-39-settled) for areas and saved games, [step 40](../../docs/dev/Engine-Design.md#what-step-40-settled) for conversations, and [step 46](../../docs/dev/Engine-Design.md#what-step-46-settled) for the libraries.

## Boundaries

- **None of the first four knows another.** `TopDown` depends on `Core` and `TileMaps`, `Travel` and `SavedGames` only on `Core`, and `Conversations` on `Core`, `Graphics` and `Menus`. `PublicApiTests` checks it. 
- **`StoryMaps` connects** maps, conversations, chests and quests, so that these need not know each other.
- **`MapViews` only draws.** It knows maps and figures, and no fight, story or battle. `FightViews` and `BattleViews` build on it.
- **A game names each one in its project,** so that other games do not carry it.
- **They know no story.** A fact, a mark and a kind of change are only names. Things and quests are in `Shvlchck.Finds` and `Shvlchck.Quests`, and fights and enemies in `Shvlchck.Fights` and `Shvlchck.Enemies`, which the [Fights agent](SHVLCHCK-Fights.agent.md) owns.
- **They play no sound of their own, load no area and open no window.** They say what happened, such as `HasNewWords`, and the game does the rest.

## Rules to keep

Each of these has tests.

- **The same steps give the same result.** Everything counts steps and never looks at a clock. A walker's place comes from a `TileBox`, so it is made of whole numbers.
- **Walking and finding a way make no garbage** after they were created.
- **Every saved game that a released version wrote still loads.** The file of the first version in `GameMemoryTests` must never change. A change to the format needs a new version, and a way to read the old one. A game that uses nothing new goes on writing the older version, byte for byte.
- **A damaged file or a full disk never stops a game.** The slot says that it is unreadable, and the file is kept.
- **A conversation that passes the check can always be finished.** A new kind of way or condition needs its part in `ConversationWaysCheck`. Between `ways` the player cannot choose, so all of them have to lead to an end.
- **A conversation knows no voices.** The game hands `ConversationBox.Step` how many characters were spoken. Without that number, every game types its text as before.
- **`ConversationPlace` can be in saved games.** The names of parts and the counting of lines from 0 must not change.
- **The schema in `schemas/conversation.schema.json` comes from the C# records.** A test says how to save it again.
- **Every mistake in a file has its file, line and column,** and all of them come at once.

- **A fence always gets the piece that its neighbors ask for.** `MapFencesTests` goes through all 16 cases, walls and gates.
- **`MapOrder` sorts without garbage,** and two at the same height always come in the same order.

## Verification

Run the tests of the library, `tests/Shvlchck.Samples.Tests` for the examples in the guide, and `tests/Shvlchck.DeepSett.Tests`. For a change to walking, compare `artifacts/recorded-runs/DeepSett.txt` and `DeepSett-fight.txt` from before and after, as [the development guide](../../docs/dev/DEVELOPMENT.md#change-the-parts-for-games-seen-from-above) says.
