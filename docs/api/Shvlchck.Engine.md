❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Engine</h1>

</div>

This library starts a game and runs its fixed simulation steps and drawing. It also provides a windowless runner for scripted or recorded input. It uses [Shvlchck.Core](../../src/Shvlchck.Core/), [Shvlchck.Audio](Shvlchck.Audio.md), [Shvlchck.Graphics](../../src/Shvlchck.Graphics/) and [Shvlchck.Platform](../../src/Shvlchck.Platform/).

| Type | What it does |
| --- | --- |
| [Game](#game) | Base class the engine calls to load, update and draw a game. |
| [GameRunner](#gamerunner) | Starts the game from the program entry point. |
| [GameStart](#gamestart) | Provides game data, player files and random numbers to the game factory. |
| [GameDevices](#gamedevices) | Provides the graphics, sound and window objects during loading. |
| [GameWindow](#gamewindow) | Controls full screen, desktop requests and game shutdown. |
| [HeadlessGame](#headlessgame) | Starts and loads a game without a window. |
| [HeadlessGame&lt;TGame&gt;](#headlessgame-of-tgame) | Runs a loaded game without a window and exposes its results. |
| [PlayedSound](#playedsound) | Records a sound started during windowless play. |
| [PlayedVibration](#playedvibration) | A vibration that a game asked for while it ran without a window. |

The engine also uses [Shvlchck.Videos](../../src/Shvlchck.Videos/) for the intro.

## Game

[Source](../../src/Shvlchck.Engine/Game.cs) · [AI guide](../man/AI-Guide.md#the-main-ideas)

Inherit from this abstract class and supply an instance through the game factory. The engine calls the game’s overrides on the thread that started the runner. It loads drawing and audio resources once before stepping. Simulation steps have a fixed duration and there may be several or none between rendered pictures. Update simulation state in the step callback. Use the current frame only during drawing. The windowed runner pauses simulation when minimized. Windowless state reporting is for observing the simulation and should leave it as it was.

Write `protected override` in front of each method that your game overrides. Only the engine calls them.

| Member | Behavior |
| --- | --- |
| `protected virtual void Load(GameDevices devices)` | Makes the game's textures and meshes, and reads its sounds. The engine calls it once, before everything else. Keep what you need of `devices`, and make nothing in `Draw`. Does nothing unless overridden. |
| `protected abstract void Update(StepTime time, InputState input)` | Moves the game forward by one step. It runs a fixed number of times per second of game time, several times or not at all between two pictures, and not while the window is minimized. `input` holds the actions of the game's `input.json`. `InputState.WasFocusLost` is true in the step in which the player switches to another window. |
| `protected abstract void Draw(Frame frame)` | Draws one picture. Do not change the state of the game here. `Frame.Blend` helps make movement smooth. |
| `protected virtual void ReportState(GameState state)` | Says what is going on, for someone who cannot see the picture. The `run` command writes it as JSON. The engine calls it only while the game runs without a window. Do not change the state of the game here. Does nothing unless overridden. |

[Game structure](../man/README.md#how-a-game-works) · [State reporting](../man/AI-Guide.md#report-the-state)

## GameRunner

[Source](../../src/Shvlchck.Engine/GameRunner.cs) · [AI guide](../man/AI-Guide.md#the-main-ideas)

Call this static class from the program entry point, on the main thread when opening a window on macOS.

`static int Run<TGame>(string[] args, Func<GameStart, TGame> createGame)` requires `TGame : Game`. Pass command-line arguments and a factory that returns the game. It loads game data using the game type’s assembly and normally opens a window and runs until closed. Development arguments support recording, playback and windowless execution. Exported games ignore arguments. Null arguments throw `ArgumentNullException`. For a normal development run, 0 means success, 1 a reported engine or data failure, and 2 invalid command usage. Windowless and exported runs can return 3 for a crash. Unhandled exceptions from game code can propagate in a windowed development run.

*Not compiled.*

```csharp
return GameRunner.Run(args, createGame);
```

In development, `--show-boxes` sets `GameStart.ShowsBoxes` and `--intro` plays the engine intro before the game.

## GameStart

[Source](../../src/Shvlchck.Engine/GameStart.cs) · [AI guide](../man/AI-Guide.md#the-main-ideas)

Receive this object in the factory passed to the runner. The game can retain its data and services while the runner is active. The runner owns data it opens.

| Property | Meaning |
| --- | --- |
| `GameData Data { get; }` | Game data files. |
| `PlayerFiles PlayerFiles { get; }` | Player settings and saves. Recording and playback use fresh in-memory files. Windowless runs do so by default, and can receive their own player files. |
| `RandomNumbers Random { get; }` | Random stream for game rules. Normal play chooses a seed. Windowless and recorded play use the supplied or recorded seed. |
| `bool IsExported { get; }` | Whether the run has exported-game behavior. Windowless tests can request this value. |

| Member | Behavior |
| --- | --- |
| `ChosenControls Controls { get; }` | Gets the keys and buttons that do each action, which the player can change when the game has a page for it. A help line asks it for the name of a key. While a recording plays, it has what `input.json` says. |

*Not compiled.*

```csharp
GameData data = start.Data;
RandomNumbers random = start.Random;
```

Changes to files in an exported game take effect on the next start.

| Member | What it does |
| --- | --- |
| `bool ShowsBoxes { get; }` | Gets whether to show the boxes of the rules above the picture, such as with `FightView`. It is true when the game was started with `--show-boxes`, with or without a window. The players of an exported game cannot turn it on. Use it only for drawing, so that a recording still plays the same. |

## GameDevices

[Source](../../src/Shvlchck.Engine/GameDevices.cs) · [AI guide](../man/AI-Guide.md#the-main-ideas)

Receive this object when the engine loads the game. Keep the devices you need during the game. Their lifetime belongs to the runner.

| Property | Meaning |
| --- | --- |
| `GraphicsDevice Graphics { get; }` | Creates drawing resources while loading. Windowless play without screenshots uses a device without a graphics card. |
| `SoundMixer Mixer { get; }` | Plays sounds. Playback advances even if the speakers are unavailable. |
| `GameWindow Window { get; }` | Controls the active window or records the corresponding requests during windowless play. |

| Member | Behavior |
| --- | --- |
| `GamepadVibration Vibration { get; }` | Gets what makes the gamepad vibrate. Without a gamepad it works the same, but nothing is felt. |

*Not compiled.*

```csharp
SoundMixer mixer = devices.Mixer;
GameWindow window = devices.Window;
```

## GameWindow

[Source](../../src/Shvlchck.Engine/GameWindow.cs) · [AI guide](../man/AI-Guide.md#the-main-ideas)

Get it from `GameDevices.Window`. Work with it on the game thread.

| Member | Meaning |
| --- | --- |
| `bool IsFullScreen { get; set; }` | Requests full-screen mode or reads the current mode. The operating system can refuse changes. Without a window it stores the requested value, initially false. |
| `TypingMode Typing { get; set; }` | Keyboard text mode, initially `Off`. Set it for the current need. Typed input becomes available in later steps. |
| `bool AsksBeforeClosing { get; set; }` | When true, a normal close request becomes `InputState.WasCloseRequested` so the game can confirm or save. Defaults to false. Call `Close` when confirmed. |
| `string? CopiedText { get; }` | Last text copied by this game window, or null. |
| `void CopyText(string text)` | Records the text and copies it to the system clipboard in live windowed play. Null throws `ArgumentNullException` and empty text throws `ArgumentException`. If the system refuses the write, the system clipboard can retain its old text while `CopiedText` records the request. |
| `void AskForFile(FileQuestion question)` | Asks for a file or folder without waiting for a reply. Read `InputState.FileAnswers` in later steps. A live window permits one open question at a time and ignores another request while it is open. Windowless and playback runs use scripted replies. Null throws `ArgumentNullException`. |
| `void ShowLicenses()` | Shows the packaged software notices in a text program. Without a window it has no visible effect. A development build shows a notice about its export status. |
| `void Close()` | Requests the game to end. The current update finishes. The windowed runner can still draw that frame before shutdown. |

| Member | Behavior |
| --- | --- |
| `bool IsSilentInBackground { get; set; }` | Gets or sets whether nothing is heard while the player uses another program. Sounds and music go on unheard. While the window is minimized, the sound always stops. |
| `bool ShowFolder(string folder)` | Shows a folder in the program that the system has for folders, such as the one with the player's saved games. The folder is made when it does not exist yet. Without a window, and while a recording plays, nothing opens and nothing is made. A test finds the path in `HeadlessGame<TGame>.OpenedFolders`. `folder` — The whole path of the folder. An empty path, as with in-memory player files, returns false without recording a request. Failure to create the directory due to an I/O or permission error also returns false. Returns whether it was opened, or would be if there was a window. Passing null for `folder` throws `ArgumentNullException`. |
| `bool ShowWebPage(string address)` | Shows a page on the web in the player's browser. Ask the player first, because the game goes behind another window. Without a window, and while a recording plays, nothing opens. A test finds the address in `HeadlessGame<TGame>.OpenedWebPages`. `address` — The whole address, such as "https://example.com/". Never one that comes from another player or the internet. Returns whether it was opened, or would be if there was a window. `ArgumentException` — Supply an absolute HTTP or HTTPS URI. A malformed address or another scheme throws this exception. Passing null for `address` throws `ArgumentNullException`. |

*Not compiled.*

```csharp
window.AsksBeforeClosing = true;
if (input.WasCloseRequested && mayClose)
{
    window.Close();
}
```

| Member | What it does |
| --- | --- |
| `string? TitleBarText { get; set; }` | Gets or sets the text in the title bar, or null for the title of the game. A program with several pages can say here which one is open. A game rarely needs it. |

## HeadlessGame

[Source](../../src/Shvlchck.Engine/HeadlessGame.cs) · [AI guide](../man/AI-Guide.md#the-main-ideas)

Use this static factory for simulated runs and programmatic tests.

`static HeadlessGame<TGame> Start<TGame>(Func<GameStart, TGame> createGame, int seed = 0, bool canTakeScreenshots = false, ScreenSize? screenSize = null, GameData? data = null, PlayerFiles? playerFiles = null, bool isExported = false, bool showsBoxes = false)` requires `TGame : Game`. `showsBoxes` sets `GameStart.ShowsBoxes`. It loads the game and returns it before any simulation steps have run. The seed must be nonnegative. An omitted size uses the game’s window dimensions. Game art scale comes from game settings. Omitted data is opened from the game assembly. If you supply data, you must dispose it yourself after the run. Omitted player files are temporary in-memory files. Enable screenshots only when the graphics device is needed. On macOS, create screenshot-capable runs on the main thread.

Null factory throws `ArgumentNullException`. Negative seed throws `ArgumentOutOfRangeException`. A factory that returns null throws `ArgumentException`. Bad game data or unavailable graphics can throw `ShvlchckException`. Dispose the returned run when finished.

[Windowless tests](../man/AI-Guide.md#test)

## HeadlessGame of TGame

[Source](../../src/Shvlchck.Engine/HeadlessGame.cs) · [AI guide](../man/AI-Guide.md#the-main-ideas)

Get `HeadlessGame<TGame>` from `HeadlessGame.Start` and dispose it when done. The run keeps simulation state between calls. Use the runner on the game thread. Keep screenshot work on the main thread on macOS.

| Member | Meaning |
| --- | --- |
| `TGame Game { get; }` | Game instance for inspection. |
| `long StepCount { get; }` | Completed steps. Starts at 0. |
| `bool IsClosed { get; }` | Whether the game requested shutdown. |
| `IReadOnlyList<PlayedSound> PlayedSounds { get; }` | Live list of sound starts, in order. A recorded stop can replace a list entry. |
| `IReadOnlyList<FileQuestion> FileQuestions { get; }` | File questions asked by the game. |
| `IReadOnlyDictionary<string, byte[]> WrittenFiles { get; }` | Files written through answered file dialogs in this run’s in-memory file store. |
| `string? CopiedText { get; }` | Last clipboard text from the game, or null. |
| `TypingMode Typing { get; }` | Current typing mode requested by the game. |
| `void Play(string script, Action? afterStep = null)` | Parses and runs script input using the game’s actions, rate and seed. Null script throws `ArgumentNullException`. Malformed input throws `ShvlchckException`. |
| `void Play(InputRecording recording, Action? afterStep = null)` | Runs a recording that matches the game’s seed, step rate and actions. Null recording throws `ArgumentNullException`. Incompatible data can throw `ShvlchckException`. |
| `GameState GetState()` | Returns a new state report from the game. |
| `Image TakeScreenshot()` | Draws at the last simulation state with blend 1 and returns its image. Throws `InvalidOperationException` if screenshots were disabled. Drawing or device errors can propagate. |
| `void Dispose()` | Releases the runner’s devices and owned data. Repeated calls do nothing. |

Both `Play` overloads stop advancing once the game closes. When supplied, `afterStep` runs after each completed step and sees the updated `StepCount`.

[Writing scripts](../man/AI-Guide.md#play-without-a-window)

| Member | Behavior |
| --- | --- |
| `IReadOnlyList<PlayedVibration> PlayedVibrations { get; }` | Gets every vibration that the game has asked for so far, in order. A real gamepad never vibrates here. |
| `IReadOnlyList<string> OpenedFolders { get; }` | Gets the folders that the program would have shown with `GameWindow.ShowFolder` so far, in order. |
| `IReadOnlyList<string> OpenedWebPages { get; }` | Gets the pages on the web that the program would have shown with `GameWindow.ShowWebPage` so far, in order. |

*Not compiled.*

```csharp
using HeadlessGame<MyGame> running = HeadlessGame.Start(createGame);
running.Play("wait 3 steps");
GameState state = running.GetState();
```

## PlayedSound

[Source](../../src/Shvlchck.Engine/PlayedSound.cs) · [AI guide](../man/AI-Guide.md#the-main-ideas)

Read these records from `HeadlessGame<TGame>.PlayedSounds`. Their positional constructor is `PlayedSound(long Step, string File, bool IsMusic, float Volume, float Pan, float Pitch)`. These six arguments become init-only properties and deconstruct in order.

| Property | Meaning |
| --- | --- |
| `long Step` | Start step, counted from 1, or 0 while loading. |
| `string File` | File or sound name. Speech entries use the voice name. |
| `bool IsMusic` | Whether the entry is music. |
| `float Volume` | Requested playback volume from 0 to 1, before applying group volume. |
| `float Pan` | Balance from −1 left to 1 right. Music records 0. |
| `float Pitch` | Start speed multiplier. Music and voices record 1. |
| `bool IsLoop { get; init; }` | Whether the sound is a repeating effect. Defaults to false. |
| `bool IsVoice { get; init; }` | Whether it is speech. Defaults to false. |
| `long? StoppedStep { get; init; }` | Step of a recorded stop, or null if no stop was reported. Natural completion can leave it null. |

*Not compiled.*

```csharp
bool played = running.PlayedSounds.Any(sound => sound.Step == running.StepCount && sound.File == "sounds/hit.wav");
```

## PlayedVibration

[Source](../../src/Shvlchck.Engine/PlayedVibration.cs) · [AI guide](../man/AI-Guide.md#make-the-gamepad-vibrate)

A vibration that a game asked for while it ran without a window. `HeadlessGame<TGame>.PlayedVibrations` lists them. `Step` — The step in which it started, where 1 is the first one. 0 means that it was asked for while the game was loading. `Slow` — How strongly the slow motor was asked to run, from 0 to 1. The player's setting is not in it. `Quick` — The same for the quick motor. `Seconds` — For how long it was asked for.

Construct with `PlayedVibration(long Step, float Slow, float Quick, float Seconds)`. The arguments are init-only properties and deconstruct in that order.

| Member | Behavior |
| --- | --- |
| `long? StoppedStep { get; init; }` | Gets the step in which the game stopped all vibration while this one still went on, or null when it did not. |

***

❰ [Back to the API reference](README.md)
