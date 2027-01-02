# Cards

## What it does

**Deck and hand:** a deck of 36 cards, your hand at the bottom, another hand at the top whose cards you cannot see, and three places for cards. A card fits on one of the same color or with the same number. Drag a card to a place, click the card and then the place, or use keys or a gamepad. Then the other hand lays a card too, or takes one. A card that does not fit goes back. You can take cards until your hand is full, and deal anew at any time. One key makes all movements calm.

![Three places with cards, and a red card that is carried from the hand to the first place](../../docs/man/img/deck-and-hand.png)

**Counting cards:** a small game of 21 against a dealer. Take cards until you are as close to 21 as you can get, but not above. An ace counts 1 or 11, and J, Q and K count 10. The second card of the dealer lies with its back up until you stop. Then the dealer takes cards until they have 17 or more. There is no money and no bet: a round is won, lost or even.

![The player has 21 with a 6, a 5 and a J, and the dealer has 18](../../docs/man/img/counting-cards.png)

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
| What both share: how cards look, move and sound | [placeholder_cards.json](../data/placeholder_cards.json) | [PlainCards.cs](../../../../src/Shvlchck.Placeholders/PlainCards.cs) | [Shvlchck.CardViews](../../../../src/Shvlchck.CardViews) |

**From blocks to pictures:** in the guide, [Card games](../../../../docs/man/AI-Guide.md#card-games) has all parts, and its example is a table in 3D. For flat cards with pictures, draw a [Sprite](../../../../docs/man/AI-Guide.md#draw) of a sprite sheet where [PlainCards.cs](../../../../src/Shvlchck.Placeholders/PlainCards.cs) draws blocks.

## What usually goes wrong

- **The player can read a hidden card somewhere.** Draw, count and report only what the `CardView` says, and never the `CardTable`. Here, the line at the top counts the cards of the dealer from the view.
- **The result is there before the last card.** The rules are always ahead of the picture. Wait until `Movement.IsMoving` is false.
- **Nothing is dealt at the start.** The movement begins with the cards as they lie when it is made. Deal after that.
- **Collecting and dealing look like nothing happened.** Both in the same step cancel each other out for a card that ends where it was. `PlainCards.Play` takes two actions, and does the second one when the first can be seen.
- **A carried card jumps back.** Say in each step what is carried, before the movement goes on.
- **A card falls when the game pauses.** `Rest` interrupts dragging, so that letting go of the button behind the menu drops nothing.
- **A fan of flat cards has straight numbers.** Texts cannot turn, so the spreads here have a `fan` of 0. Pictures can turn.
