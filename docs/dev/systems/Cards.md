❰ [Back to the engine design](../Engine-Design.md)

<div align="center">

  <img src="../../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Cards</h1>

</div>

The engine has what every card game needs: a deck, hands and piles, what each side may see, cards that are dealt, move and turn over, and dragging them to places. For a game like a trading card game, it also has the rules: turns, costs, fights, reactions, keywords, tokens, and abilities that a data file puts together. It writes the text of each card from them, has a computer opponent that plays them, and has what a page for building decks needs.

## Libraries

| Library | What it does | Uses |
|---|---|---|
| `Shvlchck.Cards` | A deck from a file, shuffling, a table on which each card is in one place, and what one side may see of it | `Core` |
| `Shvlchck.CardMatches` | A match between two sides, from data files: turns, shards, fights, reactions, keywords, tokens, abilities, the text of each card, ready-made decks, and what each side can do and may know | `Cards`, `Core` |
| `Shvlchck.CardOpponents` | A computer player for any match, with what it likes in a data file | `CardMatches`, `Cards`, `Core` |
| `Shvlchck.CardCollections` | Looking for cards, changing a deck with undo, filling it, and the saved decks of a player | `CardMatches`, `Core` |
| `Shvlchck.CardViews` | Where cards lie in a hand, a row, a pile or a grid that scrolls, and how they are dealt, move and turn over, flat or in 3D | `Cards`, `Core`, `Graphics` |
| `Shvlchck.CardFaces` | What a card looks like: frames, a picture, texts that fit, signs, numbers and marks, from a data file | `Core`, `Graphics` |
| `Shvlchck.CardMatchViews` | Shows a match one event after the other, with movements, effects and sounds, and a data file says which of them belong to what | `Audio`, `CardMatches`, `CardViews`, `Cards`, `Core`, `Effects`, `Graphics`, `Particles` |
| `Shvlchck.CardTables` | The finished table for a match: it puts the others together, draws the table, and turns what a player presses into choices. Places, looks and texts are in a data file | `CardFaces`, `CardMatches`, `CardMatchViews`, `CardViews`, `Cards`, `Core`, `Dragging`, `Graphics`, `Music` |
| `Shvlchck.Dragging` | Moves things to places with the mouse, clicks, keys and a gamepad | `Core` |
| `Shvlchck.Graphics` | Has the soft movements: values, turns and poses that follow a goal | `Core`, `Platform` |

## Public names

