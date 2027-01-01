// 270101_code
// 270101_documentation
using System.Globalization;
using System.Text;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Panels;

namespace Shvlchck.Games.Spaces.Menus.ButtonsForEditors;

/// <summary>A page with every control, for trying them out. All of it is described anew in each step.</summary>
internal sealed class ControlsPage(ListsFile lists)
{
    private static readonly string[] Answers = ["Save", "Don't save", "Cancel"];
    private static readonly FileQuestion OpenQuestion = new("open", FileQuestionKind.OpenFile);
    private static readonly FileQuestion SaveQuestion = new("save", FileQuestionKind.SaveFile) { FilesName = "Texts", Endings = [".txt"] };

    private string searched = "";
    private int openTab;
    private bool isAsking;
    private string clickNote = "";
    private IReadOnlyList<string> foundThemes = lists.Themes;
    private int chosenFound;

    public ChangeHistory<TryOut> History { get; } = new(new TryOut());

    /// <summary>What happened to the last file.</summary>
    public string FileNote { get; private set; } = "";

    private TryOut Now => History.Current;

    public void Show(ToolScreen screen, GameWindow window, InputState input)
    {
        foreach (FileAnswer answer in input.FileAnswers)
        {
            FileNote = Describe(answer);
        }

        screen.BeginArea("buttons", AreaSide.Left, 380f, 200f);
        ShowButtons(screen);
        ShowFiles(screen, window);
        screen.EndArea();

        screen.BeginArea("lists", AreaSide.Right, 380f, 200f);
        ShowLists(screen);
        screen.EndArea();

        screen.BeginArea("values", AreaSide.Rest);
        ShowValues(screen);
        ShowHistory(screen);
        screen.EndArea();

        KeepHistory(screen);
        AskQuestion(screen);
    }

    public void ReportState(GameState state)
    {
        state.Add("name", Now.Name);
        state.Add("smoke", Now.Smoke);
        state.Add("file", FileNote);
        state.Add("undo", History.UndoName);
    }

    private void ShowButtons(ToolScreen screen)
    {
        screen.Heading("Buttons");

        if (screen.Button("Press me"))
        {
            clickNote = clickNote.Length == 0 ? "You pressed it." : "You pressed it again.";
        }

        screen.Hint("This is a hint. It appears when the mouse rests on a control.");
        screen.SameLine();
        screen.BeginDisabled();
        screen.Button("Not now");
        screen.EndDisabled();
        screen.SameLine();
        screen.Note(clickNote);

        (bool isRepeated, bool hasSmoke) = (Now.IsRepeated, Now.HasSmoke);

        if (screen.ToggleButton("Repeat", ref isRepeated))
        {
            History.Change("Repeat", Now with { IsRepeated = isRepeated });
        }

        screen.Hint("Stays on until you press it again.");

        if (screen.CheckBox("With smoke", ref hasSmoke))
        {
            History.Change("With smoke", Now with { HasSmoke = hasSmoke });
        }

        screen.Heading("Tabs");
        screen.Tabs("tabs", lists.Tabs, ref openTab);
        screen.Note(lists.TabTexts[openTab]);
        screen.Heading("A question");
        isAsking |= screen.Button("Ask me something");
    }

    private void ShowFiles(ToolScreen screen, GameWindow window)
    {
        screen.Heading("Files");

        // The window of Windows or macOS opens. The answer comes in a later step.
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

        screen.Hint("Writes the name into a file.");
        screen.Note(FileNote);
    }

    private void ShowValues(ToolScreen screen)
    {
        screen.Heading("Text");
        (string name, string notes) = (Now.Name, Now.Notes);

        if (screen.TextField("Name", ref name, "Name of the effect", 60))
        {
            History.Change("Name", Now with { Name = name });
        }

        if (screen.TextArea("Notes", ref notes, lines: 3))
        {
            History.Change("Notes", Now with { Notes = notes });
        }

        (float smoke, float seconds) = (Now.Smoke, Now.Seconds);
        Color main = Now.Main;
        screen.Heading("Sliders");
        screen.BeginDisabled(!Now.HasSmoke);

        if (screen.Slider("Smoke", ref smoke, 0f, 2f))
        {
            History.Change("Smoke", Now with { Smoke = smoke });
        }

        screen.Hint("Drag it, use the arrow keys, or type the number.");
        screen.EndDisabled();

        if (screen.NumberField("Seconds", ref seconds, 0.1f, 10f, 0.1f))
        {
            History.Change("Seconds", Now with { Seconds = seconds });
        }

        screen.Heading("Colors");

        if (screen.ColorField("Main color", ref main))
        {
            History.Change("Main color", Now with { Main = main });
        }
    }

    private void ShowLists(ToolScreen screen)
    {
        screen.Heading("Choosing");
        int style = Now.Style;

        if (screen.Choice("Style", lists.Styles, ref style))
        {
            History.Change("Style", Now with { Style = style });
        }

        screen.Heading("Searching in a list");

        if (screen.SearchField("search", ref searched, "Search"))
        {
            foundThemes = [.. lists.Themes.Where(theme => theme.Contains(searched, StringComparison.CurrentCultureIgnoreCase))];
            chosenFound = foundThemes.Count > 0 ? 0 : -1;
        }

        screen.List("themes", foundThemes, ref chosenFound, 190f);
        screen.Note("The borders between the three areas can be dragged. A double click brings back the first size.");
    }

    private void ShowHistory(ToolScreen screen)
    {
        screen.Heading("Undo the last change");
        bool isUndo = ShowButtonIf(screen, "Undo", History.CanUndo);
        screen.SameLine();
        bool isRedo = ShowButtonIf(screen, "Redo", History.CanRedo);
        screen.Note(History.UndoName ?? "Nothing has changed yet.");

        if (isUndo || screen.WasShortcutPressed('z'))
        {
            History.Undo();
        }

        if (isRedo || screen.WasShortcutPressed('y') || screen.WasShortcutPressed('z', hasShift: true))
        {
            History.Redo();
        }
    }

    private static bool ShowButtonIf(ToolScreen screen, string name, bool canBeUsed)
    {
        screen.BeginDisabled(!canBeUsed);
        bool isPressed = screen.Button(name);
        screen.EndDisabled();
        return isPressed;
    }

    /// <summary>Everything that belongs to one drag or one word counts as one change.</summary>
    private void KeepHistory(ToolScreen screen)
    {
        if (!screen.IsChanging)
        {
            History.Settle();
        }
    }

    private void AskQuestion(ToolScreen screen)
    {
        if (isAsking && screen.Question(
            "save", "Save the changes?", "You changed \"Big blast\". If you don't save it, the changes are gone.", Answers) is int answer)
        {
            isAsking = false;
            clickNote = $"You chose: {Answers[answer]}";
        }
    }

    private string Describe(FileAnswer answer)
    {
        if (answer.Path is null)
        {
            return answer.Problem ?? "You chose nothing.";
        }

        try
        {
            if (answer.Question == OpenQuestion.Name)
            {
                return string.Create(CultureInfo.InvariantCulture, $"{answer.Name} has {answer.ReadBytes().Length} bytes.");
            }

            answer.WriteBytes(Encoding.UTF8.GetBytes(Now.Name));
            return $"Saved {answer.Name}.";
        }
        catch (ShvlchckException exception)
        {
            return exception.Message;
        }
    }
}
