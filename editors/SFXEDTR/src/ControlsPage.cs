// 261229_code
// 261228_documentation
using System.Globalization;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>What can be changed on the page for trying the controls. Every change makes a new one, so that it can be undone.</summary>
internal sealed record TryOut
{
    public string Name { get; init; } = "Größe für Zoë";

    public bool IsRepeated { get; init; } = true;

    public bool IsSlow { get; init; }

    public bool HasSmoke { get; init; } = true;

    public float Smoke { get; init; } = 1f;

    public int Sparks { get; init; } = 40;

    public float Seconds { get; init; } = 1.6f;

    public int Style { get; init; }

    public int Theme { get; init; }

    public Color Main { get; init; } = new(1f, 0.54f, 0.19f);

    public Color Fog { get; init; } = new(0.55f, 0.65f, 0.8f, 0.5f);
}

/// <summary>A page with every control, for trying them out. It changes nothing that matters.</summary>
internal sealed class ControlsPage
{
    private static readonly string[] StyleNames = ["Realistic", "Cartoon", "Pixel art"];

    private static readonly string[] ThemeNames =
    [
        "Fire and blasts", "Hits", "Magic and energy", "Breaking and changing", "Rewards and signs", "Screen and scene changes",
        "Light and moods", "Water", "Weather and sky", "Nature and ground",
        "Materials", "Sounds",
    ];

    private static readonly string[] TabNames = ["Fire", "Smoke", "Light"];

    private static readonly string[] Answers = ["Save", "Don't save", "Cancel"];

    private static readonly FileQuestion OpenQuestion = new("open", FileQuestionKind.OpenFile);
    private static readonly FileQuestion SaveQuestion = new("save", FileQuestionKind.SaveFile) { FilesName = "Texts", Endings = [".txt"] };
    private static readonly FileQuestion FolderQuestion = new("folder", FileQuestionKind.ChooseFolder);

    private string searched = "";
    private int openTab;
    private bool isAsking;
    private int clicks;
    private string clickNote = "";
    private string fileNote = "";
    private string undoNote = "";
    private (string? Undo, string? Redo, bool IsUnsaved) shownHistory;
    private string[] foundThemes = ThemeNames;
    private int chosenFound;

    public ChangeHistory<TryOut> History { get; } = new(new TryOut());

    public string LastFileNote => fileNote;

    public int Clicks => clicks;

    public void Show(ToolScreen screen, GameWindow window, InputState input)
    {
        ReadFileAnswers(input);
        TryOut now = History.Current;

        screen.BeginArea("buttons", AreaSide.Left, 380f, 200f);
        ShowButtons(screen, ref now);
        ShowFiles(screen, window);
        screen.EndArea();

        screen.BeginArea("lists", AreaSide.Right, 380f, 200f);
        ShowLists(screen, ref now);
        screen.EndArea();

        screen.BeginArea("values", AreaSide.Rest);
        ShowValues(screen, ref now);
        ShowHistory(screen);
        screen.EndArea();

        KeepHistory(screen);
        AskQuestion(screen);
    }

    public void ReportState(GameState state)
    {
        TryOut now = History.Current;
        state.Add("name", now.Name);
        state.Add("isRepeated", now.IsRepeated);
        state.Add("isSlow", now.IsSlow);
        state.Add("hasSmoke", now.HasSmoke);
        state.Add("smoke", now.Smoke);
        state.Add("sparks", now.Sparks);
        state.Add("seconds", now.Seconds);
        state.Add("style", StyleNames[now.Style]);
        state.Add("theme", ThemeNames[now.Theme]);
        state.Add("clicks", clicks);
        state.Add("file", fileNote);
        state.Add("undo", History.UndoName);
        state.Add("redo", History.RedoName);
        state.Add("hasUnsavedChanges", History.HasUnsavedChanges);
    }

    private void ShowButtons(ToolScreen screen, ref TryOut now)
    {
        screen.Heading("Buttons");

        if (screen.Button("Press me"))
        {
            clicks++;
            clickNote = clicks == 1 ? "Pressed once" : $"Pressed {clicks.ToString(CultureInfo.InvariantCulture)} times";
        }

        screen.Hint("This is a hint. It appears when the mouse rests on a control.");
        screen.SameLine();
        screen.BeginDisabled();
        screen.Button("Not now");
        screen.EndDisabled();
        screen.SameLine();
        screen.Note(clickNote);

        bool isRepeated = now.IsRepeated;
        bool isSlow = now.IsSlow;
        bool hasSmoke = now.HasSmoke;

        if (screen.ToggleButton("Repeat", ref isRepeated))
        {
            Change("Repeat", now with { IsRepeated = isRepeated }, ref now);
        }

        screen.Hint("Stays on until you press it again.");
        screen.SameLine();

        if (screen.ToggleButton("Slow motion", ref isSlow))
        {
            Change("Slow motion", now with { IsSlow = isSlow }, ref now);
        }

        if (screen.CheckBox("With smoke", ref hasSmoke))
        {
            Change("With smoke", now with { HasSmoke = hasSmoke }, ref now);
        }

        screen.Heading("Tabs");
        screen.Tabs("tabs", TabNames, ref openTab);
        screen.Note(openTab switch
        {
            0 => "What belongs to the fire would be here.",
            1 => "What belongs to the smoke would be here.",
            _ => "What belongs to the light would be here.",
        });

        screen.Heading("A question");

        if (screen.Button("Ask me something"))
        {
            isAsking = true;
        }
    }

