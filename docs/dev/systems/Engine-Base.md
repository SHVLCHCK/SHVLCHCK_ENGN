❰ [Back to the engine design](../Engine-Design.md)

<div align="center">

  <img src="../../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>The base of the engine</h1>

</div>

The base is what every game stands on: the window, the loop, input, data files, what is kept for a player, and runs without a window for tests and AI models.

## Libraries

| Library | What it does | Uses |
|---|---|---|
| `Shvlchck.Core` | Time, random numbers, input, data files, packs, player files and errors | |
| `Shvlchck.Platform` | Everything that talks to SDL3. It has no public types | `Core` |
| `Shvlchck.Engine` | The game loop, and the one library that a game starts from | `Audio`, `Core`, `Graphics`, `Platform`, `Videos` |
| `src/Shared` | A few lines that several libraries compile into themselves, such as `NumberCheck` | |

## Public names

| Group | Names |
|---|---|
| A game | `Game`, `GameRunner`, `GameStart`, `GameDevices`, `GameWindow` |
| Without a window | `HeadlessGame`, `PlayedSound`, `PlayedVibration`, `GameState` |
| Time and chance | `StepTime`, `RandomNumbers` |
| Input | `InputState`, `InputFile`, `InputRecording`, `InputControl`, `ControlDevice`, `ChosenControls`, `GamepadVibration`, `DroppedFile` |
| Typing and files | `TypingMode`, `Keystroke`, `KeystrokeKind`, `EditingKey`, `FileQuestion`, `FileQuestionKind`, `FileAnswer` |
| Data | `GameData`, `GameFile`, `DataFormat`, `DataValueAttribute`, `Color`, `Amount`, `FactRule`, `JsonPlaceFinder`, `PixelArtSettings`, `WindowSize`, `ScreenSize`, `EngineIntroLength`, `VoiceMode`, `DataMistake` |
| The player's files | `PlayerFiles`, `SafePlayerFiles`, `FilePlace`, `PlayerFileProblem`, `PortableChange`, `PortableObstacle` |
| Errors and version | `ShvlchckException`, `EngineInfo` |

## Decisions that hold

**The libraries**

- **Dependencies go one way,** and `Core` depends on nothing. A game names each further library that it wants.
- **A library is split only when a game would really want one half alone.**
- **`Core`, the mixing of sounds and all rules run without a window, a graphics card and a sound device.** So tests can cover them.
- **No type of SDL is public.** A test keeps it that way.
- **What makes no sense is refused where it comes in,** with what to do instead. Each library has error codes of its own, such as `SHV8001`.

**The loop**

- **Input, steps, sound, draw, show.** Steps have a fixed length, 60 in a second. After a stall at most five are caught up.
- **A game has `Load`, `Update`, `Draw` and `ReportState`.** `Frame.Blend` says how far a picture is between two steps.
- **Time, chance and input come only from the engine.** The same program, number and input then give the same result on the same PC. Between Windows and a Mac nothing is promised.
- **A minimized window pauses.** A window that loses the focus tells the game in one step, with `WasFocusLost`.

**Input**

- **Code knows only names of actions.** `data/input.json` connects them to keys, buttons and sticks. Keys go by their place on a US keyboard.
- **A short press counts for one step.** What was held before the start is ignored until it is let go.
- **All gamepads are one player.** An action chooses between plain directions for menus and exact ones for steering.
- **Recordings hold actions and not keys.** Pasted text and answers of file windows are input too. New parts of a recording are always optional.
- **The clipboard is read only when somebody pastes.** Windows for choosing files never open in a recording or a run without a window.
- **Vibration is told to the motors in every step** and stops by itself after 0.2 seconds. The game stops it in a pause.

**SDL3**

