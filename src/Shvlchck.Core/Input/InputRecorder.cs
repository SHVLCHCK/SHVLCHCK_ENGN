// 261229_code
// 261228_documentation
using System.Numerics;

namespace Shvlchck.Core.Input;

/// <summary>Writes down what changes from step to step.</summary>
internal sealed class InputRecorder
{
    private readonly int stepsPerSecond;
    private readonly int seed;
    private readonly string[] actionNames;
    private readonly float[] lastStrengths;
    private readonly List<RecordedChange> changes = [];
    private Vector2? lastPointer;
    private ScreenSize? lastScreen;
    private float lastDisplayScale = 1f;
    private int stepCount;

    public InputRecorder(IEnumerable<string> actionNames, int stepsPerSecond, int seed)
    {
        this.actionNames = [.. actionNames];
        this.stepsPerSecond = stepsPerSecond;
        this.seed = seed;
        lastStrengths = new float[this.actionNames.Length];
    }

    /// <summary>Adds the next step.</summary>
    public void Add(InputState input)
    {
        RecordedChange change = new()
        {
            Step = stepCount,
            Strengths = TakeChangedStrengths(input.Strengths),
            Pointer = TakeChangedPointer(input.MousePosition),
            Screen = TakeChangedScreen(input.ScreenSize),
            FocusLost = input.WasFocusLost ? true : null,
            DroppedFiles = input.DroppedFiles.Count > 0 ? [.. input.DroppedFiles.Select(file => file.Path)] : null,
            DisplayScale = TakeChangedDisplayScale(input.ScreenSize.DisplayScale),
            Keystrokes = input.Keystrokes.Count > 0 ? [.. input.Keystrokes.Select(ToolInputRecords.Record)] : null,
            Wheel = input.WheelTurn == Vector2.Zero ? null : new RecordedWheel { X = input.WheelTurn.X, Y = input.WheelTurn.Y },
            FileAnswers = input.FileAnswers.Count > 0 ? [.. input.FileAnswers.Select(ToolInputRecords.Record)] : null,
            CloseRequested = input.WasCloseRequested ? true : null,
            PressedControl = input.PressedControl,
        };

        if (change != new RecordedChange { Step = stepCount })
        {
            changes.Add(change);
        }

        stepCount++;
    }

    public InputRecording Finish()
    {
        return new InputRecording(new RecordingFile
        {
            StepsPerSecond = stepsPerSecond,
            Seed = seed,
            StepCount = stepCount,
            Actions = actionNames,
            Changes = [.. changes],
        });
    }

    private Dictionary<string, float>? TakeChangedStrengths(ReadOnlySpan<float> strengths)
    {
        Dictionary<string, float>? changed = null;

        for (int index = 0; index < strengths.Length; index++)
        {
            if (strengths[index] != lastStrengths[index])
            {
                changed ??= [];
                changed.Add(actionNames[index], strengths[index]);
                lastStrengths[index] = strengths[index];
            }
        }

        return changed;
    }

    private RecordedPointer? TakeChangedPointer(Vector2? pointer)
    {
        // The pointer never goes back to null, because the last place counts when the mouse leaves the window.
        if (pointer is not Vector2 position || pointer == lastPointer)
        {
            return null;
        }

        lastPointer = pointer;
        return new RecordedPointer { X = position.X, Y = position.Y };
    }

    private WindowSize? TakeChangedScreen(ScreenSize screen)
    {
        if (lastScreen is ScreenSize last && (screen.Width, screen.Height) == (last.Width, last.Height))
        {
            return null;
        }

        lastScreen = screen;
        return new WindowSize { Width = screen.Width, Height = screen.Height };
    }

    private float? TakeChangedDisplayScale(float displayScale)
    {
        if (displayScale == lastDisplayScale)
        {
            return null;
        }

        lastDisplayScale = displayScale;
        return displayScale;
    }
}
