// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Core.Input;
using Shvlchck.Platform;

namespace Shvlchck.Engine;

/// <summary>Turns the player's keyboard, mouse and gamepads into the game's actions.</summary>
internal sealed class LiveInput : IStepInput
{
    private readonly PlatformWindow window;
    private readonly GameWindow? gameWindow;
    private readonly ChosenFiles chosenFiles = ChosenFiles.OnDisk();
    private readonly int? artPixelsPerUnit;
    private readonly InputState state;
    private readonly InputControl[][] controlsByAction;
    private readonly float[] strengths;

    /// <param name="window">The window that has the focus of the player.</param>
    /// <param name="file">The game's actions, or null when the player controls nothing.</param>
    /// <param name="artPixelsPerUnit">How many pixels of the art make one unit of the world, or null for a game that is not pixel art.</param>
    /// <param name="gameWindow">What the game sees of the window, or null when it cannot ask before it closes.</param>
    public LiveInput(PlatformWindow window, InputFile? file, int? artPixelsPerUnit = null, GameWindow? gameWindow = null)
    {
        this.window = window;
        this.gameWindow = gameWindow;
        this.artPixelsPerUnit = artPixelsPerUnit;
        controlsByAction = file is null ? [] : [.. file.Actions.Values.Select(controls => controls.ToArray())];
        strengths = new float[controlsByAction.Length];
        state = new InputState(file is null ? [] : file.Actions.Keys);
    }

    public bool IsFinished => false;

    public InputState Next()
    {
        for (int action = 0; action < controlsByAction.Length; action++)
        {
            strengths[action] = GetStrongest(controlsByAction[action]);
        }

        bool wasFocusLost = window.Input.HasLostFocus;
        IReadOnlyList<string> droppedPaths = window.Input.DroppedFiles;
        ToolInput? toolInput = TakeToolInput();
        window.Input.EndStep();
        Vector2? pointer = window.GetPointerInPixels();
        ScreenSize screenSize = WindowScreenSize.Read(window, artPixelsPerUnit);
        state.Advance(strengths, pointer, screenSize, wasFocusLost, CreateDroppedFiles(droppedPaths), toolInput);
        return state;
    }

    /// <summary>Gives what was typed and answered. Nearly always there is nothing, and then this makes no garbage.</summary>
    private ToolInput? TakeToolInput()
    {
        IReadOnlyList<Keystroke> keystrokes = window.Input.Keystrokes;
        Vector2 wheelTurn = window.Input.WheelTurn;
        bool isCloseRequested = window.IsCloseRequested && (gameWindow?.AsksBeforeClosing ?? false);
        List<FileAnswer>? answers = null;

        while (window.FileWindows.TryTakeAnswer(out FileWindowAnswer answer))
        {
            answers ??= [];
            answers.Add(new FileAnswer(answer.Question, answer.Path, answer.Problem, chosenFiles));
        }

        if (isCloseRequested)
        {
            window.TakeBackCloseRequest();
        }

        if (keystrokes.Count == 0 && wheelTurn == Vector2.Zero && answers is null && !isCloseRequested)
        {
            return null;
        }

        return new ToolInput
        {
            Keystrokes = keystrokes,
            WheelTurn = wheelTurn,
            FileAnswers = answers is null ? [] : answers,
            IsCloseRequested = isCloseRequested,
        };
    }

    /// <summary>Nearly always there are none, and then this makes no garbage.</summary>
    private static DroppedFile[]? CreateDroppedFiles(IReadOnlyList<string> paths)
    {
        return paths.Count == 0 ? null : [.. paths.Select(path => new DroppedFile(path))];
    }

    private float GetStrongest(InputControl[] controls)
    {
        float strongest = 0f;

        foreach (InputControl control in controls)
        {
            strongest = Math.Max(strongest, window.Input.GetStrength(control));
        }

        return strongest;
    }
}
