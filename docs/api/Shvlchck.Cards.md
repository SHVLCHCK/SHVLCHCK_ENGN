❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Cards</h1>

</div>

Tracks cards in decks, hands and piles. Give each player a view that hides the cards they cannot see. It uses [Shvlchck.Core](Shvlchck.Core.md).

| Type | What it does |
| --- | --- |
| [CardDeck](#carddeck) | All cards of a game, wherever they are now. |
| [CardKind](#cardkind) | What is printed on a card. |
| [CardMove](#cardmove) | That a card went from one place to another, as everybody at the table saw it. |
| [CardPlace](#cardplace) | A place for any number of cards, such as a deck, a hand, a pile or a row on the table. |
| [CardSeries](#cardseries) | Cards that go through the same numbers in several groups, such as the four suits of a usual deck. |
| [CardSight](#cardsight) | Who can see what is printed on a card. |
| [CardTable](#cardtable) | All cards of a game and where they are. |
| [CardView](#cardview) | What one side sees of a `CardTable`. |
| [CardsFile](#cardsfile) | Which cards a deck has. |
| [SingleCard](#singlecard) | A card with a name of its own, such as a joker or a card with a power. |

## CardDeck

[Source](../../src/Shvlchck.Cards/CardDeck.cs) · [AI guide](../man/AI-Guide.md#a-deck-and-a-table)

`sealed class CardDeck`

All cards of a game, wherever they are now. Everything else names a card by its number in this deck, from 0. Two cards of the same kind have different numbers, because they are two things. It never changes. Where the cards are is in a `CardTable`.

Load it with `CardDeck.Load`.

| Member | What it does |
| --- | --- |
| `CardDeck(IEnumerable<CardKind> cards)` | Makes a deck in code. Most games load it from a file with `Load`. `cards` — What is printed on each card. The same kind can be there several times. `ArgumentException` — Thrown when there are no cards, or more than 1000. `ArgumentNullException` if `cards` is null. |
| `int Count { get; }` | Gets how many cards there are. |
| `CardKind this[int card] { get; }` | Gets what is printed on a card. `card` — The number of the card, from 0. The index must be from 0 through `Count - 1`. An invalid index throws `IndexOutOfRangeException`. |
| `static CardDeck Load(GameData data, string fileName)` | Reads a deck from a file, and finds what does not fit together. `data` — The game's data. `fileName` — The file, such as `cards.json`. `ShvlchckException` — Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how to correct them. **Returns** The deck, with its cards in the order of the file. `ArgumentNullException` if `data` is null. |

Given `GameData data`.

```csharp
var deck = CardDeck.Load(data, "cards.json");
var first = deck[0];
```

## CardKind

[Source](../../src/Shvlchck.Cards/CardKind.cs) · [AI guide](../man/AI-Guide.md#card-games)

`sealed record CardKind(string Name, string? Group = null, int? Number = null)`

What is printed on a card. What it does or how much it counts is a matter of the game. `Name` — Its name, such as `red-7` or `joker`. `Group` — The color, the suit or the family that it belongs to, or null when it has none. `Number` — Its number, or null when it has none.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## CardMove

[Source](../../src/Shvlchck.Cards/CardMove.cs) · [AI guide](../man/AI-Guide.md#card-games)

`readonly record struct CardMove(int From, int? FromIndex, int To, int? ToIndex)`

That a card went from one place to another, as everybody at the table saw it. It never says which card it was. `From` — The number of the place that it left. `FromIndex` — Where it was there, from 0, or null when that is a secret. Nobody else knows the order of the cards that somebody holds in their hand. `To` — The number of the place to which it went. `ToIndex` — Where it is there, from 0, or null when that is a secret.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## CardPlace

[Source](../../src/Shvlchck.Cards/CardPlace.cs) · [AI guide](../man/AI-Guide.md#a-deck-and-a-table)

`sealed record CardPlace(string Name, CardSight Sight, int? Owner = null)`

A place for any number of cards, such as a deck, a hand, a pile or a row on the table. `Name` — Its name, for messages and tests. `Sight` — Who sees a card that comes here. A single card can be different. `Owner` — The number of the side that it belongs to, or null when it belongs to nobody.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## CardSeries

[Source](../../src/Shvlchck.Cards/CardSeries.cs) · [AI guide](../man/AI-Guide.md#card-games)

`sealed record CardSeries`

Cards that go through the same numbers in several groups, such as the four suits of a usual deck.

Create it with `new CardSeries { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required IReadOnlyList<string> Groups { get; init; }` | Gets the names of the groups, such as colors or suits. |
| `required int LowestNumber { get; init; }` | Gets the first number of each group. In a data file, minimum `-1000`, maximum `1000`. |
| `required int HighestNumber { get; init; }` | Gets the last number of each group. In a data file, minimum `-1000`, maximum `1000`. |
| `required int Copies { get; init; }` | Gets how often each card is in the deck. In a data file, minimum `1`, maximum `100`. |

## CardSight

[Source](../../src/Shvlchck.Cards/CardSight.cs) · [AI guide](../man/AI-Guide.md#a-deck-and-a-table)

`enum CardSight`

Who can see what is printed on a card.

Use `CardSight.Everybody` or another value below.

| Value | What it does |
| --- | --- |
| `Everybody = 0` | Everybody, such as for a card that lies open on the table. |
| `Owner = 1` | Only the side to which the place belongs, such as for a card in a hand. |
| `Nobody = 2` | Nobody, such as for a card in the deck, or one that lies with its back up. |

## CardTable

[Source](../../src/Shvlchck.Cards/CardTable.cs) · [AI guide](../man/AI-Guide.md#a-deck-and-a-table)

`sealed class CardTable`

All cards of a game and where they are. Every card is always in exactly one place, so none can get lost or be there twice. It is the truth about the game, and knows what is hidden too. Give a picture or a computer player only a `CardView`, in which hidden cards have no name. It knows no rules: which move is allowed, and what a card does, is a matter of the game. A place is named by its number in the list that the table was made with. The cards in it have an order: the first lies at the bottom or on the left, and the last on top or on the right. Apart from `CardTable(CardDeck, IReadOnlyList<CardPlace>)`, it makes no garbage.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `CardTable(CardDeck deck, IReadOnlyList<CardPlace> places)` | Puts all cards into the first place, in the order of the deck. They are not shuffled yet. `deck` — The cards. `places` — The places. The first one is where the cards begin. `ArgumentException` — Thrown when there is no place, or when a place belongs to nobody although only its owner may see the cards. `ArgumentNullException` if `deck` is null. `ArgumentNullException` if `places` is null. |
| `CardDeck Deck { get; }` | Gets the cards and what is printed on them. |
| `IReadOnlyList<CardPlace> Places { get; }` | Gets the places. |
| `ReadOnlySpan<int> GetCards(int place)` | Gets the cards in a place, also the hidden ones. The last one lies on top. `place` — The number of the place. **Returns** The numbers of the cards. Do not keep them, because they change with the next move. |
| `int Count(int place)` | Counts the cards in a place. `place` — The number of the place. |
| `int? GetTop(int place)` | Gets the card that lies on top, or null when the place is empty. `place` — The number of the place. |
| `int FindPlace(int card)` | Finds the place where a card is. `card` — The number of the card. **Returns** The number of the place. |
| `CardSight GetSight(int card)` | Gets who can see a card. `card` — The number of the card. |
| `void SetSight(int card, CardSight sight)` | Changes who can see a card, such as to turn it over where it lies. It counts until the card moves. `card` — The number of the card. `sight` — Who sees it from now on. `ArgumentException` — Thrown when only an owner may see it, and the place has none. |
| `void Move(int card, int to, int? index = null, CardSight? sight = null)` | Moves a card, from wherever it is. `card` — The number of the card. `to` — The number of the place to which it goes. It may be the one where it is. `index` — Where it goes there, from 0, or null for on top. `sight` — Who sees it there, or null for what is usual in that place. `ArgumentOutOfRangeException` — Thrown when the place has fewer cards than the index says. `ArgumentException` — Thrown when only an owner may see it, and the place has none. |
| `int? Draw(int from, int to, CardSight? sight = null)` | Moves the card that lies on top of a place, such as to draw it from the deck. `from` — The number of the place that it leaves. `to` — The number of the place to which it goes. `sight` — Who sees it there, or null for what is usual in that place. **Returns** The number of the card, or null when there was none. |
| `void Gather(int to)` | Brings all cards back into one place, in the order of the deck. Shuffle them next. `to` — The number of the place. |
| `void Shuffle(int place, RandomNumbers random)` | Puts the cards of a place into a random order. `place` — The number of the place. `random` — The random numbers. The same seed gives the same order. `ArgumentNullException` if `random` is null. |
| `bool CanSee(int card, int? side)` | Says whether a side can see what is printed on a card. `card` — The number of the card. `side` — The number of the side, or null for somebody who only watches. |
| `void CopyFrom(CardTable other)` | Makes this table the same as another one, such as to try a move. It does not copy the moves that were made there. `other` — A table with the same deck and the same places. `ArgumentException` — Thrown when the other table has another deck or other places. `ArgumentNullException` if `other` is null. |
| `void FillWithGuess(CardView view, RandomNumbers random)` | Makes this table one that could be true for a side: what it sees is as it sees it, and all other cards are dealt at random to the hidden places. A computer player that plans with several of these guesses never cheats. `view` — What the side sees. `random` — The random numbers. Each guess is another one. `ArgumentException` — Thrown when the view shows another deck or other places. `ArgumentNullException` if `view` is null. `ArgumentNullException` if `random` is null. |

Given `CardDeck deck, RandomNumbers random`.

```csharp
CardPlace[] places = [new("Deck", CardSight.Nobody), new("Table", CardSight.Everybody)];
var table = new CardTable(deck, places);
table.Shuffle(0, random);
int? dealt = table.Draw(0, 1);
```

## CardView

[Source](../../src/Shvlchck.Cards/CardView.cs) · [AI guide](../man/AI-Guide.md#card-games)

`sealed class CardView`

What one side sees of a `CardTable`. A card that is hidden from it is `null`, so nothing that only has the view can give a secret away: no picture, no text and no computer player. Call `Look` after the cards have moved, such as once in each step. It makes no garbage.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `CardView(CardTable table, int? side)` | Makes a view, and looks at the table at once. `table` — The table. `side` — The number of the side that looks, or null for somebody who only watches. `ArgumentNullException` if `table` is null. |
| `CardDeck Deck { get; }` | Gets all cards of the game and what is printed on them. Which cards there are is no secret, only where they are. |
| `IReadOnlyList<CardPlace> Places { get; }` | Gets the places. |
| `int? Side { get; }` | Gets the side that looks, or null for somebody who only watches. |
| `int MoveCount { get; }` | Gets how many moves there were on the table until now. Each one has a number, from 0. A table that is filled anew begins at 0 again. |
| `int OldestMove { get; }` | Gets the number of the oldest move that `GetMove` still knows. Only the last ones are kept. |
| `void Look(CardTable table)` | Looks at the table as it is now. `table` — The table that the view was made with, or a copy of it. `ArgumentException` — Thrown when the table has another deck or other places. `ArgumentNullException` if `table` is null. |
| `ReadOnlySpan<int?> GetCards(int place)` | Gets the cards in a place. The last one lies on top. `place` — The number of the place. **Returns** The number of each card, or null for one that is hidden. Do not keep them, because they change with the next look. |
| `int Count(int place)` | Counts the cards in a place, also the hidden ones. `place` — The number of the place. |
| `int? GetTop(int place)` | Gets the card that lies on top, or null when it is hidden or the place is empty. `place` — The number of the place. |
| `CardSight GetSight(int place, int index)` | Gets who sees a card. That is no secret: everybody knows which cards somebody holds in their hand. `place` — The number of the place. `index` — Where the card is in it, from 0. |
| `CardMove GetMove(int number)` | Gets one of the last moves, as this side saw it. `number` — The number of the move, from `OldestMove` to one below `MoveCount`. `ArgumentOutOfRangeException` — Thrown when there was no such move, or it is forgotten. **Returns** From where to where a card went. It does not say which card. |

Given `CardTable table, int side, int pile`.

```csharp
var view = new CardView(table, side);
var visibleCards = view.GetCards(pile);
```

## CardsFile

[Source](../../src/Shvlchck.Cards/CardsFile.cs) · [AI guide](../man/AI-Guide.md#card-games)

`sealed record CardsFile`

Which cards a deck has. It comes from a file in the game's data, such as `cards.json`. The format of the file is `schemas/cards.schema.json`. Use `CardDeck.Load`, which also finds what does not fit together.

Use `new CardsFile()`.

| Member | What it does |
| --- | --- |
| `IReadOnlyList<CardSeries>? Series { get; init; }` | Gets the cards that go through the same numbers in several groups, or null. |
| `IReadOnlyList<SingleCard>? Singles { get; init; }` | Gets the cards with names of their own, or null. |

## SingleCard

[Source](../../src/Shvlchck.Cards/SingleCard.cs) · [AI guide](../man/AI-Guide.md#card-games)

`sealed record SingleCard`

A card with a name of its own, such as a joker or a card with a power.

Create it with `new SingleCard { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Name { get; init; }` | Gets the name, such as `joker`. |
| `string? Group { get; init; }` | Gets the group that it belongs to, or null. Left out, it has none. |
| `int? Number { get; init; }` | Gets its number, or null. Left out, it has none. In a data file, minimum `-1000`, maximum `1000`. |
| `required int Copies { get; init; }` | Gets how often it is in the deck. In a data file, minimum `1`, maximum `100`. |

***

❰ [Back to the API reference](README.md)
