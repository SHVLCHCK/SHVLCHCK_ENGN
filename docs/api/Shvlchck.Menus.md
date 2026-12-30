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
| [VoicesSetting](#voicessetting) | What the player wants to hear when somebody speaks. |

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

Construct `MenuPainter(MenuStyle style, Font font, GraphicsDevice graphics)` while loading with the menu style, a drawing font and the game graphics device. Null arguments throw `ArgumentNullException`. Use during drawing with the current frame.

| Method | Meaning |
| --- | --- |
| `void Draw<TAction>(Frame frame, Menu<TAction> menu, string? note = null)` | Draws the shade and menu. The optional note replaces the screen’s note. `TAction` is an enum. Null frame or menu throws `ArgumentNullException`. |
| `void DrawProblem(Frame frame, PlayerFileProblem problem, PlayerFileTexts texts)` | Draws the unreadable or unsaved warning. Draws nothing for `None`. Null texts throw `ArgumentNullException`. A warning uses the same frame checks as `Write`. |
| `void Write(Frame frame, string content, TextStyle textStyle, float x, float top, TextAlignment alignment = TextAlignment.Center)` | Draws text at horizontal anchor `x` and vertical top in design units. The alignment selects which edge or center uses that anchor. Null frame or style throws `ArgumentNullException`. Null content can throw `ArgumentException` from text drawing. Font or drawing errors can propagate. |
| `void Dispose()` | Frees painter resources. Keep the supplied font alive while drawing and dispose it with its owner. |

| Member | Behavior |
| --- | --- |
| `void Draw(Frame frame, ControlsMenu menu)` | Covers the game with the shade, and draws the page for keys and buttons on it. `frame` — The picture to draw on. `menu` — The page. A text that is too long for its place is written smaller. Passing null for `frame` or `menu` throws `ArgumentNullException`. |
| `void Draw(Frame frame, SettingsMenu menu)` | Covers the game with the shade, and draws the page for settings on it, or the one for keys that is open inside it. `frame` — The picture to draw on. `menu` — The page. A text that is too long for its place is written smaller. Passing null for `frame` or `menu` throws `ArgumentNullException`. |
| `void Draw(Frame frame, ManualMenu menu)` | Covers the game with the shade, and draws the page with the manual on it. `frame` — The picture to draw on. `menu` — The page. Passing null for `frame` or `menu` throws `ArgumentNullException`. |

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

| Member | Behavior |
| --- | --- |
| `int? VibrationStrength { get; init; }` | Gets how strongly the gamepad vibrates, from 0 for not at all to 100. It is null in a game without vibration, and in files that were saved before a game had it. `SettingsKeeper` then takes the one of a new player. File range is 0 to 100. |
| `int? MainVolume { get; init; }` | Gets the volume of everything together, from 0 for silent to 100, or null in a game without it. File range is 0 to 100. |
| `bool? IsSilentInBackground { get; init; }` | Gets whether nothing is heard while the player uses another program, or null in a game that does not ask. |
| `VoicesSetting? Voices { get; init; }` | Gets how voices speak, or null in a game without voices. |
| `bool? IsCalm { get; init; }` | Gets whether effects are calm, or null in a game that does not ask. |
| `ReadingSize? TextSize { get; init; }` | Gets how large texts are, or null in a game that does not ask. |
| `ReadingSpeed? TextSpeed { get; init; }` | Gets how fast the words of a story appear, or null in a game that does not ask. |
| `IReadOnlyDictionary<string, string>? Choices { get; init; }` | Gets what the player chose in the lines that only this game has, by the names of the lines, or null in a game without them. `SettingsKeeper.GetChoice` reads one. |
| `float MainLoudness { get; }` | Gets `MainVolume` in the form that the sound mixer's `MainVolume` takes. Without one, it is the loudest. |
| `float TextScale { get; }` | Gets how many times as high as normal texts are, from `TextSize`: 1, 1.25 or 1.5. Multiply the line heights of the game's own texts with it. Menus take `MenuStyle.WithTextSize` instead. |
| `VoicesSetting VoicesOrFirst { get; }` | Gets `Voices`, or the first way to speak when the game does not ask. |
| `float VibrationShare { get; }` | Gets `VibrationStrength` in the form that `GamepadVibration.PlayerStrength` takes. Without one, it is the strongest. |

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

[Source](../../src/Shvlchck.Menus/SettingsScreen.cs) · [AI guide](../man/AI-Guide.md#a-page-for-settings)

What the page for settings says about a portable game, for data files. It is a part of `SettingsTexts`.

Use `new PortableTexts { … }` and set all required properties.

| Member | Behavior |
| --- | --- |
| `required string Stop { get; init; }` | Gets the text of the line in a game that is portable. |
| `required string StopNote { get; init; }` | Gets what the page says about that line while it is selected. |
| `required string Started { get; init; }` | Gets the message after the game became portable. |
| `required string Stopped { get; init; }` | Gets the message after the game stopped being portable. |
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
| `Voices` | How voices speak. Its choices are those of `VoicesSetting`. |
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

## VoicesSetting

[Source](../../src/Shvlchck.Menus/VoicesSetting.cs) · [AI guide](../man/AI-Guide.md#a-page-for-settings)

What the player wants to hear when somebody speaks. It has the same names and numbers as `VoiceMode` of the library for voices, which menus do not need. So a game with voices writes `speech.Mode = (VoiceMode)settings.VoicesOrFirst`.

| Value | Behavior |
| --- | --- |
| `WordsAndMurmurs` | Each voice speaks as it was made: some say real words, and others murmur. |
| `OnlyMurmurs` | Everybody murmurs. |
| `Silent` | Nobody is heard. |

***

❰ [Back to the API reference](README.md)
