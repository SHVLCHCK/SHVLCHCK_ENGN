// 261229_code
// 261229_documentation
using System.Globalization;
using Shvlchck.Core.Data;

namespace Shvlchck.Core.Input;

/// <summary>Reads written input, such as "hold move-left for 30 steps", and turns it into a recording.</summary>
/// <remarks>Each line is one instruction. docs/man/AI-Guide.md describes all of them.</remarks>
internal sealed class InputScript
{
    private const string Instructions = """
        Write one of these on each line:
          wait 30 steps
          press launch
          hold move-left for 30 steps
          hold move-left and launch for 30 steps
          hold move-left at 0.5 for 30 steps
          move mouse to 640 360
          lose focus
          drop file songs/castle.txt
        In a program that lets the player type:
          type "Käse #1"
          paste "two\nlines"
          press key enter
          press key left with shift and control
          press key z with control
          turn wheel down 2
          answer open-song with songs/castle.txt
          cancel open-song
          ask to close
        On a page where the player chooses keys and buttons:
          press control keyJ
        """;

    private readonly string name;
    private readonly string folder;
    private readonly IReadOnlyList<string> actionNames;
    private readonly List<DataProblem> problems = [];
    private readonly List<RecordedChange> changes = [];
    private Dictionary<string, float> heldStrengths = [];

    /// <summary>A mouse move takes no time. It counts from the next step on.</summary>
    private RecordedPointer? waitingPointer;

    /// <summary>Losing the focus takes no time either. It counts in the next step.</summary>
    private bool isFocusLossWaiting;

    /// <summary>The files that are dragged onto the window in the next step.</summary>
    private List<string> waitingFiles = [];

    /// <summary>What was chosen in the system's windows, for the next step.</summary>
    private List<RecordedFileAnswer> waitingAnswers = [];

    /// <summary>The player wants to close the window. It counts in the next step.</summary>
    private bool isClosingWaiting;

    private int stepCount;

    private InputScript(string name, string folder, IReadOnlyList<string> actionNames)
    {
        this.name = name;
        this.folder = folder;
        this.actionNames = actionNames;
    }

    /// <summary>Reads a script.</summary>
    /// <param name="text">The instructions.</param>
    /// <param name="name">The name of the script for error messages.</param>
    /// <param name="actionNames">The actions of the game.</param>
    /// <param name="stepsPerSecond">The speed of the game.</param>
    /// <param name="seed">The seed of the game.</param>
    /// <param name="folder">Where the paths of dropped files can begin, or null for the current folder of the program.</param>
    /// <exception cref="ShvlchckException">
    /// Thrown when the script has mistakes. The message lists all of them.
    /// </exception>
    public static InputRecording Read(
        string text, string name, IReadOnlyList<string> actionNames, int stepsPerSecond, int seed, string? folder = null)
    {
        InputScript script = new(name, folder ?? Environment.CurrentDirectory, actionNames);
        script.ReadLines(text);

        if (script.problems.Count > 0)
        {
            string list = string.Join(Environment.NewLine, script.problems);
            throw new ShvlchckException(InputErrorCodes.MistakeInScript, $"{list}{Environment.NewLine}{Instructions}");
        }

        return new InputRecording(new RecordingFile
        {
            StepsPerSecond = stepsPerSecond,
            Seed = seed,
            StepCount = script.stepCount,
            Actions = [.. script.changes.SelectMany(change => change.Strengths?.Keys ?? []).Distinct()],
            Changes = script.changes,
        });
    }

    private void ReadLines(string text)
    {
        int lineNumber = 0;

        foreach (string line in text.ReplaceLineEndings("\n").Split('\n'))
        {
            lineNumber++;

            if (FollowLine(line) is string mistake)
            {
                problems.Add(new DataProblem(name, lineNumber, mistake));
            }
        }

        if (problems.Count == 0 && DescribeWhatWaits() is string waiting)
        {
            problems.Add(new DataProblem(name, lineNumber, $"{waiting} after the last step, so the game never sees it. Add 'wait 1 step'."));
        }
    }

    /// <summary>Says what takes no time and has no step to happen in, or null.</summary>
    private string? DescribeWhatWaits()
    {
        if (waitingPointer is not null)
        {
            return "The mouse moves";
        }

        if (isFocusLossWaiting)
        {
            return "The focus is lost";
        }

        if (waitingAnswers.Count > 0)
        {
            return "A question is answered";
        }

        if (isClosingWaiting)
        {
            return "The window is asked to close";
        }

        return waitingFiles.Count > 0 ? "A file is dropped" : null;
    }

