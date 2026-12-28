// 261228_code
// 261228_documentation
using System.Text;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>What the player writes with <see cref="NoteTool"/>. Every change makes a new one.</summary>
internal sealed record Note(string Title, float Size);

/// <summary>The small tool in docs/man/AI-Guide.md: a note with a title and a size that can be undone and saved.</summary>
internal sealed class NoteTool : Game
{
    private static readonly FileQuestion SaveQuestion =
        new("save", FileQuestionKind.SaveFile) { FilesName = "Notes", Endings = [".txt"] };

    private readonly GameData data;
    private readonly ChangeHistory<Note> history = new(new Note("New note", 1f));
    private GameWindow window = null!;
    private ToolScreen screen = null!;
    private string message = "";

    public NoteTool(GameStart start)
    {
        data = start.Data;
    }

    public Note Note => history.Current;

    public string Message => message;

    protected override void Load(GameDevices devices)
    {
        window = devices.Window;
        screen = new ToolScreen(data.Read(PanelStyle.FileName, PanelStyle.Format), data, devices.Graphics);
    }

    protected override void Update(StepTime time, InputState input)
    {
        ReadAnswers(input);
        screen.Begin(time, input);

        screen.BeginArea("note", AreaSide.Left, 380f, 200f);
        ShowNote();
        screen.EndArea();

        screen.BeginArea("view", AreaSide.Rest);
        screen.Heading(history.Current.Title);
        screen.Note(message);
        screen.EndArea();

        screen.End();
        window.Typing = screen.Typing;

        if (screen.CopiedText is string copied)
        {
            window.CopyText(copied);
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(Color.Black);
        screen.Draw(frame);
    }

    protected override void ReportState(GameState state)
    {
        state.Add("title", history.Current.Title);
        screen.ReportState(state.AddGroup("controls"));
    }

    private void ShowNote()
    {
        Note note = history.Current;
        string title = note.Title;
        float size = note.Size;

        if (screen.TextField("Title", ref title))
        {
            history.Change("Title", note with { Title = title });
        }

        if (screen.Slider("Size", ref size, 0.5f, 3f))
        {
            history.Change("Size", note with { Size = size });
        }

        screen.Hint("How large the title is printed.");

        if (!screen.IsChanging)
        {
            history.Settle();
        }

        if (screen.WasShortcutPressed('z'))
        {
            history.Undo();
        }

        if (screen.Button("Save as"))
        {
            window.AskForFile(SaveQuestion);
        }
    }

    private void ReadAnswers(InputState input)
    {
        foreach (FileAnswer answer in input.FileAnswers)
        {
            if (answer.Path is null)
            {
                continue;
            }

            try
            {
                answer.WriteBytes(Encoding.UTF8.GetBytes(history.Current.Title));
                history.MarkSaved();
                message = "Saved";
            }
            catch (ShvlchckException exception)
            {
                message = exception.Message;
            }
        }
    }
}
