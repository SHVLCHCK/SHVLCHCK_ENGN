❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Menus</h1>

</div>

This library handles selectable menus, player settings and lists that scroll. It draws them over the game with a layout that scales to the screen. It depends on [Shvlchck.Core](../../src/Shvlchck.Core/), [Shvlchck.Graphics](../../src/Shvlchck.Graphics/) and [Shvlchck.Manuals](Shvlchck.Manuals.md).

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
| [ChangeableAction](#changeableaction) | An action whose keys and buttons a player can change, for data files. |
| [ControlsKeeper](#controlskeeper) | Keeps the keys and buttons that the player chose, so that they are still there after a restart. |
| [ControlsMenu](#controlsmenu) | The page on which players see what each action is on the keyboard, the mouse and the gamepad, and choose something else. |
| [ControlsMenuResponse](#controlsmenuresponse) | What the player did on the page for keys and buttons during one step. |
| [ControlsScreen](#controlsscreen) | The page on which players choose their keys and buttons, for data files. |
| [ControlsTexts](#controlstexts) | What the page for keys and buttons says, for data files. |
| [DoubleUse](#doubleuse) | A key or button that does two things. |
| [ManualButton](#manualbutton) | A button of the page with the manual. |
| [ManualColors](#manualcolors) | The colors of the page with the manual, for data files. |
| [ManualMenu](#manualmenu) | The page on which players read the manual of the game. |
| [ManualMenuResponse](#manualmenuresponse) | What the player did in the manual during one step. |
| [ManualScreen](#manualscreen) | The page on which players read the manual: the contents of `manual-page.json`. |
| [ManualTexts](#manualtexts) | What the page with the manual says, for data files. |
| [PortableTexts](#portabletexts) | What the page for settings says about a portable game, for data files. |
| [ReadingSize](#readingsize) | How large the player wants texts to be. |
| [ReadingSpeed](#readingspeed) | How fast the player wants the words of a story to appear. |
| [SettingsChoice](#settingschoice) | One of the things that a line of the page for settings can be set to, for data files. |
| [SettingsLine](#settingsline) | A line of the page for settings, for data files. |
| [SettingsLineKind](#settingslinekind) | What a line of the page for settings shows and changes. |
| [SettingsMenu](#settingsmenu) | The page on which players change everything that they can set in a game. |
| [SettingsMenuResponse](#settingsmenuresponse) | What the player did on the page for settings during one step. |
| [SettingsPart](#settingspart) | A part of the page for settings, such as sound, for data files. |
| [SettingsScreen](#settingsscreen) | The page on which players change their settings: the contents of `settings-page.json`. |
| [SettingsTexts](#settingstexts) | What the page for settings says, for data files. |
| [GameMenus](#gamemenus) | What the file with the menus has in every game, for data files. |
| [MenuFlow](#menuflow) | Leads from one menu to the next and back: it makes the menu of each screen, and remembers which one opened a page. |
| [Notice](#notice) | What has just happened, in words that stay on the screen for a while. |
| [PlayerPages](#playerpages) | The pages that every game has: settings, keys and buttons, and the manual, with what the player chose on them. |
| [QuestLine](#questline) | A quest on the page: what it is called, what it says now, and whether it is done. |
| [QuestsMenuResponse](#questsmenuresponse) | What one step on the page with the quests did. |
| [QuestsMenu](#questsmenu) | The page with what is open and what is done, in the style of the menus. |
| [QuestsTexts](#queststexts) | The words of the page with the quests, such as in the language of a game. |
| [QuestsScreen](#questsscreen) | Where the things of the page with the quests are, which `QuestsMenu` shows. |
| [ResultLine](#resultline) | One line of a list of results, ready to show. |
| [ResultsList](#resultslist) | A list of results, ready to show on a `ResultsMenu`. |
| [ResultsMenuResponse](#resultsmenuresponse) | What happened on the page with results in one step. |
| [ResultsMenu](#resultsmenu) | A page with the best results in the style of the menus. |
| [ResultsTexts](#resultstexts) | What the page with results says, for data files. |
| [ResultsScreen](#resultsscreen) | The page with the best results, for data files. |
| [ScreenText](#screentext) | Writes texts at the top or the bottom of the screen, with the keys in them that the player has now. |
| [ScreenTextFile](#screentextfile) | The contents of a file such as `screen-text.json`: how the texts look that a game writes on the screen. |

[VoiceMode](Shvlchck.Core.md#voicemode) comes from Core.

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

*Not compiled.*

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

| Value | Behavior |
| --- | --- |
| `VibrationStrength = 4` | How strongly the gamepad vibrates, with a bar. At 0 it is off. Only a game that vibrates needs it. |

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

| Member | Behavior |
| --- | --- |
| `MenuStyle WithTextSize(ReadingSize? size)` | Gives the same menus with texts in the size that the player chose. Lines grow with their texts. Give the result to each `Menu<TAction>`. Headings are large already and stay as they are. The places of a menu stay too, so leave room below its last line: at the largest size, a line is one and a half times as high. `size` — The player's choice, such as `PlayerSettings.TextSize`. Without one, nothing changes. Returns the style for that size. |

## TextStyle

[Source](../../src/Shvlchck.Menus/MenuStyle.cs) · [AI guide](../man/AI-Guide.md#menus)

Read it from game data or initialize it for text drawn by menus and other UI. Both properties are required. Line height is in design units.

| Init-only property | Meaning |
| --- | --- |
| `required float LineHeight` | The distance from one line to the next. Range 0.1 to 1000. |
| `required Color Color` | The color. |

| Member | Behavior |
| --- | --- |
| `TextStyle WithTextSize(ReadingSize? size)` | Gives the same text in the size that the player chose. `size` — The player's choice, such as `PlayerSettings.TextSize`. Without one, nothing changes. Returns the text with another height. |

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

`sealed class MenuPainter`

Draws menus on top of everything else. What is drawn later covers what was drawn before.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `MenuPainter(MenuStyle style, Font font, GraphicsDevice graphics)` | Prepares for drawing. Call this while the game loads. `style` — The sizes and colors. `font` — The font, which `Font.Load` reads with the name in `MenuStyle.Font`. `graphics` — The graphics card. `ArgumentNullException` if `style` is null. `ArgumentNullException` if `font` is null. `ArgumentNullException` if `graphics` is null. |
| `void Draw<TAction>(Frame frame, Menu<TAction> menu, string? note = null) where TAction : struct, Enum` | Covers the game with the shade, and draws a menu on it. The sizes of its texts are those of the style that the menu has. `TAction` — The game's enum with everything that a line can do. `frame` — The picture to draw on. `menu` — The menu. `note` — The text below the heading, when the game puts something into it, such as a score. Without it, the one of the screen. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `menu` is null. |
| `void Draw(Frame frame, ControlsMenu menu)` | Covers the game with the shade, and draws the page for keys and buttons on it. `frame` — The picture to draw on. `menu` — The page. A text that is too long for its place is written smaller. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `menu` is null. |
| `void Draw(Frame frame, SettingsMenu menu)` | Covers the game with the shade, and draws the page for settings on it, or the one for keys that is open inside it. `frame` — The picture to draw on. `menu` — The page. A text that is too long for its place is written smaller. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `menu` is null. |
| `void Draw(Frame frame, ManualMenu menu)` | Covers the game with the shade, and draws the page with the manual on it. `frame` — The picture to draw on. `menu` — The page. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `menu` is null. |
| `void Draw(Frame frame, ResultsMenu menu)` | Draws the page with results and darkens what is behind it. `frame` — The frame. `menu` — The page. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `menu` is null. |
| `void Draw(Frame frame, QuestsMenu menu)` | Darkens the frame and draws the page with what is open and what is done. `frame` — The picture to draw on. `menu` — The page. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `menu` is null. |
| `void DrawProblem(Frame frame, PlayerFileProblem problem, PlayerFileTexts texts)` | Tells the player that something could not be read or saved. Draws nothing when all is well. `frame` — The picture to draw on. `problem` — What went wrong, from `SafePlayerFiles.Problem`. `texts` — What to say, and where. `ArgumentNullException` if `texts` is null. |
| `void Write(Frame frame, string content, TextStyle textStyle, float x, float top, TextAlignment alignment = TextAlignment.Center)` | Writes a text of your own on a menu, such as a list of high scores. `frame` — The picture to draw on. `content` — The text. `textStyle` — Its size and color. `x` — Where it is from the left, in the unit of `MenuStyle.DesignWidth`. `top` — Where its top is, in the same unit. `alignment` — Whether `x` is its middle, its left end or its right end. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `textStyle` is null. |

*Not compiled.*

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

*Not compiled.*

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

*Not compiled.*

```csharp
ScrollingList list = new(visibleLines: 4, count: 12);
list.MoveBy(5);
int topRow = list.FirstVisible;
```

## ScrollingListPainter

[Source](../../src/Shvlchck.Menus/ScrollingListPainter.cs) · [AI guide](../man/AI-Guide.md#menus)

`sealed class ScrollingListPainter`

Draws a scrolling list on the screen, with a bar at its right edge when not all of it is in view. It draws only the lines. What is behind them, such as a panel, belongs to the game, which draws it first.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `ScrollingListPainter(ScrollingListStyle style, Font font, GraphicsDevice graphics)` | Prepares for drawing. Call this while the game loads. `style` — The sizes and colors. `font` — The font. `graphics` — The graphics card. `ArgumentNullException` if `style` is null. `ArgumentNullException` if `font` is null. `ArgumentNullException` if `graphics` is null. |
| `void Draw(Frame frame, ScrollingList list, in DesignFit fit, Vector2 place, float width, Func<int, string> getName, Func<int, string?>? getValue = null)` | Draws the lines that show. The list is as high as `ScrollingList.VisibleLines` of the list times `ScrollingListStyle.RowHeight`. `frame` — The picture to draw on. `list` — Which lines show, and which one is selected. `fit` — Where the picture that all sizes are for is on the screen. `place` — The top left corner of the list, in the unit of that picture. `width` — The width of the list with its bar, in the same unit. `getName` — Gives the text at the left end of a line. The first line of the list has the number 0. `getValue` — Gives the text at the right end of a line, or null for none. Without it, no line has one. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `list` is null. `ArgumentNullException` if `getName` is null. |

*Not compiled.*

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

| Member | Behavior |
| --- | --- |
| `int? VibrationStrength { get; init; }` | Gets how strongly the gamepad vibrates, from 0 for not at all to 100. It is null in a game without vibration, and in files that were saved before a game had it. `SettingsKeeper` then takes the one of a new player. File range is 0 to 100. |
| `int? MainVolume { get; init; }` | Gets the volume of everything together, from 0 for silent to 100, or null in a game without it. File range is 0 to 100. |
| `bool? IsSilentInBackground { get; init; }` | Gets whether nothing is heard while the player uses another program, or null in a game that does not ask. |
| `VoiceMode? Voices { get; init; }` | Gets how voices speak, or null in a game without voices. |
| `bool? IsCalm { get; init; }` | Gets whether effects are calm, or null in a game that does not ask. |
| `ReadingSize? TextSize { get; init; }` | Gets how large texts are, or null in a game that does not ask. |
| `ReadingSpeed? TextSpeed { get; init; }` | Gets how fast the words of a story appear, or null in a game that does not ask. |
| `IReadOnlyDictionary<string, string>? Choices { get; init; }` | Gets what the player chose in the lines that only this game has, by the names of the lines, or null in a game without them. `SettingsKeeper.GetChoice` reads one. |
| `float MainLoudness { get; }` | Gets `MainVolume` in the form that the sound mixer's `MainVolume` takes. Without one, it is the loudest. |
| `float TextScale { get; }` | Gets how many times as high as normal texts are, from `TextSize`: 1, 1.25 or 1.5. Multiply the line heights of the game's own texts with it. Menus take `MenuStyle.WithTextSize` instead. |
| `VoiceMode VoicesOrFirst { get; }` | Gets `Voices`, or the first way to speak when the game does not ask. |
| `float VibrationShare { get; }` | Gets `VibrationStrength` in the form that `GamepadVibration.PlayerStrength` takes. Without one, it is the strongest. |

*Not compiled.*

```csharp
PlayerSettings defaults = data.Read(PlayerSettings.FileName, PlayerSettings.Format);
mixer.MusicVolume = defaults.MusicLoudness;
```

## SettingsKeeper

[Source](../../src/Shvlchck.Menus/SettingsKeeper.cs) · [AI guide](../man/AI-Guide.md#menus)

Construct `SettingsKeeper(SafePlayerFiles files, PlayerSettings newPlayerSettings, SettingsScreen? page = null)`. It reads the player’s settings or falls back to the supplied defaults if the file is missing or unreadable. It also fills missing voice volume from the defaults. Pass the settings page to check saved choices against it. Null files or defaults throw `ArgumentNullException`.

`PlayerSettings Current { get; set; }` is the live settings record. Assign an updated record to change it. `void Save()` attempts to write when the settings differ from the last attempted save. A failed write is reported through the supplied `SafePlayerFiles`. Calling `Save` again with identical values does not retry it.

| Member | Behavior |
| --- | --- |
| `string GetChoice(string name)` | Gets what is chosen in a line that only this game has. `name` — The name of the line in `settings-page.json`, such as "difficulty". Returns the name of the choice, such as "normal". `ShvlchckException` — Thrown when the game's own `settings.json` does not say what a new player has. Passing null for `name` throws `ArgumentNullException`. |
| `void ResetAll()` | Gives the player the settings of someone who never changed them. `Save` keeps that. |

*Not compiled.*

```csharp
SettingsKeeper keeper = new(files, defaults);
keeper.Current = keeper.Current with { MusicVolume = 60 };
keeper.Save();
```

## ChangeableAction

[Source](../../src/Shvlchck.Menus/ControlsScreen.cs) · [AI guide](../man/AI-Guide.md#let-players-choose-their-keys)

An action whose keys and buttons a player can change, for data files.

Use `new ChangeableAction { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `required string Action { get; init; }` | Gets the name of the action in `input.json`. |
| `required string Text { get; init; }` | Gets what players read. |

## ControlsKeeper

[Source](../../src/Shvlchck.Menus/ControlsKeeper.cs) · [AI guide](../man/AI-Guide.md#let-players-choose-their-keys)

Keeps the keys and buttons that the player chose, so that they are still there after a restart. Make one when the game starts, and the player's choices count from the first step on. They are in `controls.json` among the player's files, and `input.json` never changes. What no longer fits the game is left out, and a damaged file counts as none.

| Member | Behavior |
| --- | --- |
| `ControlsKeeper(SafePlayerFiles files, ChosenControls controls, ControlsScreen screen)` | Reads what the player chose, and lets it count from now on. `files` — Where the choices are kept. `controls` — The controls of the game, which a game gets as `start.Controls`. `screen` — The page, which says what can be changed. `ShvlchckException` — Thrown when the page has no actions, one that the game does not have, one twice, or one that all menus need. Passing null for `files` or `controls` or `screen` throws `ArgumentNullException`. |
| `ChosenControls Controls { get; }` | Gets the controls of the game with everything that the player chose. |
| `bool Choose(string action, InputControl control)` | Lets a key or button do an action, in place of all others of the same device, and keeps that for the player. The other devices stay as they are. `action` — The name of the action in `input.json`. `control` — The key, button or direction of a stick. Returns false when it cannot be, because the action is `pause` and menus need the key or button for something else. Nothing changed then. `ShvlchckException` — Thrown when there is no such action on the page. |
| `void Reset(string action)` | Gives an action the controls of `input.json` again. `action` — The name of the action in `input.json`. `ShvlchckException` — Thrown when there is no such action on the page. |
| `void ResetAll()` | Gives all actions of the page the controls of `input.json` again. |
| `DoubleUse? FindDoubleUse(string action)` | Finds a key or button of an action that also does another one. Menus do not count, because nobody plays while one is open. What the game itself uses twice in `input.json` is no mistake either. `action` — The name of the action in `input.json`. Returns the first one, or null when there is none. |
| `void ReportState(GameState state)` | Adds the controls of each action on the page to what a game reports about itself. `state` — The group for them, such as `state.AddGroup("controls")`. Passing null for `state` throws `ArgumentNullException`. |

Example from the AI guide

*Not compiled.*

```csharp
keys = new ControlsKeeper(files, start.Controls, menus.Page);
```

## ControlsMenu

[Source](../../src/Shvlchck.Menus/ControlsMenu.cs) · [AI guide](../man/AI-Guide.md#let-players-choose-their-keys)

The page on which players see what each action is on the keyboard, the mouse and the gamepad, and choose something else. Call `Step` in each step while the page is on the screen, and draw it with `MenuPainter.Draw(Graphics.Frame, ControlsMenu)`. The new key takes the place of all that did the action on the same device. Escape cannot be chosen, because it leaves everything as it is, and so does waiting. The actions that start with "menu-" never change, so nobody can lock themselves out.

| Member | Behavior |
| --- | --- |
| `ControlsMenu(ControlsKeeper keeper, MenuStyle style)` | Creates the page. Its first line is selected. `keeper` — What keeps the choices, and has the page's texts and places. `style` — The sizes and colors that all menus of the game share. Passing null for `keeper` or `style` throws `ArgumentNullException`. |
| `int SelectedIndex { get; }` | Gets the number of the selected line, where 0 is the first action. After the actions, there is one that resets everything and one that goes back. |
| `bool IsResetSelected { get; }` | Gets whether the button at the end of the line is selected, which resets only this action. |
| `bool IsListening { get; }` | Gets whether the page waits for a new key or button. |
| `ControlsMenuResponse Step(StepTime time, InputState input)` | Lets the player use the page for one step. `time` — How long the step is. `input` — What the player does. The game's `input.json` needs the same actions as for every menu. Returns what happened. New keys count from the next step on, and are kept already. Passing null for `input` throws `ArgumentNullException`. |
| `MenuBox GetRow(int index)` | Gives the area of a line, such as to click on it in a test. `index` — The number of the line, as in `SelectedIndex`. Returns the area, in the unit of `MenuStyle.DesignWidth`. It is outside the list for a line that does not show now. |
| `MenuBox GetReset(int index)` | Gives the area of the button that resets one action. `index` — The number of the line, as in `SelectedIndex`. Returns the area, in the unit of `MenuStyle.DesignWidth`. |
| `void ReportState(GameState state)` | Adds what is selected, and whether the page waits for a key, to what a game reports about itself. `state` — What the game adds the rest to. Passing null for `state` throws `ArgumentNullException`. |

Example from the AI guide

*Not compiled.*

```csharp
page = new ControlsMenu(keeper, keys.Style);
```

## ControlsMenuResponse

[Source](../../src/Shvlchck.Menus/ControlsMenu.cs) · [AI guide](../man/AI-Guide.md#let-players-choose-their-keys)

What the player did on the page for keys and buttons during one step. `HasMoved` — Whether something else is selected now. This is the moment for a soft sound. `HasChosen` — Whether the player chose something, such as a line or a new key. `IsLeaving` — Whether the player wants to leave the page. The game then shows what was there before.

Construct with `ControlsMenuResponse(bool HasMoved, bool HasChosen, bool IsLeaving)`. The arguments are init-only properties and deconstruct in that order.

## ControlsScreen

[Source](../../src/Shvlchck.Menus/ControlsScreen.cs) · [AI guide](../man/AI-Guide.md#let-players-choose-their-keys)

The page on which players choose their keys and buttons, for data files. Colors and text sizes come from the `MenuStyle`. Give it to a `ControlsKeeper` and a `ControlsMenu`.

Use `new ControlsScreen { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `required string Heading { get; init; }` | Gets the large text. |
| `required float HeadingTop { get; init; }` | Gets where the top of the heading is. File range is 0 to 10000. |
| `required IReadOnlyList<ChangeableAction> Actions { get; init; }` | Gets the actions that can be changed. |
| `required float ListTop { get; init; }` | Gets where the top of the first line is. File range is 0 to 10000. |
| `required int VisibleLines { get; init; }` | Gets how many lines show at once. File range is 1 to 100. |
| `required float RowHeight { get; init; }` | Gets the height of a line. File range is 1 to 1000. |
| `required float RowWidth { get; init; }` | Gets the width of a line. File range is 10 to 10000. |
| `required float NameWidth { get; init; }` | Gets the width for the name of an action. File range is 1 to 10000. |
| `required float ResetWidth { get; init; }` | Gets the width for the button that resets one action. File range is 1 to 10000. |
| `required float MessageTop { get; init; }` | Gets where the top of the message is. File range is 0 to 10000. |
| `required Color WarningColor { get; init; }` | Gets the color for something that the player should notice. |
| `required ControlsTexts Texts { get; init; }` | Gets the texts. |

## ControlsTexts

[Source](../../src/Shvlchck.Menus/ControlsScreen.cs) · [AI guide](../man/AI-Guide.md#let-players-choose-their-keys)

What the page for keys and buttons says, for data files. It is a part of a `ControlsScreen`. The names of the keys and buttons themselves come from the engine and are in English.

Use `new ControlsTexts { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `required string Keyboard { get; init; }` | Gets the title of the first column. |
| `required string Mouse { get; init; }` | Gets the title of the second column. |
| `required string Gamepad { get; init; }` | Gets the title of the third column. |
| `required string Reset { get; init; }` | Gets the text of the button that resets one action. |
| `required string ResetAll { get; init; }` | Gets the text of the line that resets everything. |
| `required string Back { get; init; }` | Gets the text of the line that leaves the page. |
| `required string Press { get; init; }` | Gets the message that asks for a key or button. |
| `required string UsedTwice { get; init; }` | Gets the message about a key that also does something else on the page. |
| `required string UsedElsewhere { get; init; }` | Gets the message about a key that also does something that is not on the page. |
| `required string NeededInMenus { get; init; }` | Gets the message about a key that the menus need. |

## DoubleUse

[Source](../../src/Shvlchck.Menus/ControlsKeeper.cs) · [AI guide](../man/AI-Guide.md#let-players-choose-their-keys)

A key or button that does two things. `Control` — The key or button. `OtherAction` — The name of the other action in `input.json`.

Construct with `DoubleUse(InputControl Control, string OtherAction)`. The arguments are init-only properties and deconstruct in that order.

## ManualButton

[Source](../../src/Shvlchck.Menus/ManualMenu.cs) · [AI guide](../man/AI-Guide.md#the-manual-inside-the-game)

A button of the page with the manual.

| Value | Behavior |
| --- | --- |
| `Back` | Goes back, and in the end out of the manual. |
| `Previous` | Shows the page before. |
| `Next` | Shows the next page. |
| `Contents` | Shows the list of all pages. |

## ManualColors

[Source](../../src/Shvlchck.Menus/ManualScreen.cs) · [AI guide](../man/AI-Guide.md#the-manual-inside-the-game)

The colors of the page with the manual, for data files. It is a part of a `ManualScreen`.

Use `new ManualColors { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `required Color Bold { get; init; }` | Gets the color of bold words. |
| `required Color Code { get; init; }` | Gets the color of code. |
| `required Color CodeBack { get; init; }` | Gets what is behind code that has lines of its own. |
| `required Color Link { get; init; }` | Gets the color of links. |
| `required Color Label { get; init; }` | Gets the color of the headings of a table. |
| `required Color Line { get; init; }` | Gets the color of lines between the rows of a table, and beside a quote. |

## ManualMenu

[Source](../../src/Shvlchck.Menus/ManualMenu.cs) · [AI guide](../man/AI-Guide.md#the-manual-inside-the-game)

The page on which players read the manual of the game. Call `Open` when the player wants to read, `Step` in each step while the page is on the screen, and draw it with `MenuPainter.Draw(Frame, ManualMenu)`. It begins with the list of all pages. The keys for up and down go through the page and select each link on the way, those for left and right turn pages, the one that chooses a line follows a link, and the one for back goes back. A mouse can do all of it too.

 Dispose it when you finish using it.

| Member | Behavior |
| --- | --- |
| `ManualMenu(GameManual manual, ManualScreen screen, MenuStyle style, Font font, GraphicsDevice graphics, SettingsKeeper? settings = null, ControlsKeeper? controls = null)` | Creates the page. It shows the list of all pages. `manual` — The manual, which `GameManual.Open` reads. `screen` — The texts, places and colors. `style` — The sizes and colors that all menus of the game share, before the player's text size changes them. `font` — The font, which `Font.Load` reads with the name in `ManualScreen.Font`. `graphics` — The graphics card, which gets the pictures of the page that shows. `settings` — What keeps the settings, for the text size of the player. Without it, texts are of normal size. `controls` — What keeps the keys and buttons. With it, the manual also has a table with those that the player has now. `ShvlchckException` — Thrown when the font does not have a character of the manual. The check command finds this too, and all others at once. Passing null for `manual` or `screen` or `style` or `font` or `graphics` throws `ArgumentNullException`. |
| `string PageTitle { get; }` | Gets the title of the page that shows: a main heading of the manual, or the heading of the list of all pages. |
| `bool IsInContents { get; }` | Gets whether the list of all pages shows. |
| `string? SelectedLink { get; }` | Gets the words of the selected link, or null when none is selected. |
| `string? AskedAddress { get; }` | Gets the address on the web that the page asks about now, or null. |
| `void Dispose()` | Frees the pictures. Call it when the game makes another page, such as after reading its data again. |
| `void Open(string? page = null)` | Opens the manual anew, with the keys and buttons that the player has now. `page` — The page, as a link would name it from `README.md`, such as "#tips" or "Keys.md#mouse". Without it, the list of all pages shows. `ArgumentException` — Thrown when the manual does not have the page. |
| `ManualMenuResponse Step(StepTime time, InputState input)` | Lets the player use the page for one step. `time` — How long the step is. `input` — What the player does. The game's `input.json` needs the same actions as for every menu. Returns what happened. Passing null for `input` throws `ArgumentNullException`. |
| `MenuBox GetLink(string words)` | Gives the area of a link that shows now, such as to click on it in a test. `words` — What the link says. Returns the area of its first line, in the unit of `MenuStyle.DesignWidth`. `ArgumentException` — Thrown when the page does not have the link. It can be above or below what shows. |
| `MenuBox GetButton(ManualButton button)` | Gives the area of a button. `button` — The button. Returns the area, in the unit of `MenuStyle.DesignWidth`. |
| `void ReportState(GameState state)` | Adds what the player sees to what a game reports about itself. `state` — What the game adds the rest to. Passing null for `state` throws `ArgumentNullException`. |

Example from the AI guide

*Not compiled.*

```csharp
page = new ManualMenu(manual, screen, menus.Style, font, devices.Graphics, settings, keys);
```

## ManualMenuResponse

[Source](../../src/Shvlchck.Menus/ManualMenu.cs) · [AI guide](../man/AI-Guide.md#the-manual-inside-the-game)

What the player did in the manual during one step. `HasMoved` — Whether something else shows or is selected now. This is the moment for a soft sound. `HasChosen` — Whether the player followed a link or used a button. `IsLeaving` — Whether the player wants to leave the manual. The game then shows what was there before. `AddressToOpen` — The page on the web that the player wants to see, and null in every other step. The player was asked already. Give it to `GameWindow.ShowWebPage`.

Construct with `ManualMenuResponse(bool HasMoved, bool HasChosen, bool IsLeaving, string? AddressToOpen)`. The arguments are init-only properties and deconstruct in that order.

## ManualScreen

[Source](../../src/Shvlchck.Menus/ManualScreen.cs) · [AI guide](../man/AI-Guide.md#the-manual-inside-the-game)

The page on which players read the manual: the contents of `manual-page.json`. Give it to a `ManualMenu`. The shade and the colors of what is selected come from the `MenuStyle`, and all places are in its unit. Its schema is `schemas/manual-page.schema.json`.

Use `new ManualScreen { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `const string FileName = "manual-page.json"` | The name of the file in the game's data folder. |
| `static DataFormat<ManualScreen> Format { get; }` | Gets the format of the file. |
| `required string Heading { get; init; }` | Gets the heading of the list of all pages. |
| `required string Font { get; init; }` | Gets the name of the font's JSON file. |
| `required float Left { get; init; }` | Gets where the left side of the text is. File range is 0 to 10000. |
| `required float Top { get; init; }` | Gets where the top of the text is. File range is 0 to 10000. |
| `required float Width { get; init; }` | Gets the width of the text. File range is 100 to 10000. |
| `required float Height { get; init; }` | Gets how much of the page shows at once. File range is 100 to 10000. |
| `required float ButtonsTop { get; init; }` | Gets where the top of the buttons is. File range is 0 to 10000. |
| `required float ButtonsHeight { get; init; }` | Gets the height of the buttons. File range is 1 to 1000. |
| `required TextStyle Title { get; init; }` | Gets the look of the title of a page. |
| `required TextStyle SmallHeading { get; init; }` | Gets the look of a smaller heading. |
| `required TextStyle Text { get; init; }` | Gets the look of the text. |
| `required ManualColors Colors { get; init; }` | Gets the colors of everything else. |
| `string? KeysHeading { get; init; }` | Gets the name of the heading below which the player's own keys are, or null for "controls". |
| `required ManualTexts Texts { get; init; }` | Gets the texts of the buttons and of the question. |

Example from the AI guide

*Not compiled.*

```csharp
screen = data.Read(ManualScreen.FileName, ManualScreen.Format);
```

## ManualTexts

[Source](../../src/Shvlchck.Menus/ManualScreen.cs) · [AI guide](../man/AI-Guide.md#the-manual-inside-the-game)

What the page with the manual says, for data files. It is a part of a `ManualScreen`.

Use `new ManualTexts { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `required string Back { get; init; }` | Gets the text of the button that goes back. |
| `required string Previous { get; init; }` | Gets the text of the button for the page before. |
| `required string Next { get; init; }` | Gets the text of the button for the next page. |
| `required string Contents { get; init; }` | Gets the text of the button for the list of pages. |
| `required string YourKeys { get; init; }` | Gets what stands above the table with the player's own keys. |
| `required string WebQuestion { get; init; }` | Gets the question before an address on the web is opened. |
| `required string OpenWeb { get; init; }` | Gets the answer that opens it. |
| `required string Stay { get; init; }` | Gets the answer that does not. |

## PortableTexts

[Source](../../src/Shvlchck.Menus/SettingsScreen.cs) · [AI guide](../man/AI-Guide.md#menus)

`sealed record PortableTexts`

What the page for settings says about a portable game, for data files. It is a part of `SettingsTexts`.

Create it with `new PortableTexts { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Stop { get; init; }` | Gets the text of the line in a game that is portable. |
| `required string StopNote { get; init; }` | Gets what the page says about that line while it is selected. Explain that the data folder becomes an archive. |
| `required string Started { get; init; }` | Gets the message after the game became portable. |
| `required string Stopped { get; init; }` | Gets the message after the game stopped being portable. Use `{folder}` for the active folder and `{archive}` for the archive name. |
| `required string ReplaceQuestion { get; init; }` | Gets the question before files of the player are replaced. |
| `required string Failed { get; init; }` | Gets the message when copying did not work. |
| `required string HiddenPlace { get; init; }` | Gets why it is impossible on a freshly downloaded game on a Mac. |
| `required string TemporaryPlace { get; init; }` | Gets why it is impossible from inside a download. |
| `required string CannotWrite { get; init; }` | Gets why it is impossible where nothing can be written. |
| `required string OtherGame { get; init; }` | Gets why it is impossible beside another portable game. |
| `required string HasFilesAlready { get; init; }` | Gets why it is impossible when there are files beside the game already. |
| `required string NotExported { get; init; }` | Gets why it is impossible in a game that is still being made. |

## ReadingSize

[Source](../../src/Shvlchck.Menus/ReadingSize.cs) · [AI guide](../man/AI-Guide.md#a-page-for-settings)

How large the player wants texts to be. `TextStyle.WithTextSize` and `MenuStyle.WithTextSize` use it.

| Value | Behavior |
| --- | --- |
| `Normal` | As the game's data says. |
| `Large` | A quarter larger. |
| `Largest` | Half as large again. |

## ReadingSpeed

[Source](../../src/Shvlchck.Menus/ReadingSpeed.cs) · [AI guide](../man/AI-Guide.md#a-page-for-settings)

How fast the player wants the words of a story to appear. A game with conversations gives it to the `At` method of its `TypingSpeed`.

| Value | Behavior |
| --- | --- |
| `Normal` | As the game's data says. It is first, so that it is what a game gets that does not ask. |
| `Slow` | A good half as fast. |
| `Fast` | Twice as fast. |
| `AtOnce` | Requests immediate text. [TypingSpeed.At](Shvlchck.Conversations.md#typingspeed) uses 10,000 letters per second and keeps the delay before a choice. |

## SettingsChoice

[Source](../../src/Shvlchck.Menus/SettingsScreen.cs) · [AI guide](../man/AI-Guide.md#a-page-for-settings)

One of the things that a line of the page for settings can be set to, for data files.

Use `new SettingsChoice { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `required string Id { get; init; }` | Gets the name that the game knows. |
| `required string Text { get; init; }` | Gets what players read. |

## SettingsLine

[Source](../../src/Shvlchck.Menus/SettingsScreen.cs) · [AI guide](../man/AI-Guide.md#a-page-for-settings)

A line of the page for settings, for data files. It has either a setting that the engine knows or a name of its own.

Use `new SettingsLine { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `required string Text { get; init; }` | Gets what players read. |
| `SettingsLineKind? Setting { get; init; }` | Gets the setting of the engine, or null for a line that only this game has. |
| `string? Name { get; init; }` | Gets the name of a line that only this game has, or null. |
| `IReadOnlyList<SettingsChoice>? Choices { get; init; }` | Gets what the line can be set to, or null for one without choices. |
| `string? Note { get; init; }` | Gets what the page says while the line is selected, or null. |

## SettingsLineKind

[Source](../../src/Shvlchck.Menus/SettingsScreen.cs) · [AI guide](../man/AI-Guide.md#a-page-for-settings)

What a line of the page for settings shows and changes. The page does all of it without any code of the game.

| Value | Behavior |
| --- | --- |
| `MainVolume` | The volume of everything together, with a bar. |
| `EffectsVolume` | The volume of all sounds that are neither music nor voices, with a bar. |
| `MusicVolume` | The volume of the music, with a bar. |
| `VoicesVolume` | The volume of the voices, with a bar. |
| `SilentInBackground` | Whether nothing is heard while the player uses another program. |
| `Voices` | How voices speak. Its choices are those of `VoiceMode`. |
| `FullScreen` | Whether the game covers the whole screen. |
| `Calm` | Whether effects are calm. |
| `TextSize` | How large texts are. Its choices are those of `ReadingSize`. |
| `TextSpeed` | How fast the words of a story appear. Its choices are those of `ReadingSpeed`. |
| `Keys` | Opens the page for keys and buttons. |
| `Vibration` | How strongly the gamepad vibrates, with a bar. |
| `SaveFolder` | Shows the folder with the player's files. |
| `Portable` | Makes the game portable, and ends that again. |
| `OriginalSettings` | Gives the player all settings of a new player, after a question. |

## SettingsMenu

[Source](../../src/Shvlchck.Menus/SettingsMenu.cs) · [AI guide](../man/AI-Guide.md#a-page-for-settings)

The page on which players change everything that they can set in a game. Call `Step` in each step while the page is on the screen, and draw it with `MenuPainter.Draw(Graphics.Frame, SettingsMenu)`. It changes and saves `SettingsKeeper.Current` by itself, and the game applies the settings in every step, so that each change is seen and heard at once. The page for keys and buttons opens inside it, and it makes the game portable without help. All texts follow the size that the player chose, also on this page.

| Member | Behavior |
| --- | --- |
| `SettingsMenu(SettingsKeeper settings, SettingsScreen screen, MenuStyle style, PlayerFiles? player = null, ControlsKeeper? controls = null)` | Creates the page. Its first line is selected. `settings` — What keeps the settings. `screen` — The lines, texts and places. `style` — The sizes and colors that all menus of the game share, before the player's text size changes them. `player` — The player's files, which a game gets as `start.PlayerFiles`. Only the lines `SettingsLineKind.SaveFolder` and `SettingsLineKind.Portable` need them. `controls` — What keeps the keys and buttons. Only the line `SettingsLineKind.Keys` needs it. `ShvlchckException` — Thrown when the page has a mistake, such as a line without choices, or a line needs something that is missing here. Passing null for `settings` or `screen` or `style` throws `ArgumentNullException`. |
| `string SelectedName { get; }` | Gets the name of the selected line: the one that it has in `settings-page.json` as its setting or name, or "back". While the page asks a question, it is "yes" or "no". |
| `string? Question { get; }` | Gets the question that the page asks now, or null. |
| `ControlsMenu? KeysPage { get; }` | Gets the page for keys and buttons while it is open inside this one, or null. |
| `SettingsMenuResponse Step(StepTime time, InputState input)` | Lets the player use the page for one step. `time` — How long the step is. `input` — What the player does. The game's `input.json` needs the same actions as for every menu. Returns what happened. The settings have already changed. They are saved at once, or, while the mouse button is held, once it is up. Passing null for `input` throws `ArgumentNullException`. |
| `void Select(string name)` | Selects a line by its name, such as to continue where the player was. `name` — The name, as in `SelectedName`. `ArgumentException` — Thrown when the page does not show such a line now. |
| `MenuBox GetRow(string name)` | Gives the area of a line, such as to click on it in a test. `name` — The name, as in `SelectedName`. Returns the area, in the unit of `MenuStyle.DesignWidth`. It is outside the list for a line that does not show now. `ArgumentException` — Thrown when the page does not show such a line now. |
| `MenuBox GetSlider(string name)` | Gives the area of the bar in a line that has one. `name` — The name, as in `SelectedName`. Returns the area, in the unit of `MenuStyle.DesignWidth`. `ArgumentException` — Thrown when the page does not show such a line now. |
| `void ReportState(GameState state)` | Adds what is selected and what the page says to what a game reports about itself. `state` — What the game adds the rest to. Passing null for `state` throws `ArgumentNullException`. |

Example from the AI guide

*Not compiled.*

```csharp
page = new SettingsMenu(settings, screen, menus.Style, playerFiles, keys);
```

## SettingsMenuResponse

[Source](../../src/Shvlchck.Menus/SettingsMenu.cs) · [AI guide](../man/AI-Guide.md#a-page-for-settings)

What the player did on the page for settings during one step. `HasMoved` — Whether something else is selected now, or a setting changed. This is the moment for a soft sound. `HasChosen` — Whether the player chose something, such as a line that is switched, or a new key. `IsLeaving` — Whether the player wants to leave the page. The game then shows what was there before. `FolderToShow` — The folder with the player's files when the player wants to see it, and null in every other step. Give it to `GameWindow.ShowFolder`.

Construct with `SettingsMenuResponse(bool HasMoved, bool HasChosen, bool IsLeaving, string? FolderToShow)`. The arguments are init-only properties and deconstruct in that order.

## SettingsPart

[Source](../../src/Shvlchck.Menus/SettingsScreen.cs) · [AI guide](../man/AI-Guide.md#a-page-for-settings)

A part of the page for settings, such as sound, for data files.

Use `new SettingsPart { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `required string Heading { get; init; }` | Gets the text above the lines. |
| `required IReadOnlyList<SettingsLine> Lines { get; init; }` | Gets the lines. |

## SettingsScreen

[Source](../../src/Shvlchck.Menus/SettingsScreen.cs) · [AI guide](../man/AI-Guide.md#a-page-for-settings)

The page on which players change their settings: the contents of `settings-page.json`. Give it to a `SettingsMenu`. Text sizes and most colors come from the `MenuStyle`, and all places are in its unit. Its schema is `schemas/settings-page.schema.json`.

Use `new SettingsScreen { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `const string FileName = "settings-page.json"` | The name of the file in the game's data folder. |
| `static DataFormat<SettingsScreen> Format { get; }` | Gets the format of the file. |
| `required string Heading { get; init; }` | Gets the large text. |
| `required float HeadingTop { get; init; }` | Gets where the top of the heading is. File range is 0 to 10000. |
| `required IReadOnlyList<SettingsPart> Parts { get; init; }` | Gets the parts of the page. |
| `required float ListTop { get; init; }` | Gets where the top of the first line is. File range is 0 to 10000. |
| `required float ListHeight { get; init; }` | Gets the height of all lines that show at once. File range is 1 to 10000. |
| `required float RowHeight { get; init; }` | Gets the height of a line. File range is 1 to 1000. |
| `required float RowWidth { get; init; }` | Gets the width of a line. File range is 10 to 10000. |
| `required float MessageTop { get; init; }` | Gets where the top of the message is. File range is 0 to 10000. |
| `required float MessageHeight { get; init; }` | Gets the height that the message can have. File range is 1 to 10000. |
| `required Color UnavailableColor { get; init; }` | Gets the color of a line that cannot be used now. |
| `required Color WarningColor { get; init; }` | Gets the color of a message that the player should notice. |
| `required SettingsTexts Texts { get; init; }` | Gets the texts that belong to no line. |

Example from the AI guide

*Not compiled.*

```csharp
settings = new SettingsKeeper(files, data.Read(PlayerSettings.FileName, PlayerSettings.Format), screen);
```

## SettingsTexts

[Source](../../src/Shvlchck.Menus/SettingsScreen.cs) · [AI guide](../man/AI-Guide.md#a-page-for-settings)

What the page for settings says, for data files. It is a part of a `SettingsScreen`.

Use `new SettingsTexts { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `required string Back { get; init; }` | Gets the text of the line that leaves the page. |
| `required string Yes { get; init; }` | Gets the answer yes. |
| `required string No { get; init; }` | Gets the answer no. |
| `string? SaveFolder { get; init; }` | Gets where the files are, or null for a page without that line. |
| `string? OriginalSettingsQuestion { get; init; }` | Gets the question before all settings are reset, or null for a page without that line. |
| `string? OriginalSettingsDone { get; init; }` | Gets the message after all settings were reset, or null for a page without that line. |
| `PortableTexts? Portable { get; init; }` | Gets the texts about a portable game, or null for a page without that line. |

## GameMenus

[Source](../../src/Shvlchck.Menus/GameMenus.cs) · [AI guide](../man/AI-Guide.md#menus)

`abstract record GameMenus`

What the file with the menus has in every game, for data files. A game adds its own menus in a record that inherits from it. The file is usually `menus.json`. `PlayerPages` makes the pages that every game has from it, and `MenuFlow<TScreen, TAction>` leads from one menu to the next.

Derive a record from `GameMenus` and set the required properties.

| Member | What it does |
| --- | --- |
| `required MenuStyle Style { get; init; }` | Gets the sizes and colors that all menus share. |
| `required ControlsScreen Keys { get; init; }` | Gets the page on which players choose their keys and buttons. |
| `required PlayerFileTexts PlayerFiles { get; init; }` | Gets what the menus say when the player's files are damaged or cannot be saved. |

## MenuFlow

[Source](../../src/Shvlchck.Menus/MenuFlow.cs) · [AI guide](../man/AI-Guide.md#menus)

`abstract class MenuFlow<TScreen, TAction> where TScreen : struct, Enum where TAction : struct, Enum`

Leads from one menu to the next and back: it makes the menu of each screen, and remembers which one opened a page. A game inherits from it, and says which menu a screen has and what its lines do. It knows nothing about pictures, sounds or windows. After each step, the game looks at `MenuSounds`, `RequestedFolder`, `AreLicensesRequested` and `IsQuitRequested`, and does what they say. `TScreen` — Everything that the player can see, such as the title screen, the game itself and each page. `TAction` — What the lines of the game's menus do.

Derive a type from `MenuFlow` and implement its abstract members.

| Member | What it does |
| --- | --- |
| `protected MenuFlow(PlayerPages pages)` | Creates the flow. It shows nothing before `Begin`. `pages` — The pages that every game has. `ArgumentNullException` if `pages` is null. |
| `SettingsKeeper Settings { get; }` | Gets what keeps the settings. |
| `TScreen Screen { get; }` | Gets what the player sees. |
| `Menu<TAction>? Menu { get; }` | Gets the menu on the screen, or null on a screen without one, such as the game itself or a page. |
| `SettingsMenu? SettingsPage { get; }` | Gets the page for settings while it is open, or null. |
| `(bool HasMoved, bool HasChosen) MenuSounds { get; protected set; }` | Gets or sets what the menus did in the last step, for their sounds. |
| `string? RequestedFolder { get; }` | Gets the folder with the player's files when the player asked to see it in the last step, or null. |
| `bool AreLicensesRequested { get; protected set; }` | Gets or sets whether the player asked for the licenses in the last step. |
| `bool IsQuitRequested { get; protected set; }` | Gets or sets whether the player wants to leave the game. |
| `void StepSettingsPage(StepTime time, InputState input)` | Lets the player use the page for settings for one step. Without an open page, it does nothing. `time` — How long the step is. `input` — What the player does. The page also needs a key that was pressed. |
| `void CloseManual()` | Shows the menu again that opened the manual. Without an open manual, it does nothing. |
| `protected abstract MenuScreen<TAction>? FindMenu(TScreen screen)` | Finds the menu of a screen. `screen` — The screen. **Returns** The menu, or null for a screen without one. |
| `protected void Begin(TScreen firstScreen)` | Checks the menus of all screens and the page for settings, and shows the first screen. Call it at the end of the constructor, so that a mistake in a menu stops the game at the start, and not when the player gets there. `firstScreen` — The first screen. `ShvlchckException` — Thrown when a menu has a mistake, such as no lines. |
| `protected void CheckMenu(MenuScreen<TAction>? menu)` | Checks a menu that a screen has only sometimes. Call it for each of them at the start. `menu` — The menu, or null for none. `ShvlchckException` — Thrown when the menu has a mistake, such as no lines. |
| `protected void ForgetRequests()` | Forgets what the player asked for, and the sounds. Call it at the beginning of each step. |
| `protected TAction? StepMenu(in MenuInput input)` | Lets the player use the menu on the screen for one step. `input` — What the player does. **Returns** What the line does that the player chose, or null. |
| `protected virtual void Open(TScreen screen)` | Shows a screen, with its menu if it has one. `screen` — The screen. |
| `protected void OpenPage(TScreen page)` | Shows a page, and remembers the screen before it with its selected line, for `GoBack`. `page` — The screen of the page. |
| `protected void OpenSettings(TScreen page)` | Opens the page for settings. Call `StepSettingsPage` in each step while it is open. `page` — The screen of the page. |
| `protected void OpenManual(TScreen page)` | Opens the page with the manual. The game draws and steps its `ManualMenu` until `CloseManual`. `page` — The screen of the page. |
| `protected void GoBack()` | Shows the screen again that opened the page, with the same line selected. |

## Notice

[Source](../../src/Shvlchck.Menus/Notice.cs) · [AI guide](../man/AI-Guide.md#menus)

`sealed class Notice(int stepsToStay)`

What has just happened, in words that stay on the screen for a while. `stepsToStay` — How many steps the words stay.

Pass the arguments shown above.

| Member | What it does |
| --- | --- |
| `string? Words { get; }` | Gets the words, or null when they have been on the screen long enough. |
| `void Step()` | Goes on by one step. A game can wait with it while something else is read. |
| `void Clear()` | Takes the words away at once. |
| `void Add(string more)` | Says something more, after what is on the screen already. `more` — The words. |

Given `Notice notice, string message`.

```csharp
notice.Add(message);
```

## PlayerPages

[Source](../../src/Shvlchck.Menus/PlayerPages.cs) · [AI guide](../man/AI-Guide.md#menus)

`sealed class PlayerPages`

The pages that every game has: settings, keys and buttons, and the manual, with what the player chose on them.

Load it with `PlayerPages.Load`.

| Member | What it does |
| --- | --- |
| `SafePlayerFiles Files { get; }` | Gets the player's files, for everything that the game keeps. A damaged one counts as none. |
| `SettingsKeeper Settings { get; }` | Gets what keeps the player's settings. |
| `ControlsKeeper Keys { get; }` | Gets what keeps the keys and buttons that the player chose. |
| `static PlayerPages Load(GameData data, GameMenus menus, PlayerFiles playerFiles, ChosenControls controls)` | Reads the pages and what the player chose on them. The game's data needs `settings-page.json` and `settings.json`. `data` — The game's data. `menus` — The file with the menus of the game. `playerFiles` — The player's files, which a game gets as `start.PlayerFiles`. `controls` — The controls of the game, which a game gets as `start.Controls`. `ShvlchckException` — Thrown when a file is missing or has a mistake. The message says how to correct it. **Returns** The pages. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `menus` is null. `ArgumentNullException` if `playerFiles` is null. `ArgumentNullException` if `controls` is null. |
| `SettingsMenu CreateSettingsMenu()` | Creates the page for settings, with the one for keys and buttons. Its first line is selected. `ShvlchckException` — Thrown when the page has a mistake, such as a line without choices. **Returns** The page. |
| `ManualMenu LoadManualMenu(GraphicsDevice graphics)` | Loads the page with the manual. Its texts and places are in `manual-page.json` of the game's data, and `game.json` needs `"showsManual": true`. `graphics` — The graphics card, which gets the letters and pictures of the page. `ShvlchckException` — Thrown when a file is missing or has a mistake, or when the font lacks a character. **Returns** The page, which shows the list of all pages. `ArgumentNullException` if `graphics` is null. |

Given `GameData data, GameMenus menus, PlayerFiles files, ChosenControls controls`.

```csharp
var pages = PlayerPages.Load(data, menus, files, controls);
```

## QuestLine

[Source](../../src/Shvlchck.Menus/QuestsMenu.cs) · [AI guide](../man/AI-Guide.md#menus)

`readonly record struct QuestLine(string Name, string Says, bool IsDone = false)`

A quest on the page: what it is called, what it says now, and whether it is done. `Name` — The name that the player sees. `Says` — The sentence of what to do now, or of the end. `IsDone` — Whether it is done, which puts it below the ones that are open.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## QuestsMenuResponse

[Source](../../src/Shvlchck.Menus/QuestsMenu.cs) · [AI guide](../man/AI-Guide.md#menus)

`readonly record struct QuestsMenuResponse(bool HasMoved, bool IsLeaving)`

What one step on the page with the quests did. `HasMoved` — Whether the list scrolled, such as for a sound. `IsLeaving` — Whether the player wants to leave the page.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## QuestsMenu

[Source](../../src/Shvlchck.Menus/QuestsMenu.cs) · [AI guide](../man/AI-Guide.md#quests-doors-keys-and-chests)

`sealed class QuestsMenu`

The page with what is open and what is done, in the style of the menus. It takes plain lines of text, so that it works with any list of tasks, and scrolls with the mouse, the keys and a gamepad. Make a new one each time the page opens. Draw it with `MenuPainter.Draw(Frame, QuestsMenu)`. A list that overlaps the button or a button that extends below the page causes `ShvlchckException`.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `QuestsMenu(QuestsScreen screen, MenuStyle style, Font font, IReadOnlyList<QuestLine> quests, ReadingSize? textSize = null)` | Creates the page. `screen` — Where its things are. `style` — The style of the menus. `font` — The font of the style, with which the sentences are split into lines. `quests` — The quests, in the order in which they show. Open ones come first, whatever their order. `textSize` — How large the player wants to read, or null for the normal size. `ArgumentNullException` if `screen` is null. `ArgumentNullException` if `style` is null. `ArgumentNullException` if `font` is null. `ArgumentNullException` if `quests` is null. A list that overlaps the button or a button that extends below the page causes `ShvlchckException`. |
| `MenuBox Button { get; }` | Gets the button that leaves the page, in the picture of the menus. |
| `static string? FindMistake(QuestsScreen screen, MenuStyle style, Font font, string sentence)` | Says what is wrong with a sentence on the page, so that a game can check its quests when it loads. `screen` — Where the things of the page are. `style` — The style of the menus. `font` — The font of the style. `sentence` — The sentence. **Returns** What is wrong, or null when it fits at every text size. `ArgumentNullException` if `screen` is null. `ArgumentNullException` if `style` is null. `ArgumentNullException` if `font` is null. `ArgumentNullException` if `sentence` is null. |
| `QuestsMenuResponse Step(InputState input)` | Lets the player scroll and leave the page. `input` — The input of this step, with the actions of the menus. **Returns** What happened. `ArgumentNullException` if `input` is null. |
| `void ReportState(GameState state)` | Writes what the page shows into a report on the game. `state` — The report. `ArgumentNullException` if `state` is null. |

Given `QuestsMenu menu, InputState input`.

```csharp
var response = menu.Step(input);
```

## QuestsTexts

[Source](../../src/Shvlchck.Menus/QuestsScreen.cs) · [AI guide](../man/AI-Guide.md#menus)

`sealed record QuestsTexts`

The words of the page with the quests, such as in the language of a game.

Create it with `new QuestsTexts { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Open { get; init; }` | Gets the line above what is open. |
| `required string Done { get; init; }` | Gets the line above what is done. |
| `required string Empty { get; init; }` | Gets what the page says while there is nothing on it. |
| `required string Back { get; init; }` | Gets the button that leaves the page. |

## QuestsScreen

[Source](../../src/Shvlchck.Menus/QuestsScreen.cs) · [AI guide](../man/AI-Guide.md#menus)

`sealed record QuestsScreen`

Where the things of the page with the quests are, which `QuestsMenu` shows. All places are in the picture of the `MenuStyle`. The page has a heading, the lines of what is open and what is done, and a button. A sentence that is too long for a line takes up to three of them.

Create it with `new QuestsScreen { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Heading { get; init; }` | Gets the heading. |
| `required float HeadingTop { get; init; }` | Gets the top of the heading. In a data file, minimum `0`, maximum `10000`. |
| `required float ListTop { get; init; }` | Gets the top of the first line. In a data file, minimum `0`, maximum `10000`. |
| `required int VisibleLines { get; init; }` | Gets how many lines show at once. In a data file, minimum `3`, maximum `100`. |
| `required float RowHeight { get; init; }` | Gets the distance from one line to the next. In a data file, minimum `1`, maximum `1000`. |
| `required float RowWidth { get; init; }` | Gets the width of a line. In a data file, minimum `100`, maximum `10000`. |
| `required float ButtonTop { get; init; }` | Gets the top of the button. In a data file, minimum `0`, maximum `10000`. |
| `required Color DoneColor { get; init; }` | Gets the color of what is done. |
| `required QuestsTexts Texts { get; init; }` | Gets the words of the page. |

## ResultLine

[Source](../../src/Shvlchck.Menus/ResultsList.cs) · [AI guide](../man/AI-Guide.md#menus)

`readonly record struct ResultLine(string Value, string? Text = null)`

One line of a list of results, ready to show. `Value` — The result, such as "1250" or "1:05.23". It stands at the right. `Text` — What belongs to it, such as "Level 3", or null. It stands beside the place.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## ResultsList

[Source](../../src/Shvlchck.Menus/ResultsList.cs) · [AI guide](../man/AI-Guide.md#menus)

`sealed record ResultsList(string Name, IReadOnlyList<ResultLine> Lines)`

A list of results, ready to show on a `ResultsMenu`. `Name` — What the list is about, such as "The meadow, 3 laps". `Lines` — The results, with the best one first.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## ResultsMenuResponse

[Source](../../src/Shvlchck.Menus/ResultsMenu.cs) · [AI guide](../man/AI-Guide.md#menus)

`readonly record struct ResultsMenuResponse(bool HasMoved, bool IsLeaving)`

What happened on the page with results in one step. `HasMoved` — Whether another list shows, or other lines of it. A game can play a sound then. `IsLeaving` — Whether the player leaves the page. Show the menu from before, or go on with the game.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## ResultsMenu

[Source](../../src/Shvlchck.Menus/ResultsMenu.cs) · [AI guide](../man/AI-Guide.md#a-list-of-the-best-results)

`sealed class ResultsMenu`

A page with the best results in the style of the menus. It is used with the mouse, the keyboard or a gamepad. There are two kinds. The one with all lists opens from a menu: left and right show another list. The one from `AfterGame` shows a single list with the new result marked, and says which place it has. It knows only lines of text, so the results can come from anywhere, such as the library Shvlchck.Records. Call `Step(InputState)` once in each step, and `MenuPainter.Draw(Shvlchck.Graphics.Frame, ResultsMenu)` to draw it.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `ResultsMenu(ResultsScreen screen, MenuStyle style, IReadOnlyList<ResultsList> lists, ReadingSize? textSize = null, int shown = 0)` | Creates the page with all lists. `screen` — The places and texts of the page. `style` — The sizes and colors of the menus, as they are in the file. `lists` — The lists. There must be at least one. `textSize` — The text size that the player chose, or null for the normal one. `shown` — Which of the lists shows first. `ArgumentException` — Thrown when there is no list. `ShvlchckException` — Thrown when the parts of the page do not fit below each other. |
| `int Shown { get; }` | Gets which of the lists shows. |
| `ResultsList List { get; }` | Gets the list that shows. |
| `string? Message { get; }` | Gets what the page says about the game that was just played, or null on the page with all lists. |
| `MenuBox Button { get; }` | Gets the button that leaves the page, in units of the menus. |
| `static ResultsMenu AfterGame(ResultsScreen screen, MenuStyle style, ResultsList list, string value, int? place, ReadingSize? textSize = null)` | Creates the page for the end of a game, with its list and its place. `screen` — The places and texts of the page. `style` — The sizes and colors of the menus, as they are in the file. `list` — The list, with the new result in it. `value` — The new result, ready to show. `place` — The place of the new result, where 0 is the best, or null when it is not in the list. `textSize` — The text size that the player chose, or null for the normal one. `ShvlchckException` — Thrown when the parts of the page do not fit below each other. **Returns** The page. `ArgumentNullException` if `screen` is null. `ArgumentNullException` if `list` is null. `ArgumentNullException` if `value` is null. |
| `ResultsMenuResponse Step(InputState input)` | Goes on by one step. `input` — What the player does. **Returns** What happened. `ArgumentNullException` if `input` is null. |
| `void ReportState(GameState state)` | Writes down what shows, for the state report of the game. `state` — The report. `ArgumentNullException` if `state` is null. |
| `MenuBox GetArrow(bool isNext)` | Gives the box with the arrow to another list, in units of the menus. `isNext` — True for the arrow at the right, false for the one at the left. **Returns** The box. On a page with a single list, nothing is drawn there. |

Given `ResultsMenu menu, InputState input`.

```csharp
var response = menu.Step(input);
```

## ResultsTexts

[Source](../../src/Shvlchck.Menus/ResultsScreen.cs) · [AI guide](../man/AI-Guide.md#menus)

`sealed record ResultsTexts`

What the page with results says, for data files. It is a part of a `ResultsScreen`.

Create it with `new ResultsTexts { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Place { get; init; }` | Gets how the place of a result is written. |
| `required string Empty { get; init; }` | Gets what an empty list says. |
| `required string Back { get; init; }` | Gets the text of the button that leaves the page with all lists. |
| `required string GoOn { get; init; }` | Gets the text of the button that goes on after a game. |
| `required string NewBest { get; init; }` | Gets what the page says after a game that is the best one. |
| `required string NewPlace { get; init; }` | Gets what the page says after a game with another place in the list. |
| `required string NoPlace { get; init; }` | Gets what the page says after a game that is not in the list. |

## ResultsScreen

[Source](../../src/Shvlchck.Menus/ResultsScreen.cs) · [AI guide](../man/AI-Guide.md#menus)

`sealed record ResultsScreen`

The page with the best results, for data files. Put it into the menu file of the game and give it to a `ResultsMenu`. Its texts, colors and margins come from the `MenuStyle`.

Create it with `new ResultsScreen { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required string Heading { get; init; }` | Gets the heading. |
| `required float HeadingTop { get; init; }` | Gets the top of the heading. In a data file, minimum `0`, maximum `10000`. |
| `required float NameTop { get; init; }` | Gets the top of the line with the name of the list. In a data file, minimum `0`, maximum `10000`. |
| `required float ListTop { get; init; }` | Gets the top of the results. In a data file, minimum `0`, maximum `10000`. |
| `required int VisibleLines { get; init; }` | Gets how many results show at once. In a data file, minimum `1`, maximum `100`. |
| `required float RowHeight { get; init; }` | Gets the distance from one line to the next. In a data file, minimum `1`, maximum `1000`. |
| `required float RowWidth { get; init; }` | Gets the width of a line. In a data file, minimum `1`, maximum `10000`. |
| `required float PlaceWidth { get; init; }` | Gets how much of a line the place has. In a data file, minimum `1`, maximum `10000`. |
| `required float MessageTop { get; init; }` | Gets the top of what the page says after a game. In a data file, minimum `0`, maximum `10000`. |
| `required float ButtonTop { get; init; }` | Gets the top of the button. In a data file, minimum `0`, maximum `10000`. |
| `required Color NewColor { get; init; }` | Gets the color of the result of the game that was just played. |
| `required ResultsTexts Texts { get; init; }` | Gets what the page says. |

## ScreenText

[Source](../../src/Shvlchck.Menus/ScreenText.cs) · [AI guide](../man/AI-Guide.md#menus)

`sealed class ScreenText : IDisposable`

Writes texts at the top or the bottom of the screen, with the keys in them that the player has now. Dispose it to free its font.

Load it with `ScreenText.Load`. Dispose it when you finish using it.

| Member | What it does |
| --- | --- |
| `const int TextLayer = -1` | The layer on the screen for texts and other signs. The menus are on layer 0 and above. |
| `static ScreenText Load(GameData data, string fileName, ChosenControls controls, ControlsScreen keys, SettingsKeeper settings, GraphicsDevice graphics)` | Loads the look and the font. `data` — The game's data. `fileName` — The file with the look, such as `screen-text.json`. `controls` — The keys and buttons that the player has chosen. `keys` — The page with the actions, which knows all their names. `settings` — The player's settings, for the size of the texts. `graphics` — The graphics card. `ShvlchckException` — Thrown when the file or the font is missing or has a mistake. **Returns** What writes the texts. `ArgumentNullException` if `data` is null. `ArgumentNullException` if `controls` is null. `ArgumentNullException` if `keys` is null. `ArgumentNullException` if `settings` is null. `ArgumentNullException` if `graphics` is null. |
| `string NameControls(string text)` | Replaces the name of each action in braces, such as `{swing}`, by the key or button that does it now. It is only for drawing, because a recording does not know which device was used. `text` — The text. **Returns** The text with the names of the keys. `ArgumentNullException` if `text` is null. |
| `void Draw(Frame frame, string content, bool isAtTop)` | Writes a text with a panel behind it. `frame` — The frame. `content` — The text. `isAtTop` — Whether it is at the top of the screen, or at the bottom. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `content` is null. |
| `void Dispose()` | Frees the font. |

Given `ScreenText text, Frame frame, string message`.

```csharp
text.Draw(frame, message, isAtTop: true);
```

## ScreenTextFile

[Source](../../src/Shvlchck.Menus/ScreenTextFile.cs) · [AI guide](../man/AI-Guide.md#menus)

`sealed record ScreenTextFile`

The contents of a file such as `screen-text.json`: how the texts look that a game writes on the screen.

Create it with `new ScreenTextFile { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `static DataFormat<ScreenTextFile> Format { get; }` | Gets the format, with which a game reads the file. Format version 1. |
| `required string Font { get; init; }` | Gets the font. |
| `required float LineShare { get; init; }` | Gets the height of a line, as a share of the height of the window. In a data file, minimum `0.01`, maximum `0.2`. |
| `required float MarginShare { get; init; }` | Gets the space around a text, as a share of the height of the window. In a data file, minimum `0`, maximum `0.2`. |
| `required Color Color { get; init; }` | Gets the color of the text. |
| `required Color Panel { get; init; }` | Gets the color behind it. |

***

❰ [Back to the API reference](README.md)
