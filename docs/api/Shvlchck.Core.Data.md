❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Core data</h1>

</div>

These [Core](Shvlchck.Core.md) types read game data, describe its format and store player files.

| Type | What it does |
| --- | --- |
| [GameData](#gamedata) | Reads validated game data from a folder or a pack. |
| [DataFormat](#dataformat) | Defines a versioned JSON file and its C# type. |
| [DataValueAttribute](#datavalueattribute) | Defines validation metadata for a data property. |
| [GameFile](#gamefile) | Defines the game identity, window and simulation rate. |
| [WindowSize](#windowsize) | Defines the configured size of the game window. |
| [PixelArtSettings](#pixelartsettings) | Defines the scale of pixel artwork. |
| [PlayerFiles](#playerfiles) | Stores validated saves and settings outside game data. |
| [SafePlayerFiles](#safeplayerfiles) | Reports player-file read and write failures without interrupting a game. |
| [PlayerFileProblem](#playerfileproblem) | Names the types of player-file problems. |
| [JsonPlaceFinder](#jsonplacefinder) | Finds a precise location for a JSON data error. |
| [FilePlace](#fileplace) | Gives a diagnostic line and column. |
| [DataColorConverter](#datacolorconverter) | Reads and writes colors in hex notation. |
| [DataAmountConverter](#dataamountconverter) | Reads and writes amount values in compact notation. |
| [DataEnumConverter](#dataenumconverter) | Reads enum names in the engine’s JSON naming style. |
| [PortableChange](#portablechange) | What came of making a game portable, or of ending that. |
| [PortableObstacle](#portableobstacle) | Why a game cannot become portable now. |

## GameData

[Source](../../src/Shvlchck.Core/GameData.cs) · [AI guide](../man/AI-Guide.md#data-files)

Get it from the active game’s startup data or open it yourself. Dispose instances you open after use. Packs stay open for that lifetime. A folder instance indexes its files at opening. Reopen it to notice newly added files.

| Member | Meaning |
| --- | --- |
| `IReadOnlyList<string> FileNames { get; }` | Available data paths, in ordinal order. |
| `string? Folder { get; }` | Full folder path for folder data, or null for a pack. |
| `static GameData Open(Assembly program)` | Opens an embedded pack or the folder specified by the assembly’s data metadata. Null assembly throws `ArgumentNullException`. Missing data or damaged packs can throw `ShvlchckException`. |
| `static GameData OpenFolder(string folder)` | Opens an existing data folder. |
| `static GameData OpenPack(string path)` | Opens a pack at the given path. |
| `GameFile ReadGameFile()` | Reads and validates `game.json`. |
| `InputFile? ReadInputFile()` | Reads and validates `input.json`, or returns null if absent. |
| `T Read<T>(string fileName, DataFormat<T> format)` | Reads JSON, validates it using the format and returns the deserialized class. |
| `byte[] ReadBytes(string fileName)` | Reads all bytes from the exact relative data path. |
| `void Dispose()` | Releases an open pack. Stop using the instance after disposing it. |

Null paths, read names or format arguments throw `ArgumentNullException`. Opening with a blank path throws `ArgumentException`. Missing files or folders, malformed data or invalid packs can throw `ShvlchckException`. File access errors from the underlying file system can also propagate.

*Not compiled.*

```csharp
GameFile settings = data.ReadGameFile();
InputFile? bindings = data.ReadInputFile();
```

In an exported game, files that a player changed can count instead of the game's own. A game reads them in the same way and never has to ask. See [Files that players change](../man/AI-Guide.md#files-that-players-change).

| Member | What it does |
| --- | --- |
| `IReadOnlyList<string> ChangeProblems { get; }` | Gets what is wrong with the files that a player changed, one text for each problem. The game uses its own files instead. The engine shows these texts to the player, so a game does not have to. They are for tests. |
| `T ReadChecked<T>(Func<T> read)` | Runs code that reads files and then finds mistakes in them, such as a level with a map. When a file that a player changed has a mistake, the game's own file is used instead, and the code runs again. `Read` and what the engine loads from a single file do this already. Use it around checks of your own, and around files that are read while somebody plays. Without it, the engine begins the whole game again without the changed file. The code must only read, because it can run several times. A mistake in the game's own files is thrown as always. `T` — What the code makes of the files. `read` — Reads and checks. It throws an error when something is wrong. **Returns** What `read` returned. `ArgumentNullException` if `read` is null. |
| `void UseChangedFiles(string folder)` | Lets the files in a folder count instead of the game's own, as the folder `mods` beside an exported game does. This is for tests. The engine does it by itself for players. The files have the same names as in the data folder, also with their folders. Call it before the game starts. The folder of a later call counts before that of an earlier one. `folder` — The path of the folder. Files that are added to it later are not noticed. `ShvlchckException` — Thrown when the folder does not exist. |

## DataFormat

[Source](../../src/Shvlchck.Core/DataFormat.cs) · [AI guide](../man/AI-Guide.md#data-files)

Construct `DataFormat<T>(string name, int version, string description, JsonTypeInfo<T> typeInfo)` with a short format name, positive file version, nonblank description and metadata for a class type. The metadata can come from a generated serializer context. Add `DataValueAttribute` to persisted properties. The format stores its version separately from the record. Null arguments throw `ArgumentNullException`. Blank names or descriptions throw `ArgumentException`. Version below 1 throws `ArgumentOutOfRangeException`.

`string SchemaFileName { get; }` is the format name plus `.schema.json`. `string CreateSchema()` generates the JSON schema text. Unsupported or undocumented properties can throw `NotSupportedException`. Validation shape construction also runs when the format is first used to read a file.

*Not compiled.*

```csharp
string schema = GameFile.Format.CreateSchema();
```

| Member | What it does |
| --- | --- |
| `int? OldestVersion { get; init; }` | Gets the oldest formatVersion that can still be read, or null when only the newest can. It is for files that players keep for years, such as saved games. Everything that is new since then must be a value that can be null, because it is null after reading an old file. `ArgumentOutOfRangeException` — Thrown when it is below 1 or above the version of the format. |
| `Func<T, int>? ChooseVersion { get; init; }` | Gets what says with which formatVersion some contents are written, or null for always the newest. Contents without anything new can keep the older one, so that an older program still reads them. |
| `string? AdviceForOlder { get; init; }` | Gets what the error message says about a file of an older version, such as "Since version 2, 'size' is called 'box'. Change the name, and then the version." It is in the schema too, for the check command. Without it, the message only says that the file is older. |

## DataValueAttribute

[Source](../../src/Shvlchck.Core/DataValueAttribute.cs) · [AI guide](../man/AI-Guide.md#data-files)

Apply `DataValueAttribute(string description)` to a property used by `DataFormat<T>`. An attribute attaches metadata to a declaration. The constructor stores the text in `string Description { get; }`.

| Property | Meaning |
| --- | --- |
| `double Minimum { get; set; }`, `double Maximum { get; set; }` | Inclusive numeric limits. Default `double.NaN` means no limit on that side. |
| `string? Pattern { get; set; }` | Regular expression for allowed text. Defaults to null. |
| `string? PatternMeaning { get; set; }` | Short human-readable description of the pattern. Defaults to null. |
| `string? FileExtension { get; set; }` | Expected ending of a referenced game data file, such as `.png`. Defaults to null. |
| `bool CanUseCurve { get; set; }` | Allows a named curve in an amount. Defaults to false. |
| `bool IsSpoken { get; set; }` | Marks text that a scene or other data can speak. Defaults to false. |
| `bool IsVoiceName { get; set; }` | Marks a voice name. Defaults to false. |

| Member | Behavior |
| --- | --- |
| `string? OtherFileExtension { get; set; }` | Gets or sets another kind of file that the text can name instead, such as ".json" for a sound that is made while it plays. It needs `FileExtension` too. |

*Not compiled.*

```csharp
[DataValue("The starting score.", Minimum = 0)]
public int StartingScore { get; init; }
```

## GameFile

[Source](../../src/Shvlchck.Core/GameFile.cs) · [AI guide](../man/AI-Guide.md#data-files)

Read it with `GameData.ReadGameFile` or `static DataFormat<GameFile> Format { get; }`. `const string FileName = "game.json"` is its file name. See the [game schema](../../schemas/game.schema.json). Required properties have no defaults. Optional ones default to null.

| Init-only property | Meaning |
| --- | --- |
| `required string Id` | The short name that tells this game apart from the publisher's other games. |
| `required string Title` | The name that players see. |
| `required string Publisher` | The name of the person or company that makes the game. |
| `required string Version` | The game's own version, such as 0.1.0. |
| `string? Icon` | The name of the picture that players see on the exported game, or null when it has none. |
| `required WindowSize Window` | The size of the window when the game starts. |
| `bool? WindowGrowsWithDisplay` | Whether the window opens larger when the system shows everything larger, or null when the file does not say so. |
| `required int StepsPerSecond` | How many simulation steps make one second of game time. Range 1 to 1000. |
| `bool? SmoothEdges` | Whether the edges of 3D shapes are smooth, or null when the file does not say so. They are not smooth then. |
| `PixelArtSettings? PixelArt` | How the game is drawn as pixel art, or null when the file does not say so. It is drawn as usual then. |

| Member | Behavior |
| --- | --- |
| `bool? CanBePortable { get; init; }` | Gets whether players can keep their saves beside the game, or null when the file does not say so. They cannot then. |
| `bool? BringsManual { get; init; }` | Include `docs/manual.html` in the download. Null means yes if the manual exists. This is independent of `ShowsManual`. |
| `bool? ShowsManual { get; init; }` | Gets whether the program shows its manual on a page of its own, or null when the file does not say so. It has no such page then. |

| Member | What it does |
| --- | --- |
| `EngineIntroLength? EngineIntro { get; init; }` | Gets which video of the engine the exported game shows when it starts, or null for none. Without it, the game starts at once. |

## WindowSize

[Source](../../src/Shvlchck.Core/WindowSize.cs) · [AI guide](../man/AI-Guide.md#data-files)

Read it from `GameFile.Window` or initialize both required properties. Dimensions are in pixels.

| Init-only property | Meaning |
| --- | --- |
| `required int Width` | The width in pixels. Range 1 to 16384. |
| `required int Height` | The height in pixels. Range 1 to 16384. |

## PixelArtSettings

[Source](../../src/Shvlchck.Core/PixelArtSettings.cs) · [AI guide](../man/AI-Guide.md#data-files)

Read it from `GameFile.PixelArt` or initialize the required pixels-per-unit property.

| Init-only property | Meaning |
| --- | --- |
| `required int PixelsPerUnit` | How many pixels of the game's pictures make one unit of the world. Range 1 to 1024. |

## PlayerFiles

[Source](../../src/Shvlchck.Core/PlayerFiles.cs) · [AI guide](../man/AI-Guide.md#data-files)

Get it at game startup, or create an isolated store with `static PlayerFiles InMemory()`. Use `static PlayerFiles InFolder(string folder)` to select a folder. All named files are relative to the store. In a portable export, settings go under `data/config` and other files under `data/save` beside the program. The settings files are `settings.json`, `controls.json`, `preferences.json`, their unreadable backups and files under `settings/`. Keep using the same relative names. See [portable games](../man/Exporting.md#a-game-that-can-be-taken-along). The root folder is created as needed on write.

| Member | Meaning |
| --- | --- |
| `string Folder { get; }` | The backing folder, or an empty string for in-memory files. |
| `T? Read<T>(string fileName, DataFormat<T> format)` | Reads and validates a file, or returns null if it is missing. Requires `T : class`. |
| `void Write<T>(string fileName, T contents, DataFormat<T> format)` | Validates and writes a record. A valid disk file is replaced after the new bytes are ready. An invalid old file is saved beside it with `.unreadable` and a number if needed. Requires `T : class`. |

Null names, format or contents throw `ArgumentNullException`. A blank folder path throws `ArgumentException`, with `ArgumentNullException` for null. File names that violate data naming rules, invalid records and wrapped file-access failures throw `ShvlchckException`.

| Member | Behavior |
| --- | --- |
| `bool IsPortable { get; }` | Gets whether the files are in a folder beside the game, so that they move along with it. |
| `static PlayerFiles InFolders(string ownFolder, string programFolder)` | Uses two folders of your choice, as an exported game does that can be portable. This is for tests. Uses a writable `data` folder beside the program if it belongs to this game or is unclaimed. An empty one starts fresh. If preparation fails or the folder belongs to another game, the store stays in `ownFolder`. Null paths throw `ArgumentNullException` and empty or blank paths throw `ArgumentException`. `ownFolder` — The path that stands for the player's own folder. It does not have to exist yet. `programFolder` — The path of the folder that stands for the one with the game. It must exist. Returns the files. |
| `PortableObstacle FindPortableObstacle()` | Finds out why the game cannot become portable now. This looks at the disk, so do not call it in every step. Returns what is in the way, or `PortableObstacle.None` when `MakePortable` can work or did. |
| `PortableChange MakePortable()` | Copies all files into a folder named `data` beside the game, and uses that folder from now on. The files in the player's own folder stay where they are. A copy that stops halfway counts for nothing, also when the computer is turned off. Returns `PortableChange.Done` or `PortableChange.Failed`. It fails when `FindPortableObstacle` finds something. |
| `PortableChange StopBeingPortable(bool canReplaceFiles)` | Copies all files back into the player's own folder, and uses that folder from now on. The folder beside the game is packed into an archive beside the game, such as `data-2026-12-30.zip`, and deleted once the archive is complete. When anything goes wrong before that, the folder stays and the game is still portable. Files of the game that the player changed no longer count, but what the game has read already stays until it starts again. `canReplaceFiles` — Whether the player said that other files in their own folder may be replaced. Try without that first. **Returns** What came of it. |

*Not compiled.*

```csharp
PlayerFiles files = PlayerFiles.InMemory();
GameFile? stored = files.Read("example.json", GameFile.Format);
```

Portable games can also keep player changes to game data under `data/game`.

| Member | What it does |
| --- | --- |
| `string? ArchivePath { get; }` | Gets the whole path of the archive that `StopBeingPortable` made of the folder beside the game, or null when it made none since the game started. |

## SafePlayerFiles

[Source](../../src/Shvlchck.Core/SafePlayerFiles.cs) · [AI guide](../man/AI-Guide.md#data-files)

Construct `SafePlayerFiles(PlayerFiles files, TextWriter? warnings = null)`. Null files throw `ArgumentNullException`. Warnings default to standard error. `PlayerFileProblem Problem { get; }` reports the latest failure seen by this wrapper, initially `None`. A successful operation does not reset it.

`T? Read<T>(string fileName, DataFormat<T> format)` returns a checked record or null for a missing file or a caught engine read failure. `bool Write<T>(string fileName, T contents, DataFormat<T> format)` returns true on success or false for a caught engine write failure. Both require `T : class`. They report `ShvlchckException` to the warning writer. Other exceptions, including null argument errors, propagate.

*Not compiled.*

```csharp
SafePlayerFiles safe = new(files);
GameFile? stored = safe.Read("example.json", GameFile.Format);
```

## PlayerFileProblem

[Source](../../src/Shvlchck.Core/SafePlayerFiles.cs) · [AI guide](../man/AI-Guide.md#data-files)

Read it from `SafePlayerFiles.Problem`.

| Value | Meaning |
| --- | --- |
| `None = 0` | Nothing went wrong. |
| `Unreadable = 1` |  A file is damaged or from another version. The game goes on as if there was none. The file is kept under another name when a new one is written.  |
| `NotSaved = 2` | A file could not be written, such as when the disk is full. What it should keep is gone after a restart. |

## JsonPlaceFinder

[Source](../../src/Shvlchck.Core/JsonPlaceFinder.cs) · [AI guide](../man/AI-Guide.md#data-files)

Use it on the original UTF-8 bytes after game data has checked the file. Values returned are one-based file positions. JSON object paths separate names with dots and use brackets for zero-based array indices.

| Method | Meaning |
| --- | --- |
| `static FilePlace FindValue(ReadOnlySpan<byte> file, string path)` | Returns the first character of a value. |
| `static FilePlace FindName(ReadOnlySpan<byte> file, string groupPath, string name)` | Returns the first character of a property name in the given group, after the opening quote. |
| `static FilePlace FindCharacter(ReadOnlySpan<byte> file, string listPath, int item, int character)` | Locates a character in a string within a list. Item and character count from zero. The character after the last is the closing quote. |

Missing named path components and missing indexed values can throw `ArgumentException`. Invalid JSON or a value of the wrong shape can fail in the JSON reader. Supply paths and indexes that exist.

*Not compiled.*

```csharp
FilePlace place = JsonPlaceFinder.FindValue(data.ReadBytes("game.json"), "window.width");
```

## FilePlace

[Source](../../src/Shvlchck.Core/FilePlace.cs) · [AI guide](../man/AI-Guide.md#data-files)

Get it from `JsonPlaceFinder` or construct `FilePlace(int Line, int Column)`. Both init-only values use one-based coordinates. They deconstruct in order. `override string ToString()` formats the place as `line 27, column 9` for those values. The default record has both numbers zero.

## DataColorConverter

[Source](../../src/Shvlchck.Core/DataColorConverter.cs) · [AI guide](../man/AI-Guide.md#data-files)

`Color` uses this converter automatically in JSON. The converter also has a public parameterless constructor.

`override Color Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)` reads the value at the current token. Accepts a JSON string with `#` and six RGB or eight RGBA hexadecimal digits. Six digits use alpha 1. Returns color channels divided by 255. An invalid value shape throws `JsonException`. Pass the value type for `typeToConvert`. The method ignores serializer options.

`override void Write(Utf8JsonWriter writer, Color value, JsonSerializerOptions options)` writes the given value. Rounds channels to bytes after clamping to 0 through 1. Writes lowercase hex and omits alpha when the rounded byte is 255. A null writer throws `ArgumentNullException`. The method ignores serializer options.

## DataAmountConverter

[Source](../../src/Shvlchck.Core/DataAmountConverter.cs) · [AI guide](../man/AI-Guide.md#data-files)

`Amount` uses this converter automatically in JSON. The converter also has a public parameterless constructor.

`override Amount Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)` reads the value at the current token. Accepts a number, a curve name, a numeric range, or an array with an optional curve name followed by one or two numbers. A curve name alone uses both endpoints 1. An invalid value shape throws `JsonException`. Pass the value type for `typeToConvert`. The method ignores serializer options.

`override void Write(Utf8JsonWriter writer, Amount value, JsonSerializerOptions options)` writes the given value. Writes a number for a fixed amount, a name for a unit curve, or a list containing only the needed values. Nonfinite numbers can throw `ArgumentException` from the writer. A null writer throws `ArgumentNullException`. The method ignores serializer options.

## DataEnumConverter

[Source](../../src/Shvlchck.Core/DataEnumConverter.cs) · [AI guide](../man/AI-Guide.md#data-files)

Use `DataEnumConverter<TEnum>()` as a converter for `TEnum : struct, Enum`. It configures the standard JSON string enum converter to write camel-case names and reject numeric enum values. The read and write operations are inherited. Supply names of declared enum members to data files.

## PortableChange

[Source](../../src/Shvlchck.Core/PortableChange.cs) · [AI guide](../man/AI-Guide.md#a-page-for-settings)

What came of making a game portable, or of ending that.

| Value | Behavior |
| --- | --- |
| `Done` | The game is now as it was asked to be: portable, or not. When that changed, all files were copied and read back first, and the game uses the copies from now on. When it was so already, nothing was copied. |
| `NeedsAnswer` | The player's own folder has other files with the same names. Nothing changed. Ask the player whether they may be replaced. |
| `Failed` | It did not work. The old files are as they were, and the game goes on with them. |

## PortableObstacle

[Source](../../src/Shvlchck.Core/PortableObstacle.cs) · [AI guide](../man/AI-Guide.md#a-page-for-settings)

Why a game cannot become portable now. `PlayerFiles.FindPortableObstacle` finds it. The page for settings has a text for each of them, so a game that uses that page needs none of its own.

| Value | Behavior |
| --- | --- |
| `None` | Nothing is in the way. |
| `NotAllowed` | The game's `game.json` does not say that it can be portable. |
| `NotExported` | This is not the exported game that players have, or its files are only in memory. |
| `HiddenPlace` | macOS runs a freshly downloaded game from a hidden place where nothing can be written. The player has to move the game to another folder with Finder, and start it again. |
| `TemporaryPlace` | The game was started from inside its download, so the system unpacked it into a folder that is deleted later. The player has to unpack the download first. |
| `CannotWrite` | Nothing can be written beside the game, such as on a disk that can only be read. |
| `OtherGame` | Another game keeps its saves beside this one. The player has to give each game a folder of its own. |
| `HasFilesAlready` | There are saves beside the game already. The game uses them when it is started again. |

***

❰ [Back to the API reference](README.md)