    /// <summary>Follows one line, which can be empty. Returns null, or what is wrong with it.</summary>
    private string? FollowLine(string line)
    {
        // Text in quotes can have a #, which starts a comment everywhere else.
        if (WrittenKeystrokes.FindText(line) is WrittenText text)
        {
            return text.Mistake ?? AddSteps([], 1, new RecordedChange { Step = stepCount, Keystrokes = [text.Keystroke!] });
        }

        string instruction = line.Split('#')[0];
        string[] words = instruction.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return words.Length == 0 ? null : FollowLine(words, instruction);
    }

    /// <summary>Follows one instruction. Returns null, or what is wrong with it.</summary>
    /// <param name="words">The words of the instruction.</param>
    /// <param name="instruction">The same as one text, because a path can have several spaces in a row.</param>
    private string? FollowLine(string[] words, string instruction)
    {
        return words switch
        {
            ["wait", string count, "step" or "steps"] => Hold([], count),
            ["press", "key", not "and", ..] => PressKey(words[2..]),
            ["press", "control", not "and", ..] => PressControl(words[2..]),
            ["press", .. string[] actions] => Press(actions),
            ["hold", .. string[] actions, "for", string count, "step" or "steps"] => Hold(actions, count),
            ["move", "mouse", "to", string x, string y] => MoveMouse(x, y),
            ["lose", "focus"] => LoseFocus(),
            ["drop", "file", _, ..] => DropFile(FindRest(instruction, after: "file")),
            ["turn", "wheel", "up", string notches] => TurnWheel(notches, direction: 1f),
            ["turn", "wheel", "down", string notches] => TurnWheel(notches, direction: -1f),
            ["answer", string question, "with", _, ..] => AnswerWith(question, FindRest(instruction, after: "with")),
            ["cancel", string question] => Answer(new RecordedFileAnswer { Question = question }),
            ["ask", "to", "close"] => AskToClose(),
            _ => $"'{string.Join(' ', words)}' is not an instruction.",
        };
    }

    /// <summary>Gives everything after a word. A path can have several spaces in a row, so the single words are not enough.</summary>
    private static string FindRest(string instruction, string after)
    {
        return instruction[(instruction.IndexOf($" {after} ", StringComparison.Ordinal) + after.Length + 2)..].Trim();
    }

    private string? PressKey(string[] words)
    {
        (RecordedKeystroke? keystroke, string? mistake) = WrittenKeystrokes.ReadKey(words);
        return mistake ?? AddSteps([], 1, new RecordedChange { Step = stepCount, Keystrokes = [keystroke!] });
    }

    /// <summary>Presses a key or button itself, by its name in <c>input.json</c>, and not an action.</summary>
    private string? PressControl(string[] words)
    {
        string written = string.Join(' ', words);

        if (ControlNames.FindByNameInFiles(written) is InputControl control)
        {
            return AddSteps([], 1, new RecordedChange { Step = stepCount, PressedControl = control });
        }

        string advice = CloseName.Find(written, ControlNames.InFiles) is string closeName
            ? $"Did you mean '{closeName}'?"
            : "Use a name from schemas/input.schema.json, such as keyJ or gamepadSouth.";
        return $"There is no key or button named '{written}'. {advice}";
    }

    private string? TurnWheel(string notches, float direction)
    {
        return TryReadNumber(notches, out float number) && number > 0f
            ? AddSteps([], 1, new RecordedChange { Step = stepCount, Wheel = new RecordedWheel { X = 0f, Y = number * direction } })
            : $"'{notches}' is not a number of notches. It must be a number above 0, such as 1.";
    }

    private string? AnswerWith(string question, string path)
    {
        return Answer(new RecordedFileAnswer { Question = question, Path = Path.GetFullPath(path, folder) });
    }

    private string? Answer(RecordedFileAnswer answer)
    {
        waitingAnswers.Add(answer);
        return null;
    }

    private string? AskToClose()
    {
        isClosingWaiting = true;
        return null;
    }

    private string? LoseFocus()
    {
        isFocusLossWaiting = true;
        return null;
    }

    private string? DropFile(string path)
    {
        (string wholePath, string? mistake) = DroppedPaths.Find(path, folder);

        if (mistake is null)
        {
            waitingFiles.Add(wholePath);
        }

        return mistake;
    }

    /// <summary>Lets go again after one step, so that the next press of the same action counts as a new one.</summary>
    private string? Press(string[] words)
    {
        (Dictionary<string, float> strengths, string? mistake) = ReadActions(words);

        if (mistake is null)
        {
            mistake = AddSteps(strengths, 1) ?? AddSteps([], 1);
        }

        return mistake;
    }

