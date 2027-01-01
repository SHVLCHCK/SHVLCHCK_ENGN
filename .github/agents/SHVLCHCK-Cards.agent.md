---
description: Guides changes to decks, hands and piles of cards, to what each side may see, and to how cards lie and move.
---

<!--
  SHVLCHCK Cards Agent
  Copyright 2027 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 270101
-->

# SHVLCHCK Cards Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

Own `src/Shvlchck.Cards` and `src/Shvlchck.CardViews` with their test projects. Use this file with the [Development agent](SHVLCHCK-Development.agent.md), which has the rules for all of the engine. Picking cards up is [dragging](SHVLCHCK-Dragging.agent.md), which has rules of its own. A game that only uses these parts needs the guide and not this file: [Card games](../../docs/man/AI-Guide.md#card-games).

[Cards](../../docs/dev/systems/Cards.md) has the decisions that hold, with their reasons, and what is still weak.

## Boundaries

- **`Cards` depends only on `Core`, and `CardViews` only on `Cards`, `Core` and `Graphics`.** `PublicApiTests` checks it.
- **Neither knows dragging.** A game connects them: it says what is carried, and answers the questions of `IDragGame` with `FindCard` and `FindPlace`.
- **Neither knows a game.** No turns, no points, no money, and nothing that a card can do. What an ace counts belongs to the game.
- **They draw nothing and play no sound.** `CardViews` says where each card is and what can be heard.

## Rules to keep

Each of these has tests.

- **A card is always in exactly one place,** also after thousands of random moves. So cards only move, and nothing adds or removes one.
- **Nothing that one side gets has a name for a hidden card.** That holds for `CardView`, for its moves, for `ShownCard` and for the exception texts. A new member of `CardView` must not say which card it is, or from where in a hidden hand it came.
- **A hidden card has no number in the picture** as soon as its back is up.
- **The same seed shuffles the same way,** on every computer. `Gather` therefore restores the order of the deck.
- **The movement never changes the game, and the rules never wait for it.** `Finish` puts everything into its place at once, but for what is carried.
- **Flat cards and cards in 3D come from the same poses.** Anything new has to work for both.
- **A step makes no garbage,** and neither do `Look`, `CopyFrom` and `FillWithGuess`, because a planner calls them often.
- **Calm movements** are shorter, and nothing hops or tilts.
- **The limits of settings are written down twice,** for the schema and for settings made in code.

## Verification

Run `tests/Shvlchck.Cards.Tests`, `tests/Shvlchck.CardViews.Tests`, `tests/Shvlchck.Samples.Tests` for the example in the guide, and `tests/Shvlchck.Spaces.Tests` for both places in Common Ground. Then look at pictures of both, made [without a window](../../docs/dev/DEVELOPMENT.md#play-a-game-without-a-window). Call a Spade has its own, older cards and does not use these libraries.
