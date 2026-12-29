❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Panels</h1>

</div>

This library lays out interactive controls, handles keyboard and mouse input, and draws the result. It also keeps editable versions for undo and redo. It depends on [Shvlchck.Core](../../src/Shvlchck.Core/) and [Shvlchck.Graphics](../../src/Shvlchck.Graphics/).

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
| `bool TextArea(string name, ref string text, string example = "", int lines = 6, int mostCharacters = 4000)` | Multiline entry, with the specified number of visible lines and character limit. |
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

```csharp
screen.Begin(time, input);
screen.BeginArea("controls", AreaSide.Rest);
screen.Slider("Volume", ref volume, 0f, 1f);
screen.EndArea();
screen.End();
// During Draw.
screen.Draw(frame);
```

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

```csharp
ChangeHistory<string> history = new("first");
history.Change("Rename", "second");
history.Settle();
history.Undo();
```

## PanelsErrorCodes

[Source](../../src/Shvlchck.Panels/PanelsErrorCodes.cs) · [AI guide](../man/AI-Guide.md#buttons-sliders-and-text-fields)

Look at `ShvlchckException.Code`. `const string SameNameTwice = "SHV17001"` identifies a repeated area or control identity. `const string WrongOrder = "SHV17002"` identifies an invalid begin/end sequence.

***

❰ [Back to the API reference](README.md)
