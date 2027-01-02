# Cards

## What it does

**Deck and hand:** a deck of 36 cards, your hand at the bottom, another hand at the top whose cards you cannot see, and three places for cards. A card fits on one of the same color or with the same number. Drag a card to a place, click the card and then the place, or use keys or a gamepad. Then the other hand lays a card too, or takes one. A card that does not fit goes back. You can take cards until your hand is full, and deal anew at any time. One key makes all movements calm.

![Three places with cards, and a red card that is carried from the hand to the first place](../../docs/man/img/deck-and-hand.png)

**Counting cards:** a small game of 21 against a dealer. Take cards until you are as close to 21 as you can get, but not above. An ace counts 1 or 11, and J, Q and K count 10. The second card of the dealer lies with its back up until you stop. Then the dealer takes cards until they have 17 or more. There is no money and no bet: a round is won, lost or even.

![The player has 21 with a 6, a 5 and a J, and the dealer has 18](../../docs/man/img/counting-cards.png)

**Cards with powers:** a match against the computer, in which every card has rules of its own. You both have 12 life and the same deck with two of each of the 12 cards. Each turn, you can turn one card of your hand into a coin, and coins pay for the others.

- **Blocks** stay on the table. They attack the other side, and can stop its attackers. A new one waits for a turn first, unless it is Quick.
- **The flag** makes all your blocks stronger as long as it stands.
- **Tricks** do something once. Mortar mends a block and you, and Rocket hits a block or the other side.
- **The answer** Gust can be played only while you are attacked.

Signs on the cards stand for four powers: Quick, High, Thick and Bubble. Point at a card for a moment, and it is shown large and explains them. Play with the mouse, with keys or with a gamepad. You win when the other side has no life left.

![Both sides have a flag and blocks on the table. The player aims the answer Gust at a Boulder that attacks](../../docs/man/img/cards-with-powers.png)

## Which files to change

Change the data first. Most ideas need nothing else.

| To change | Data | Code | Engine |
|---|---|---|---|
| **Deck and hand:** which cards there are | [placeholder_deck.json](../data/cards/deck-and-hand/placeholder_deck.json) | None | [Shvlchck.Cards](../../../../src/Shvlchck.Cards) |
| **Deck and hand:** where the deck, the hands and the places are, and how many cards are dealt | [placeholder_deck-and-hand.json](../data/cards/deck-and-hand/placeholder_deck-and-hand.json) | [DeckAndHandFile.cs](DeckAndHand/DeckAndHandFile.cs) | [Shvlchck.CardViews](../../../../src/Shvlchck.CardViews) |
| **Deck and hand:** which card fits, and what the other hand does | None | [MatchingCards.cs](DeckAndHand/MatchingCards.cs) | [Shvlchck.Cards](../../../../src/Shvlchck.Cards) |
| **Deck and hand:** dragging, clicks and keys | The same file, at `dragging` | [DeckAndHandSpace.cs](DeckAndHand/DeckAndHandSpace.cs) | [Shvlchck.Dragging](../../../../src/Shvlchck.Dragging) |
| **Counting cards:** 21, what an ace counts, and when the dealer stops | [placeholder_counting-cards.json](../data/cards/counting-cards/placeholder_counting-cards.json), at `rules` | [CountingRound.cs](CountingCards/CountingRound.cs) | None, because these are the rules of this game |
| **Counting cards:** which cards there are | [placeholder_deck.json](../data/cards/counting-cards/placeholder_deck.json) | None | [Shvlchck.Cards](../../../../src/Shvlchck.Cards) |
| **Counting cards:** the words, and where the cards lie | [placeholder_counting-cards.json](../data/cards/counting-cards/placeholder_counting-cards.json) | [CountingFile.cs](CountingCards/CountingFile.cs), [CountingSpace.cs](CountingCards/CountingSpace.cs) | [Shvlchck.CardViews](../../../../src/Shvlchck.CardViews) |
| **Cards with powers:** which cards there are, what they cost and what they can do | [placeholder_cards.json](../data/cards/cards-with-powers/placeholder_cards.json), and the decks in [placeholder_card-decks.json](../data/cards/cards-with-powers/placeholder_card-decks.json) | None | [Shvlchck.CardMatches](../../../../src/Shvlchck.CardMatches) |
| **Cards with powers:** life, coins, the kinds of cards and the names of the powers | [placeholder_card-rules.json](../data/cards/cards-with-powers/placeholder_card-rules.json) | None | [Shvlchck.CardMatches](../../../../src/Shvlchck.CardMatches) |
| **Cards with powers:** the words on the cards | [placeholder_card-words.json](../data/cards/cards-with-powers/placeholder_card-words.json) | None | [Shvlchck.CardMatches](../../../../src/Shvlchck.CardMatches) |
| **Cards with powers:** how carefully the computer plays | [placeholder_card-opponent.json](../data/cards/cards-with-powers/placeholder_card-opponent.json) | None | [Shvlchck.CardOpponents](../../../../src/Shvlchck.CardOpponents) |
| **Cards with powers:** what a card looks like | [placeholder_card-faces.json](../data/cards/cards-with-powers/placeholder_card-faces.json), with the signs in [placeholder_card-signs.json](../data/cards/cards-with-powers/placeholder_card-signs.json) | None | [Shvlchck.CardFaces](../../../../src/Shvlchck.CardFaces) |
| **Cards with powers:** where everything lies, and what the table and its buttons say | [placeholder_card-table.json](../data/cards/cards-with-powers/placeholder_card-table.json) | [CardMatchSpace.cs](CardsWithPowers/CardMatchSpace.cs) | [Shvlchck.CardTables](../../../../src/Shvlchck.CardTables) |
| **Cards with powers:** effects and sounds of what happens | [placeholder_match-effects.json](../data/cards/cards-with-powers/placeholder_match-effects.json) | None | [Shvlchck.CardMatchViews](../../../../src/Shvlchck.CardMatchViews) |
| **Cards with powers:** the names of the players, the deck, and the sounds of the buttons | [placeholder_cards-with-powers.json](../data/cards/cards-with-powers/placeholder_cards-with-powers.json) | [CardsWithPowersFile.cs](CardsWithPowers/CardsWithPowersFile.cs) | None |
| What the first two share: how cards look, move and sound | [placeholder_cards.json](../data/placeholder_cards.json) | [PlainCards.cs](../../../../src/Shvlchck.Placeholders/PlainCards.cs) | [Shvlchck.CardViews](../../../../src/Shvlchck.CardViews) |

