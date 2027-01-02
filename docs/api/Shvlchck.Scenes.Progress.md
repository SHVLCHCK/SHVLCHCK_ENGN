❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Scenes progress</h1>

</div>

These [Shvlchck.Scenes](Shvlchck.Scenes.md) types persist progress, show what was said and check routes through a story.

| Type | What it does |
| --- | --- |
| [StoryPosition](#storyposition) | Stores a route and the current line for restoring progress. |
| [StoryVisit](#storyvisit) | Records a visited scene part and the selected answer. |
| [StoryBook](#storybook) | Reads and writes story positions in player save slots. |
| [ReadLines](#readlines) | Remembers the lines that a player can skip. |
| [Chapters](#chapters) | Saves routes to named chapter entry points. |
| [SaidLine](#saidline) | Represents a spoken line or an answer in history. |
| [SaidPage](#saidpage) | Keeps a scrollable view of the lines already spoken. |
| [SaidPagePainter](#saidpagepainter) | Draws the speech history over the game. |
| [SaidPageStyle](#saidpagestyle) | Sets the speech history layout, colors and text. |
| [StoryExplorer](#storyexplorer) | Searches the story for reachable situations and problems. |
| [StoryReport](#storyreport) | Summarizes a story exploration. |
| [StoryWays](#storyways) | Enumerates and measures routes through a story. |
| [StoryWay](#storyway) | Reports measurements and choices for one completed route. |
| [StoryWaysSettings](#storywayssettings) | Controls which routes are enumerated and how time is measured. |

## StoryPosition

[Source](../../src/Shvlchck.Scenes/Telling/StoryPosition.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Read the position from `StoryProgress.Position` or `StoryBook.Load`. `StoryPosition(IReadOnlyList<StoryVisit> Visits, int Line)` takes a route with at least one visit and a zero-based line in its last part. These init-only properties can be deconstructed in order. `IReadOnlyList<string> StartingFacts { get; init; }` defaults to an empty list. `int? DirectionsDone { get; init; }` counts the completed directions on the current line or is null once the words begin. The record stores the supplied values. Restore via `StoryProgress.Continue`.

## StoryVisit

[Source](../../src/Shvlchck.Scenes/Telling/StoryPosition.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Get a visit from `StoryPosition.Visits` or construct `StoryVisit(string Scene, string Part, int? Answer = null)`. The arguments are init-only properties and deconstruct in order. `Answer` is the zero-based index in the file’s full choice list. Null means there was no chosen answer yet or this part ends without one.

## StoryBook

[Source](../../src/Shvlchck.Scenes/Saving/StoryBook.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Construct `StoryBook(PlayerFiles files, int count = 3, TextWriter? warnings = null)` with player files and at least one slot. The warning writer defaults to standard error. Null files or a nonpositive count throws `ArgumentNullException` or `ArgumentOutOfRangeException`, respectively. The backing store uses the saved-games library.

| Member | Meaning |
| --- | --- |
| `int Count { get; }` | Slot count. |
| `bool HasStory { get; }` | Whether `Newest` identifies a story to continue. |
| `int? Newest { get; }` | Newest readable slot if it contains a decodable story. If that slot has no story, the result is null even if an older slot has one. |
| `int? FirstEmpty { get; }` | First empty slot or null. |
| `PlayerFileProblem Problem { get; }` | Problem reported by the backing slots for reads or saves. |
| `string? GetTitle(int slot)` | Stored title, or null if that slot has no readable save. |
| `void Save(int slot, StoryPosition position, string title)` | Saves a route with a display title. Null position throws `ArgumentNullException`. Supply at least one visit. Failed file writes are reflected by `Problem`. |
| `StoryPosition? Load(int slot)` | Returns a position for `StoryProgress.Continue`, or null if the slot has no decodable story. |

Slot indices run from 0 through `Count - 1`. Methods with a slot reject invalid indices with `ArgumentOutOfRangeException`.

*Not compiled.*

```csharp
StoryBook book = new(files);
book.Save(0, progress.Position, progress.Scene.Title);
StoryPosition? saved = book.Load(0);
```

## ReadLines

[Source](../../src/Shvlchck.Scenes/Saving/ReadLines.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Construct `ReadLines(SafePlayerFiles files)` to read `read-lines.json` from player files. A missing or unreadable file starts with no recorded lines. Null files throws `ArgumentNullException`. Give it to the reader through settings.

| Method | Meaning |
| --- | --- |
| `bool WasRead(string scene, ConversationPlace place)` | True if the line falls before the recorded first unread line of the given scene and part. Use a valid zero-based line. |
| `void Remember(string scene, ConversationPlace place)` | Records this line and all earlier lines of the same part. |
| `void Save()` | Writes if the memory changed. Call when the reader signals it is time to save. A failed write is reported by the file wrapper. An unchanged record is not retried. |

*Not compiled.*

```csharp
ReadLines read = new(files);
read.Remember(sceneName, place);
read.Save();
```

## Chapters

[Source](../../src/Shvlchck.Scenes/Saving/Chapters.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Construct `Chapters(SafePlayerFiles files)` to read `chapters.json`. Null files throw `ArgumentNullException`. Missing or unreadable data starts with no chapters.

| Method | Meaning |
| --- | --- |
| `bool HasReached(string scene)` | Whether there is a route stored for that chapter’s first scene. |
| `void Remember(StoryPosition position, IReadOnlyList<string> chapters)` | Writes the route if the last visit is the first in its scene, the line is 0 and the scene is in the chapter list. Null inputs throw `ArgumentNullException`. Provide at least one visit. |
| `StoryPosition? Find(string scene)` | Returns a stored route at line 0 for `StoryProgress.Continue`, or null. |

A null scene key in `Find` or `HasReached` throws `ArgumentNullException`.

*Not compiled.*

```csharp
Chapters chapters = new(files);
chapters.Remember(progress.Position, [progress.Scene.Name]);
StoryPosition? chapter = chapters.Find(progress.Scene.Name);
```

## SaidLine

[Source](../../src/Shvlchck.Scenes/Telling/StoryProgress.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Get it from `StoryProgress.ListSaid()`. `SaidLine(StoryLine? Line, string Text, string? Place)` has init-only properties for the optional story line, displayed text and optional place. For a chosen answer, the story line is null. The values deconstruct in constructor order.

## SaidPage

[Source](../../src/Shvlchck.Scenes/Reading/SaidPage.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Construct `SaidPage(IReadOnlyList<SaidLine> said, SaidPageStyle style, ConversationStyle box, ILineSpeaker? speaker = null)` when opening history. Use the list from `StoryProgress.ListSaid`. Pass the box style for its design dimensions. The optional speaker allows replaying lines. Null required arguments throw `ArgumentNullException`. A list capacity below one throws `ArgumentOutOfRangeException`.

`IReadOnlyList<SaidLine> Said { get; }` is the history. `ScrollingList List { get; }` starts at the last line when there is one. `SaidLine? SaidAgain { get; }` is the last replay that started, or null. `void Step(in MenuInput input)` moves by lines or pages, selects with mouse input, and replays the chosen spoken line. It clamps keyboard navigation at the ends. The game pauses the scene reader while this page is open.

*Not compiled.*

```csharp
SaidPage history = new(progress.ListSaid(), style, box);
history.Step(input);
```

## SaidPagePainter

[Source](../../src/Shvlchck.Scenes/Reading/SaidPagePainter.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

`sealed class SaidPagePainter`

Draws a `SaidPage` on the screen, over everything else.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `SaidPagePainter(SaidPageStyle style, ConversationStyle box, IReadOnlyDictionary<string, SceneCastMember> cast, Font font, GraphicsDevice graphics)` | Prepares for drawing. Call this while the game loads. `style` — How the page looks. `box` — How the box with the words looks. The page breaks every text into the same lines. `cast` — Everybody who can speak, for their names and colors. `font` — The font of the box. `graphics` — The graphics card. `ArgumentNullException` if `style` is null. `ArgumentNullException` if `box` is null. `ArgumentNullException` if `cast` is null. `ArgumentNullException` if `font` is null. `ArgumentNullException` if `graphics` is null. |
| `void Draw(Frame frame, SaidPage page)` | Draws the page. `frame` — The picture to draw on. `page` — The page. `ArgumentNullException` if `frame` is null. `ArgumentNullException` if `page` is null. |

## SaidPageStyle

[Source](../../src/Shvlchck.Scenes/Reading/SaidPageStyle.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Read it from game data or initialize it for the page and painter. All properties are required. Layout lengths are in the conversation design units.

| Init-only property | Meaning |
| --- | --- |
| `required string Heading` | The words above the list. |
| `required string Help` | Help text drawn at the configured HelpTop position. |
| `required Color Shade` | The color over the picture behind the page. |
| `required float X` | Where the left side of the list is. Range 0 to 10000. |
| `required float HeadingTop` | Where the top of the heading is. Range 0 to 10000. |
| `required float HelpTop` | Where the top of the help is. Range 0 to 10000. |
| `required float ListTop` | Where the top of the list is. Range 0 to 10000. |
| `required float Width` | The width of the list. Range 50 to 10000. |
| `required int TextLines` | Maximum number of wrapped lines below a speaker name when the story loader checks this look. The painter does not truncate to this limit. Range 1 to 10. |
| `required TextStyle HeadingText` | How the heading looks. |
| `required TextStyle HelpText` | How the help looks. |
| `required TextStyle Words` | How the names and the words look. Names have the colors of the cast. |
| `required Color AnswerColor` | The color of what the player chose. |
| `required ScrollingListStyle List` | The list itself. The name of its text style is not used. |

## StoryExplorer

[Source](../../src/Shvlchck.Scenes/Checking/StoryExplorer.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Call `static StoryReport Explore(Story story, IEnumerable<IReadOnlyList<string>>? startingFacts = null)` with a valid story. It explores the ordinary start and each supplied extra set of starting facts. The default has no extra sets. The result contains diagnostic messages, reached endings and the number of situations tracked. Null story throws `ArgumentNullException`. The search can use substantial time for large stories.

*Not compiled.*

```csharp
StoryReport report = StoryExplorer.Explore(story);
IReadOnlySet<string> endings = report.Endings;
```

## StoryReport

[Source](../../src/Shvlchck.Scenes/Checking/StoryExplorer.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Get this from `StoryExplorer.Explore`. Its constructor `StoryReport(IReadOnlyList<string> Mistakes, IReadOnlySet<string> Endings, int SituationCount)` stores the diagnostic messages, reached ending names and count of tracked situations in init-only properties. The values deconstruct in order.

## StoryWays

[Source](../../src/Shvlchck.Scenes/Checking/StoryWays.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Call `static IReadOnlyList<StoryWay> ReadAll(Story story, StoryWaysSettings? settings = null)` to enumerate completed routes using the supplied options or defaults. Null story throws `ArgumentNullException`. An excessive number of routes or a return to a part without a higher fact count throws `InvalidOperationException`.

`static int CountWords(string text)` counts nonempty runs separated by literal spaces. Other whitespace is not a separator in this method. Null throws `ArgumentNullException`.

*Not compiled.*

```csharp
IReadOnlyList<StoryWay> ways = StoryWays.ReadAll(story);
```

## StoryWay

[Source](../../src/Shvlchck.Scenes/Checking/StoryWays.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Read this from `StoryWays.ReadAll` or initialize all required properties in code. Times are in seconds.

| Init-only property | Meaning |
| --- | --- |
| `required IReadOnlyList<string> Answers` | The part of each choice and the part that was chosen there, such as `spoon: tell-grandmother`. |
| `required IReadOnlySet<string> Facts` | All facts at the end. |
| `required string Ending` | The name of the ending. |
| `required int Words` | How many words were read, without the choices. |
| `required float Seconds` | How long it takes in seconds, by the measure of the game. The time for choosing is not in it. |
| `required float LongestSecondsWithoutChoice` | The longest time in seconds from one choice to the next, or to the beginning or the end. |
| `required string PartAfterLongest` | The part where that time ends. |

## StoryWaysSettings

[Source](../../src/Shvlchck.Scenes/Checking/StoryWays.cs) · [AI guide](../man/AI-Guide.md#stories-with-scenes-and-large-figures)

Initialize it for `StoryWays.ReadAll`. A null time callback means no speech time is measured.

| Init-only property | Meaning |
| --- | --- |
| `Func<StoryLine, float>? MeasureSeconds` | A measure of how long a line takes in seconds, such as with `VoiceBank.MeasureSeconds`, or null when nobody asks for times. |
| `IReadOnlyCollection<string> ScenesWithOneAnswer` |  Gets the names of scenes where only the first open answer of each choice is taken, because the others change nothing that matters. Each choice that is left out divides the number of ways.  Defaults to `[]`. |
| `IReadOnlyList<string> StartingFacts` | The facts that the story begins with. Defaults to `[]`. |
| `int MostWays` | How many ways there may be. Twenty choices with two answers are already a million. Defaults to `100_000`. |

***

❰ [Back to the API reference](README.md)
