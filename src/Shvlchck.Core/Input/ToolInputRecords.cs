// 261229_code
// 261228_documentation
using System.Numerics;

namespace Shvlchck.Core.Input;

/// <summary>Turns what was typed and answered into the form that a recording has, and back.</summary>
internal static class ToolInputRecords
{
    public static RecordedKeystroke Record(Keystroke keystroke)
    {
        return new RecordedKeystroke
        {
            Text = keystroke.Kind == KeystrokeKind.Text ? keystroke.Text : null,
            Paste = keystroke.Kind == KeystrokeKind.Paste ? keystroke.Text : null,
            Key = keystroke.Kind == KeystrokeKind.Key ? keystroke.Key : null,
            Shortcut = keystroke.Kind == KeystrokeKind.Shortcut ? keystroke.Letter.ToString() : null,
            Shift = TrueOrNothing(keystroke.HasShift),
            Control = TrueOrNothing(keystroke.HasControl && keystroke.Kind == KeystrokeKind.Key),
            Repeat = TrueOrNothing(keystroke.IsRepeat),
        };
    }

    public static RecordedFileAnswer Record(FileAnswer answer)
    {
        return new RecordedFileAnswer { Question = answer.Question, Path = answer.Path, Problem = answer.Problem };
    }

    /// <summary>Says whether it is clear what was typed.</summary>
    public static bool IsComplete(RecordedKeystroke keystroke)
    {
        int count = CountIfThere(keystroke.Text)
            + CountIfThere(keystroke.Paste)
            + CountIfThere(keystroke.Key)
            + CountIfThere(keystroke.Shortcut);
        return count == 1 && keystroke.Text != "" && keystroke.Paste != "";
    }

    /// <summary>Gives what was typed and answered just before a step, or null for nothing.</summary>
    /// <param name="change">What the recording has for the step.</param>
    /// <param name="files">Reads and writes the files that were chosen.</param>
    public static ToolInput? Play(RecordedChange change, ChosenFiles files)
    {
        if (change is { Keystrokes: null, Wheel: null, FileAnswers: null, CloseRequested: null, PressedControl: null })
        {
            return null;
        }

        return new ToolInput
        {
            Keystrokes = change.Keystrokes is null ? [] : [.. change.Keystrokes.Select(Play)],
            WheelTurn = change.Wheel is RecordedWheel wheel ? new Vector2(wheel.X, wheel.Y) : Vector2.Zero,
            FileAnswers = change.FileAnswers is null
                ? []
                : [.. change.FileAnswers.Select(answer => new FileAnswer(answer.Question, answer.Path, answer.Problem, files))],
            IsCloseRequested = change.CloseRequested ?? false,
            PressedControl = change.PressedControl,
        };
    }

    private static Keystroke Play(RecordedKeystroke keystroke)
    {
        bool hasShift = keystroke.Shift ?? false;
        bool isRepeat = keystroke.Repeat ?? false;

        return keystroke switch
        {
            { Text: string text } => Keystroke.ForText(text),
            { Paste: string text } => Keystroke.ForPaste(text),
            { Key: EditingKey key } => Keystroke.ForKey(key, hasShift, keystroke.Control ?? false, isRepeat),
            { Shortcut: string letter } => Keystroke.ForShortcut(letter[0], hasShift, isRepeat),
            _ => throw new ArgumentException("The keystroke is empty.", nameof(keystroke)),
        };
    }

    private static bool? TrueOrNothing(bool value)
    {
        return value ? true : null;
    }

    private static int CountIfThere(object? value)
    {
        return value is null ? 0 : 1;
    }
}