    private string? Hold(string[] words, string count)
    {
        if (!int.TryParse(count, NumberStyles.None, CultureInfo.InvariantCulture, out int steps) || steps < 1)
        {
            return $"'{count}' is not a number of steps. It must be a whole number, 1 or more.";
        }

        // Waiting is holding nothing.
        if (words.Length == 0)
        {
            return AddSteps([], steps);
        }

        (Dictionary<string, float> strengths, string? mistake) = ReadActions(words);
        return mistake ?? AddSteps(strengths, steps);
    }

    private string? MoveMouse(string x, string y)
    {
        if (!TryReadNumber(x, out float left) || !TryReadNumber(y, out float top))
        {
            return $"'{x} {y}' is not a place. Give two numbers: the pixels from the left and from the top of the picture.";
        }

        waitingPointer = new RecordedPointer { X = left, Y = top };
        return null;
    }

    /// <summary>Reads "move-left and launch", where each action can have a strength, such as "move-left at 0.5".</summary>
    private (Dictionary<string, float> Strengths, string? Mistake) ReadActions(string[] words)
    {
        Dictionary<string, float> strengths = [];
        ReadOnlySpan<string> rest = words;

        while (true)
        {
            if (rest.IsEmpty)
            {
                return (strengths, "The name of an action is missing.");
            }

            string action = rest[0];
            rest = rest[1..];

            if (!actionNames.Contains(action))
            {
                return (strengths, DescribeUnknownAction(action));
            }

            float strength = 1f;

            if (rest is ["at", string number, ..])
            {
                if (!TryReadNumber(number, out strength) || strength is not (> 0f and <= 1f))
                {
                    return (strengths, $"'{number}' is not a strength. It must be a number above 0 and up to 1, such as 0.5.");
                }

                rest = rest[2..];
            }

            if (!strengths.TryAdd(action, strength))
            {
                return (strengths, $"The action '{action}' is named twice. Remove one of them.");
            }

            if (rest.IsEmpty)
            {
                return (strengths, null);
            }

            if (rest[0] != "and")
            {
                return (strengths, $"There is '{rest[0]}' after '{action}'. Put 'and' between two actions.");
            }

            rest = rest[1..];
        }
    }

    private string DescribeUnknownAction(string action)
    {
        string advice = CloseName.Find(action, actionNames) is string closeName
            ? $"Did you mean '{closeName}'?"
            : actionNames.Count == 0
                ? $"The game has no actions, because it has no {InputFile.FileName}."
                : $"The game's actions are: {string.Join(", ", actionNames)}.";
        return $"There is no action named '{action}'. {advice}";
    }

    /// <summary>Goes on by some steps.</summary>
    /// <param name="strengths">The actions that are held during these steps.</param>
    /// <param name="steps">How many steps.</param>
    /// <param name="first">What else happens in the first of them, such as typing, or null for nothing.</param>
    /// <returns>Null, or what is wrong.</returns>
    private string? AddSteps(Dictionary<string, float> strengths, int steps, RecordedChange? first = null)
    {
        if (steps > int.MaxValue - stepCount)
        {
            return $"All steps together are more than {int.MaxValue}. Make the script shorter.";
        }

        Dictionary<string, float> changedStrengths = FindChanges(strengths);

        RecordedChange nothing = new() { Step = stepCount };
        RecordedChange change = (first ?? nothing) with
        {
            Strengths = changedStrengths.Count > 0 ? changedStrengths : null,
            Pointer = waitingPointer,
            FocusLost = isFocusLossWaiting ? true : null,
            DroppedFiles = waitingFiles.Count > 0 ? waitingFiles : null,
            FileAnswers = waitingAnswers.Count > 0 ? waitingAnswers : null,
            CloseRequested = isClosingWaiting ? true : null,
        };

        if (change != nothing)
        {
            changes.Add(change);
        }

        heldStrengths = strengths;
        waitingPointer = null;
        isFocusLossWaiting = false;
        waitingFiles = [];
        waitingAnswers = [];
        isClosingWaiting = false;
        stepCount += steps;
        return null;
    }

    private Dictionary<string, float> FindChanges(Dictionary<string, float> strengths)
    {
        Dictionary<string, float> changed = [];

        foreach (string released in heldStrengths.Keys.Where(action => !strengths.ContainsKey(action)))
        {
            changed.Add(released, 0f);
        }

        foreach ((string action, float strength) in strengths)
        {
            if (heldStrengths.GetValueOrDefault(action) != strength)
            {
                changed.Add(action, strength);
            }
        }

        return changed;
    }

    private static bool TryReadNumber(string text, out float number)
    {
        const NumberStyles Style = NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign;
        return float.TryParse(text, Style, CultureInfo.InvariantCulture, out number) && float.IsFinite(number);
    }
}
