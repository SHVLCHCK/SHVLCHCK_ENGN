---
description: Guides changes to decks, hands and piles of cards, to what each side may see, to the rules of matches, to their computer opponent, and to how cards lie and move.
---

<!--
  SHVLCHCK Cards Agent
  Copyright 2027 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 270102
-->

# SHVLCHCK Cards Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

Own `src/Shvlchck.Cards`, `src/Shvlchck.CardMatches`, `src/Shvlchck.CardOpponents`, `src/Shvlchck.CardCollections`, `src/Shvlchck.CardViews`, `src/Shvlchck.CardFaces`, `src/Shvlchck.CardMatchViews` and `src/Shvlchck.CardTables` with their test projects. Use this file with the [Development agent](SHVLCHCK-Development.agent.md), which has the rules for all of the engine. Picking cards up is [dragging](SHVLCHCK-Dragging.agent.md), which has rules of its own. A game that only uses these parts needs the guide and not this file: [Card games](../../docs/man/AI-Guide.md#card-games).

[Cards](../../docs/dev/systems/Cards.md) has the decisions that hold, with their reasons, and what is still weak.

## Boundaries

- **`Cards` depends only on `Core`, `CardMatches` only on `Cards` and `Core`, `CardOpponents` only on these three, `CardCollections` only on `CardMatches` and `Core`, `CardViews` only on `Cards`, `Core` and `Graphics`, `CardFaces` only on `Core` and `Graphics`, `CardMatchViews` on `Audio`, `CardMatches`, `CardViews`, `Cards`, `Core`, `Effects`, `Graphics` and `Particles`, and `CardTables` on `CardFaces`, `CardMatches`, `CardMatchViews`, `CardViews`, `Cards`, `Core`, `Dragging`, `Graphics` and `Music`.** `PublicApiTests` checks it. `CardMatchViews` does not know `CardFaces`: it only reads the groups, colors and grades of its file.
- **Only `CardTables` knows dragging,** because it is a finished table. Otherwise, a game connects them: it says what is carried, and answers the questions of `IDragGame` with `FindCard` and `FindPlace`.
- **`Cards` and `CardViews` know no rules.** No turns, no points, no money, and nothing that a card can do. What an ace counts belongs to the game.
- **`CardMatches` knows rules, but no game.** Every number and every limit is in the data of the game, and so are the names of kinds and keywords. No name of a card or of a game is in its code, its tests or its texts.
- **`CardOpponents` uses only public names of `CardMatches`.** So it cannot see more than a player. `InternalsVisibleTo` is there only for its tests, and never for the library.
- **`CardCollections` has no list of traits, and no words.** What only a game knows, such as a rarity, comes in as a `CardTrait`. What is wrong with a deck is a value, and the game says it.
- **`CardTables` only puts the others together.** What a second game could want without the whole table belongs in one of them. The table knows no opponent: a game gives it a function that chooses. It has no word, color or place of its own, because all of them are in the file of the table.
- **Only `CardFaces`, `CardMatchViews` and `CardTables` draw, and only `CardMatchViews` plays sounds.** It is silent when a game gives it no `MatchSounds`. `CardViews` says where each card is and what can be heard. `CardFaces` knows no faction, rarity or keyword by name: they are groups, grades and signs in the data of the game.

## Rules to keep

Each of these has tests.

- **A card is always in exactly one place,** also after thousands of random moves. So cards only move, and nothing adds or removes one.
- **Nothing that one side gets has a name for a hidden card.** That holds for `CardView`, for its moves, for `ShownCard` and for the exception texts. A new member of `CardView` must not say which card it is, or from where in a hidden hand it came.
- **The same holds for a match:** `MatchView`, its events, its refusals and the texts of its exceptions. Everybody sees the group of a shard, and nothing else about it. A new event needs the right `CardSight`.
- **A guess depends only on what the side sees.** A new value of a card that stays with it in a hidden place has to be mixed too.
- **Whatever changes a match goes through `MatchTable`,** also a power. So there is one way to destroy a card, and each one is written down and noticed.
- **An ability is only data.** A new block goes into the engine, with its entry in the schema, its check, its preparation and a card in `Data/powers.json`. A test finds a block that no card there uses.
- **A new block needs words too.** It gets a text in `CardWordsFile` or `EffectWords`, its line in `EffectPhrase`, its case in `CardTextWriter`, and a line in `CardWordsTests`. The engine has no word of its own, because every word is data of the game.
- **The text and the search for missing words go the same way.** `CardTextWriter` writes all cards once while loading, and notes each word that it did not find. So a word can never be missing later.
- **Abilities wait in one queue,** first in and first out. All that are destroyed go away before each one. `Notice` only puts abilities into the queue, and nothing takes place inside of it.
- **When its turn comes,** an ability finds its card by number and serial, because a token can be another one by then. Its side is the one of the moment when it began to wait. Its condition and its target are looked at only now.
- **What lasts is counted anew** each time somebody asks for a number, a keyword or a cost. Nothing stores the result.
- **All chance of a match goes through `MatchTable.Choose`.** The order of the questions is a promise: first the decks of side 0 and side 1, then who begins.
- **What is offered is accepted,** and what is refused changes nothing.
- **The same start and the same choices give the same match.** A change of the rules therefore breaks matches that were saved. Say so in the changelog.
- **A new block needs points too.** `LifeEffectJudge`, `CardEffectJudge` or `PlayerEffectJudge` in `CardOpponents` says what it is worth, with a line in `EffectPointsTests` and a number in `EffectNumbers` when it is a matter of taste. An opponent has no list of special cards.
- **The opponent always gives a choice that is allowed,** and ends its turn at some point. It remembers nothing between two choices.
- **How good a target is** comes from `MatchView.Judge`, with which the match itself chooses. Do not write it a second time.
- **The rules are compared with csb's old game,** and 30 recorded matches in the tests of Aetherfall 2b hold them in place. Run those tests too when a change can touch how a match goes. When they fail and the change is wanted, ask csb first. The game also has 11 matches between two opponents. They may change with the numbers of the opponent, and the test says how to save them again.
- **A deck of a player is never lost.** A file that cannot be read stays as it is, a card that is gone stays in its deck, and an unfinished deck can be saved. Saved decks are a promise: the format of `CardDecksFile` can only grow.
- **A filled deck is always one that `CheckDeck` accepts,** when the cards of the game allow it, and what was in it stays.
- **Keys find their way with `CardGrid.GetRestingPose`,** never with a card that is still moving.
- **A hidden card has no number in the picture** as soon as its back is up.
- **The same seed shuffles the same way,** on every computer. `Gather` therefore restores the order of the deck.
- **The movement never changes the game, and the rules never wait for it.** `Finish` puts everything into its place at once, but for what is carried.
- **Flat cards and cards in 3D come from the same poses.** Anything new has to work for both.
- **Everything that changes how a card looks is in its data file.** A new kind of part or a new look of a material is code, and its numbers and colors are not.
- **A state of a card is never shown by color alone.** It has a sign, a shape or a brightness too.
- **A text that does not fit is found,** with `TooLongTexts`. A game tests all of its cards with it.
- **Drawing a card makes no garbage.** What needs measuring happens in `Create`.
- **The rules never wait for the picture.** What is shown comes from the log of the match, through `ShownMatch`. Something new that one should see gets an event there, and never a look into the real match.
- **After everything was shown, the shown match is the same as the real one.** A test plays whole matches and compares both.
- **Which effect and which sound belong to what is data,** and so is each time. A new event or keyword needs no code to get them.
- **A sound is heard when its event is seen,** never more at once than the file allows, and after `Finish` only what the file marks.
- **A card never copies itself.** `AbilityTargets` leaves it out for every effect with `NeedsCopyable`, also in a group.
- **Every turn ends,** also with abilities that pay for each other. `MatchPermissions.MostThingsDone` is the limit.
- **Everything that begins also ends,** also when the match ends in the middle, and `Finish` and `Clear` work at any moment.
- **Calm pictures never shake or flash,** and still have a sign for everything.
- **A step makes no garbage,** and neither do `Look`, `CopyFrom`, `FillWithGuess` and `Do` in a copy of a match, also with abilities, because a planner calls them often.
- **Calm movements** are shorter, and nothing hops or tilts.
- **The limits of settings are written down twice,** for the schema and for settings made in code.

## Verification

Run `tests/Shvlchck.Cards.Tests`, `tests/Shvlchck.CardMatches.Tests`, `tests/Shvlchck.CardOpponents.Tests`, `tests/Shvlchck.CardCollections.Tests`, `tests/Shvlchck.CardViews.Tests`, `tests/Shvlchck.CardFaces.Tests`, `tests/Shvlchck.CardMatchViews.Tests`, `tests/Shvlchck.CardTables.Tests`, `tests/Shvlchck.Graphics.Tests` when cards are drawn in another way, `tests/Shvlchck.Samples.Tests` for the example in the guide, and `tests/Shvlchck.Spaces.Tests` for the places in Common Ground. Then look at pictures of them, made [without a window](../../docs/dev/DEVELOPMENT.md#play-a-game-without-a-window). Call a Spade, which is in the archive, has its own, older cards.
