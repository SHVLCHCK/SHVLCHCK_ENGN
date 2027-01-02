❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Panels</h1>

</div>

This library lays out interactive controls, handles keyboard and mouse input, and draws the result. It also keeps editable versions for undo and redo. It depends on [Shvlchck.Core](../../src/Shvlchck.Core/), [Shvlchck.Graphics](../../src/Shvlchck.Graphics/) and [Shvlchck.Manuals](Shvlchck.Manuals.md).

| Type | What it does |
| --- | --- |
| [ToolScreen](#toolscreen) | Builds and draws a step’s controls and keeps their interaction state. |
| [PanelStyle](#panelstyle) | Collects control fonts, dimensions and colors. |
| [PanelFontNames](#panelfontnames) | Names the normal and bold TrueType fonts. |
| [PanelSizes](#panelsizes) | Sets logical control dimensions. |
| [PanelColors](#panelcolors) | Sets control colors and disabled appearance. |
| [AreaSide](#areaside) | Names the side of the available space to occupy. |
| [AreaOptions](#areaoptions) | Controls padding, background and border behavior. |
| [OwnControl](#owncontrol) | Reports one custom control’s actual bounds and input. |
| [ChangeHistory](#changehistory) | Keeps whole versions for undo, redo and tracking unsaved work. |
| [PanelsErrorCodes](#panelserrorcodes) | Names stable error codes for panel failures. |
| [ManualPanel](#manualpanel) | The manual of a program such as an editor. |
| [ManualPanelResponse](#manualpanelresponse) | What the player did in the manual during one step. |
| [ManualPanelTexts](#manualpaneltexts) | The words around the manual. |
| [ProgramBar](#programbar) | What an editor has around its pages: the tabs at the top, how large everything is, and the manual that can cover the page. |
| [CardSizes](#cardsizes) | How cards with pictures stand in the room that there is. |
| [ShownCard](#showncard) | A card that `ToolScreen.Card` put on the screen. |

## ToolScreen

[Source](../../src/Shvlchck.Panels/ToolScreen.cs) · [AI guide](../man/AI-Guide.md#buttons-sliders-and-text-fields)

Construct `ToolScreen(PanelStyle style, GameData data, GraphicsDevice? graphics, string pressAction = "press")`. Supply a style and game data that contains its fonts. Use null graphics for a screen that will only process input. The press action should map to the left mouse button alone. Null style, data or action throws `ArgumentNullException`. A blank action throws `ArgumentException`.

Keep the screen across steps. Call `Begin`, describe the controls, then call `End` in the game update. Call `Draw` with the current frame later. Control names must be unique within their area and name scope. A name with `##` can carry an identifier suffix that is hidden from the player. The style uses logical units for a 100% display. Control rectangles returned for drawing are in screen pixels.

| Property | Meaning |
| --- | --- |
| `PanelStyle Style { get; }` | Style supplied at construction. |
| `float Zoom { get; set; }` | Additional scale from 0.5 to 3, default 1. Invalid values including `NaN` throw `ArgumentException`. |
| `float Scale { get; }` | Pixels per logical unit, based on display scale times zoom after the screen has prepared its style. Before that it returns zoom. |
| `TypingMode Typing { get; }` | Text mode when a field has focus, otherwise controls mode. Give it to the game window after the step. |
| `string? CopiedText { get; }` | Text copied in this step, or null. Forward it to the window to copy to the system clipboard. |
| `bool IsChanging { get; }` | Whether a value is being edited across steps. Use to group edits for undo or saving. |
| `bool HasPopup { get; }` | Whether a question or another pop-up is open. |
| `bool WasListEntered { get; }` | Whether the most recently described list was entered by double click or Enter this step. Read immediately after `List`. |

| Lifecycle and keys | Meaning |
| --- | --- |
| `void Begin(StepTime stepTime, InputState input)` | Starts a step, clears the previous description and preserves focus, editing and scrolling state. Null input throws `ArgumentNullException`. Repeated begin, missing input action and font load failures can throw `ShvlchckException`. |
| `void End()` | Finishes the description and handles unused navigation keys. An unbalanced area, name scope or disabled scope (also one that disables nothing), or an end without a begin, throws `ShvlchckException` with `SHV17002`. |
| `void Draw(Frame frame)` | Draws the most recently described step on the current frame. Null throws `ArgumentNullException`. |
| `bool WasShortcutPressed(char letter, bool hasShift = false)` | Consumes an available shortcut using the lowercase letter or digit and the exact Shift state. Returns false while a pop-up is open or when the focused field needs the shortcut. |
| `bool WasKeyPressed(EditingKey key)` | Consumes an unused editing key, or returns false. Ask after controls have used input. Pop-ups block it. |
| `bool GiveKeyboardTo(string name)` | Focuses a control from the preceding step using its complete name, including a `##` suffix. False if no match. Null name throws `ArgumentNullException`, empty name `ArgumentException`. |
| `void ReportState(GameState state)` | Reports focus, typing, pop-ups and usable control names and centers. Null state throws `ArgumentNullException`. Duplicate fields can throw `ArgumentException`. |
| `void Dispose()` | Releases prepared fonts and shapes. Dispose when replacing or releasing the screen. |

### Layout

[Layout source](../../src/Shvlchck.Panels/ToolScreen.Areas.cs)

| Member | Meaning |
| --- | --- |
| `ScreenArea BeginArea(string name, AreaSide side, float size = 0f, float leastSize = 80f, AreaOptions options = AreaOptions.None)` | Cuts an area from remaining room and returns its content view in screen pixels. Size is logical width for horizontal sides and height for vertical sides. `Rest` takes all remaining room. `leastSize` limits dragging. Use a unique area name. Pair with `EndArea`. |
| `void EndArea()` | Closes the most recently opened area. |
| `float? GetAreaSize(string name)` | Wanted size in logical units, or null if it is not set. Null name throws `ArgumentNullException`. |
| `void SetAreaSize(string name, float size)` | Sets wanted size for an existing or future area. |
| `void SameLine()` | Puts the next control beside the previous one. |
| `void SetNextWidth(float width)` | Sets the next control’s width, including its label, in positive logical units. |
| `float GetFreeWidth()`, `float GetFreeHeight()` | Remaining logical space. In a scrolling area the free height can be 0. |
| `void Space(float height)` | Skips a nonnegative height in logical units. |
| `void BeginNames(int number)`, `void EndNames()` | Opens and closes a scope for repeated control names, using an integer identifier. |
| `void BeginDisabled(bool isDisabled = true)`, `void EndDisabled()` | Opens and closes a disabled scope. False leaves its own scope enabled and respects a disabled outer scope. |

Null or empty required names throw `ArgumentNullException` or `ArgumentException`. Negative or nonfinite sizes and heights, or nonpositive width, throw `ArgumentOutOfRangeException`. Controls outside a step and unmatched end calls can throw `SHV17002`. Duplicate names in a scope can throw `SHV17001`. Both codes are carried by `ShvlchckException`.

### Controls and custom drawing

The boolean controls return true when clicked or when their referenced value changes, as described below. Use the same names across steps to preserve state.

| Member | Meaning |
| --- | --- |
| `void Heading(string text)`, `void Text(string text)`, `void Note(string text)` | Adds heading, ordinary text or quiet explanatory text. Null throws `ArgumentNullException`. |
| `void Separator()` | Adds a dividing line. |
| `bool Button(string name)` | True when activated this step. |
| `bool ToggleButton(string name, ref bool isOn)`, `bool CheckBox(string name, ref bool isOn)` | Changes the supplied toggle and reports whether it changed. |
| `bool Tabs(string name, IReadOnlyList<string> tabs, ref int open)` | Displays tabs and updates the zero-based open index. Null list throws `ArgumentNullException`. Empty list throws `ArgumentOutOfRangeException`. |
| `bool Slider(string name, ref float value, float least, float most, float step = 0f)` | Slider with an editable number. Returns whether the value changed. Positive steps set increments and zero chooses an increment near one hundredth of the range. |
| `bool Slider(string name, ref int value, int least, int most)` | Whole-number slider with increment 1. |
| `bool NumberField(string name, ref float value, float least, float most, float step = 0f)` | Numeric entry by itself. Typed values commit on Enter or loss of focus and are clamped to the range. Unreadable entries leave the value alone. |
| `bool TextField(string name, ref string text, string example = "", int mostCharacters = 1000)` | Single-line text entry. The example is placeholder text. Returns true when the text changes. |
| `bool SearchField(string name, ref string text, string example)` | Search text entry with a clear control and an example. |
| `bool TextArea(string name, ref string text, string example = "", int lines = 6, int mostCharacters = 4000, int mostLines = 0, bool isNameBeside = false)` | Shows a field for text of several lines, with its name above it or beside it. Long lines break between words, and the text scrolls with the cursor and the mouse wheel. Enter begins a new line, Tab goes on to the next control, and Escape brings back the text from before. The value changes with every letter, and its lines end with `\n`. `name` — Its name. One that begins with `##` is not shown. `text` — The text. `example` — What an empty field shows in a pale color. `lines` — How many lines can be seen at once. `mostCharacters` — The most characters that fit. `mostLines` — Up to how many lines the field grows with its text, after which it scrolls. 0 keeps it at `lines`. `lines` and `mostCharacters` must each be at least 1. A nonzero `mostLines` must be at least `lines`. Violations throw `ArgumentOutOfRangeException`. `isNameBeside` — Whether the name is beside the field, as for a field of one line. Returns true when the player changed the text in this step. Passing null for `text` or `example` throws `ArgumentNullException`. |
| `bool ColorField(string name, ref Color color, bool hasAlpha = false)` | Color editor. Enable alpha to edit transparency. Returns true when the color changes. |
| `bool List(string name, IReadOnlyList<string> lines, ref int chosen, float height)` | Scrollable list. Use a zero-based choice or −1 for none. Height 0 uses the remaining room. True means selection changed. |
| `bool Choice(string name, IReadOnlyList<string> options, ref int chosen)` | Pop-up selection list. Use zero-based choice or −1 for none. True means a different option was selected. |
| `int? Question(string name, string heading, string text, IReadOnlyList<string> answers)` | Describes a modal question while needed. Returns the zero-based answer in the step it is given, or null. Supply at least one answer. |
| `void Hint(string text)` | Associates a wrapping hint with the last control for hover or focus. |
| `OwnControl AddOwnControl(string name, float width, float height)` | Reserves a rectangle with nonnegative logical dimensions and returns interaction flags. |
| `void PaintBox(ScreenArea area, Color color, bool hasRoundCorners = false)` | Queues a box in screen pixels. |
| `void PaintText(string text, Vector2 place, Color? color = null, float? wrapWidth = null)` | Queues text at a pixel position. Uses style color when omitted. Pass a pixel width to wrap, or null for no width limit. |
| `void PaintSprite(in Sprite sprite)` | Queues a sprite in screen coordinates. |
| `Vector2 MeasureText(string text, float? wrapWidth = null)` | Measures text in pixels with the current panel font and optional pixel wrap width. |

Null text, examples and collections throw `ArgumentNullException` where required. Text character limits and line counts below 1, empty answer lists, and negative or nonfinite list and custom-control sizes throw `ArgumentOutOfRangeException`. Numeric controls require finite values and bounds with `least < most`, or throw `ArgumentException`. Negative or nonfinite numeric increments throw `ArgumentOutOfRangeException`.

[Buttons and custom drawing](../../src/Shvlchck.Panels/ToolScreen.Buttons.cs) · [Numeric controls](../../src/Shvlchck.Panels/ToolScreen.Sliders.cs) · [Text fields](../../src/Shvlchck.Panels/ToolScreen.Fields.cs) · [Text areas](../../src/Shvlchck.Panels/ToolScreen.TextAreas.cs) · [Color](../../src/Shvlchck.Panels/ToolScreen.Colors.cs) · [Lists](../../src/Shvlchck.Panels/ToolScreen.Lists.cs) · [Pop-ups](../../src/Shvlchck.Panels/ToolScreen.Popups.cs)

[Layout](../../src/Shvlchck.Panels/ToolScreen.Areas.cs) · [Custom controls](../../src/Shvlchck.Panels/ToolScreen.Buttons.cs) · [Manual](../../src/Shvlchck.Panels/ToolScreen.Manual.cs) · [Names](../../src/Shvlchck.Panels/ToolScreen.cs)

| Member | Behavior |
| --- | --- |
| `void LeaveRoomRight(float width)` | Leaves room at the right of the next control that has its name beside it, such as for a button that `SameLine` then puts there. The name stays as wide as in the other lines, so that a form stays straight. `width` — How wide the control beside it is, in units. The space between the two comes on top. |
| `void ScrollTo(ScreenArea place)` | Scrolls the current area just as far as needed to show a place in it, such as a line of an own control. It counts from the next step on. Call it once when something is chosen. In every step, the player could not scroll away. `place` — The place on the screen, in pixels, as it is now. |
| `OwnControl AddNamedOwnControl(string name, float height)` | The same as `AddOwnControl`, with its name beside it as for a field. The control itself takes the rest of the line. `name` — Its name, which is shown. `height` — Its height in units. Returns where it is, without its name, and what the player does with it. |
| `ManualPanelResponse Manual(ManualPanel manual)` | Shows the manual in all the room that is left in the area: buttons for going through it, and the page below them. Give it an area of its own, or all of the window. On the page, the up and down arrows go through the text and select each link on the way, the left and right ones turn pages, Enter follows a link, and Backspace or Escape goes back. All of it works with the mouse too. `manual` — The manual. Returns whether the player wants to leave it, and a page on the web to open. Passing null for `manual` throws `ArgumentNullException`. |
| `bool AlignsNamesRight { get; set; }` | Gets or sets whether the names beside fields and other controls stand against their control, as in a form, and not at the left side of the line. It counts for the controls that are described after it. |

*Not compiled.*

```csharp
screen.Begin(time, input);
screen.BeginArea("controls", AreaSide.Rest);
screen.Slider("Volume", ref volume, 0f, 1f);
screen.EndArea();
screen.End();
// During Draw.
screen.Draw(frame);
```

Disabled controls also show hints. `TextArea` throws `ArgumentOutOfRangeException` when `lines` or `mostCharacters` is below 1, or when `mostLines` is not 0 and below `lines`.

| Member | What it does |
| --- | --- |
| `void Indent(float width)` | Lets the next control stand further to the right, such as to put a line into the middle. `width` — How far, in units. Zero or less changes nothing. |
| `void SetNextNameWidth(float width)` | Gives the name beside the next control a width of its own, in units, so that several controls of one line can have names that line up with those of other lines. `width` — The width of the name with the gap after it. `ArgumentOutOfRangeException` unless `width` is finite and positive. |
| `Vector2 MeasureHeading(string text)` | Finds out how much room a heading needs, such as to put it into the middle with `Indent`. `text` — The words. **Returns** The size in pixels, on one line. `ArgumentNullException` if `text` is null. |
| `bool InfoButton(string name)` | Shows a small circle with an i in it, which the player presses to learn more. `name` — Its name, which is not shown. **Returns** True in the step in which the player presses it. |
| `CardSizes MeasureCards(float leastWidth, float pictureShape)` | Finds out how many cards fit beside each other, and how large they get. They fill the whole width of the area. `leastWidth` — How narrow a card can get before there are fewer beside each other, in units. `pictureShape` — The height of a picture as a part of its width. **Returns** The sizes, for `Card`. `ArgumentOutOfRangeException` unless `leastWidth` is finite and positive. `ArgumentOutOfRangeException` unless `pictureShape` is finite and positive. |
| `ShownCard Card(string name, string note, int index, CardSizes sizes, bool isChosen = false)` | Adds a card with a name and a line below its picture. It works like a button, with the mouse and the keyboard. `name` — Its name. Everything from `##` on is not shown. `note` — The second line. `index` — The place of the card among all of them, from 0 on. It decides where a new row begins. `sizes` — The sizes of all cards. `isChosen` — Whether it is the one that the rest of the page is about. **Returns** Where the picture belongs, and what the player does with the card. Draw the picture with `PaintSprite`. `ArgumentNullException` if `note` is null. |
| `bool TopBar(ProgramBar bar, string? manualPage = null)` | Shows the bar at the top of an editor: a tab for each page, and on the right the size of everything and the buttons for the manual and the licenses. Call it before all other areas. `bar` — What the bar is about. `manualPage` — The page of the manual about what is on the screen now, or null for the list of all pages. **Returns** Whether the player wants to read the licenses. Call `ShowLicenses` of the window then. `ArgumentNullException` if `bar` is null. |
| `string? ManualPage(ProgramBar bar)` | Shows the manual in all the room that is left, and closes it when the player leaves it. `bar` — The bar whose manual is open. **Returns** A page on the web that the player wants to see, or null. Give it to `ShowWebPage` of the window. The player was asked already. `ArgumentNullException` if `bar` is null. |

## PanelStyle

[Source](../../src/Shvlchck.Panels/PanelStyle.cs) · [AI guide](../man/AI-Guide.md#buttons-sliders-and-text-fields)

Use `const string FileName = "panels.json"` and `static DataFormat<PanelStyle> Format { get; }` to read the style. Pass it to `ToolScreen`. All properties are required.

| Init-only property | Meaning |
| --- | --- |
| `required PanelFontNames Fonts` | The fonts. |
| `required PanelSizes Sizes` | The sizes. |
| `required PanelColors Colors` | The colors. |

## PanelFontNames

[Source](../../src/Shvlchck.Panels/PanelStyle.cs) · [AI guide](../man/AI-Guide.md#buttons-sliders-and-text-fields)

Read it as part of a panel style or initialize both required paths. Use relative game data paths with the `.ttf` extension.

| Init-only property | Meaning |
| --- | --- |
| `required string Normal` | The name of the font for nearly everything. |
| `required string Bold` | The name of the font for headings and for what is on. |

## PanelSizes

[Source](../../src/Shvlchck.Panels/PanelStyle.cs) · [AI guide](../man/AI-Guide.md#buttons-sliders-and-text-fields)

Read it as part of a panel style or initialize all required values. Size units are pixels at 100% display scale before zoom, except fractional values.

| Init-only property | Meaning |
| --- | --- |
| `required float TextHeight` | The height of a line of text. Range 8 to 100. |
| `required float HeadingHeight` | The height of a line in a heading. Range 8 to 100. |
| `required float ControlHeight` | The height of buttons, fields and all other controls with one line. Range 10 to 200. |
| `required float ControlPadding` | The space between the side of a control and its text. Range 0 to 100. |
| `required float Spacing` | The space between two controls. Range 0 to 100. |
| `required float AreaPadding` | The space between the side of an area and what is in it. Range 0 to 100. |
| `required float CornerRadius` | How round the corners are. Range 0 to 50. |
| `required float LineWidth` | How thick the line around a control is. Range 0 to 10. |
| `required float FocusWidth` | How thick the line around the control is that the keyboard steers. Range 1 to 10. |
| `required float BorderWidth` | How wide the border between two areas is for the mouse. The line on it is thinner. Range 2 to 50. |
| `required float ScrollBarWidth` | The width of the bar that shows how far an area is scrolled. Range 2 to 50. |
| `required float NamePart` | Which part of a line the name of a slider or field takes. Range 0.1 to 0.8. |
| `required float NumberWidth` | The width of the number beside a slider. Range 10 to 500. |
| `required float QuestionWidth` | The widest that a question or a hint can be. Range 50 to 2000. |

## PanelColors

[Source](../../src/Shvlchck.Panels/PanelStyle.cs) · [AI guide](../man/AI-Guide.md#buttons-sliders-and-text-fields)

Read it as part of a panel style or initialize all required properties.

| Init-only property | Meaning |
| --- | --- |
| `required Color Background` | What is behind everything. |
| `required Color Popup` | The color of lists that open and of questions. |
| `required Color Shade` | What covers the program while it asks something. |
| `required Color Line` | The lines around controls and between areas. |
| `required Color Text` | The color of texts. |
| `required Color FaintText` | The color of texts that matter less. |
| `required Color Button` | The color of buttons. |
| `required Color Field` | The color of fields and lists. |
| `required Color Hovered` | The color of a control under the mouse. |
| `required Color Pressed` | The color of a control while it is pressed. |
| `required Color On` | The color of what is on, chosen or full. |
| `required Color OnText` | The color of texts on what is on. |
| `required Color Focus` | The line around the control that the keyboard steers. |
| `required Color Marked` | What is behind marked text. |
| `required float DisabledStrength` | How much of a control can be seen that cannot be used at the moment, from 0 to 1. Range 0 to 1. |

## AreaSide

[Source](../../src/Shvlchck.Panels/AreaSide.cs) · [AI guide](../man/AI-Guide.md#buttons-sliders-and-text-fields)

Use with `BeginArea`. `Left = 0`, `Right = 1`, `Top = 2` and `Bottom = 3` take space from that side. `Rest = 4` takes what remains. Begin it last among sibling areas.

## AreaOptions

[Source](../../src/Shvlchck.Panels/AreaOptions.cs) · [AI guide](../man/AI-Guide.md#buttons-sliders-and-text-fields)

Combine flags with `|` when calling `BeginArea`.

| Value | Meaning |
| --- | --- |
| `None = 0` | Ordinary area with background, padding, draggable border and scrolling. |
| `FixedSize = 1` | Disables the draggable border. |
| `SeeThrough = 2` | Leaves out the background fill. |
| `NoPadding = 4` | Removes inside padding. |
| `NoLine = 8` | Hides the separator line. Use with fixed size when no boundary should show. |

## OwnControl

[Source](../../src/Shvlchck.Panels/OwnControl.cs) · [AI guide](../man/AI-Guide.md#buttons-sliders-and-text-fields)

Read it from `AddOwnControl`. The constructor and deconstruction take `ScreenArea Area`, then `bool IsHovered`, `IsHeld`, `HasFocus`, `WasClicked` and `WasDoubleClicked`. These are init-only properties. The area is in pixels. Hover means the mouse is over the control. Held means a press began on the control and is still down. Focus means keyboard input is directed to it. Click includes keyboard activation. Double click flags a second quick click.

## ChangeHistory

[Source](../../src/Shvlchck.Panels/ChangeHistory.cs) · [AI guide](../man/AI-Guide.md#buttons-sliders-and-text-fields)

Construct `ChangeHistory<T>(T start, int most = 200)` with a reference type that can represent an immutable version of what is edited. Null start throws `ArgumentNullException`. A history limit below 1 throws `ArgumentOutOfRangeException`. The start is marked saved.

| Member | Meaning |
| --- | --- |
| `T Current { get; }` | Current version. |
| `bool CanUndo { get; }`, `bool CanRedo { get; }` | Whether there is a version in the corresponding direction. |
| `string? UndoName { get; }`, `string? RedoName { get; }` | Name of the next change, or null. |
| `bool HasUnsavedChanges { get; }` | True when the current version is unequal to the saved version. |
| `void Change(string name, T changed)` | Replaces the current version and clears redo if the version changed. Consecutive changes with the same name share an undo entry until settled. Null arguments throw `ArgumentNullException`. Empty name throws `ArgumentException`. |
| `void Settle()` | Closes the current undo group. |
| `bool Undo()`, `bool Redo()` | Ends the current group and travels one version if possible. Returns whether it moved. |
| `void MarkSaved()` | Marks the current version saved and settles the group. |
| `void Restart(T start)` | Clears both histories and installs a new saved version. Null throws `ArgumentNullException`. |

*Not compiled.*

```csharp
ChangeHistory<string> history = new("first");
history.Change("Rename", "second");
history.Settle();
history.Undo();
```

## PanelsErrorCodes

[Source](../../src/Shvlchck.Panels/PanelsErrorCodes.cs) · [AI guide](../man/AI-Guide.md#buttons-sliders-and-text-fields)

Look at `ShvlchckException.Code`. `const string SameNameTwice = "SHV17001"` identifies a repeated area or control identity. `const string WrongOrder = "SHV17002"` identifies an invalid begin/end sequence.

## ManualPanel

[Source](../../src/Shvlchck.Panels/ManualPanel.cs) · [AI guide](../man/AI-Guide.md#the-manual-in-an-editor)

The manual of a program such as an editor. `ToolScreen.Manual` shows it and lets the player use it. The game uses `ManualMenu` of `Shvlchck.Menus` instead, which looks like its menus and works with a gamepad.

 Dispose it when you finish using it.

| Member | Behavior |
| --- | --- |
| `ManualPanel(GameManual manual, GraphicsDevice graphics, ManualPanelTexts? texts = null)` | Creates the panel. It shows the list of all pages. `manual` — The manual, which `GameManual.Open` reads. `graphics` — The graphics card, which gets the pictures of the page that shows. `texts` — The words around the manual, or null for the English ones. Passing null for `manual` or `graphics` throws `ArgumentNullException`. |
| `string? PageTitle { get; }` | Gets the title of the page that shows, or null before the panel was on the screen. |
| `string? SelectedLink { get; }` | Gets the words of the selected link, or null when none is selected. |
| `string? AskedAddress { get; }` | Gets the address on the web that the page asks about now, or null. |
| `void Dispose()` | Frees the pictures. |
| `void Open(string? page = null)` | Opens the manual anew, such as with F1. It gets the keyboard in the next step. `page` — The page, as a link would name it from `README.md`, such as "#tips" or "Keys.md#mouse". Without it, the list of all pages shows. `ArgumentException` — Thrown when the manual does not have the page. |
| `void ReportState(GameState state)` | Adds what the player sees to what a program reports about itself. `state` — What the program adds the rest to. Passing null for `state` throws `ArgumentNullException`. |

Example from the AI guide

*Not compiled.*

```csharp
ManualPanelResponse response = parts.Screen.Manual(parts.ManualPanel);
```

## ManualPanelResponse

[Source](../../src/Shvlchck.Panels/ManualPanel.cs) · [AI guide](../man/AI-Guide.md#the-manual-in-an-editor)

What the player did in the manual during one step. `IsLeaving` — Whether the player wants to leave the manual. The program then shows what was there before. `AddressToOpen` — The page on the web that the player wants to see, and null in every other step. The player was asked already. Give it to `GameWindow.ShowWebPage`.

Construct with `ManualPanelResponse(bool IsLeaving, string? AddressToOpen)`. The arguments are init-only properties and deconstruct in that order.

## ManualPanelTexts

[Source](../../src/Shvlchck.Panels/ManualPanel.cs) · [AI guide](../man/AI-Guide.md#the-manual-in-an-editor)

The words around the manual. Each one is English until the program gives another one.

Use `new ManualPanelTexts { … }` and set the properties you need.

| Member | Behavior |
| --- | --- |
| `string Heading { get; init; } = "Manual"` | Gets the heading of the list of all pages. |
| `string Back { get; init; } = "Back"` | Gets the button that goes back, and in the end out of the manual. |
| `string Contents { get; init; } = "All pages"` | Gets the button for the list of all pages. |
| `string Previous { get; init; } = "< Previous"` | Gets the button for the page before. |
| `string Next { get; init; } = "Next >"` | Gets the button for the next page. |
| `string WebQuestion { get; init; } = "Open this page in your browser?"` | Gets the question before an address on the web is opened. |
| `string OpenWeb { get; init; } = "Open it"` | Gets the answer that opens it. |
| `string Stay { get; init; } = "Stay here"` | Gets the answer that does not. |

## ProgramBar

[Source](../../src/Shvlchck.Panels/ProgramBar.cs) · [AI guide](../man/AI-Guide.md#buttons-sliders-and-text-fields)

`sealed class ProgramBar`

What an editor has around its pages: the tabs at the top, how large everything is, and the manual that can cover the page. It is the same in all of our editors. `ToolScreen.TopBar` shows the bar, and `ToolScreen.ManualPage` the manual.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `ProgramBar(IReadOnlyList<string> pageNames, IReadOnlyList<int> zooms, ManualPanel manual)` | Creates a bar that shows the first page at the usual size. `pageNames` — The names of the pages, in the order of their tabs. `zooms` — The sizes that can be chosen, in percent. Without 100 among them, it begins with the first one. `manual` — The manual. `ArgumentNullException` if `pageNames` is null. `ArgumentNullException` if `zooms` is null. `ArgumentNullException` if `manual` is null. `ArgumentOutOfRangeException` if `pageNames.Count` is zero. `ArgumentOutOfRangeException` if `zooms.Count` is zero. |
| `int Page { get; set; }` | Gets or sets the number of the page that is open. The first one is 0. `ArgumentOutOfRangeException` — Thrown when there is no such page. |
| `int Zoom { get; }` | Gets how large everything is, in percent. Give a hundredth of it to `ToolScreen.Zoom` before each step. |
| `bool IsManualOpen { get; }` | Gets whether the manual covers the page. The page is the same as before when it is closed. |
| `ManualPanel Manual { get; }` | Gets the manual. |
| `void OpenOrCloseManual(string? manualPage = null)` | Opens the manual, or closes it when it is open. Call it for the key F1. `manualPage` — The page about what is on the screen now, as `ManualPanel.Open` needs it. Without one, the list of all pages shows. `ArgumentException` — Thrown when the manual does not have the page. |

Given `IReadOnlyList<string> pages, IReadOnlyList<int> zooms, ManualPanel manual`.

```csharp
var bar = new ProgramBar(pages, zooms, manual);
```

## CardSizes

[Source](../../src/Shvlchck.Panels/ToolScreen.Cards.cs) · [AI guide](../man/AI-Guide.md#buttons-sliders-and-text-fields)

`readonly record struct CardSizes(int Columns, float Width, float PictureHeight)`

How cards with pictures stand in the room that there is. `ToolScreen.MeasureCards` finds it. `Columns` — How many cards are beside each other. `Width` — The width of a card, in units. `PictureHeight` — The height of the picture on it, in units.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

## ShownCard

[Source](../../src/Shvlchck.Panels/ToolScreen.Cards.cs) · [AI guide](../man/AI-Guide.md#buttons-sliders-and-text-fields)

`readonly record struct ShownCard(OwnControl Control, ScreenArea Picture, ScreenArea Texts, bool IsVisible)`

A card that `ToolScreen.Card` put on the screen. The program draws the picture on it. `Control` — What the player does with it, and where it is. `Picture` — The room for the picture, in pixels. `Texts` — The room for the two lines below it, in pixels. `IsVisible` — Whether at least a part of it is in sight. A picture that nobody sees does not have to be drawn.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

***

❰ [Back to the API reference](README.md)