- **Cards:** `CardDeck`, `CardKind`, `CardsFile`, `CardSeries`, `SingleCard`, `CardTable`, `CardPlace`, `CardSight`, `CardView`, `CardMove`
- **CardMatches, the data:** `CardRulesFile` with `DeckRules`, `EmptyDeck`, `HandRules`, `TurnRules`, `ShardRules`, `CardKindRules`, `FullRow` and `CardWorthRules`, `CardSetFile`, `CardEntry`, `CardKeyword`, `KeywordSet`, `CardCatalog`, `PrintedCard`, `DeckMistake`, `DeckMistakeKind`
- **CardMatches, abilities:** `CardAbility` with `MomentAbility`, `UsedAbility` and `AlwaysAbility`, `AbilityMoment`, `AbilityCondition`, `AbilityCount`, `CardEffect` with a type for each effect, such as `DamageEffect`, `LastingEffect` with `LastingStrength`, `LastingKeyword` and `LastingCost`, `EffectTarget`, `CardTarget`, `LastingTarget`, `AffectedPlayer`
- **CardMatches, words and decks:** `CardWords`, `CardWordsFile` with `JoinWords`, `MomentWords`, `PriceWords`, `TurnWords`, `CountWords`, `EffectWords`, `TargetWords`, `KindWords`, `LimitWords` and `CountedText`, `CardDecksFile`, `DeckEntry`
- **CardMatches, a match:** `CardMatch`, `MatchStart`, `SavedMatch`, `IMatchChance`, `MatchChoice`, `MatchChoiceKind`, `MatchTarget`, `MatchBlock`, `MatchRefusal`, `MatchPhase`, `MatchEnd`, `MatchPlaces`, `MatchView`, `MatchJudge`, `MatchCard`, `MatchShard`, `MatchEvent`, `MatchEventKind`, `ShownMatch`
- **CardOpponents:** `CardOpponent`, `CardOpponentFile` with `FirstHandNumbers`, `ShardNumbers`, `ShardCardNumbers`, `PlayNumbers`, `PlayKindNumbers`, `EffectNumbers`, `FightNumbers` and `ReactionNumbers`
- **CardCollections:** `CardSearch`, `CardTrait`, `CardOrder`, `DeckDraft`, `DeckLine`, `DeckFiller`, `DeckFillingFile`, `DeckShelf`, `ShelfDeck`
- **CardViews:** `CardMovement`, `ShownCard`, `CardGrid`, `CardGridSettings`, `CardSpread`, `CardSize`, `CardMovementSettings`, `CardEvent`, `CardEventKind`, `CardCamera`, `FlatCard`, `CardActs`, `CardActSettings`
- **CardFaces:** `CardPainter`, `CardFace`, `CardFaceContent`, `CardFaceNow`, `CardNumber`, `CardNumberState`
- **CardFaces, the data:** `CardFacesFile` with `CardStyle`, `CardNumberLooks`, `CardNumberLook`, `CardMark` and `CardShadow`, `CardPart` with `CardReliefPart`, `CardPicturePart`, `CardTextPart`, `CardTextBlock` and `CardSignsPart`, `CardPartNeed`, `CardTextSource`
- **CardMatchViews:** `MatchShow`, `MatchEffects`, `MatchSounds`, `IMatchTable`, and the data: `MatchEffectsFile` with `MatchPace`, `MatchEffectEntry`, `MatchEffectOfGroup`, `MatchBeat`, `MatchEffectUse`, `MatchSoundSettings`, `MatchSoundEntry`, `MatchSoundUse`, `MatchEffectPlace`, `MatchEffectGroup`, `MatchEffectWord` and `MatchEffectSide`
- **CardTables:** `CardMatchTable`, `MatchCardLooks`, `MatchCardPrint`, `TableInput`, `TableWish`, `TableSound`, `TableSpot`, for pages of a game `TablePage`, `TableList`, `TableButton`, `TableButtonNames`, `TablePointer`, `TableWriter`, `TableButtonPainter`, `LargeCardPainter` and `CardTilt`, for tests `CardTablePlayer`, and the data: `CardTableFile` with `TableSide`, `TableBar`, `TableArea`, `TableStone`, `TableCardPage`, `TableTexts`, `TableEventText` and `TableMusicLimits`
- **Dragging:** `DragAndDrop`, `IDragGame`, `IDragMap`, `DragInput`, `DragKind`, `DragResult`, `DragEnd`, `DragSettings`
- **Soft movements, in Graphics:** `SmoothedValue`, `SmoothedTurn`, `SmoothedPose`, `Pose`, `BlendedValue`

## Decisions that hold

**The table**

- **The rules know no picture, and no game.** A game gives the table a list of places and moves cards between them. What an ace counts belongs to the game.
- **A card is a number, and only moves.** So none gets lost or is there twice.
- **Each card has a sight of its own:** everybody, its owner or nobody. It usually comes from its place, but one card of a dealer can lie with its back up beside open ones.
- **One side gets a `CardView`, in which a hidden card is null.** The picture and a computer player get only this, so a secret cannot get out by mistake. `FillWithGuess` makes a table that could be the real one, for the planner.
- **The table writes down the way of each card, but not which card it was.** So the picture needs no history of the game, and a card from a hidden hand comes from its middle.
- **Gathering restores the order of the deck,** so that the same seed always deals the same cards.

**Matches**

