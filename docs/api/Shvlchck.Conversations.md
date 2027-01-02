❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Conversations</h1>

</div>

This library reads branching conversations, tracks lines and answers, and displays text a little at a time. It can show choices and follow the timing of a voice. It depends on [Shvlchck.Core](../../src/Shvlchck.Core/), [Shvlchck.Graphics](../../src/Shvlchck.Graphics/) and [Shvlchck.Menus](../../src/Shvlchck.Menus/).

| Type | What it does |
| --- | --- |
| [ChoicesStyle](#choicesstyle) | Sets the appearance of the answer panel. |
| [Conversation](#conversation) | Tracks the current line and handles answers and facts. |
| [ConversationBox](#conversationbox) | Advances and presents a conversation in response to input. |
| [ConversationChoice](#conversationchoice) | Defines an answer and where it leads. |
| [ConversationFile](#conversationfile) | Holds and checks a conversation’s branches and lines. |
| [ConversationInput](#conversationinput) | Carries one step of keyboard, button or pointer input. |
| [ConversationLine](#conversationline) | Holds a line of text and its optional speaker. |
| [ConversationPainter](#conversationpainter) | Draws the box, text and choices. |
| [ConversationPart](#conversationpart) | Holds a series of lines and how they continue. |
| [ConversationPlace](#conversationplace) | Identifies a line by part name and line number. |
| [ConversationStyle](#conversationstyle) | Sets the layout and timing of the conversation box. |
| [ConversationWay](#conversationway) | Defines a route that can depend on facts. |
| [GoOnSignStyle](#goonsignstyle) | Sets the appearance and timing of the continue sign. |
| [ScrollingText](#scrollingtext) | Reveals text by letters and scrolls it by lines. |
| [TypingSpeed](#typingspeed) | Sets the speed of text reveal and scrolling. |

A fact is a named flag that can be set or unset. The game stores facts and supplies two functions to read and set them. The data records below can be read from game data or made with object initializers. Required properties have no defaults. Optional reference properties default to `null`. File ranges below include their endpoints. Initializers alone do not apply file validation.

## ChoicesStyle

[Source](../../src/Shvlchck.Conversations/ChoicesStyle.cs) · [AI guide](../man/AI-Guide.md#talk-to-people)

Read or create this record for `ConversationStyle.Choices`. All properties are required and use `get; init;`. Sizes are in design pixels, the units of the reference screen before the layout is scaled.

| Property | Meaning |
| --- | --- |
| `float Width` | Answer panel width, 50 to 10,000. |
| `float SpaceBelow` | Gap below the panel, 0 to 1,000. |
| `float RowHeight` | Distance from one answer to the next, 1 to 1,000. |
| `TextStyle Text` | Appearance of an answer. |
| `Color SelectedColor` | Text color of the selected answer. |
| `Color SelectedRowColor` | Background color of the selected answer. |

## Conversation

[Source](../../src/Shvlchck.Conversations/Conversation.cs) · [AI guide](../man/AI-Guide.md#talk-to-people)

Create one to begin or resume a conversation. A [ConversationBox](#conversationbox) can advance it for the game.

- `Conversation(ConversationFile file, Func<string, bool> hasFact, Action<string> addFact)` enters the first beginning whose conditions pass.
- `Conversation(ConversationFile file, Func<string, bool> hasFact, Action<string> addFact, ConversationPlace place)` resumes at a line. `place` comes from a previous `Place` value. It sets the facts for the entered part, even if they were already set. A missing part or invalid line number throws `ArgumentException`. A null part name in a default place can throw `ArgumentNullException`.

Both constructors require a validated conversation and non-null `file`, `hasFact` and `addFact`. Null arguments throw `ArgumentNullException`. `hasFact` receives a fact name and returns whether it is set. `addFact` receives a fact name to set. Exceptions from those functions propagate. Invalid unvalidated data can cause `InvalidOperationException` when no route is open or `KeyNotFoundException` when a target part is missing.

| Member | Meaning |
| --- | --- |
| `bool IsOver { get; }` | True after the conversation reaches the end. |
| `ConversationLine? Line { get; }` | Current line, or `null` at the end. |
| `ConversationPlace? Place { get; }` | Current part and line for resuming later, or `null` at the end. |
| `int LinesBegun { get; }` | Number of lines begun by this instance. The first shown line counts as one, including when resuming. |
| `ConversationChoice? Answer { get; }` | Last choice that led to the current part or to the end. Initially `null`. It clears on an automatic transition to another part or the end. |
| `IReadOnlyList<ConversationChoice> Choices { get; }` | Open answers in file order. Available on the last line of a part. Empty when none applies. |
| `void GoOn()` | Advances a line or follows an automatic route. Does nothing when over or when an answer is required. |
| `void Choose(int choice)` | Follows the answer at the given index in `Choices`. Throws `ArgumentOutOfRangeException` unless the index is from 0 through `Choices.Count - 1`. |

*Not compiled.*

```csharp
Conversation conversation = new(conversations["conversations/baker.json"], hasFact, addFact);
```

## ConversationBox

[Source](../../src/Shvlchck.Conversations/ConversationBox.cs) · [AI guide](../man/AI-Guide.md#talk-to-people)

Create a box for each conversation to reveal text, scroll it and handle player input. Keep the box while it is active. It replaces its text object when a new line begins.

`ConversationBox(Conversation conversation, ConversationStyle style, Font font, int stepsPerSecond)` takes the active conversation, its style, the matching font and a positive game step rate. A font loaded for measuring suffices here. The constructor throws `ArgumentNullException` for null objects and `ArgumentOutOfRangeException` for a step rate below 1. Wrapping and scrolling can also throw the exceptions described under [ConversationStyle](#conversationstyle) and [ScrollingText](#scrollingtext).

| Property | Meaning |
| --- | --- |
| `bool IsOver { get; }` | Whether the conversation has ended. |
| `string? Who { get; }` | Current speaker name, or `null`. |
| `ScrollingText Text { get; }` | Current text and its reveal state. |
| `IReadOnlyList<ConversationChoice> Choices { get; }` | Choices after the text is complete. Before then the list is empty. |
| `int SelectedChoice { get; }` | Current selection, with 0 as the first index and reset value. |
| `bool IsWaitingForButton { get; }` | True if more text needs a button press to scroll without voice timing, or a complete line needs a press to continue. False after the end. |
| `bool HasNewWords { get; }` | True if more letters of the same text were revealed on the last step. |
| `bool IsGoOnSignVisible { get; }` | Whether the blinking continue sign is currently shown. |

`void Step(in ConversationInput input, int? charactersSpoken = null)` advances one game step. Supply the number of characters the voice has begun in the current line, starting at 0, or omit it to use typing speed. A press during reveal shows what fits or starts a scroll, and switches the rest of that line to its own timing. The game can stop the voice then. With choices showing, up and down wrap the selection. Pressing continue or clicking a choice selects it after the choice delay. An ended conversation ignores input.

`void ReportState(GameState state)` adds the current speaker, visible lines, button wait state and choices to the supplied state. Give it a group dedicated to the box. Null `state` throws `ArgumentNullException`. Reusing a group with the same field names can throw `ArgumentException`.

*Not compiled.*

```csharp
ConversationBox box = new(conversation, style, font, stepsPerSecond);
box.Step(new ConversationInput(IsGoOnPressed: usePressed));
```

## ConversationChoice

[Source](../../src/Shvlchck.Conversations/ConversationChoice.cs) · [AI guide](../man/AI-Guide.md#talk-to-people)

Read an answer from a part or make one with an initializer. This record inherits `Needs`, `Unless` and required `GoTo` from [ConversationWay](#conversationway). Its required `string Text { get; init; }` is the visible answer. It must be nonblank, drawable by the font and fit on one choice row when validated.

## ConversationFile

[Source](../../src/Shvlchck.Conversations/ConversationFile.cs) · [AI guide](../man/AI-Guide.md#talk-to-people)

Get this record from `LoadAll`, or build it with an initializer and check it before play. The [conversation schema](../../schemas/conversation.schema.json) describes the file shape.

| Member | Meaning |
| --- | --- |
| `const string End = "end"` | Destination that stops the conversation. Reserved as a part name. |
| `const int MostChoices = 3` | Maximum choices in a part when validated. |
| `required IReadOnlyList<ConversationWay> Beginnings { get; init; }` | Ordered beginnings. The first open route wins. Supply at least one, with an unconditional fallback last. An initial route must lead to a part. |
| `required IReadOnlyDictionary<string, ConversationPart> Parts { get; init; }` | Parts by name. Names use lowercase ASCII letters and digits, with single hyphens between groups. |

`static IReadOnlyDictionary<string, ConversationFile> LoadAll(GameData data, IEnumerable<string> fileNames, ConversationStyle style, IEnumerable<string>? otherFacts = null)` reads and checks the named data files together, then returns them by file name. Duplicate names are read once. Supply all the related files so they can share facts. `otherFacts` lists facts set by the game, or `null` for none.

`static void ThrowIfWrong(GameData data, IReadOnlyDictionary<string, ConversationFile> conversations, ConversationStyle style, IEnumerable<string>? otherFacts = null)` checks records the game already built. Keys are source file names. Keep the conversation lists and names in those files in the same places as in the records so diagnostics can locate errors.

Both methods need game data and a style with a loadable font. They throw `ArgumentNullException` for null required arguments. The checks cover bad destinations, unreachable parts, missing ways to end, facts, missing font characters and oversized names or choices. Reported conversation problems throw `ShvlchckException` with code `SHV11001`. Earlier data or font loading errors can throw their own exceptions. The checks can report multiple problems together after files and font have loaded.

*Not compiled.*

```csharp
IReadOnlyDictionary<string, ConversationFile> conversations =
    ConversationFile.LoadAll(data, ["conversations/baker.json"], style);
```

| Member | What it does |
| --- | --- |
| `IReadOnlyList<FactRule> ListFactRules()` | Gives which facts this conversation can set, and what has to be set before, so that a check of what a player can reach knows it. It looks at every way through the conversation and at the facts that the ways need. It does not look at `unless` and at the order of the beginnings, so it can say that something is reachable when one of these closes it. **Returns** The ways in which facts are set. A part that several ways lead to can be in the list several times. |

## ConversationInput

[Source](../../src/Shvlchck.Conversations/ConversationInput.cs) · [AI guide](../man/AI-Guide.md#talk-to-people)

Construct this value for one game step. Supply button presses that happened during the step.

`ConversationInput(bool IsGoOnPressed, bool IsUpPressed = false, bool IsDownPressed = false)` initializes three same-named init-only properties. Continue reveals text, reads on or confirms a choice. Up and down move to adjacent choices. The generated `Deconstruct` outputs the three booleans in constructor order.

| Additional property | Meaning |
| --- | --- |
| `bool IsClickPressed { get; init; }` | Whether a click began in this step. A click advances text when no choices are showing, or picks the pointed choice. Default false. |
| `bool HasMouseMoved { get; init; }` | Whether the pointer moved this step. A resting pointer leaves the keyboard selection alone. Default false. |
| `Vector2? Pointer { get; init; }` | Pointer position in pixels from the top left. Defaults to `null`. |
| `ScreenSize ScreenSize { get; init; }` | Size of the picture in pixels. Supply it for pointer hit testing. Defaults to the zero-initialized size. |

## ConversationLine

[Source](../../src/Shvlchck.Conversations/ConversationLine.cs) · [AI guide](../man/AI-Guide.md#talk-to-people)

Read this record from a part or make one with an initializer.

| Property | Meaning |
| --- | --- |
| `string? Who { get; init; }` | Display name of the speaker, or `null` for narration. A supplied name must be nonblank and fit on one line. |
| `required string Says { get; init; }` | Nonblank text. Long text can wrap and scroll. |

## ConversationPainter

[Source](../../src/Shvlchck.Conversations/ConversationPainter.cs) · [AI guide](../man/AI-Guide.md#talk-to-people)

`sealed class ConversationPainter`

Draws a conversation in a box at the lower edge of the screen, and the choices in another one above it.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `ConversationPainter(ConversationStyle style, Font font, GraphicsDevice graphics)` | Prepares for drawing. Call this while the game loads. `style` — The sizes and colors. `font` — The font, which `Font.Load` reads with the name in `ConversationStyle.Font`. `graphics` — The graphics card. `ArgumentNullException` if `style` is null. `ArgumentNullException` if `font` is null. `ArgumentNullException` if `graphics` is null. |
| `void Draw(Frame frame, ConversationBox box, Color? nameColor = null)` | Draws a conversation on top of everything that was drawn before. `frame` — The picture to draw on. `box` — The conversation. `nameColor` — The color of the name of who speaks, or null for the one in the style. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `box` is null. |

*Not compiled.*

```csharp
ConversationPainter painter = new(style, font, graphics);
// During Draw.
painter.Draw(frame, box);
```

## ConversationPart

[Source](../../src/Shvlchck.Conversations/ConversationPart.cs) · [AI guide](../man/AI-Guide.md#talk-to-people)

Read a part from a conversation file or make it with an initializer. Checked data requires at least one line and exactly one of `Choices`, `GoTo` and `Ways`.

| Property | Meaning |
| --- | --- |
| `IReadOnlyList<string>? Sets { get; init; }` | Facts set on entry, or `null` for none. |
| `required IReadOnlyList<ConversationLine> Lines { get; init; }` | Lines in display order. |
| `IReadOnlyList<ConversationChoice>? Choices { get; init; }` | One to three candidate answers, including one unconditional answer, or `null`. |
| `string? GoTo { get; init; }` | Next part or `"end"` after the final line. Optional. |
| `IReadOnlyList<ConversationWay>? Ways { get; init; }` | Routes after the final line, or `null`. The first open route wins. A supplied list needs an unconditional route last. |

## ConversationPlace

[Source](../../src/Shvlchck.Conversations/ConversationPlace.cs) · [AI guide](../man/AI-Guide.md#talk-to-people)

Read this value from `Conversation.Place` or construct it to resume a line. `ConversationPlace(string Part, int Line)` initializes `string Part { get; init; }` to the part name and `int Line { get; init; }` to the line index. Count from 0. The constructor stores the supplied values and the resuming conversation checks the location. `Deconstruct` outputs the part and line in that order.

## ConversationStyle

[Source](../../src/Shvlchck.Conversations/ConversationStyle.cs) · [AI guide](../man/AI-Guide.md#talk-to-people)

Read this record from game data or create it for a box. All properties are required and use `get; init;`. The box scales from the design size. Layout lengths are in design pixels.

| Property | Meaning |
| --- | --- |
| `string Font` | Path of the font’s `.json` file in game data. |
| `float DesignWidth` | Reference picture width, 100 to 10,000. |
| `float DesignHeight` | Reference picture height, 100 to 10,000. |
| `float Width` | Centered text panel width, 50 to 10,000. |
| `float SpaceBelow` | Space below the text panel, 0 to 10,000. |
| `float Margin` | Inset between the panel edge and text, 0 to 1,000. |
| `int VisibleLines` | Lines that fit at once, 1 to 20. |
| `Color Panel` | Background color of both panels. |
| `TextStyle Name` | Appearance of the speaker’s name. |
| `TextStyle Text` | Appearance of the line text. |
| `ChoicesStyle Choices` | Appearance of the choices panel. |
| `GoOnSignStyle GoOnSign` | Appearance and timing of the continue sign. |
| `TypingSpeed Typing` | Timing of the text reveal, scroll and choice delay. |

`IReadOnlyList<string> SplitIntoLines(Font font, string words)` wraps the text to fit the panel after accounting for its margins and continue sign. Returns the display lines. A measuring font works here. Null font or words throws `ArgumentNullException`. A missing character without a fallback glyph can throw `ShvlchckException`.

*Not compiled.*

```csharp
IReadOnlyList<string> lines = style.SplitIntoLines(font, "Welcome to the village.");
```

## ConversationWay

[Source](../../src/Shvlchck.Conversations/ConversationWay.cs) · [AI guide](../man/AI-Guide.md#talk-to-people)

Read this record as a beginning or an automatic route, or make one with an initializer. A route opens when all its needed facts are set and none of its blocking facts are set. Fact names in the file use lowercase ASCII letters and digits, with single hyphens between groups.

| Property | Meaning |
| --- | --- |
| `IReadOnlyList<string>? Needs { get; init; }` | Facts that must be set. Null or empty means no requirement. |
| `IReadOnlyList<string>? Unless { get; init; }` | Facts that close the route. Null or empty means no blockers. |
| `required string GoTo { get; init; }` | Target part name or `"end"`. Beginning routes need a part name. |

## GoOnSignStyle

[Source](../../src/Shvlchck.Conversations/GoOnSignStyle.cs) · [AI guide](../man/AI-Guide.md#talk-to-people)

Read this record from game data or set it on `ConversationStyle.GoOnSign`. All properties are required and use `get; init;`.

| Property | Meaning |
| --- | --- |
| `float Width` | Triangle width, 1 to 1,000 design pixels. The height is half the width. |
| `Color Color` | Triangle color. |
| `float SecondsOfBlink` | Time for each on or off phase, 0.02 to 10 seconds. A box rounds this to game steps and uses at least one step. |

## ScrollingText

[Source](../../src/Shvlchck.Conversations/ScrollingText.cs) · [AI guide](../man/AI-Guide.md#talk-to-people)

Get it from `ConversationBox.Text` or make one for standalone text. `ScrollingText(IReadOnlyList<string> lines, int visibleLines, TypingSpeed speed, int stepsPerSecond)` expects pre-wrapped lines, at least one visible row, a typing speed and a positive step rate. Null lines or speed throws `ArgumentNullException`. A visible row count or step rate below 1 throws `ArgumentOutOfRangeException`. A letter speed that is zero, negative or `NaN` throws `ArgumentException`.

| Member | Meaning |
| --- | --- |
| `int FirstLine { get; }` | Zero-based index of the top visible line. Starts at 0. |
| `bool IsScrolling { get; }` | Whether text has more lines to scroll upward to reach the requested top line. |
| `int LettersShown { get; }` | Count of revealed letters, including those that scrolled away. A two-unit Unicode surrogate pair counts as one. |
| `bool IsComplete { get; }` | Whether all text has appeared. |
| `bool IsWaiting { get; }` | Whether the visible space is full and needs a scroll to show more text. |
| `string GetVisibleLine(int place)` | Returns the revealed text at the given visible row, counting from 0, or an empty string if none has appeared there. Use indices from 0 through `visibleLines - 1`. Indexing before the first source line can throw from the supplied list. |
| `void Step()` | Advances a game step using the typing speed. Stops revealing while waiting for a scroll. |
| `void StepTo(int characters)` | Reveals toward a cumulative count of UTF-16 code units across all wrapped lines. UTF-16 code units are the units counted by `string.Length`. It can scroll automatically, subject to the scroll timer. Lower counts leave revealed text in place. |
| `void GoOn()` | Reveals what fits at once or requests a scroll when the visible area is full. |

*Not compiled.*

```csharp
ScrollingText text = new(lines, visibleLines: 3, speed, stepsPerSecond);
text.Step();
string firstVisible = text.GetVisibleLine(0);
```

## TypingSpeed

[Source](../../src/Shvlchck.Conversations/TypingSpeed.cs) · [AI guide](../man/AI-Guide.md#talk-to-people)

Read this record from game data or set it on `ConversationStyle.Typing`. All properties are required and use `get; init;`.

| Property | Meaning |
| --- | --- |
| `float LettersPerSecond` | Reveal rate, 1 to 10,000 letters per second in game data. |
| `float SecondsAfterSentence` | Extra wait after a period, exclamation mark or question mark at the end of a word, 0 to 5 seconds. |
| `float SecondsPerScrolledLine` | Delay per scrolled line, 0 to 5 seconds. |
| `float SecondsBeforeChoosing` | Delay after answers appear before the box accepts a choice, 0 to 5 seconds. |

| Member | Behavior |
| --- | --- |
| `TypingSpeed At(ReadingSpeed? speed)` | Pass [the player’s reading speed](Shvlchck.Menus.md#readingspeed). `Slow` multiplies the rate by 0.6 and `Fast` doubles it. `AtOnce` uses 10,000 letters per second and removes the sentence delay. Other values, including null, return the original record. Scrolling and the delay before choosing stay the same. |

***

❰ [Back to the API reference](README.md)
