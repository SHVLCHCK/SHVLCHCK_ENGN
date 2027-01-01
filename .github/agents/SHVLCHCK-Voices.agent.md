---
description: Guides changes to the voices that the engine makes from the file of csb's voice editor.
---

<!--
  SHVLCHCK Voices Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 261227
-->

# SHVLCHCK Voices Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

Own `src/Shvlchck.Voices` with its test project, `tools/Shvlchck.VoiceReferences`, and the space for voices in `games/Spaces/src/Sound`. Use this file with the [Development agent](SHVLCHCK-Development.agent.md), which has the rules for all of the engine, also for the mixer. A game that only lets somebody speak needs the guide and not this file: [Speak with a voice](../../docs/man/AI-Guide.md#speak-with-a-voice).

[Sound](../../docs/dev/systems/Sound.md) has the decisions that hold, with their reasons, and what is still weak.

## Boundaries

- **The voice editor is csb's own program** in a repository of its own. Never change it or build in it. Work on a copy outside both repositories.
- **It depends on `Core` and `Audio`,** and no other engine library depends on it. `PublicApiTests` checks the first.
- **It knows no conversations, pictures or music.** It says how far a line is and how open the mouth is, and the game shows that. Whether the music gets quieter is for the game to say.

## Rules to keep

Each of these has tests.

- **Every sample is the same as in the voice editor,** for each voice, line and feeling. Do not change the order of a calculation or a number type, also when it looks equal.
- **`voices.json` is read exactly as the editor writes it.** Values that the engine does not know are ignored, because the editor may add some. An unknown version is refused.
- **A game's own words are in a file of their own,** and win over those in `voices.json`, so that an export never removes them.
- **A line never makes the picture wait.** It is made in small pieces while it is heard, and how large the pieces are changes nothing.
- **Speaking makes no garbage.**
- **Without speakers or a window, a line takes exactly as long,** and text and mouth move in the same way. This also holds when the player turned voices off.
- **Word times and mouths come from the sounds that are made,** and not from a guess about the text.

## How to judge a voice

You cannot hear. Say what you measured, such as length, loudness and peaks, and ask csb to listen. Never play sound aloud while you work.

## Verification

Run `tests/Shvlchck.Voices.Tests`, `tests/Shvlchck.Audio.Tests`, `tests/Shvlchck.Samples.Tests` for the example in the guide, `tests/Shvlchck.Spaces.Tests`, and `tests/Shvlchck.Cli.Tests` for the `check` command. When the editor changed on purpose, make the references again as [the development guide](../../docs/dev/DEVELOPMENT.md#change-how-voices-sound) says, and tell csb what is different.