- **A library of its own,** so that a game with plain cards does not carry the rules. Everything that a game can choose is in its data, and the code has no name of any game.
- **What is printed on a card is in the match, not in the `CardDeck`.** All cards of that deck are called `card`. So nobody who has a `CardView` can look up what the other side has in its deck.
- **Tokens are free cards that wait in a place outside of the match.** A token takes the one that was unused for the longest time, and goes back there when it leaves. So a card still is in exactly one place, a copy of the match makes no garbage, and a picture has time to show how a token leaves before its number comes back. `Serial` tells two tokens with the same number apart.
- **All chance goes through `IMatchChance`:** the shuffles and who begins. A test can answer in its place. A copy gets chance of its own, so trying things out tells nothing about what will really come.
- **The place of the shards has the sight of its owner.** Their group goes out only through `MatchView` and the event, so `Shvlchck.Cards` did not need a new kind of sight.
- **A match has its own guess.** `CardTable.FillWithGuess` would give one side the cards of the other. This one deals the hidden cards of each player only among their own places, and each shard gets a card of its group. It begins with an order that depends only on what the side sees, or else many guesses could tell how the cards really lie. What is printed on the hidden cards also gets new numbers, because in a deck that was not shuffled, the numbers say the order.
- **One class for each job:** `MatchPermissions` says what is allowed, `MatchTable` does each single thing in one way, `MatchFight` and `MatchTurns` say what comes when, and `MatchState` only holds everything. Abilities change the match through `MatchTable` too.
- **Abilities come in at one place, `MatchPowers`.** `Notice` says what happened and puts abilities into a queue. `Settle` works through it, first in and first out, and removes the dead before each one. After 5,000 it stops, and an event says so.
- **A side can play 100 cards and use 100 abilities in a turn, both counted together.** A price that comes back from another ability would otherwise let a computer player go on forever, because each choice is allowed and worth it. `CardAbilityCheck` refuses an ability that pays for itself directly. Ways around over other cards are too many to find while loading, so the limit is in the match. No usual turn comes near it.
- **An ability is made of fields that the schema checks,** and not of a little language in a string. So an editor can offer the blocks, and each mistake has a line and a column. There is one type for each effect, so that an effect has only the values that mean something for it.
- **Abilities are in the same library as the rules,** because a match with cards that only fight needs the queue for nothing else. Games with plain cards carry neither.
- **A game cannot add a block in code.** What no block can say becomes a new block, so that the schema, the check and the choice of targets know it too.
- **Abilities are read once into arrays, and a target is a number.** So a copy in which the computer tries things out makes no garbage.
- **What a card is worth is data, and what an effect makes of it is code.** `TargetChooser` chooses a target when no player does. The worth of keywords and kinds belongs to the game, because their names do, and it changes when the game is balanced. That damage should destroy the best card that it can destroy is the same in every game.
- **The engine writes the text of a card, and the game has the words.** So a text cannot disagree with what happens, and the engine has no word of its own. All texts are written once while loading. What is missing then is a mistake, and the same code finds it, so no list of needed words can get old.
- **Words are fields with names, and not patterns for whole abilities.** Each part has its place, such as the price before the effects. That is enough for English. A language that puts the parts in another order may need more.
- **Words for targets, moments and kinds are lists,** because their names are values of the schema there, which an editor offers. Words for keywords and tokens are groups, because the game gives the names.
- **A deck in a file counts each card once with its number,** and is checked with the same `CheckDeck` that a page for building decks will use.
- **`check` finds the files of a card game by their schemas.** The cards, words and decks belong to the closest rules in their folder or above it. It uses the same loaders as a game.
- **A waiting ability knows its card by number and serial, and keeps what was printed on it.** The number of a token that is gone can belong to another one when its turn comes.
- **A player who names a wrong target gets one answer, whatever was wrong.** So the refusal says nothing about a hidden card.
- **All damage of a round is worked out before any of it is dealt.** The match still ends with the first hit that takes the last life, so the order of the hits can decide.
- **Whether a card can be copied is a choice of its kind,** `cannotBeCopied`. Such a card is no target for an ability that copies, also when that ability does something else to it first. Without this, a copy of a card of which there is only one takes the place of its original.
- **A card that is taken over finds its room as a played one does,** with `HasRoom` and `MakeRoom`. It is outside of the match while the oldest one leaves for it. So its abilities do not see that, as those of a card from the hand would not.
- **The rules were compared with those of csb's first Aetherfall,** in 30,000 matches and after every choice. 30 of them are in the tests of Aetherfall 2b. They fail when a change of the engine lets a match go in another way.

**The computer opponent**

