❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Core</h1>

</div>

This library provides shared game types, input, data loading and player-file access. It has no other SHVLCHCK library dependencies. See [data and files](Shvlchck.Core.Data.md) and [input](Shvlchck.Core.Input.md) for the rest of its public types.

| Type | What it does |
| --- | --- |
| [StepTime](#steptime) | Reports the current fixed simulation step. |
| [ScreenSize](#screensize) | Describes the current drawing size and display scale. |
| [GameState](#gamestate) | Collects named game state for tests and reports. |
| [RandomNumbers](#randomnumbers) | Supplies repeatable random choices for game rules. |
| [Color](#color) | Represents red, green, blue and alpha channels. |
| [ShvlchckException](#shvlchckexception) | Reports an engine error with a stable code. |
| [Amount](#amount) | Holds a fixed number, range and optional named curve. |
| [EngineInfo](#engineinfo) | Says which version of the engine this is. |

## StepTime

[Source](../../src/Shvlchck.Core/StepTime.cs) · [AI guide](../man/AI-Guide.md#the-main-ideas)

Get it in the game’s update callback or construct `StepTime(long StepNumber, int StepsPerSecond)`. Those init-only properties are the zero-based step index and steps per second. Use a nonnegative index and a positive rate. The constructor stores the values and `Deconstruct` outputs them in order. `float StepSeconds { get; }` gives the step duration. `double TotalSeconds { get; }` gives game time before the current step. A zero rate produces nonfinite results.

```csharp
float way = unitsPerSecond * time.StepSeconds;
```

## ScreenSize

[Source](../../src/Shvlchck.Core/ScreenSize.cs) · [AI guide](../man/AI-Guide.md#the-main-ideas)

Get it from input or the current frame, or construct `ScreenSize(int Width, int Height)` with sizes in pixels. The constructor stores the init-only dimensions and `Deconstruct` returns them in order. Supply positive dimensions when using a camera.

| Member | Meaning |
| --- | --- |
| `float AspectRatio { get; }` | Width divided by height. Height zero gives a nonfinite result. |
| `int? ArtPixelsPerUnit { get; init; }` | Artwork pixels per world unit, or null for non-pixel-art drawing. The engine fills this from game settings. |
| `float DisplayScale { get; init; }` | Operating system display scale. Defaults to 1 on construction. A zero-initialized `default(ScreenSize)` has scale 0. |

## GameState

[Source](../../src/Shvlchck.Core/GameState.cs) · [AI guide](../man/AI-Guide.md#the-main-ideas)

Use the supplied state when reporting the game, or construct an empty `GameState()`. JSON fields keep their insertion order.

| Member | Meaning |
| --- | --- |
| `void Add(string name, string? value)` | Stores a text value or null. |
| `void Add(string name, bool value)` | Stores true or false. |
| `void Add(string name, long value)` | Stores an integer. |
| `void Add(string name, float value)`, `void Add(string name, double value)` | Stores a number. Nonfinite values are written as text, such as `"NaN"`. |
| `void Add(string name, Vector2 value)`, `void Add(string name, Vector3 value)` | Stores an object with `x` and `y`, and with `z` for a `Vector3`. Nonfinite components are written as text. |
| `void Add<TEnum>(string name, TEnum value)` | Stores the name of the enum value. Requires `TEnum : struct, Enum`. |
| `GameState AddGroup(string name)` | Adds a child group and returns it for filling in. |
| `void AddList<T>(string name, IEnumerable<T> items, Action<GameState, T> addItem)` | Stores one group per item in enumeration order. The callback fills each group. |
| `string ToJson()` | Serializes the collected data as readable JSON. |

Blank or duplicate names in a group throw `ArgumentException`. Null names, list items collection or callback throw `ArgumentNullException` when required. List enumeration and callback exceptions can propagate.

```csharp
GameState state = new();
state.AddGroup("player").Add("score", 10L);
string report = state.ToJson();
```

## RandomNumbers

[Source](../../src/Shvlchck.Core/RandomNumbers.cs) · [AI guide](../man/AI-Guide.md#the-main-ideas)

Get the game’s random generator at startup, or construct `RandomNumbers(int seed)`. The same seed and sequence of calls give the same results. Keep a separate stream for drawing so differences in frame rate do not change rule outcomes.

| Member | Meaning |
| --- | --- |
| `int Seed { get; }` | Initial seed. |
| `int NextInteger(int lowest, int highest)` | Random integer between both endpoints inclusive. Reversed bounds throw `ArgumentOutOfRangeException`. |
| `float NextFloat()` | Random number from 0 inclusive to 1 exclusive. |
| `float NextFloat(float lowest, float highest)` | Scaled random number within the supplied bounds. Floating-point rounding can produce the upper bound. Nonfinite range width or reversed bounds throw `ArgumentOutOfRangeException`. |
| `bool NextBool(float chance = 0.5f)` | True with the given probability from 0 to 1. Invalid values including `NaN` throw `ArgumentOutOfRangeException`. Endpoint probabilities still advance the stream. |
| `T Pick<T>(IReadOnlyList<T> items)` | Picks one item. Null list throws `ArgumentNullException`, empty list `ArgumentException`. |
| `void Shuffle<T>(IList<T> items)` | Shuffles in place. Null throws `ArgumentNullException`. Provide writable elements. A read-only implementation can throw `NotSupportedException`. |

[Random choices in game rules](../man/AI-Guide.md#random-numbers)

```csharp
RandomNumbers random = new(seed: 3);
int roll = random.NextInteger(1, 6);
```

## Color

[Source](../../src/Shvlchck.Core/Color.cs) · [AI guide](../man/AI-Guide.md#the-main-ideas)

Construct `Color(float Red, float Green, float Blue, float Alpha = 1f)`. The components are init-only properties and can be deconstructed in that order. For ordinary colors use 0 to 1 per channel, with alpha 0 transparent and 1 opaque. The constructor stores supplied values. The zero-initialized value has alpha 0.

`static Color Black { get; }` and `static Color White { get; }` are opaque. `static Color Blend(Color from, Color to, float amount)` linearly interpolates each component. Use amount 0 for the first color and 1 for the second. The method does not clamp the amount.

```csharp
Color gray = Color.Blend(Color.Black, Color.White, 0.5f);
```

## ShvlchckException

[Source](../../src/Shvlchck.Core/ShvlchckException.cs) · [AI guide](../man/AI-Guide.md#the-main-ideas)

Catch it for failures reported by the engine, or construct `ShvlchckException(string code, string problem, Exception? innerException = null)`. Pass a code and text explaining the problem. The optional inner exception is available through `InnerException`. `string Code { get; }` gives the code, and inherited `Message` includes it with the problem text.

[Engine error codes](../TROUBLESHOOTING.md)

## Amount

[Source](../../src/Shvlchck.Core/Amount.cs) · [AI guide](../man/AI-Guide.md#the-main-ideas)

Construct `Amount(float From, float To, string? Curve = null)` with endpoints and a curve name, or `Amount(float number)` for a single value. The three init-only properties deconstruct in constructor order. `bool IsRange { get; }` is true when the endpoints differ. `float Choose(RandomNumbers random)` takes one random number even for a fixed amount, interpolates between the endpoints and ignores the curve. Null random throws `ArgumentNullException`. The caller interprets the curve name.

```csharp
Amount size = new(2f, 3f);
float chosen = size.Choose(random);
```

## EngineInfo

[Source](../../src/Shvlchck.Core/EngineInfo.cs)

Says which version of SHVLCHCK the game is made with, such as for its credits or an error message.

| Member | Meaning |
| --- | --- |
| `static string Version { get; }` | The version in four numbers, such as `26.12.8.8`. It is not the game's own version. |

```csharp
string madeWith = $"Made with SHVLCHCK {EngineInfo.Version}";
```

***

❰ [Back to the API reference](README.md)
