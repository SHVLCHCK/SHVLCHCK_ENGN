❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Menus</h1>

</div>

This library handles selectable menus, player settings and lists that scroll. It draws them over the game with a layout that scales to the screen. It depends on [Shvlchck.Core](../../src/Shvlchck.Core/) and [Shvlchck.Graphics](../../src/Shvlchck.Graphics/).

| Type | What it does |
| --- | --- |
| [Menu](#menu) | Handles selection and changes to settings. |
| [MenuResponse](#menuresponse) | Reports what happened during a menu step. |
| [MenuSetting](#menusetting) | Identifies a setting row. |
| [MenuInput](#menuinput) | Maps game input to menu operations. |
| [MenuItem](#menuitem) | Describes one action or settings row. |
| [MenuScreen](#menuscreen) | Describes the text and rows of one menu screen. |
| [MenuStyle](#menustyle) | Sets the look and dimensions of a menu. |
| [TextStyle](#textstyle) | Sets a text line’s height and color. |
| [SliderStyle](#sliderstyle) | Sets volume bar size and colors. |
| [ScrollingListStyle](#scrollingliststyle) | Sets the look of a scrolling list. |
| [PlayerFileTexts](#playerfiletexts) | Supplies messages for player-file failures. |
| [MenuPainter](#menupainter) | Draws menus and accompanying text. |
| [MenuBox](#menubox) | Describes a rectangle in menu coordinates. |
| [DesignFit](#designfit) | Converts between design coordinates and screen pixels. |
| [ScrollingList](#scrollinglist) | Keeps selection and the visible window of a list. |
| [ScrollingListPainter](#scrollinglistpainter) | Draws the visible rows and the scroll bar. |
| [PlayerSettings](#playersettings) | Stores volumes and full-screen mode. |
| [SettingsKeeper](#settingskeeper) | Loads player settings and writes changes. |

## Menu

[Source](../../src/Shvlchck.Menus/Menu.cs) · [AI guide](../man/AI-Guide.md#menus)

Construct `Menu<TAction>(MenuScreen<TAction> screen, MenuStyle style, SettingsKeeper? settings = null)` with a game-defined action enum. Use one menu per screen and keep it while the screen is open. The first row is selected. Null screen or style throws `ArgumentNullException`. An empty list, a row without exactly one action or setting, or setting rows without a keeper throw `ShvlchckException` with code `SHV6001`.

| Member | Meaning |
| --- | --- |
| `MenuScreen<TAction> Screen { get; }` | Screen supplied at construction. |
| `int SelectedIndex { get; }` | Current row, counted from 0. |
| `MenuItem<TAction> SelectedItem { get; }` | Row at the current index. |
| `MenuResponse<TAction> Step(in MenuInput input)` | Reads one step of input, wraps directional selection, and handles pointer selection, choosing and setting changes. It saves changed settings when the mouse button is up. Volume sliders use left or right and dragging. Selecting a volume row alone does not choose it. The game handles back and pause. |
| `void Select(int index)` | Selects a row from 0 through the last index and ends any drag. Outside that range throws `ArgumentOutOfRangeException`. |
| `MenuBox GetRow(int index)` | Calculates the row rectangle in design units. Pass a zero-based row index. |
| `MenuBox GetSlider(int index)` | Calculates the volume bar rectangle in design units. Pass the row index. The rectangle calculations do not check whether the row or its slider exists. |
| `void ReportState(GameState state)` | Reports the selected action or setting as `selectedMenuItem`. A null state throws `ArgumentNullException`. A duplicate field can throw `ArgumentException`. |

```csharp
Menu<Choice> menu = new(screen, style, keeper);
MenuResponse<Choice> response = menu.Step(MenuInput.Read(input));
```

## MenuResponse

[Source](../../src/Shvlchck.Menus/Menu.cs) · [AI guide](../man/AI-Guide.md#menus)

Get it from `Menu<TAction>.Step`. The positional constructor `MenuResponse<TAction>(bool HasMoved, bool HasChosen, TAction? Chosen)` stores those init-only values, and `Deconstruct` returns them in order. `TAction` must be an enum. `HasMoved` means selection or settings changed. `HasChosen` means an action row or a toggle was chosen. `Chosen` is the action or null. Its default value is false, false and null.

## MenuSetting

[Source](../../src/Shvlchck.Menus/MenuScreen.cs) · [AI guide](../man/AI-Guide.md#menus)

Use this enum in a menu item. `MusicVolume = 0`, `EffectsVolume = 1` and `VoicesVolume = 3` adjust their corresponding volumes. `FullScreen = 2` switches full screen.

## MenuInput

[Source](../../src/Shvlchck.Menus/MenuInput.cs) · [AI guide](../man/AI-Guide.md#menus)

Initialize this value for one step or call `static MenuInput Read(InputState input)`. That method reads the actions `menu-up`, `menu-down`, `menu-left`, `menu-right`, `menu-select`, `menu-back`, `menu-click` and `pause`. Missing actions throw `ShvlchckException`. Null input throws `ArgumentNullException`. Omitted booleans are false, the pointer is null and the screen size has its default value.

| Init-only property | Meaning |
| --- | --- |
| `bool IsUpPressed` | Whether the player goes to the line above. |
| `bool IsDownPressed` | Whether the player goes to the line below. |
| `bool IsLeftPressed` | Whether the player lowers the selected setting. |
| `bool IsRightPressed` | Whether the player raises the selected setting. |
| `bool IsSelectPressed` | Whether the player chooses the selected line. |
| `bool IsBackPressed` | Whether the player wants to leave the menu. The menu does not use this, because only the game knows where to go. |
| `bool IsPausePressed` | Whether the player wants to pause the game, or to go on with it. The menu does not use this either. |
| `bool WasFocusLost` | Whether the window lost the focus. A game that is being played should pause. The menu does not use this. |
| `bool IsClickPressed` | Whether the mouse button went down in this step. |
| `bool IsClickDown` | Whether the mouse button is held. |
| `bool HasMouseMoved` | Whether the mouse moved since the step before. |
| `Vector2? Pointer` | Where the mouse is in pixels from the top left corner, or null when it was never over the window. |
| `ScreenSize ScreenSize` | The size of the picture that `Pointer` is on. |

## MenuItem

[Source](../../src/Shvlchck.Menus/MenuScreen.cs) · [AI guide](../man/AI-Guide.md#menus)

Initialize it for `MenuScreen<TAction>.Items`, with the game’s action enum as `TAction`. Supply exactly one of Action and Setting. Omitted optional properties are null.

| Init-only property | Meaning |
| --- | --- |
| `required string Text` | The text. |
| `TAction? Action` | What the game does when the line is chosen, or null for a setting. |
| `MenuSetting? Setting` | The setting that the line shows and changes, or null. |
| `string? Value` | A text for the right end of the line, such as a best time, or null. Code usually gives this one. |

## MenuScreen

[Source](../../src/Shvlchck.Menus/MenuScreen.cs) · [AI guide](../man/AI-Guide.md#menus)

Initialize it and give it to `Menu<TAction>`. Use an action enum for `TAction`. Required properties have no defaults. Positions are in design units, measured down from the top. Note defaults to null.

| Init-only property | Meaning |
| --- | --- |
| `required string Heading` | The large text. |
| `required float HeadingTop` | Where the top of the heading is. Range 0 to 10000. |
| `string? Note` | The text below the heading, or null. |
| `required float NoteTop` | Where the top of the text below the heading is. Range 0 to 10000. |
| `required IReadOnlyList<MenuItem<TAction>> Items` | The lines from top to bottom. |
| `required float ItemsTop` | Where the top of the first line is. Range 0 to 10000. |

## MenuStyle

[Source](../../src/Shvlchck.Menus/MenuStyle.cs) · [AI guide](../man/AI-Guide.md#menus)

Read it from game data or initialize it for the menu and painter. Required properties have no defaults. Lengths are in design units, which scale to the drawable screen.

| Init-only property | Meaning |
| --- | --- |
| `required string Font` | The name of the font's JSON file. |
| `required float DesignWidth` | The width of the picture that all places and sizes are for. Range 100 to 10000. |
| `required float DesignHeight` | The height of that picture. Range 100 to 10000. |
| `required Color Shade` | What covers the game behind a menu. |
| `required TextStyle Heading` | The look of a heading. |
| `required TextStyle Note` | The look of the text below a heading. |
| `required TextStyle Item` | The look of the lines that can be chosen. |
| `required Color SelectedColor` | The color of the text of the selected line. |
| `required Color SelectedRowColor` | The color behind the selected line. |
| `required float RowWidth` | The width of a line. Range 10 to 10000. |
| `required float RowHeight` | The height of a line. Range 1 to 1000. |
| `required float RowMargin` | The space between the ends of a line and its texts, when it has a text at both ends. Range 0 to 1000. |
| `required SliderStyle Slider` | The look of the bar that shows a volume. |
| `required int VolumeStep` | How much a key changes a volume. Range 1 to 100. |
| `required string On` | The text for a setting that is on. |
| `required string Off` | The text for a setting that is off. |

## TextStyle

[Source](../../src/Shvlchck.Menus/MenuStyle.cs) · [AI guide](../man/AI-Guide.md#menus)

Read it from game data or initialize it for text drawn by menus and other UI. Both properties are required. Line height is in design units.

| Init-only property | Meaning |
| --- | --- |
| `required float LineHeight` | The distance from one line to the next. Range 0.1 to 1000. |
| `required Color Color` | The color. |

## SliderStyle

[Source](../../src/Shvlchck.Menus/MenuStyle.cs) · [AI guide](../man/AI-Guide.md#menus)

Read it from game data or initialize it for `MenuStyle.Slider`. All properties are required. Lengths are in design units.

| Init-only property | Meaning |
| --- | --- |
| `required float Width` | The width at full volume. Range 1 to 10000. |
| `required float Height` | The height. Range 1 to 1000. |
| `required float RightSpace` | The space between the bar and the right end of the line. Range 0 to 10000. |
| `required Color EmptyColor` | The color of the part that is still free. |
| `required Color FullColor` | The color of the part that shows the volume. |

## ScrollingListStyle

[Source](../../src/Shvlchck.Menus/ScrollingListStyle.cs) · [AI guide](../man/AI-Guide.md#menus)

Read it from game data or initialize it for a scrolling list painter. All fields are required. Lengths are in design units.

| Init-only property | Meaning |
| --- | --- |
| `required int VisibleLines` | How many lines show at once. Range 1 to 50. |
| `required float RowHeight` | The distance from one line to the next. Range 1 to 1000. |
| `required float RowMargin` | The space between the left and right edge of a line and its words. Range 0 to 1000. |
| `required TextStyle Text` | How the words of a line look. |
| `required Color SelectedColor` | The color of the words of the selected line. |
| `required Color SelectedRowColor` | The color behind the selected line. |
| `required float BarWidth` | The width of the bar at the right edge. Range 1 to 100. |
| `required Color BarColor` | The color of the whole bar. |
| `required Color BarThumbColor` | The color of the part of the bar for what is in view. |

## PlayerFileTexts

[Source](../../src/Shvlchck.Menus/PlayerFileTexts.cs) · [AI guide](../man/AI-Guide.md#menus)

Read it from game data or create it for `MenuPainter.DrawProblem`. All properties are required. Top is in design units from the top of the design.

| Init-only property | Meaning |
| --- | --- |
| `required string Unreadable` | The text for `PlayerFileProblem.Unreadable`. |
| `required string NotSaved` | The text for `PlayerFileProblem.NotSaved`. |
| `required float Top` | Where the top of the text is. Range 0 to 10000. |
| `required TextStyle Style` | The size and color. |

## MenuPainter

[Source](../../src/Shvlchck.Menus/MenuPainter.cs) · [AI guide](../man/AI-Guide.md#menus)

Construct `MenuPainter(MenuStyle style, Font font, GraphicsDevice graphics)` while loading with the menu style, a drawing font and the game graphics device. Null arguments throw `ArgumentNullException`. Use during drawing with the current frame.

| Method | Meaning |
| --- | --- |
| `void Draw<TAction>(Frame frame, Menu<TAction> menu, string? note = null)` | Draws the shade and menu. The optional note replaces the screen’s note. `TAction` is an enum. Null frame or menu throws `ArgumentNullException`. |
| `void DrawProblem(Frame frame, PlayerFileProblem problem, PlayerFileTexts texts)` | Draws the unreadable or unsaved warning. Draws nothing for `None`. Null texts throw `ArgumentNullException`. A warning uses the same frame checks as `Write`. |
| `void Write(Frame frame, string content, TextStyle textStyle, float x, float top, TextAlignment alignment = TextAlignment.Center)` | Draws text at horizontal anchor `x` and vertical top in design units. The alignment selects which edge or center uses that anchor. Null frame or style throws `ArgumentNullException`. Null content can throw `ArgumentException` from text drawing. Font or drawing errors can propagate. |
| `void Dispose()` | Frees painter resources. Keep the supplied font alive while drawing and dispose it with its owner. |

```csharp
// During Load. Keep the painter with the game’s drawing resources.
MenuPainter painter = new(style, font, graphics);
// During Draw.
painter.Draw(frame, menu);
```

## MenuBox

[Source](../../src/Shvlchck.Menus/MenuBox.cs) · [AI guide](../man/AI-Guide.md#menus)

Construct `MenuBox(float Left, float Top, float Width, float Height)` or get one from menu layout. Those values are init-only properties and can be deconstructed in order. Use design units increasing right and down. `float Right { get; }` is left plus width. `float Bottom { get; }` is top plus height. `Vector2 Center { get; }` is the midpoint.

## DesignFit

[Source](../../src/Shvlchck.Menus/DesignFit.cs) · [AI guide](../man/AI-Guide.md#menus)

Get it with `static DesignFit Create(float designWidth, float designHeight, ScreenSize screen)`. It fits the design in the screen using the smaller of the width and height scales, then centers it. Nonpositive design dimensions throw `ArgumentOutOfRangeException`. Supply finite positive dimensions and a screen with positive width and height.

`DesignFit(float Scale, Vector2 Origin)` stores the pixels per design unit and top-left screen point as init-only properties. They can be deconstructed in that order. `Vector2 ToScreen(Vector2 place)` multiplies a design point by scale and adds origin. `Vector2 FromScreen(Vector2 pixel)` reverses the conversion. Both coordinate systems have Y downward. Use a nonzero scale for the reverse conversion.

```csharp
DesignFit fit = DesignFit.Create(1280f, 720f, screenSize);
Vector2 designPoint = fit.FromScreen(pointer);
```

## ScrollingList

[Source](../../src/Shvlchck.Menus/ScrollingList.cs) · [AI guide](../man/AI-Guide.md#menus)

Construct `ScrollingList(int visibleLines, int count = 0)` for the number of on-screen rows and total items. A visible count below 1 or total count below 0 throws `ArgumentOutOfRangeException`.

| Member | Meaning |
| --- | --- |
| `int VisibleLines { get; }` | Row capacity. |
| `int Count { get; }` | Item count. |
| `int Selected { get; }` | Selected index, initially 0. Also 0 for an empty list. |
| `int FirstVisible { get; }` | Index of the top row, initially 0. |
| `int ShownCount { get; }` | Number of visible items. |
| `bool HasMoreAbove { get; }`, `bool HasMoreBelow { get; }` | Whether rows are hidden in each direction. |
| `void MoveBy(int lines)` | Moves selection down by a signed offset, wrapping at the ends. An empty list stays idle. |
| `void Select(int line)` | Selects and scrolls to an index. Throws `ArgumentOutOfRangeException` outside 0 through `Count - 1`. |
| `int? FindLine(Vector2 place, float width, ScrollingListStyle style)` | Returns the row at the pointer, or an index proportional to the pointer height on the scrollbar. Returns null when no row or bar is hit. Use design units from the list’s top-left and include the scrollbar in `width`. Null style throws `ArgumentNullException`. |
| `void SetCount(int count)` | Resizes the logical list and clamps the selection and scroll. Negative counts throw `ArgumentOutOfRangeException`. |

```csharp
ScrollingList list = new(visibleLines: 4, count: 12);
list.MoveBy(5);
int topRow = list.FirstVisible;
```

## ScrollingListPainter

[Source](../../src/Shvlchck.Menus/ScrollingListPainter.cs) · [AI guide](../man/AI-Guide.md#menus)

Construct `ScrollingListPainter(ScrollingListStyle style, Font font, GraphicsDevice graphics)` during loading. Null inputs throw `ArgumentNullException`. Call `void Dispose()` when releasing painter resources. The font stays with its owner.

`void Draw(Frame frame, ScrollingList list, in DesignFit fit, Vector2 place, float width, Func<int, string> getName, Func<int, string?>? getValue = null)` draws on the current frame. Pass the list’s top-left point and full width in design units, and a fit for that design. Callbacks return left and optional right text for the zero-based index passed to them. Null frame, list or name callback throws `ArgumentNullException`. Height uses `list.VisibleLines` times row height. Reserve room for the scrollbar within the width. Draw any background yourself first.

```csharp
// During Load. Keep the painter with the game’s drawing resources.
ScrollingListPainter painter = new(style, font, graphics);
// During Draw.
painter.Draw(frame, list, fit, position, width, getName);
```

## PlayerSettings

[Source](../../src/Shvlchck.Menus/PlayerSettings.cs) · [AI guide](../man/AI-Guide.md#menus)

Read it with `static DataFormat<PlayerSettings> Format { get; }` or initialize it for a new player. `const string FileName = "settings.json"` is used for the game defaults and player settings. See the [settings schema](../../schemas/settings.schema.json).

| Member | Meaning |
| --- | --- |
| `required int MusicVolume { get; init; }`, `required int EffectsVolume { get; init; }` | Music and effect volume from 0 to 100. |
| `int? VoicesVolume { get; init; }` | Voice volume from 0 to 100, or null when omitted. |
| `required bool IsFullScreen { get; init; }` | Whether to use full-screen display. |
| `float MusicLoudness { get; }`, `float EffectsLoudness { get; }`, `float VoicesLoudness { get; }` | Mixer volumes, calculated by squaring the percentage divided by 100. Missing voice volume uses 100. |
| `void ReportState(GameState state)` | Adds music and effect volumes, optional voice volume and full-screen state. Null state throws `ArgumentNullException`. A duplicate field can throw `ArgumentException`. |

```csharp
PlayerSettings defaults = data.Read(PlayerSettings.FileName, PlayerSettings.Format);
mixer.MusicVolume = defaults.MusicLoudness;
```

## SettingsKeeper

[Source](../../src/Shvlchck.Menus/SettingsKeeper.cs) · [AI guide](../man/AI-Guide.md#menus)

Construct `SettingsKeeper(SafePlayerFiles files, PlayerSettings newPlayerSettings)`. It reads the player’s settings or falls back to the supplied defaults if the file is missing or unreadable. It also fills missing voice volume from the defaults. Null arguments throw `ArgumentNullException`.

`PlayerSettings Current { get; set; }` is the live settings record. Assign an updated record to change it. `void Save()` attempts to write when the settings differ from the last attempted save. A failed write is reported through the supplied `SafePlayerFiles`. Calling `Save` again with identical values does not retry it.

```csharp
SettingsKeeper keeper = new(files, defaults);
keeper.Current = keeper.Current with { MusicVolume = 60 };
keeper.Save();
```

***

❰ [Back to the API reference](README.md)