- **It is a library of its own, so that it cannot cheat.** It can use only the public names of `CardMatches`, and there is no way from a `MatchView` to what it hides. The compiler makes sure of it, also for later changes. A test adds the rest: in hundreds of situations, it chooses the same when everything hidden is dealt anew. And a game without an opponent does not carry it.
- **It gives points and does not look ahead,** like the one of csb's first Aetherfall. So a choice takes about 0.01 ms, and a game can ask between two pictures. A planner that tries choices in a guess is still possible with the same view.
- **What the match knows about the worth of cards and targets comes from it,** through `MatchView.Judge`. So the opponent and an ability that chooses by itself agree, and nothing is there twice.
- **Numbers of taste are data, and logic is code.** When to keep a hand or what a drawn card is worth is in `CardOpponentFile`. Whether a fight kills is not. Each number has a usual value, so a new game needs no file.
- **A game can give its cards labels,** and the file says how much longer a card with a label stays in the hand. That is how rarity counts, without the engine knowing the word.
- **What depends on life is a share of the life at the start,** so the same numbers fit a game with 10 life and one with 50.
- **Eight mistakes of the original opponent are not copied,** because they would be strange in other games. [The making-of](../makingof/R27.01.01.06.md) lists them. Everything else was compared in 6,000 matches, and is the same.

**Looking for cards and building decks**

- **A library of its own, which draws nothing.** It needs the rules for what a deck may have, and no picture. A game with fixed decks does not carry it. The grid is only places of cards, so it is in `CardViews`, and typing is for any game, so `TextEditor` is in `Core`.
- **The engine has no list of traits.** Kind, group, cost and keywords come from the rules, and a game adds what only it knows, such as a rarity. So no name of a game is in the library.
- **All of the chosen keywords have to be on a card, and only one of the chosen kinds.** A card can have several keywords, so somebody who chooses two wants both.
- **A deck that is open is a `DeckDraft`, and a deck that is kept is a `DeckEntry`,** the same type as in `CardDecksFile`. So there is one format, and a player could send a deck to somebody.
- **One file for each deck, called by a number.** A damaged file costs one deck and not all. The title is only inside, so it can have any signs, and two decks can share one.
- **Nothing is lost silently.** A file that cannot be read stays and keeps its number, and a card that the game no longer has stays as a line. Both are said.
- **Filling follows a wanted deck and not rules about good cards.** Each card gets points for a cost and a kind that are still missing, for its worth, which the rules know already, and for what it shares with the others. All weights are data. In Aetherfall 2b, filled decks win about half of their matches against ready-made ones.
- **Mistakes and obstacles are values.** The words for them belong to the game.
- **`GetRestingPose` is for keys.** While a grid scrolls, its cards pass other things on the page, and a quick press to the side went to one of those.

**Showing cards**

- **One library serves flat cards and cards on a table in 3D.** All that is hard is the same for both: who sets off when, soft ways, turning over, which card is which after a hidden move, and what lies above what. Each card is a `Pose` on a table in space. A 3D game draws that pose. `FlatCard` turns it into a flat picture with a middle, a turn and a size, which gets narrow while the card turns over, and `CardCamera` finds cards below the mouse in both. Two libraries would have had two copies of the rest.
- **Neither library knows dragging.** The game says in each step what is carried.
- **`Finish` ends all movements but that of a carried card,** so a dropped card flies from the mouse and does not jump back first.
- **Many cards set off within a limited time.** The pauses get shorter when a whole deck is collected.
- **A hidden card forgets its number** as soon as its back is up.

**The faces of cards**

- **A library of its own, which knows no rules, no match and no deck.** It gets words, numbers and names of signs. So a game with any rules can use it, and so can a page with a collection.
- **The whole design is data:** a face is a list of parts on a card, from the lowest to the highest. A game gets a new design without new code. What a part can be is code: something raised, the picture, a text or a row of signs.
- **Groups and grades only change what names mean.** A part says "the rim in the color metal", and the grade says what rim and metal are. So there is one list of parts and not one for each faction and rarity.
- **Texts are measured once, when a face is created.** The letters get smaller in steps until the text fits. `TooLongTexts` says what does not fit at all, so a test can go through all cards of a game.
- **The usual look of a card and what is so at this moment are two things:** `CardFace` and `CardFaceNow`. So drawing makes no garbage.
- **A state is never only a color.** The file has a sign for each state of a number, and marks can add parts with other shapes.
- **Cards are drawn from back to front, each one as a whole,** with `BeginTogether`.

**Showing a match with effects**