- **It is pinned to 3.4.22.** [The plan](../Plan.md#not-in-a-step-yet) says when and how to move to 3.6. The version is in `src/Shvlchck.Platform/Sdl3/SdlVersion.cs`, and the checksums are in `tools/Shvlchck.Cli/Setup/Sdl3Package.cs` and `tools/Shvlchck.Cli/Export/Sdl3Source.cs`. Change them together.
- **Our own small bindings,** because building SDL3 into a program needs control over how it is linked.

<a id="why-directinput-is-left-out"></a>

- **DirectInput is left out,** because on csb's PC it hung again and again, and every window then waited about 40 seconds. SDL can only search on the main thread. Lost are old gamepads that neither XInput nor HIDAPI knows. The environment variable `SDL_JOYSTICK_DIRECTINPUT=1` turns it on again.

<a id="why-sdl-makes-no-list-of-keyboards-and-mice"></a>

- **SDL makes no list of keyboards and mice.** When it does, it asks each one for its name, and one mouse did not answer. A closed game then went on in the background for about 17 seconds. Only the names are lost, which nobody uses. The setting is `SDL_WINDOWS_DETECT_DEVICE_HOTPLUG`, which SDL does not document. A test notices when a new version drops it. As an environment variable with the value 1, it turns the list on again.

**Data files**

- **Everything that changes how a game looks or plays is in `data/`,** where possible. Logic stays in C#, and nothing calculates in a file.
- **Strict:** an unknown name, a missing value or a wrong type is an error with file, line and what to do. Nothing is silently replaced.
- **Each kind of file has a schema made from its C# type,** and a `formatVersion`. A new value that can be left out keeps the version. `DataFormat` can also read older versions, or say in `AdviceForOlder` what to change in an older file.
- **The game and the `check` command use the same code.** Rules that no schema can express are in the game's own check or tests.
- **Colors are text,** such as `"#2b2b2b"`, or `"#2b2b2b80"` for half see-through.

**What is kept for a player**

- **`PlayerFiles` alone decides where.** That is the player's own folder on the PC, or a folder beside a portable game.
- **Files are replaced in one step.** One that cannot be read is kept as `.unreadable`.
- **Players can change a game's files.** `mods/` comes first, then `data/game/`, then the pack in the program. A broken file is skipped with a message.
- **Nothing of a player's is deleted without a yes.**

**AI first**

- **One way to do each thing,** and names that somebody understands who knows only the guide.
- **`run` plays a game without a window** and writes pictures and `state.json`. The same run gives the same file, byte for byte. A step of more than 30 seconds counts as an endless loop.
- **Runs and tests start like a new player** and never touch real files.
- **The examples in the guide are parts of files that the tests build.**

**A walk like a person**

- **`tools/Shvlchck.Walk` tests what runs without a window cannot:** the window, the way from a key or a gamepad into the game, the real loop, and the picture that arrives. It plays every space of Common Ground and Starter. [Development](../DEVELOPMENT.md#walk-through-the-games-like-a-person) has the command.
- **The person pushes events of SDL into one window of ours,** and its gamepad is a virtual one. It never touches the mouse, the keyboard or the focus of the PC, and makes no sound.
- **`PretendPlayer`, `PretendGamepad` and `OpenedGame` are not public,** and no game refers to the walk, so an exported game has nothing of it.
- **A watched window is drawn onto a picture first,** because SDL gives the picture of a window only for writing.

**One version number** for everything, `ShvlchckEngineVersion` in `Directory.Build.props`.

## What is still weak

- The walk hears nothing, drags nothing, opens no bag, and was only tried with one graphics card.
- Player files cannot be listed or deleted, and a very large file cannot be read in parts.
- The mouse pointer cannot be hidden or held.
- Two gamepads for two players are missing.
- A player can write values into a changed file that are allowed but make no sense.
- Vibration was never felt with a real gamepad, and nothing was started on a real Mac.

## Read next

- [The main ideas](../../man/AI-Guide.md#the-main-ideas), [Input](../../man/AI-Guide.md#input), [Data files](../../man/AI-Guide.md#data-files) and [What is kept for the player](../../man/AI-Guide.md#what-is-kept-for-the-player) in the guide, and [Reading a run](../../man/Reading-a-Run.md)
- [The rules for the engine's code](../../../.github/agents/SHVLCHCK-Development.agent.md), [for data](../../../.github/agents/SHVLCHCK-GameData.agent.md) and [for AI first](../../../.github/agents/SHVLCHCK-AIFirst.agent.md), and [Development](../DEVELOPMENT.md)

**History:** steps 1, 4, 5, 7, 9, 38b, 78, 84b, 87b, 101, 112, in [the old design document](../Engine-Design.md#the-history-of-the-steps), and step 141.

***

❰ [Back to the engine design](../Engine-Design.md)
