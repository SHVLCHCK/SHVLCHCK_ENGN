❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.CardViews</h1>

</div>

Places cards on a table and animates moves and turns. Use the camera to find the card under the pointer. It uses [Shvlchck.Cards](Shvlchck.Cards.md), [Shvlchck.Core](Shvlchck.Core.md), [Shvlchck.Graphics](Shvlchck.Graphics.md).

| Type | What it does |
| --- | --- |
| [CardCamera](#cardcamera) | Finds cards below the mouse. |
| [CardEventKind](#cardeventkind) | What can be seen and heard when cards move. |
| [CardEvent](#cardevent) | Something that can be seen now, such as for a sound. |
| [CardMovement](#cardmovement) | Lets all cards move softly to where the rules say they are. |
| [CardMovementSettings](#cardmovementsettings) | How cards move. |
| [CardSize](#cardsize) | How large the cards are. |
| [CardSpread](#cardspread) | How the cards of one place lie: as a pile, as a row, or like a fan in a hand. |
| [FlatCard](#flatcard) | How a card looks from straight above, for a game that draws flat pictures. |
| [ShownCard](#showncard) | A card as the picture shows it, which can still be on its way. |

## CardCamera

[Source](../../src/Shvlchck.CardViews/CardCamera.cs) · [AI guide](../man/AI-Guide.md#show-the-cards)

`sealed class CardCamera`

Finds cards below the mouse. The cards always lie on the same table. Either a camera looks at it in 3D, or the game draws it flat with `FlatCard`.

Get it from `CardCamera.CreateFlat`.

| Member | What it does |
| --- | --- |
| `static CardCamera CreateFlat(Camera camera)` | For a game that draws cards as flat pictures. The camera is one for 2D games, without a turn. `camera` — The camera that the game draws with. |
| `static CardCamera CreateInSpace(Camera camera)` | For a game that draws cards as things in 3D. `camera` — The camera that the game draws with. It can look at the table from any side. |
| `Vector2? FindOnScreen(Vector3 place, ScreenSize screen)` | Finds where a place of the table is in the picture. `place` — The place, with Y up from the table and Z toward the player. `screen` — The size of the picture. **Returns** The place in pixels, or null when it is behind the camera. |
| `Vector3? FindOnTable(Vector2 mouse, ScreenSize screen, float height = 0f)` | Finds the place of the table that is below the mouse. `mouse` — Where the mouse is on the picture, in pixels. `screen` — The size of the picture. `height` — How high above the table to look, such as where a card is carried. **Returns** The place, or null when the mouse is above the horizon. |

Given `Camera camera`.

```csharp
var tableCamera = CardCamera.CreateFlat(camera);
```

## CardEventKind

[Source](../../src/Shvlchck.CardViews/CardEvent.cs) · [AI guide](../man/AI-Guide.md#show-the-cards)

`enum CardEventKind`

What can be seen and heard when cards move.

Use `CardEventKind.SetOff` or another value below.

| Value | What it does |
| --- | --- |
| `SetOff = 0` | A card set off to another place, such as when it is drawn. |
| `Arrived = 1` | A card came to the place where it belongs. |
| `TurnedOver = 2` | A card was turned over where it lies. |

## CardEvent

[Source](../../src/Shvlchck.CardViews/CardEvent.cs) · [AI guide](../man/AI-Guide.md#show-the-cards)

`readonly record struct CardEvent(CardEventKind Kind, int From, int To)`

Something that can be seen now, such as for a sound. The rules were there earlier. `Kind` — What happened. `From` — The number of the place that the card left. `To` — The number of the place to which it goes. For a card that was turned over, it is the same.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## CardMovement

[Source](../../src/Shvlchck.CardViews/CardMovement.cs) · [AI guide](../man/AI-Guide.md#show-the-cards)

`sealed class CardMovement`

Lets all cards move softly to where the rules say they are. They are dealt one after the other, turn over on the way and make room. It only looks at a `CardView` and never changes anything, so no rule can depend on a movement and nobody has to wait for one: the rules may be several moves ahead. It gets no name of a hidden card, so it cannot give one away. The cards lie on a table and have a `Pose` each. Draw them in 3D, or flat with `FlatCard`. Call `Step` once in each step. It makes no garbage.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `CardMovement(CardView view, IReadOnlyList<CardSpread> spreads, CardSize size, CardMovementSettings motion, int stepsPerSecond)` | Lets every card lie where it belongs, without a movement. `view` — What the side sees for which the picture is made. `spreads` — How the cards of each place lie, in the order of the places. `size` — How large the cards are. `motion` — How they move. `stepsPerSecond` — How many steps make one second, as in the `game.json` of the game. `ArgumentException` — Thrown when there is not one spread for each place, or a setting is outside of its limits. `ArgumentOutOfRangeException` — Thrown when there is not even one step in a second. `ArgumentNullException` if `view` is null. `ArgumentNullException` if `spreads` is null. `ArgumentNullException` if `size` is null. `ArgumentNullException` if `motion` is null. |
| `bool IsCalm { get; set; }` | Gets or sets whether movements are short and straight, for players who chose that. |
| `int? Pointed { get; set; }` | Gets or sets the number of the card at which the player points, or null. It comes up a little. |
| `IReadOnlyList<ShownCard> FromBelow { get; }` | Gets all cards in the order in which a flat picture draws them: the lowest first, then those that fly, and the one that the player carries last. In 3D, the order makes no difference. |
| `IReadOnlyList<CardEvent> Events { get; }` | Gets what could be seen since the last `ClearEvents`, such as for sounds. The same is there only once. |
| `bool IsMoving { get; }` | Gets whether any card is still on its way. |
| `IReadOnlyList<ShownCard> GetCards(int place)` | Gets the cards that belong to a place, in their order, also those that are still on their way. `place` — The number of the place. |
| `int CountLying(int place)` | Counts the cards that lie in a place in the picture. Those that wait to be dealt still count, and those that fly do not. `place` — The number of the place. |
| `void ClearEvents()` | Forgets what could be seen, after the game has played its sounds. |
| `void CarryWithMouse(int card, Vector2 mouse, ScreenSize screen, CardCamera camera)` | Lets a card follow the mouse in this step. Call it in each step while the player drags the card. `card` — The number of the card. `mouse` — Where the mouse is on the picture, in pixels. `screen` — The size of the picture. `camera` — What finds the table below the mouse. `ArgumentNullException` if `camera` is null. |
| `void CarryAbove(int card, int? place)` | Lets a card wait above a place in this step, for a player who uses clicks, keys or a gamepad. Call it in each step while the card is picked up. `card` — The number of the card. `place` — The number of the place to which it would go now, or null when it only comes up where it is. |
| `void Step(CardView view)` | Plays one step. `view` — What the side sees after the same step of the rules. It must be for the same table. `ArgumentNullException` if `view` is null. |
| `void Finish(CardView view)` | Puts every card into its place at once. Call it when the player does something while cards are still on their way, so that nobody has to wait. A card that the player carried in the last step stays where it is, because it is about to go somewhere. `view` — What the side sees. `ArgumentNullException` if `view` is null. |
| `int? FindCard(Vector2 mouse, ScreenSize screen, CardCamera camera, int place)` | Finds the card of a place that is below the mouse. A card that has come up still counts where it lay before. `mouse` — Where the mouse is on the picture, in pixels. `screen` — The size of the picture. `camera` — What finds the table below the mouse. `place` — The number of the place. **Returns** Where the card is in its place, from 0, or null. Ask the `CardView` which card that is. `ArgumentNullException` if `camera` is null. |
| `int? FindPlace(Vector2 mouse, ScreenSize screen, CardCamera camera, float margin = 0f)` | Finds the place that is below the mouse, also an empty one. Where two are above each other, the last one in the list counts. `mouse` — Where the mouse is on the picture, in pixels. `screen` — The size of the picture. `camera` — What finds the table below the mouse. `margin` — How far beside the cards still counts, in units, so that nobody has to aim exactly. **Returns** The number of the place, or null. `ArgumentNullException` if `camera` is null. `ArgumentOutOfRangeException` unless `margin` is finite and at least 0. |

Given `CardMovement movement, CardView view, int hand`.

```csharp
movement.Step(view);
var shown = movement.GetCards(hand);
```

## CardMovementSettings

[Source](../../src/Shvlchck.CardViews/CardMovementSettings.cs) · [AI guide](../man/AI-Guide.md#show-the-cards)

`sealed record CardMovementSettings`

How cards move. It can be a part of a data file.

Create it with `new CardMovementSettings { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float SecondsBehind { get; init; }` | Gets how far a card stays behind when it makes room or comes up, in seconds. In a data file, minimum `0`, maximum `5`. |
| `required float FlySeconds { get; init; }` | Gets how far a card stays behind on the way from one place to another, in seconds. In a data file, minimum `0`, maximum `5`. |
| `required float Hop { get; init; }` | Gets how much higher a card flies for each unit that it still has to go. In a data file, minimum `0`, maximum `5`. |
| `required float PauseSeconds { get; init; }` | Gets how long the next card waits when several set off together, such as while they are dealt, in seconds. In a data file, minimum `0`, maximum `5`. |
| `required float MostPauseSeconds { get; init; }` | Gets how long it takes at most until all cards that move together have set off, in seconds. In a data file, minimum `0`, maximum `60`. |
| `required float CarrySeconds { get; init; }` | Gets how far a card stays behind the mouse that carries it, in seconds. In a data file, minimum `0`, maximum `5`. |
| `required float CarryHeight { get; init; }` | Gets how high above the table the mouse carries a card, in units. In a data file, minimum `0`, maximum `100`. |
| `required float CarryTilt { get; init; }` | Gets how far a carried card leans toward the eye of the player, in degrees. In a data file, minimum `-90`, maximum `90`. |
| `required float LeanDegrees { get; init; }` | Gets how far a carried card tilts at a speed of one unit each second, in degrees. In a data file, minimum `0`, maximum `90`. |
| `required float MostLeanDegrees { get; init; }` | Gets how far a carried card tilts at most, in degrees. In a data file, minimum `0`, maximum `90`. |
| `required float PointedLift { get; init; }` | Gets how far a card comes up when the player points at it, in units. In a data file, minimum `0`, maximum `100`. |
| `required float ChosenLift { get; init; }` | Gets how far a card comes up that was picked up with a click or a key, in units. In a data file, minimum `0`, maximum `100`. |
| `required float CalmShare { get; init; }` | Gets which part of the usual time movements take for players who chose calm ones. In a data file, minimum `0`, maximum `1`. |

## CardSize

[Source](../../src/Shvlchck.CardViews/CardSize.cs) · [AI guide](../man/AI-Guide.md#show-the-cards)

`sealed record CardSize`

How large the cards are. It can be a part of a data file.

Create it with `new CardSize { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float Width { get; init; }` | Gets the width, in units of the world. In a data file, minimum `0.01`, maximum `100`. |
| `required float Height { get; init; }` | Gets the height of the printed side, in units. In a data file, minimum `0.01`, maximum `100`. |
| `required float Thickness { get; init; }` | Gets how thick a card is, so how much higher a pile gets with each one, in units. In a data file, minimum `0.0001`, maximum `10`. |

## CardSpread

[Source](../../src/Shvlchck.CardViews/CardSpread.cs) · [AI guide](../man/AI-Guide.md#show-the-cards)

`sealed record CardSpread`

How the cards of one place lie: as a pile, as a row, or like a fan in a hand. It can be a part of a data file. The table lies flat. X goes to the right, Y comes up from the table, and Z comes toward the player, which is down in a flat picture.

Create it with `new CardSpread { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float X { get; init; }` | Gets how far to the right the middle of the place is, in units. In a data file, minimum `-1000`, maximum `1000`. |
| `required float Y { get; init; }` | Gets how high above the table the place is. A card that lies on the table has 0. In a data file, minimum `-1000`, maximum `1000`. |
| `required float Z { get; init; }` | Gets how far toward the player the middle of the place is. In a flat picture, that is down. In a data file, minimum `-1000`, maximum `1000`. |
| `required float Scale { get; init; }` | Gets how large the cards are here, compared with their usual size. In a data file, minimum `0.01`, maximum `100`. |
| `required float Spacing { get; init; }` | Gets how far apart the middles of two cards are. 0 makes a pile. In a data file, minimum `0`, maximum `1000`. |
| `float? MostWidth { get; init; }` | Gets how wide the whole row can be, or null for any width. Cards move closer together when there are too many. Left out, the row has no limit. In a data file, minimum `0.01`, maximum `1000`. |
| `required float Fan { get; init; }` | Gets how far each card is turned against the one beside it, as in a hand, in degrees. In a data file, minimum `-90`, maximum `90`. |
| `required float Tilt { get; init; }` | Gets how far the cards lean toward the eye of the player, in degrees. 0 lies flat on the table. In a data file, minimum `-90`, maximum `90`. |
| `Pose GetPose(int index, int count, CardSize size, float lift = 0f)` | Finds where a card of this place belongs, with its front up. `index` — The place of the card, from 0, from the left or from below. `count` — How many cards are here. `size` — How large the cards are. `lift` — How far the card comes up and away from the player, such as because the mouse points at it. **Returns** The place, the turn and the size of the card. `ArgumentNullException` if `size` is null. |

Given `CardSpread spread, CardSize size`.

```csharp
var first = spread.GetPose(0, 5, size);
```

## FlatCard

[Source](../../src/Shvlchck.CardViews/FlatCard.cs) · [AI guide](../man/AI-Guide.md#show-the-cards)

`readonly record struct FlatCard(Vector2 Center, Vector2 Scale, float Turn, bool IsFrontUp)`

How a card looks from straight above, for a game that draws flat pictures. While a card turns over, it gets narrow and wide again. `Center` — The middle of the card. Y points up, as everywhere in a flat picture. `Scale` — How wide and how high it looks, compared with its usual size. `Turn` — How far it is turned, in radians against the clock. It is right for `Sprite.Rotation`. `IsFrontUp` — Whether the printed side can be seen.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

| Member | What it does |
| --- | --- |
| `static FlatCard From(in Pose pose)` | Looks at a card from above. `pose` — Where the card is on its table. **Returns** How it looks. |

## ShownCard

[Source](../../src/Shvlchck.CardViews/ShownCard.cs) · [AI guide](../man/AI-Guide.md#show-the-cards)

`sealed class ShownCard`

A card as the picture shows it, which can still be on its way.

Get it from `CardMovement.GetCards`.

| Member | What it does |
| --- | --- |
| `int? Card { get; }` | Gets the number of the card, or null when nobody may know which one it is. Draw it with a back on both sides then. A card that is turned over forgets its number as soon as its front is gone. |
| `int Place { get; }` | Gets the number of the place where the card belongs, although it may not be there yet. |
| `int From { get; }` | Gets the number of the place that it left last. |
| `bool IsFlying { get; }` | Gets whether it is on the way from one place to another. |
| `bool IsWaiting { get; }` | Gets whether it still lies where it was, because others set off first. |
| `bool IsCarried { get; }` | Gets whether the player carries it now. |
| `bool IsFrontUp { get; }` | Gets whether its front is up, or more than half of it can be seen. |
| `Pose Pose { get; }` | Gets where it is after the last step. |
| `Pose GetPose(float blend)` | Finds where to draw the card, for a picture between the last two steps. `blend` — How far the picture is between the two, from 0 to 1. It is `Frame.Blend`. **Returns** Where it is at that moment. `FlatCard.From` turns it into a flat picture. |

***

❰ [Back to the API reference](README.md)