- **The rules never wait, and the picture is behind.** `ShownMatch` is a second state of the match, which takes one event after the other from the log of the real one. So the table, the numbers and the life are as they were at that moment, and a player can choose at any time. `Finish` catches up at once.
- **It writes what one side may see,** from the same log as everything else. A hidden card has no name in it either.
- **The last step takes the state of the real match.** So a mistake on the way can never stay, and a test compares both after whole matches.
- **The order of showing is in the engine,** because every card game with these rules needs it. Which effect, how long and how large are data. The effects belong to the game.
- **Three libraries share the work.** `CardMatches` knows when, `CardViews` with `CardActs` knows how a card moves, and `CardMatchViews` connects them with the effects. So a game without effects can still use the first two.
- **`CardActs` changes a pose and owns none.** `CardMovement` still decides where a card belongs, and a rush or a landing lies on top of it.
- **Both hits of a fight are one moment.** The log has one after the other. `MatchClash` finds what belongs together, and the rest waits until the attacker is back.
- **A whole card is a picture when something acts on it.** `CardStandIn` draws it once into a `DrawnPicture`. So any effect with a look can burn, break or hide it, and the card in the rules can be gone long before.
- **One effect has variants, and not seven copies.** `EffectVariant` gives a group its colors and a few values while loading. A group may also name a file of its own.
- **A keyword says when it did something,** with `KeywordWorked` in the log. A picture could not find that out by itself, such as for armor that stopped the last point of damage.
- **An effect that goes on by itself is ended when it arrives.** A tail of light has no end of its own. A file with such an effect that never flies is a mistake.
- **Calm means no shaking and no flash at all,** and not only less, because so much happens in a match.
- **All effects are drawn once with the first picture, far too small to be seen.** The graphics card prepares itself for each style when it is drawn first, which stopped the first fight for up to 2 seconds.

- **Sounds are in the same file and the same library as the effects.** They wait for the same moment and ask for the same conditions. In a library of their own, each game would have to bring the two together again, and would play a sound when the rules decide instead of when one sees it.
- **A limit is part of the system.** One spell can hit 14 cards. So a number of sounds at once, an importance for each, and a time in which the same one is not heard again belong to every card game.
- **What was skipped stays silent.** Otherwise 20 sounds would come at once when a player does not wait. Only what the file marks, such as the end of the match, is heard.
- **The sounds choose with random numbers of their own,** so they never change a match.

**The finished table**

- **It came from a game, which still looks and plays the same with it.** Recorded matches and saved pictures of Aetherfall 2b were compared before and after, pixel by pixel.
- **A library of its own, above all the others.** A game with a table in 3D, or one that shows a match in its own way, does not need it. What such a game could still want is in the library below it.
- **The whole table is one file.** Places, looks, colors, texts, refusals and the lines of the log are data, so a second game needs no code for them. The place `cards/cards-with-powers` in Common Ground has other kinds of cards, other places and plain boxes with the same code.
- **The player is always at the bottom, as side 0.** The other side is a function that chooses, so the library knows no opponent, and two players at one screen are not possible.
- **Mouse, keys and gamepad press the same spots.** A `TableSpot` is a card, a player, a pile or a button. The pointer finds it from a place on the screen or from a direction, and `MatchControl` knows only spots. So whatever can be clicked can also be reached with keys.
- **The table says what the player wants and plays no sound for it.** `TableWish` and `TableSound` leave it to the game what comes after a match and how a button sounds.
- **The parts for buttons and texts are public,** because a game has pages beside the table, such as for choosing a deck. They should look the same and work the same.
- **`CardTablePlayer` plays whole matches in tests.** Every card game needs such a test, and the order in which buttons come and go is knowledge of the table and not of a game.
- **Pages for choosing and building decks stay in the game for now.** Only one game has them. They move when a second game needs them.

**Dragging**

- **It is a library of its own,** because most games never drag anything. It knows no cards and no table. A game answers its questions through `IDragGame`.
- **The place of the mouse decides which place is meant,** not the middle of the thing. The thing stays below the mouse where it was grabbed.
- **Only one of the six ways to end a drag changes something.** The others are: refused, let go elsewhere, left the window, interrupted, and taken back. Leaving the window ends it at once.
- **A press that hardly moves is a click.** The thing stays picked up, and the next click puts it down.
- **Keys and a gamepad go through the things, then through the places that accept the chosen one.** With `IDragMap` they go in four directions, also from one grid to another.
- **A second click on a place means the place,** when it accepts what is carried. So two things can change places.
- **Distances are shares of the height of the picture.** A recorded drag plays the same in a window of another size.

**Movement**

