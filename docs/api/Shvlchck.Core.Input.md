❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Core input</h1>

</div>

These [Core](Shvlchck.Core.md) types describe game controls, input playback and desktop file requests.

| Type | What it does |
| --- | --- |
| [InputState](#inputstate) | Gives the player’s actions and window events for one step. |
| [InputFile](#inputfile) | Maps action names to physical controls. |
| [InputControl](#inputcontrol) | Identifies a key, mouse button or gamepad control. |
| [TypingMode](#typingmode) | Controls which keyboard events the game requests. |
| [KeystrokeKind](#keystrokekind) | Identifies the kind of keyboard input event. |
| [EditingKey](#editingkey) | Names navigation and editing keys. |
| [Keystroke](#keystroke) | Holds a typed string, editing key or shortcut. |
| [InputRecording](#inputrecording) | Loads recorded input for a repeatable run. |
| [DroppedFile](#droppedfile) | Represents a path dropped onto the window. |
| [FileQuestion](#filequestion) | Describes a request for a system file dialog. |
| [FileQuestionKind](#filequestionkind) | Identifies the file dialog to open. |
| [FileAnswer](#fileanswer) | Carries the player’s response to a file request. |
| [ChosenControls](#chosencontrols) | The keys and buttons that do each action now. |
| [ControlDevice](#controldevice) | What a player holds in their hands. |
| [GamepadVibration](#gamepadvibration) | Makes the gamepad vibrate. |

## InputState

[Source](../../src/Shvlchck.Core/InputState.cs) · [AI guide](../man/AI-Guide.md#input)

Read the instance provided on each update. The engine reuses it, so copy any values you need to keep beyond that step. An action is a game-defined name bound to one or more controls in `input.json`.

| Property | Meaning |
| --- | --- |
| `Vector2? MousePosition { get; }` | Pixels from the picture’s top left. Null before a position is known. A held button can report positions outside the picture. |
| `bool HasMouseMoved { get; }` | Mouse position changed since the preceding step. |
| `ScreenSize ScreenSize { get; }` | Picture size during this step, including drawing scale metadata. Use it for input decisions. |
| `bool WasFocusLost { get; }` | Window lost focus this step. The resulting control releases can look like normal releases. |
| `IReadOnlyList<DroppedFile> DroppedFiles { get; }` | New file drops in arrival order. Records refer to paths rather than stored file contents. |
| `IReadOnlyList<Keystroke> Keystrokes { get; }` | Text, keys, shortcuts and paste events for this step, as allowed by typing mode. |
| `Vector2 WheelTurn { get; }` | Scroll in wheel notches, including fractions. Positive X means right, positive Y means away from the player. |
| `IReadOnlyList<FileAnswer> FileAnswers { get; }` | New file-dialog results, including cancellations and failures. |
| `bool WasCloseRequested { get; }` | Player requested a close while the game handles close confirmation. |

| Method | Meaning |
| --- | --- |
| `bool IsDown(string action)` | Whether strength is at least 0.5 this step. |
| `bool WasPressed(string action)` | Whether strength crossed up to 0.5 or above this step. |
| `bool WasReleased(string action)` | Whether strength crossed below 0.5 this step. |
| `float GetStrength(string action)` | Action strength from 0 to 1. |

All action methods throw `ArgumentNullException` for null names or `ShvlchckException` for an unknown action.

| Member | Behavior |
| --- | --- |
| `InputControl? PressedControl { get; }` | Gets the key, button or direction of a stick that went down since the step before, or null. It is there only after `ChosenControls.ListenInNextStep`. It is for a page on which players choose their keys. A stick has its plain direction here, such as `InputControl.GamepadLeftStickLeft`. |

*Not compiled.*

```csharp
float steer = input.GetStrength("move-right") - input.GetStrength("move-left");
bool jump = input.WasPressed("jump");
```

| Member | What it does |
| --- | --- |
| `Vector2 GetDirection(string left, string right, string down, string up)` | Reads which way the player wants to go, from four keys or from a stick. `left` — The name of the action in `input.json` that leads to the left, such as `move-left`. `right` — The same for the right. `down` — The same for down. `up` — The same for up. `ShvlchckException` — Thrown when there is no action with one of the names. **Returns** The way, where Y points up. It is at most one long, so that nobody is faster diagonally. |

## InputFile

[Source](../../src/Shvlchck.Core/InputFile.cs) · [AI guide](../man/AI-Guide.md#input)

Read it with `GameData.ReadInputFile`, or use `static DataFormat<InputFile> Format { get; }` and `const string FileName = "input.json"`. The required `IReadOnlyDictionary<string, IReadOnlyList<InputControl>> Actions { get; init; }` maps action names to their controls. See the [input schema](../../schemas/input.schema.json).

## InputControl

[Source](../../src/Shvlchck.Core/InputControl.cs) · [AI guide](../man/AI-Guide.md#input)

Use the values in `InputFile.Actions`. Data uses camel-case names like `keyLeft`. Keyboard names refer to positions on a US keyboard. Plain stick directions filter small sideways movement. Steering directions retain the stick direction and are intended to be used as a set of four.

| Value | Meaning |
| --- | --- |
| `KeyA = 0` | The A key. |
| `KeyB = 1` | The B key. |
| `KeyC = 2` | The C key. |
| `KeyD = 3` | The D key. |
| `KeyE = 4` | The E key. |
| `KeyF = 5` | The F key. |
| `KeyG = 6` | The G key. |
| `KeyH = 7` | The H key. |
| `KeyI = 8` | The I key. |
| `KeyJ = 9` | The J key. |
| `KeyK = 10` | The K key. |
| `KeyL = 11` | The L key. |
| `KeyM = 12` | The M key. |
| `KeyN = 13` | The N key. |
| `KeyO = 14` | The O key. |
| `KeyP = 15` | The P key. |
| `KeyQ = 16` | The Q key. |
| `KeyR = 17` | The R key. |
| `KeyS = 18` | The S key. |
| `KeyT = 19` | The T key. |
| `KeyU = 20` | The U key. |
| `KeyV = 21` | The V key. |
| `KeyW = 22` | The W key. |
| `KeyX = 23` | The X key. |
| `KeyY = 24` | The Y key. |
| `KeyZ = 25` | The Z key. |
| `Key1 = 26` | The 1 key above the letters. |
| `Key2 = 27` | The 2 key above the letters. |
| `Key3 = 28` | The 3 key above the letters. |
| `Key4 = 29` | The 4 key above the letters. |
| `Key5 = 30` | The 5 key above the letters. |
| `Key6 = 31` | The 6 key above the letters. |
| `Key7 = 32` | The 7 key above the letters. |
| `Key8 = 33` | The 8 key above the letters. |
| `Key9 = 34` | The 9 key above the letters. |
| `Key0 = 35` | The 0 key above the letters. |
| `KeyEnter = 36` | The Enter key, called Return on a Mac. |
| `KeyEscape = 37` | The Escape key. |
| `KeyBackspace = 38` | The Backspace key, called Delete on a Mac. |
| `KeyTab = 39` | The Tab key. |
| `KeySpace = 40` | The space bar. |
| `KeyMinus = 41` | The minus key. |
| `KeyEquals = 42` | The equals key. |
| `KeyLeftBracket = 43` | The [ key. |
| `KeyRightBracket = 44` | The ] key. |
| `KeyBackslash = 45` | The backslash key. |
| `KeySemicolon = 46` | The semicolon key. |
| `KeyApostrophe = 47` | The apostrophe key. |
| `KeyGrave = 48` | The key to the left of 1. |
| `KeyComma = 49` | The comma key. |
| `KeyPeriod = 50` | The period key. |
| `KeySlash = 51` | The slash key. |
| `KeyF1 = 52` | The F1 key. |
| `KeyF2 = 53` | The F2 key. |
| `KeyF3 = 54` | The F3 key. |
| `KeyF4 = 55` | The F4 key. |
| `KeyF5 = 56` | The F5 key. |
| `KeyF6 = 57` | The F6 key. |
| `KeyF7 = 58` | The F7 key. |
| `KeyF8 = 59` | The F8 key. |
| `KeyF9 = 60` | The F9 key. |
| `KeyF10 = 61` | The F10 key. |
| `KeyF11 = 62` | The F11 key. |
| `KeyF12 = 63` | The F12 key. |
| `KeyInsert = 64` | The Insert key. |
| `KeyHome = 65` | The Home key. |
| `KeyPageUp = 66` | The Page Up key. |
| `KeyDelete = 67` | The key that deletes forward. |
| `KeyEnd = 68` | The End key. |
| `KeyPageDown = 69` | The Page Down key. |
| `KeyRight = 70` | The right arrow key. |
| `KeyLeft = 71` | The left arrow key. |
| `KeyDown = 72` | The down arrow key. |
| `KeyUp = 73` | The up arrow key. |
| `KeypadDivide = 74` | The divide key on the number pad. |
| `KeypadMultiply = 75` | The multiply key on the number pad. |
| `KeypadMinus = 76` | The minus key on the number pad. |
| `KeypadPlus = 77` | The plus key on the number pad. |
| `KeypadEnter = 78` | The Enter key on the number pad. |
| `Keypad1 = 79` | The 1 key on the number pad. |
| `Keypad2 = 80` | The 2 key on the number pad. |
| `Keypad3 = 81` | The 3 key on the number pad. |
| `Keypad4 = 82` | The 4 key on the number pad. |
| `Keypad5 = 83` | The 5 key on the number pad. |
| `Keypad6 = 84` | The 6 key on the number pad. |
| `Keypad7 = 85` | The 7 key on the number pad. |
| `Keypad8 = 86` | The 8 key on the number pad. |
| `Keypad9 = 87` | The 9 key on the number pad. |
| `Keypad0 = 88` | The 0 key on the number pad. |
| `KeypadPeriod = 89` | The decimal point key on the number pad. |
| `KeyLeftControl = 90` | The left Control key. |
| `KeyLeftShift = 91` | The left Shift key. |
| `KeyLeftAlt = 92` | The left Alt key, called Option on a Mac. |
| `KeyRightControl = 93` | The right Control key. |
| `KeyRightShift = 94` | The right Shift key. |
| `KeyRightAlt = 95` | The right Alt key, called Option on a Mac. |
| `MouseLeft = 96` | The left mouse button. |
| `MouseMiddle = 97` | The middle mouse button, which is often the wheel. |
| `MouseRight = 98` | The right mouse button. |
| `GamepadSouth = 99` | The bottom one of the four main buttons: A on an Xbox gamepad and cross on a PlayStation one. |
| `GamepadEast = 100` | The right one of the four main buttons: B on an Xbox gamepad and circle on a PlayStation one. |
| `GamepadWest = 101` | The left one of the four main buttons: X on an Xbox gamepad and square on a PlayStation one. |
| `GamepadNorth = 102` | The top one of the four main buttons: Y on an Xbox gamepad and triangle on a PlayStation one. |
| `GamepadBack = 103` | The small button left of the middle, called View, Create or Share. |
| `GamepadStart = 104` | The small button right of the middle, called Menu or Options. |
| `GamepadLeftStickPress = 105` | Pressing the left stick in. |
| `GamepadRightStickPress = 106` | Pressing the right stick in. |
| `GamepadLeftShoulder = 107` | The upper left shoulder button. |
| `GamepadRightShoulder = 108` | The upper right shoulder button. |
| `GamepadUp = 109` | Up on the direction pad. |
| `GamepadDown = 110` | Down on the direction pad. |
| `GamepadLeft = 111` | Left on the direction pad. |
| `GamepadRight = 112` | Right on the direction pad. |
| `GamepadLeftStickLeft = 113` | Moving the left stick left. It has a strength between 0 and 1. |
| `GamepadLeftStickRight = 114` | Moving the left stick right. It has a strength between 0 and 1. |
| `GamepadLeftStickUp = 115` | Moving the left stick up. It has a strength between 0 and 1. |
| `GamepadLeftStickDown = 116` | Moving the left stick down. It has a strength between 0 and 1. |
| `GamepadRightStickLeft = 117` | Moving the right stick left. It has a strength between 0 and 1. |
| `GamepadRightStickRight = 118` | Moving the right stick right. It has a strength between 0 and 1. |
| `GamepadRightStickUp = 119` | Moving the right stick up. It has a strength between 0 and 1. |
| `GamepadRightStickDown = 120` | Moving the right stick down. It has a strength between 0 and 1. |
| `GamepadLeftStickSteerLeft = 121` | Steering left with the left stick, which keeps its exact direction. It has a strength between 0 and 1. |
| `GamepadLeftStickSteerRight = 122` | Steering right with the left stick, which keeps its exact direction. It has a strength between 0 and 1. |
| `GamepadLeftStickSteerUp = 123` | Steering up with the left stick, which keeps its exact direction. It has a strength between 0 and 1. |
| `GamepadLeftStickSteerDown = 124` | Steering down with the left stick, which keeps its exact direction. It has a strength between 0 and 1. |
| `GamepadRightStickSteerLeft = 125` | Steering left with the right stick, which keeps its exact direction. It has a strength between 0 and 1. |
| `GamepadRightStickSteerRight = 126` | Steering right with the right stick, which keeps its exact direction. It has a strength between 0 and 1. |
| `GamepadRightStickSteerUp = 127` | Steering up with the right stick, which keeps its exact direction. It has a strength between 0 and 1. |
| `GamepadRightStickSteerDown = 128` | Steering down with the right stick, which keeps its exact direction. It has a strength between 0 and 1. |
| `GamepadLeftTrigger = 129` | The left trigger. It has a strength between 0 and 1. |
| `GamepadRightTrigger = 130` | The right trigger. It has a strength between 0 and 1. |

## TypingMode

[Source](../../src/Shvlchck.Core/TypingMode.cs) · [AI guide](../man/AI-Guide.md#input)

Set it on the game window.

| Value | Meaning |
| --- | --- |
| `Off = 0` | The keyboard only does the actions of <c>input.json</c>, as every game expects. `InputState.Keystrokes` is empty. |
| `Controls = 1` |  The keyboard also moves between buttons and other controls. `InputState.Keystrokes` has keys such as Tab and Enter, shortcuts and pasted text. All actions work too.  |
| `Text = 2` |  The player types into a field. `InputState.Keystrokes` has the letters too, and the keyboard does no actions, apart from those on F1 to F12. The mouse and gamepads work as always.  |

## KeystrokeKind

[Source](../../src/Shvlchck.Core/KeystrokeKind.cs) · [AI guide](../man/AI-Guide.md#input)

Read it from `Keystroke.Kind`.

| Value | Meaning |
| --- | --- |
| `Text = 0` | Typed text, usually one letter. `Keystroke.Text` has it. |
| `Paste = 1` | Text that the player pasted. `Keystroke.Text` has it, with its line ends. |
| `Key = 2` | A key that moves or removes something. `Keystroke.Key` says which one. |
| `Shortcut = 3` | A letter or digit together with Control, or with Command on a Mac. `Keystroke.Letter` says which one. |

## EditingKey

[Source](../../src/Shvlchck.Core/EditingKey.cs) · [AI guide](../man/AI-Guide.md#input)

Read it from a key event or pass it to `Keystroke.ForKey`.

| Value | Meaning |
| --- | --- |
| `Left = 0` | The left arrow key. |
| `Right = 1` | The right arrow key. |
| `Up = 2` | The up arrow key. |
| `Down = 3` | The down arrow key. |
| `Home = 4` | The Home key. |
| `End = 5` | The End key. |
| `PageUp = 6` | The Page Up key. |
| `PageDown = 7` | The Page Down key. |
| `Backspace = 8` | The Backspace key, which removes what is before the cursor. |
| `Delete = 9` | The Delete key, which removes what is after the cursor. |
| `Enter = 10` | One of the two Enter keys. |
| `Escape = 11` | The Escape key. |
| `Tab = 12` | The Tab key. |
| `Space = 13` | The space bar. While the player types into a field, a space arrives as text instead. |

## Keystroke

[Source](../../src/Shvlchck.Core/Keystroke.cs) · [AI guide](../man/AI-Guide.md#input)

Read a value from `InputState.Keystrokes` or create one with the factories. The default value is of kind Text with an empty string.

| Property | Meaning |
| --- | --- |
| `KeystrokeKind Kind { get; }` | Input event kind. |
| `string Text { get; }` | Typed or pasted text, or empty if absent. |
| `EditingKey Key { get; }` | Editing key for a key event. |
| `char Letter { get; }` | Lowercase letter or digit for a shortcut. |
| `bool HasShift { get; }`, `bool HasControl { get; }` | Whether Shift or Control was held. Control corresponds to Command for shortcuts on macOS. |
| `bool IsRepeat { get; }` | Whether the system repeated the key. |

| Method | Meaning |
| --- | --- |
| `static Keystroke ForText(string text)`, `static Keystroke ForPaste(string text)` | Create typed or pasted text. Null throws `ArgumentNullException`. Empty text throws `ArgumentException`. |
| `static Keystroke ForKey(EditingKey key, bool hasShift = false, bool hasControl = false, bool isRepeat = false)` | Creates an editing key event with optional modifiers and repetition flag. |
| `static Keystroke ForShortcut(char letter, bool hasShift = false, bool isRepeat = false)` | Creates a shortcut with Control set. A character other than lowercase ASCII a to z or a digit throws `ArgumentException`. |
| `bool Is(EditingKey key)` | Tests the key kind and key, independent of modifiers. |
| `bool IsShortcut(char letter, bool hasShift = false)` | Tests the shortcut kind, exact letter and Shift flag. |

*Not compiled.*

```csharp
Keystroke key = Keystroke.ForShortcut('s');
bool save = key.IsShortcut('s');
```

## InputRecording

[Source](../../src/Shvlchck.Core/InputRecording.cs) · [AI guide](../man/AI-Guide.md#input)

Use `static InputRecording Load(string path)` to read a recording for the engine’s playback APIs. The result contains the changes to input and the timing needed to replay them. Null path throws `ArgumentNullException`, blank path throws `ArgumentException`, and unreadable or invalid recordings throw `ShvlchckException`. Dropped files are resolved by path, so replay can depend on files that still exist.

`int StepCount { get; }` is the number of steps recorded. `int StepsPerSecond { get; }` is the rate to match. `int Seed { get; }` is the seed to use at startup, or 0 if the recording omitted it.

*Not compiled.*

```csharp
InputRecording recording = InputRecording.Load(path);
using HeadlessGame<MyGame> game = HeadlessGame.Start(createGame, recording.Seed);
game.Play(recording);
```

## DroppedFile

[Source](../../src/Shvlchck.Core/DroppedFile.cs) · [AI guide](../man/AI-Guide.md#input)

Read it from `InputState.DroppedFiles`. `string Path { get; }` is the full path and `string Name { get; }` is the final path component. `const int LargestSize = 67108864` is the read cap in bytes (64 MiB).

`byte[] ReadBytes()` reads the file as it exists at the time of the call. An unreadable file, directory or oversized file throws `ShvlchckException`. A drop can refer to a directory, but the method reads files only.

*Not compiled.*

```csharp
if (input.DroppedFiles.Count > 0)
{
    byte[] contents = input.DroppedFiles[0].ReadBytes();
    useContents(contents);
}
```

## FileQuestion

[Source](../../src/Shvlchck.Core/FileQuestion.cs) · [AI guide](../man/AI-Guide.md#input)

Construct `FileQuestion(string name, FileQuestionKind kind)` with the game’s identifier and dialog kind. A null name throws `ArgumentNullException`. An empty name or any whitespace throws `ArgumentException`. Send the question to the game window and match the later answer by name.

| Property | Meaning |
| --- | --- |
| `string Name { get; }`, `FileQuestionKind Kind { get; }` | Identification and dialog type supplied at construction. |
| `string? FilesName { get; init; }` | Optional display name for the file filter. |
| `IReadOnlyList<string> Endings { get; init; }` | Filter extensions such as `.png`. Defaults to empty. The setter copies the list and checks that each extension starts with a dot followed by ASCII letters or digits. A null list throws `ArgumentNullException`; an invalid extension throws `ArgumentException`. The filter applies with a file-filter name. A saved name without an extension can receive the first one. |
| `string? StartPath { get; init; }` | Full path of the default folder or file, or null to let the system decide. |

*Not compiled.*

```csharp
FileQuestion question = new("open-picture", FileQuestionKind.OpenFile)
{
    FilesName = "Pictures",
    Endings = [".png"]
};
window.AskForFile(question);
```

## FileQuestionKind

[Source](../../src/Shvlchck.Core/FileQuestionKind.cs) · [AI guide](../man/AI-Guide.md#input)

Pass it to the file question constructor.

| Value | Meaning |
| --- | --- |
| `OpenFile = 0` | The player chooses a file that exists. |
| `SaveFile = 1` | The player chooses where to save a file. The system asks before it takes the name of one that exists. |
| `ChooseFolder = 2` | The player chooses a folder that exists. |

## FileAnswer

[Source](../../src/Shvlchck.Core/FileAnswer.cs) · [AI guide](../man/AI-Guide.md#input)

Read it from `InputState.FileAnswers` in the answer step. Keep the answer if the game needs to open or save the same file later. Windowless runs and playback use in-memory writes.

| Member | Meaning |
| --- | --- |
| `string Question { get; }` | Name of the request. |
| `string? Path { get; }` | Chosen full path, or null if nothing was chosen. |
| `string Name { get; }` | Final path component, or an empty string if none was chosen. |
| `string? Problem { get; }` | Reason the dialog failed, or null if there was no reported problem. |
| `byte[] ReadBytes()` | Reads the current file contents. A folder, oversized file or read failure can give `ShvlchckException` with code `SHV4005`. |
| `void WriteBytes(ReadOnlySpan<byte> contents)` | Replaces the contents when the new file is complete. A write failure can give `ShvlchckException` with code `SHV4005`. |

Reading or writing with no chosen path throws `InvalidOperationException`.

*Not compiled.*

```csharp
if (answer.Path is not null)
{
    answer.WriteBytes(contents);
}
```

## ChosenControls

[Source](../../src/Shvlchck.Core/ChosenControls.cs) · [AI guide](../man/AI-Guide.md#let-players-choose-their-keys)

The keys and buttons that do each action now. A game gets it as `start.Controls`. It begins with what `input.json` says. The library `Shvlchck.Menus` has a page on which players change it, and keeps their choices. A game that does nothing with it is steered as `input.json` says. Use `GetName` for help lines, such as "Space jumps". Never let the rules of a game depend on anything here, because a recording has the actions and not the keys.

| Member | Behavior |
| --- | --- |
| `IReadOnlyList<string> ActionNames { get; }` | Gets the names of the game's actions, in the order of `input.json`. |
| `bool IsGamepadInUse { get; }` | Gets whether the player last pressed something on a gamepad, and not on the keyboard or the mouse. It is false in a run without a window and while a recording plays. Use it only for what is drawn. |
| `static ControlDevice FindDevice(InputControl control)` | Says to which device a key or button belongs. `control` — The key, button or direction of a stick. Returns the device. |
| `IReadOnlyList<InputControl> GetControls(string action)` | Gives everything that does an action now. `action` — The name of the action in `input.json`. Returns the keys, buttons and directions of sticks. `ShvlchckException` — Thrown when there is no action with this name. |
| `IReadOnlyList<InputControl> GetFirstControls(string action)` | Gives what does an action before the player changes anything. `action` — The name of the action in `input.json`. Returns the keys, buttons and directions of sticks in `input.json`. `ShvlchckException` — Thrown when there is no action with this name. |
| `bool IsChanged(string action)` | Says whether an action has other controls than in `input.json`. `action` — The name of the action in `input.json`. Returns true when something is different on at least one device. `ShvlchckException` — Thrown when there is no action with this name. |
| `void Change(string action, ControlDevice device, IReadOnlyList<InputControl> newControls)` | Changes what does an action on one device. The other devices stay as they are. `action` — The name of the action in `input.json`. `device` — The device. `newControls` — What does the action on this device from the next step on. There must be at least one. `ArgumentException` — Thrown when there are no controls, or when one belongs to another device. `ShvlchckException` — Thrown when there is no action with this name. Passing null for `newControls` throws `ArgumentNullException`. |
| `void Reset(string action)` | Gives an action the controls of `input.json` again. `action` — The name of the action in `input.json`. `ShvlchckException` — Thrown when there is no action with this name. |
| `void ListenInNextStep()` | Asks for any key or button in the next step, which `InputState.PressedControl` then has. Call it in every step for as long as you wait for one. Meanwhile, nothing does an action, and what was pressed does none until it is let go. What is held already when you begin does not count. The page in `Shvlchck.Menus` does all this. |
| `string GetName(string action, Func<string, bool>? canDraw = null)` | Gives the name of the key or button that does an action now, for a help line. Ask again in every picture, because the player can change it, or take the gamepad into their hands. While a gamepad is in use, it is the name of a button. When the device in use has none for this action, it is that of another device. `action` — The name of the action in `input.json`. `canDraw` — See `Describe`. Returns the name, such as "Space" or "A button". It is "none" for an action without any control. `ShvlchckException` — Thrown when there is no action with this name. |
| `string Describe(InputControl control, Func<string, bool>? canDraw = null)` | Gives the name of a key or button, as it is printed on the player's own keyboard or gamepad where that is known. `control` — The key, button or direction of a stick. `canDraw` — Says whether the font has a text, such as `font.CanDraw`. Without it, letters outside A to Z are not used, and the key has the name that it has on a US keyboard. Returns the name, in English. |

Example from the AI guide

*Not compiled.*

```csharp
keys = new ControlsKeeper(files, start.Controls, menus.Page);
```

## ControlDevice

[Source](../../src/Shvlchck.Core/ControlDevice.cs) · [AI guide](../man/AI-Guide.md#let-players-choose-their-keys)

What a player holds in their hands. Each `InputControl` belongs to one of them.

| Value | Behavior |
| --- | --- |
| `Keyboard` | The keyboard with its keypad. |
| `Mouse` | The buttons of the mouse. |
| `Gamepad` | The buttons, sticks and triggers of a gamepad. |

## GamepadVibration

[Source](../../src/Shvlchck.Core/GamepadVibration.cs) · [AI guide](../man/AI-Guide.md#make-the-gamepad-vibrate)

Makes the gamepad vibrate. A game gets it as `devices.Vibration` and asks it for each thing that should be felt. A gamepad has a slow motor, which is felt as a heavy shudder, and a quick motor, which is felt as a fine buzz. A request counts in the steps of the game and stops by itself. Several at once do not add up: each motor runs as strongly as the strongest request. The engine stops everything when the window is minimized or loses the focus, and when the game ends. It does not know when a game pauses, so call `Stop` then. Nothing is felt without a gamepad, with one that cannot vibrate, in a run without a window or while a recording plays. A game does not have to care.

Create with `new GamepadVibration()`.

| Member | Behavior |
| --- | --- |
| `float PlayerStrength { get; set; } = 1f` | Gets or sets how strongly the player wants to feel it, from 0 for not at all to 1 for as the game asks. `ArgumentOutOfRangeException` — Thrown when the value is not a number from 0 to 1. |
| `bool IsVibrating { get; }` | Gets whether a request goes on. |
| `void Vibrate(float slow, float quick, float seconds)` | Asks the gamepad to vibrate from this step on. `slow` — How strongly the slow motor runs, from 0 to 1. More than 1 counts as 1. `quick` — How strongly the quick motor runs, from 0 to 1. More than 1 counts as 1. `seconds` — For how long. It is at least one step. A motor needs about 0.05 seconds to be felt. `ArgumentOutOfRangeException` — Thrown when a value is below 0 or not an ordinary number. |
| `void Stop()` | Ends all vibration at once, such as when the game pauses. |

Example from the AI guide

*Not compiled.*

```csharp
loaded.Vibration.Vibrate(buzz.Slow, buzz.Quick, buzz.Seconds);
```

***

❰ [Back to the API reference](README.md)
