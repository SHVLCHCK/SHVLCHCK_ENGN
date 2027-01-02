❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.InventoryViews</h1>

</div>

Draws an inventory and handles the mouse, keyboard and gamepad. The game decides what using a thing does. It uses [Shvlchck.Core](Shvlchck.Core.md), [Shvlchck.Dragging](Shvlchck.Dragging.md), [Shvlchck.Graphics](Shvlchck.Graphics.md), [Shvlchck.Inventory](Shvlchck.Inventory.md), [Shvlchck.Menus](Shvlchck.Menus.md).

| Type | What it does |
| --- | --- |
| [InventoryDeed](#inventorydeed) | What an `InventoryPage` has just done, such as for a sound. |
| [InventoryReply](#inventoryreply) | What the game answers when a player uses something or lays it down. |
| [IInventoryGame](#iinventorygame) | A game that shows an `InventoryPage`. |
| [InventoryCommand](#inventorycommand) | What a player can do on an `InventoryPage`, apart from carrying things from square to square. |
| [InventoryHintLine](#inventoryhintline) | One line about what a thing does. |
| [InventoryHint](#inventoryhint) | Everything that the page says about one thing. |
| [InventoryInput](#inventoryinput) | What the player does on an `InventoryPage` in one step. |
| [InventoryLookFile](#inventorylookfile) | The contents of a file such as `bag-page.json`: how an `InventoryPage` looks, and what it says. |
| [InventoryLayoutLook](#inventorylayoutlook) | Where everything is on the page. |
| [InventoryGridLook](#inventorygridlook) | Where the squares of one grid are. |
| [InventoryButton](#inventorybutton) | A button of the page. |
| [InventoryColors](#inventorycolors) | The colors of the page, and how large its texts are. |
| [InventoryPage](#inventorypage) | A page with grids of things, such as a bag beside a chest, for keys, mouse and gamepad. |
| [InventoryPainter](#inventorypainter) | Draws an `InventoryPage`: its grids, what the game says about a thing, and the buttons. |

## InventoryDeed

[Source](../../src/Shvlchck.InventoryViews/IInventoryGame.cs) · [AI guide](../man/AI-Guide.md#the-page-with-the-bag)

`enum InventoryDeed`

What an `InventoryPage` has just done, such as for a sound.

Use `InventoryDeed.None` or another value below.

| Value | What it does |
| --- | --- |
| `None = 0` | Nothing. |
| `Moved = 1` | Something is somewhere else now. |
| `Used = 2` | The game used a thing in its own way, such as eating it. |
| `Refused = 3` | Something was not possible. `InventoryPage.Message` says why. |

## InventoryReply

[Source](../../src/Shvlchck.InventoryViews/IInventoryGame.cs) · [AI guide](../man/AI-Guide.md#the-page-with-the-bag)

`readonly record struct InventoryReply(InventoryDeed Deed, string? Message = null, MoveAnswer? Answer = null)`

What the game answers when a player uses something or lays it down. `Deed` — What happened. `Message` — What the page says about it, or null for nothing. `Answer` — What the grids said, or null. When they refused and there is no message, the page says it with the text of its file.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

| Member | What it does |
| --- | --- |
| `static InventoryReply From(MoveAnswer answer, string? message = null)` | Makes the reply for a move in the grids. `answer` — What `ThingGrids` said. `message` — What the page says when it happened, or null for nothing. **Returns** The reply. |
| `static InventoryReply Refuse(string why)` | Makes the reply for something that is not possible. `why` — What the page says. **Returns** The reply. |

## IInventoryGame

[Source](../../src/Shvlchck.InventoryViews/IInventoryGame.cs) · [AI guide](../man/AI-Guide.md#the-page-with-the-bag)

`interface IInventoryGame`

A game that shows an `InventoryPage`. It decides what things do and which grids can be used now.

Implement `IInventoryGame` in the game or pass an existing implementation.

| Member | What it does |
| --- | --- |
| `bool IsOpen(int grid)` | Finds out whether things can go into a grid and out of it, such as a chest that stands here. It is asked once, when the page opens. `grid` — The number of the grid. **Returns** Whether it is open. A grid that is not open still shows, but dark. |
| `int FindGoal(SquarePlace place)` | Says where a thing goes when the player sends it, such as from the bag into the chest and back. `place` — The square, which is never empty. **Returns** The number of the grid. When it is not open, the page says so. |
| `InventoryReply Use(SquarePlace place)` | Uses a thing, such as putting it on, taking it off or eating it. `place` — The square, which is never empty. **Returns** What happened. |
| `InventoryReply PutDown(SquarePlace place)` | Lays a thing on the ground, such as with `ThingGrids.Take` and `GroundThings.Lay`. `place` — The square, which is never empty. **Returns** What happened. |

## InventoryCommand

[Source](../../src/Shvlchck.InventoryViews/InventoryCommand.cs) · [AI guide](../man/AI-Guide.md#the-page-with-the-bag)

`enum InventoryCommand`

What a player can do on an `InventoryPage`, apart from carrying things from square to square.

Use `InventoryCommand.Use` or another value below.

| Value | What it does |
| --- | --- |
| `Use = 0` | Uses a thing. The game says what that means, such as putting it on or eating it. |
| `Send = 1` | Sends everything in a square to the other grid, such as from a bag into a chest. |
| `Halve = 2` | Puts half of what is in a square into an empty one. |
| `Sort = 3` | Puts everything together and in order, in every grid that is open and accepts all things. |
| `PutDown = 4` | Lays a thing on the ground. |
| `Close = 5` | Leaves the page. |

## InventoryHintLine

[Source](../../src/Shvlchck.InventoryViews/InventoryHint.cs) · [AI guide](../man/AI-Guide.md#the-page-with-the-bag)

`readonly record struct InventoryHintLine(string Text, int Sign = 0)`

One line about what a thing does. `Text` — The line. Begin it with + or - when something gets better or worse, so that nobody needs the color. `Sign` — 1 for better, -1 for worse, and 0 for neither.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## InventoryHint

[Source](../../src/Shvlchck.InventoryViews/InventoryHint.cs) · [AI guide](../man/AI-Guide.md#the-page-with-the-bag)

`sealed record InventoryHint(string Name, string? About = null, string? Compared = null, IReadOnlyList<InventoryHintLine>? Lines = null)`

Everything that the page says about one thing. The game makes it, because only it knows what its things do. `Name` — Its name, such as with its number when there are more. `About` — The sentence about it, or null. `Compared` — With what the lines compare it, such as what somebody wears now, or null. `Lines` — What it does, or null for nothing.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## InventoryInput

[Source](../../src/Shvlchck.InventoryViews/InventoryInput.cs) · [AI guide](../man/AI-Guide.md#the-page-with-the-bag)

`readonly record struct InventoryInput(DragInput Drag, InventoryCommand? Command = null, bool IsUsingAtMouse = false)`

What the player does on an `InventoryPage` in one step. `Drag` — Where the mouse is and what the keys do. `Command` — What a key asks for, or null. The mouse presses the buttons of the page. `IsUsingAtMouse` — Whether another mouse button uses what is below the mouse.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

| Member | What it does |
| --- | --- |
| `const string Open = "bag"` | The action in `input.json` that opens the page and closes it again. |
| `static IReadOnlyList<(string Action, InventoryCommand Command)> Commands { get; }` | Gets the actions in `input.json` that only count on this page. The page also uses `menu-left`, `menu-right`, `menu-up`, `menu-down`, `menu-select`, `menu-back` and `menu-click`, and `bag-use-at-mouse` for the other mouse button. |
| `static InventoryInput Read(InputState input)` | Reads what the player does. The names of the actions have to be in `input.json`, each with a key and a button. `input` — What the engine gives a game in each step. **Returns** What it means on the page. `ArgumentNullException` if `input` is null. |

## InventoryLookFile

[Source](../../src/Shvlchck.InventoryViews/InventoryLookFile.cs) · [AI guide](../man/AI-Guide.md#the-page-with-the-bag)

`sealed record InventoryLookFile`

The contents of a file such as `bag-page.json`: how an `InventoryPage` looks, and what it says.

Load it with `InventoryLookFile.Load`.

| Member | What it does |
| --- | --- |
| `static DataFormat<InventoryLookFile> Format { get; }` | Gets the format. Read the file with `Load`, which finds more mistakes. Format version 1. |
| `required IReadOnlyList<InventoryLayoutLook> Layouts { get; init; }` | Gets where everything is. The page takes the one that can be drawn largest. |
| `required IReadOnlyList<InventoryButton> Buttons { get; init; }` | Gets the buttons, in the order in which they are on the page. |
| `required InventoryColors Colors { get; init; }` | Gets the colors and texts. |
| `required string Nothing { get; init; }` | Gets what the hint says while nothing is chosen. |
| `required string Help { get; init; }` | Gets how to carry things. |
| `IReadOnlyDictionary<string, string>? Closed { get; init; }` | Gets what is written over a grid that is not open, by the name of the grid. Leave it out when all grids are always open. |
| `required IReadOnlyDictionary<string, string> Answers { get; init; }` | Gets what the page says when a move is not possible, by the name of the `MoveAnswer`. |
| `required float ClickDistance { get; init; }` | Gets how far the mouse can move during a click, as a share of the height of the picture. In a data file, minimum `0`, maximum `0.2`. |
| `static InventoryLookFile Load(GameData data, string fileName, IReadOnlyList<ThingGridRule> grids)` | Reads the file and finds the mistakes that no schema can find, such as squares on top of each other. `data` — The game's data. `fileName` — The file, such as `bag-page.json`. `grids` — The grids that the page can show, such as `ThingGrids.Grids`. `ShvlchckException` — Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns. **Returns** The look. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `grids` is null. |
| `string GetText(MoveAnswer answer)` | Gives the text for a move that is not possible. `answer` — Any answer but `MoveAnswer.Done`. **Returns** The text. |

Given `GameData data, string fileName, IReadOnlyList<ThingGridRule> grids`.

```csharp
var look = InventoryLookFile.Load(data, fileName, grids);
```

## InventoryLayoutLook

[Source](../../src/Shvlchck.InventoryViews/InventoryLookFile.cs) · [AI guide](../man/AI-Guide.md#the-page-with-the-bag)

`sealed record InventoryLayoutLook`

Where everything is on the page. All places and sizes are parts of a design, which is made as large as the window allows.

Create it with `new InventoryLayoutLook { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float Width { get; init; }` | Gets the width of the design. In a data file, minimum `100`, maximum `4000`. |
| `required float Height { get; init; }` | Gets the height of the design. In a data file, minimum `100`, maximum `4000`. |
| `required float SquareSize { get; init; }` | Gets how large a square is. In a data file, minimum `10`, maximum `400`. |
| `required float Gap { get; init; }` | Gets how far apart squares and buttons are. In a data file, minimum `0`, maximum `200`. |
| `required IReadOnlyDictionary<string, InventoryGridLook> Grids { get; init; }` | Gets where the squares of each grid are, by its name. |
| `required IReadOnlyList<float> Hint { get; init; }` | Gets the box with everything about the chosen thing: left, top, width and height. |
| `IReadOnlyList<float>? Notes { get; init; }` | Gets the left end and the top of the notes of the game, or null when it has none. Leave it out for nothing. |
| `required IReadOnlyList<float> Message { get; init; }` | Gets the middle and the top of the line that says what just happened. |
| `required IReadOnlyList<float> Buttons { get; init; }` | Gets the left upper corner of the first button. |
| `required IReadOnlyList<float> ButtonSize { get; init; }` | Gets the width and the height of a button. |
| `required int ButtonColumns { get; init; }` | Gets how many buttons are beside each other. In a data file, minimum `1`, maximum `10`. |

## InventoryGridLook

[Source](../../src/Shvlchck.InventoryViews/InventoryLookFile.cs) · [AI guide](../man/AI-Guide.md#the-page-with-the-bag)

`sealed record InventoryGridLook`

Where the squares of one grid are.

Create it with `new InventoryGridLook { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required float Left { get; init; }` | Gets the left edge of the first square. In a data file, minimum `0`, maximum `4000`. |
| `required float Top { get; init; }` | Gets the upper edge of the first square. In a data file, minimum `0`, maximum `4000`. |
| `required int Columns { get; init; }` | Gets how many squares are beside each other. With one, the words of the places are to the left of them, and otherwise above. In a data file, minimum `1`, maximum `40`. |
| `float? Gap { get; init; }` | Gets the space between two squares, or null for the usual one. The space between two squares, or left out for the usual one. In a data file, minimum `0`, maximum `400`. |
| `required string Heading { get; init; }` | Gets the word above it. |

## InventoryButton

[Source](../../src/Shvlchck.InventoryViews/InventoryLookFile.cs) · [AI guide](../man/AI-Guide.md#the-page-with-the-bag)

`sealed record InventoryButton`

A button of the page.

Create it with `new InventoryButton { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required InventoryCommand Command { get; init; }` | Gets what it does. |
| `required string Text { get; init; }` | Gets what is written on it. |

## InventoryColors

[Source](../../src/Shvlchck.InventoryViews/InventoryLookFile.cs) · [AI guide](../man/AI-Guide.md#the-page-with-the-bag)

`sealed record InventoryColors`

The colors of the page, and how large its texts are.

Create it with `new InventoryColors { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required Color Shade { get; init; }` | Gets what covers the game behind the page. |
| `required Color Panel { get; init; }` | Gets the color behind the squares, the hint and the buttons. |
| `required Color Edge { get; init; }` | Gets the edges of the panels and squares. |
| `required Color Square { get; init; }` | Gets the color of a square. |
| `required Color Chosen { get; init; }` | Gets the frame around the chosen square. |
| `required Color Accepted { get; init; }` | Gets the frame around a square that accepts what is carried. |
| `required Color Closed { get; init; }` | Gets what covers squares that do not accept what is carried, and grids that are not open. |
| `required Color Better { get; init; }` | Gets the text of a line that gets better. |
| `required Color Worse { get; init; }` | Gets the text of a line that gets worse, and the frame around a square that does not accept what is carried. |
| `required TextStyle Heading { get; init; }` | Gets the style of headings and names. |
| `required TextStyle Text { get; init; }` | Gets the style of all other texts. |
| `required TextStyle Small { get; init; }` | Gets the style of small texts. |

## InventoryPage

[Source](../../src/Shvlchck.InventoryViews/InventoryPage.cs) · [AI guide](../man/AI-Guide.md#the-page-with-the-bag)

`sealed class InventoryPage : IDragMap<SquarePlace, SquarePlace>`

A page with grids of things, such as a bag beside a chest, for keys, mouse and gamepad. It never draws, so it can be tried without a window. `InventoryPainter` draws it. A thing is named by its square, because two stacks can be of the same thing. A step in which nothing changes makes no garbage.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `InventoryPage(ThingGrids grids, InventoryLookFile look, IInventoryGame game)` | Opens the page. `grids` — The grids with the things. The page shows those that the look has a place for. `look` — Where everything is on the page, and its texts. `game` — Says what things do, and which grids are open. `ArgumentNullException` if `grids` is null. `ArgumentNullException` if `look` is null. `ArgumentNullException` if `game` is null. |
| `ThingGrids Grids { get; }` | Gets the grids with the things. |
| `InventoryLookFile Look { get; }` | Gets how the page looks. |
| `IReadOnlyList<int> ShownGrids { get; }` | Gets the numbers of the grids that show, also of those that are not open. |
| `SquarePlace? Carried { get; }` | Gets the square whose thing is carried, or null. |
| `bool FollowsMouse { get; }` | Gets whether the carried thing is drawn below the mouse, and not at its new square. |
| `SquarePlace? Goal { get; }` | Gets the square to which the carried thing would go, or null. |
| `bool IsGoalAccepted { get; }` | Gets whether that square accepts it. |
| `SquarePlace? Chosen { get; }` | Gets the square that the mouse or the keys mean while nothing is carried, also an empty one. |
| `SquarePlace? Told { get; }` | Gets the square about whose thing the page tells, or null. |
| `int? PointedButton { get; }` | Gets the button below the mouse, by its number in the file, or null. |
| `string? Message { get; }` | Gets what the page says about the last thing that the player did, or null. |
| `InventoryDeed Deed { get; }` | Gets what happened in the last step. |
| `IReadOnlyList<SquarePlace> Things { get; }` | Gets everything that can be picked up now, in the order in which the keys go through it. Empty it to stop dragging. |
| `IReadOnlyList<SquarePlace> Places { get; }` | Gets all places, in the order in which the keys go through them. Keys leave out those that `CanDrop` refuses. |
| `bool IsOpen(int grid)` | Finds out whether things can go into a grid and out of it. `grid` — The number of the grid. **Returns** Whether it is open. |
| `bool Step(in InventoryInput input)` | Plays one step. `input` — What the player does. **Returns** Whether the player leaves the page. |
| `SquarePlace? FindThing(Vector2 mouse, ScreenSize screen)` | Finds what the mouse would pick up. `mouse` — Where the mouse is on the picture, in pixels. `screen` — The size of the picture. **Returns** One of `Things`, or null when there is none below the mouse. |
| `SquarePlace? FindPlace(Vector2 mouse, ScreenSize screen)` | Finds the place that the mouse means. `mouse` — Where the mouse is on the picture, in pixels. `screen` — The size of the picture. **Returns** The place, also when it does not accept what is carried, or null when there is none. |
| `bool CanDrop(SquarePlace thing, SquarePlace place)` | Finds out whether a carried thing can go to a square. Its own square accepts it too, which puts it back. `thing` — The square from which it comes. `place` — The square to which it would go. **Returns** Whether it can. |
| `SquarePlace? GetThingAt(SquarePlace place)` | Finds what lies in a place and can be picked up. `place` — One of `IDragGame<TThing, TPlace>.Places`. **Returns** One of `IDragGame<TThing, TPlace>.Things`, or null when the place is empty. |
| `Vector2 GetCenter(SquarePlace place, ScreenSize screen)` | Gives the middle of a place. `place` — One of `IDragGame<TThing, TPlace>.Places`. `screen` — The size of the picture. **Returns** Where it is on the picture, in pixels. |
| `Vector2 GetCenter(InventoryCommand command, ScreenSize screen)` | Gives the middle of a button, such as for a test that clicks it. `command` — What the button does. `screen` — The size of the picture. `ArgumentException` — Thrown when the page has no button for this. **Returns** Where it is on the picture, in pixels. |
| `void ReportState(GameState state)` | Tells tests and tools what shows. `state` — Where to write it. `ArgumentNullException` if `state` is null. |

Given `InventoryPage page, InputState input`.

```csharp
var controls = InventoryInput.Read(input);
page.Step(controls);
```

## InventoryPainter

[Source](../../src/Shvlchck.InventoryViews/InventoryPainter.cs) · [AI guide](../man/AI-Guide.md#the-page-with-the-bag)

`sealed class InventoryPainter`

Draws an `InventoryPage`: its grids, what the game says about a thing, and the buttons.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `InventoryPainter(GraphicsDevice graphics, InventoryLookFile look, Font font, IReadOnlyDictionary<string, Texture> pictures)` | Prepares drawing. `graphics` — The graphics card. `look` — Where everything is, its colors and its texts. `font` — The font. `pictures` — A picture for every thing, by its name, such as from `LoadPictures`. They stay the game's own. `ArgumentNullException` if `graphics` is null. `ArgumentNullException` if `look` is null. `ArgumentNullException` if `font` is null. `ArgumentNullException` if `pictures` is null. |
| `static IReadOnlyDictionary<string, Texture> LoadPictures(GameData data, GraphicsDevice graphics, InventoryFile inventory)` | Loads the pictures that an inventory file names. `data` — The game's data. `graphics` — The graphics card. `inventory` — The file with the things. `ShvlchckException` — Thrown when a thing has no picture, or its file is missing or not a picture. **Returns** A picture for every thing, by its name. Dispose them when no page needs them any more. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `graphics` is null. `ArgumentNullException` if `inventory` is null. |
| `void Draw(Frame frame, InventoryPage page, InventoryHint? hint, string? notes = null, Vector2? pointer = null, float textScale = 1f, Func<string, string>? nameKeys = null, bool isGamepadInUse = false)` | Draws the page over everything that was drawn before. `frame` — The frame. `page` — The page. `hint` — What the game says about the thing in `InventoryPage.Told`, or null. Make it anew only when that changes. `notes` — What the game writes beside the grids, such as how many coins somebody has, or null. `pointer` — Where the mouse is, in pixels, or null. `textScale` — How large the player wants texts, such as `PlayerSettings.TextScale`. `nameKeys` — Puts the names of keys and buttons into a text, or null when the texts name none. `isGamepadInUse` — Whether the player uses a gamepad, which has other names for its buttons. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `page` is null. |

Given `InventoryPainter painter, Frame frame, InventoryPage page`.

```csharp
painter.Draw(frame, page, hint: null);
```

***

❰ [Back to the API reference](README.md)