    private void ShowFiles(ToolScreen screen, GameWindow window)
    {
        screen.Heading("Files");

        if (screen.Button("Open"))
        {
            window.AskForFile(OpenQuestion);
        }

        screen.Hint("The file is only read, and nothing happens with it.");
        screen.SameLine();

        if (screen.Button("Save as"))
        {
            window.AskForFile(SaveQuestion);
        }

        screen.Hint("Writes the text of the field into a file.");
        screen.SameLine();

        if (screen.Button("Folder"))
        {
            window.AskForFile(FolderQuestion);
        }

        screen.Note(fileNote);
    }

    private void ShowValues(ToolScreen screen, ref TryOut now)
    {
        screen.Heading("Text");
        string name = now.Name;

        if (screen.TextField("Name", ref name, "Name of the effect", 60))
        {
            Change("Name", now with { Name = name }, ref now);
        }

        screen.Heading("Sliders");
        screen.BeginDisabled(!now.HasSmoke);
        float smoke = now.Smoke;

        if (screen.Slider("Smoke", ref smoke, 0f, 2f))
        {
            Change("Smoke", now with { Smoke = smoke }, ref now);
        }

        screen.Hint("Drag it, use the arrow keys, or type the number.");
        screen.EndDisabled();
        int sparks = now.Sparks;

        if (screen.Slider("Sparks", ref sparks, 0, 200))
        {
            Change("Sparks", now with { Sparks = sparks }, ref now);
        }

        float seconds = now.Seconds;

        if (screen.NumberField("Seconds", ref seconds, 0.1f, 10f, 0.1f))
        {
            Change("Seconds", now with { Seconds = seconds }, ref now);
        }

        screen.Hint("Only a number. The up and down keys change it too.");
        screen.Heading("Colors");
        Color main = now.Main;

        if (screen.ColorField("Main color", ref main))
        {
            Change("Main color", now with { Main = main }, ref now);
        }

        Color fog = now.Fog;

        if (screen.ColorField("Fog", ref fog, hasAlpha: true))
        {
            Change("Fog", now with { Fog = fog }, ref now);
        }
    }

    private void ShowHistory(ToolScreen screen)
    {
        screen.Heading("Undo");
        screen.BeginDisabled(!History.CanUndo);
        bool isUndo = screen.Button("Undo");
        screen.EndDisabled();
        screen.SameLine();
        screen.BeginDisabled(!History.CanRedo);
        bool isRedo = screen.Button("Redo");
        screen.EndDisabled();
        screen.SameLine();
        screen.BeginDisabled(!History.HasUnsavedChanges);

        if (screen.Button("Count as saved"))
        {
            History.MarkSaved();
        }

        screen.EndDisabled();
        screen.Note(undoNote);

        if (isUndo || screen.WasShortcutPressed('z'))
        {
            History.Undo();
        }

        if (isRedo || screen.WasShortcutPressed('y') || screen.WasShortcutPressed('z', hasShift: true))
        {
            History.Redo();
        }
    }

    private void ShowLists(ToolScreen screen, ref TryOut now)
    {
        screen.Heading("Choosing");
        int style = now.Style;

        if (screen.Choice("Style", StyleNames, ref style))
        {
            Change("Style", now with { Style = style }, ref now);
        }

        int theme = now.Theme;

        if (screen.Choice("Theme", ThemeNames, ref theme))
        {
            Change("Theme", now with { Theme = theme }, ref now);
        }

        screen.Heading("Searching in a list");

        if (screen.SearchField("search", ref searched, "Search"))
        {
            foundThemes = [.. ThemeNames.Where(found => found.Contains(searched, StringComparison.CurrentCultureIgnoreCase))];
            chosenFound = foundThemes.Length > 0 ? 0 : -1;
        }

        screen.List("themes", foundThemes, ref chosenFound, 190f);
        screen.Note("The borders between the three areas can be dragged. A double click brings back the first size.");
    }

    private void AskQuestion(ToolScreen screen)
    {
        if (!isAsking)
        {
            return;
        }

        int? answer = screen.Question(
            "save", "Save the changes?", "You changed \"Big blast\". If you don't save it, the changes are gone.", Answers);

        if (answer is int given)
        {
            isAsking = false;
            clickNote = $"You chose: {Answers[given]}";
        }
    }

    private void Change(string name, TryOut changed, ref TryOut now)
    {
        History.Change(name, changed);
        now = changed;
    }

    /// <summary>Everything that belongs to one drag or one word counts as one change.</summary>
    private void KeepHistory(ToolScreen screen)
    {
        if (!screen.IsChanging)
        {
            History.Settle();
        }

        (string? Undo, string? Redo, bool IsUnsaved) history = (History.UndoName, History.RedoName, History.HasUnsavedChanges);

        // The text is made only when it is a new one.
        if (history != shownHistory || undoNote.Length == 0)
        {
            shownHistory = history;
            string last = history.Undo is string undo ? $"Last change: {undo}. " : "Nothing to undo. ";
            undoNote = last + (history.IsUnsaved ? "Not saved yet." : "Everything is saved.");
        }
    }

    private void ReadFileAnswers(InputState input)
    {
        foreach (FileAnswer answer in input.FileAnswers)
        {
            fileNote = Describe(answer);
        }
    }

    private string Describe(FileAnswer answer)
    {
        if (answer.Problem is string problem)
        {
            return problem;
        }

        if (answer.Path is null)
        {
            return "You chose nothing.";
        }

        try
        {
            switch (answer.Question)
            {
                case "open":
                    return $"{answer.Name} has {answer.ReadBytes().Length.ToString(CultureInfo.InvariantCulture)} bytes.";
                case "save":
                    answer.WriteBytes(System.Text.Encoding.UTF8.GetBytes(History.Current.Name));
                    return $"Saved {answer.Name}.";
                default:
                    return $"You chose the folder {answer.Name}.";
            }
        }
        catch (ShvlchckException exception)
        {
            return exception.Message;
        }
    }
}