**A new card with powers** needs only data: an entry in the file of the cards, a place in the deck, and words if it does something that no other card does. `check games/Spaces` names what is missing.

**From blocks to pictures:** in the guide, [Card games](../../../../docs/man/AI-Guide.md#card-games) has all parts, and its example is a table in 3D. For flat cards with pictures, draw a [Sprite](../../../../docs/man/AI-Guide.md#draw) of a sprite sheet where [PlainCards.cs](../../../../src/Shvlchck.Placeholders/PlainCards.cs) draws blocks. The cards with powers have one sign for each color instead. Give `MatchCardLooks` a `FindPicture`, and a part with `"picture"` in the file of their faces, and each card shows a picture of its own.

## What usually goes wrong

- **The player can read a hidden card somewhere.** Draw, count and report only what the `CardView` says, and never the `CardTable`. Here, the line at the top counts the cards of the dealer from the view.
- **The result is there before the last card.** The rules are always ahead of the picture. Wait until `Movement.IsMoving` is false.
- **Nothing is dealt at the start.** The movement begins with the cards as they lie when it is made. Deal after that.
- **Collecting and dealing look like nothing happened.** Both in the same step cancel each other out for a card that ends where it was. `PlainCards.Play` takes two actions, and does the second one when the first can be seen.
- **A carried card jumps back.** Say in each step what is carried, before the movement goes on.
- **A card falls when the game pauses.** `Rest` interrupts dragging, so that letting go of the button behind the menu drops nothing.
- **A fan of flat cards has straight numbers.** Texts cannot turn, so the spreads here have a `fan` of 0. Pictures can turn.
- **A new card cannot be read or has no text.** Every effect needs words in the file of the words. The game says which one is missing when it starts.
- **Nobody wins for a long time.** Blocks that are strong in defense stop each other. Give attack more than health, or add cards that hit the other side.
- **The large card covers a button.** It is at the left for cards on the right, and the other way around. Keep the buttons below it, or give it another place at `reading`.