- **Movement only follows the rules, and nothing waits for it.** A card is played at once, and the picture comes a moment later.
- **What must stay secret has no name in the picture.** A hidden hand is a number of cards without names.
- **Calm movements** take less of the time, and nothing hops, tilts or shakes.

**Pictures of cards**

- **The picture on a card can live.** That is `LivingPictures` on the page [Drawing](Drawing.md), because title screens and portraits use it too.
- **Keep the edges of all cards in one color.** Smaller copies of a picture mix neighbors at the edges.
- **A picture with clear pixels makes everything that uses it see-through.** It is then drawn later and throws no shadow. So a sheet with cards has no clear pixels.

## What is still weak

- Nobody has dragged a card of the engine with a real mouse or a gamepad. Common Ground and the example in the guide were only played by tests.
- The page for building decks of Aetherfall 2b is the only one so far, and nobody has used it with a real gamepad. What it draws and how its buttons lie is in that game, because a second one would have to show what they share.
- `DeckFiller` does not know which cards work well together, apart from what they share, such as a keyword.
- The text of a card is plain: no colors or bold words, and no changed numbers during a match. Nobody has tried the words in another language than English.
- `randomOtherAlly` has one text for all cards. "Another random ally" would be wrong on a spell, and "a random ally" does not say that it is never the card itself.
- An ability has one chosen target and no choice between effects, and it cannot ask the player something in the middle. No ability lets a player look at cards and take one.
- The choice of a target looks only at the first effect that has one.
- A card never copies itself, as csb decided on 2027-01-02. Two cards that copy an ally can still copy each other, so together they can fill a row. Any other ability may choose its own card when nobody else is there, such as one that makes an ally stronger.
- The opponent has one strength. It does not plan a turn, never puts two blockers on one attacker, and does not foresee shields or cards that survive once. What makes a card stronger goes to the first own creature, because all have the same points.
- A match always has two sides, one attack in each turn, and shards as the only way to pay. Reactions are possible only against an attack.
- The pause for a reaction tells the attacker that the other side can play one. The first Aetherfall does the same.
- A guess does not remember a card that everybody saw when it went back to a hand.
- Matches were played on a table by tests only, with the mouse, keys and a gamepad that a program pressed. csb has not played one yet.
- A lasting ability writes no event when it ends or begins to hold for a card. While several things are shown, such a number can be a moment behind.
- A show works only on a flat table seen from straight above.
- csb has not judged the effects and sounds of Aetherfall 2b yet. The sounds were only measured.
- The movement of cards in a game without `MatchShow` plays nothing. `CardViews` says what can be heard, and the game plays it.
- Places lie still: no hand that scrolls and no table that turns. A table cannot be saved as it is.
- Flat texts cannot turn, so the plain cards of Common Ground lie in straight rows.
- Call a Spade has its own, older cards. It is in the archive.
- One thing is carried at a time, to places from a list. A list does not scroll by itself meanwhile.
- Soft movements have no fixed end time and no curve to choose, and they hop only upward.

## Read next

- [The space Cards](../../../games/Spaces/src/Cards/README.md) in Common Ground, to see a deck with a hand and a tiny game of 21
- [Card games](../../man/AI-Guide.md#card-games), [Drag things to places](../../man/AI-Guide.md#drag-things-to-places) and [A value that follows a goal](../../man/AI-Guide.md#a-value-that-follows-a-goal) in the guide, and the manual [Dragging](../../man/Dragging.md)
- The rules for changing [cards](../../../.github/agents/SHVLCHCK-Cards.agent.md), and [dragging and soft movements](../../../.github/agents/SHVLCHCK-Dragging.agent.md)

**History:** steps 2 to 9 of Aetherfall 2b, in their making-of files [2](../makingof/R27.01.01.02.md), [3](../makingof/R27.01.01.03.md), [4](../makingof/R27.01.01.04.md), [5](../makingof/R27.01.01.05.md), [6](../makingof/R27.01.01.06.md), [7](../makingof/R27.01.01.07.md), [8](../makingof/R27.01.01.08.md) and [9](../makingof/R27.01.01.09.md), step 134 (F9), in [its making-of](../makingof/R27.01.00.09.md), and steps 64, 67, 70, 119, 125 (K), in [the old design document](../Engine-Design.md#the-history-of-the-steps).

***

❰ [Back to the engine design](../Engine-Design.md)
