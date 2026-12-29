// 261229_code
// 261228_documentation
namespace Shvlchck.Core.Input;

/// <summary>The contents of an input recording. It lists only what changed, so that people and AI models can read it.</summary>
internal sealed record RecordingFile
{
    public static DataFormat<RecordingFile> Format { get; } = new(
        "input-recording", version: 1, "What a player did in a game, step by step.", EngineJson.Default.RecordingFile);

    [DataValue("How many simulation steps made one second of game time.", Minimum = 1, Maximum = 1000)]
    public required int StepsPerSecond { get; init; }

    [DataValue("The seed that the game's random numbers started with. It is 0 when it is left out.", Minimum = 0)]
    public int? Seed { get; init; }

    [DataValue("How many simulation steps the recording has.", Minimum = 0)]
    public required int StepCount { get; init; }

    [DataValue("The names of all actions that the game had.")]
    public required IReadOnlyList<string> Actions { get; init; }

    [DataValue("What changed, in the order of the steps. Everything else stays as it was.")]
    public required IReadOnlyList<RecordedChange> Changes { get; init; }
}

/// <summary>What was different in one step from the step before.</summary>
internal sealed record RecordedChange
{
    [DataValue("The number of the step. The first one is 0.", Minimum = 0)]
    public required int Step { get; init; }

    [DataValue("The actions that changed, with their new strength from 0 to 1. All strengths are 0 before the first step.", Minimum = 0, Maximum = 1)]
    public IReadOnlyDictionary<string, float>? Strengths { get; init; }

    [DataValue("The new place of the mouse.")]
    public RecordedPointer? Pointer { get; init; }

    [DataValue("The new size of the picture.")]
    public WindowSize? Screen { get; init; }

    [DataValue("True when the window lost the focus just before this step. It counts for this step only.")]
    public bool? FocusLost { get; init; }

    [DataValue(
        "The paths of the files that were dragged onto the window just before this step. They count for this step only. A path can "
            + "begin at the folder of the recording. The recording does not hold what is in the files.")]
    public IReadOnlyList<string>? DroppedFiles { get; init; }

    [DataValue(
        "How much larger the system now shows everything on the screen, such as 1.5 for 150 percent. It is 1 before the first step.",
        Minimum = 0.1,
        Maximum = 100)]
    public float? DisplayScale { get; init; }

    [DataValue("What was typed just before this step, in order. It counts for this step only.")]
    public IReadOnlyList<RecordedKeystroke>? Keystrokes { get; init; }

    [DataValue("How far the mouse wheel was turned just before this step. It counts for this step only.")]
    public RecordedWheel? Wheel { get; init; }

    [DataValue("The answers from the system's windows for files that arrived just before this step. They count for this step only.")]
    public IReadOnlyList<RecordedFileAnswer>? FileAnswers { get; init; }

    [DataValue("True when the player wanted to close the window just before this step. It counts for this step only.")]
    public bool? CloseRequested { get; init; }

    [DataValue(
        "The key or button that was pressed just before this step, while the player was choosing one for an action. It counts for this "
            + "step only.")]
    public InputControl? PressedControl { get; init; }
}

/// <summary>One thing that was typed. Exactly one of the first four values is there.</summary>
internal sealed record RecordedKeystroke
{
    [DataValue("The typed text.")]
    public string? Text { get; init; }

    [DataValue("The pasted text.")]
    public string? Paste { get; init; }

    [DataValue("A key that moves or removes something.")]
    public EditingKey? Key { get; init; }

    [DataValue(
        "The letter or digit that was pressed together with Control.",
        Pattern = "^[a-z0-9]$",
        PatternMeaning = "one small letter from a to z, or one digit")]
    public string? Shortcut { get; init; }

    [DataValue("True when a Shift key was held.")]
    public bool? Shift { get; init; }

    [DataValue("True when a Control key was held together with a key that moves or removes something.")]
    public bool? Control { get; init; }

    [DataValue("True when the system repeated the key because it was held.")]
    public bool? Repeat { get; init; }
}

/// <summary>A turn of the mouse wheel, in notches.</summary>
internal sealed record RecordedWheel
{
    [DataValue("How many notches to the right.")]
    public required float X { get; init; }

    [DataValue("How many notches up, which is away from the player.")]
    public required float Y { get; init; }
}

/// <summary>What was chosen in one of the system's windows for files.</summary>
internal sealed record RecordedFileAnswer
{
    [DataValue("The name of the question that the program asked.")]
    public required string Question { get; init; }

    [DataValue(
        "The path of the file or folder that was chosen. It can begin at the folder of the recording. Leave it out when none was chosen.")]
    public string? Path { get; init; }

    [DataValue("Why the system could not ask. Leave it out when it could.")]
    public string? Problem { get; init; }
}

/// <summary>A place in the picture.</summary>
internal sealed record RecordedPointer
{
    [DataValue("The distance from the left side of the picture, in pixels.")]
    public required float X { get; init; }

    [DataValue("The distance from the top of the picture, in pixels.")]
    public required float Y { get; init; }
}
