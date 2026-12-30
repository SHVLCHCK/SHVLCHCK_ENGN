// 261230_code
// 261230_documentation
using System.Globalization;
using System.Text;
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Engine;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>Uses the whole editor without a window, the way a person would.</summary>
public sealed class EffectsEditorTests : IDisposable
{
    private readonly HeadlessGame<EffectsEditor> editor = HeadlessGame.Start(start => new EffectsEditor(start));

    private TryOut Now => editor.Game.ControlsPage.History.Current;

    public void Dispose()
    {
        editor.Dispose();
    }

    [Fact]
    public void ItStartsWithTheLibrary()
    {
        editor.Play("wait 1 step");

        Assert.Equal(EditorPage.Library, editor.Game.Page);
        string state = editor.GetState().ToJson();
        Assert.Contains("\"search\"", state);
        Assert.Contains("\"library border\"", state);
        Assert.Contains("\"Lamps and glow\"", state);
    }

    [Fact]
    public void ThePageForTryingIsUsedWithTheKeyboardAlone()
    {
        OpenControls();

        // Undo and redo are left out until there is something to undo.
        List<string> reached = [];

        for (int press = 0; press < 40; press++)
        {
            editor.Play("press key tab");
            string name = editor.GetState().ToJson().Split("\"keyboard\": \"")[1].Split('"')[0];

            if (reached.Contains(name))
            {
                break;
            }

            reached.Add(name);
        }

        string[] expected =
        [
            "Press me", "Repeat", "Slow motion", "With smoke", "tabs", "Ask me something", "Open", "Save as", "Folder", "Style", "Theme",
            "search", "themes", "Name", "Smoke", "Smoke number", "Sparks", "Sparks number", "Seconds", "Main color", "Fog",
        ];
        Assert.Equal(expected, reached.Where(expected.Contains));
    }

    [Fact]
    public void AChangeIsUndoneWithTheUsualKeys()
    {
        OpenControls();
        GiveKeyboardTo("Smoke");
        editor.Play("press key right\npress key right\npress key right\nwait 60 steps\npress key end\nwait 60 steps");
        Assert.Equal(2f, Now.Smoke);

        // Several presses one after another are one change, and the one after a pause is another.
        editor.Play("press key z with control");
        Assert.Equal(1.06f, Now.Smoke, 0.001f);
        editor.Play("press key z with control");
        Assert.Equal(1f, Now.Smoke);
        editor.Play("press key y with control\npress key z with control and shift");
        Assert.Equal(2f, Now.Smoke);
    }

    [Fact]
    public void ATypedNameIsOneChange()
    {
        OpenControls();
        GiveKeyboardTo("Name");
        editor.Play("type \"Übel\"\ntype \" groß\"\npress key enter\nwait 1 step");
        Assert.Equal("Übel groß", Now.Name);
        Assert.Equal("Name", editor.Game.ControlsPage.History.UndoName);

        editor.Play("press key z with control");

        Assert.Equal(new TryOut().Name, Now.Name);
    }

    [Fact]
    public void ItAsksBeforeItClosesOnlyWhenSomethingChanged()
    {
        OpenControls();
        GiveKeyboardTo("Slow motion");
        editor.Play("press key space\nask to close\nwait 2 steps");
        Assert.True(editor.Game.Screen.HasPopup);

        editor.Play("press key escape\nwait 1 step");
        Assert.False(editor.IsClosed);
        Assert.False(editor.Game.Screen.HasPopup);

        editor.Play("ask to close\nwait 2 steps\npress key enter\nwait 1 step");
        Assert.True(editor.IsClosed);
    }

    [Fact]
    public void FilesAreAskedForReadAndWritten()
    {
        OpenControls();
        GiveKeyboardTo("Save as");
        editor.Play("press key enter");
        Assert.Equal("save", Assert.Single(editor.FileQuestions).Name);
        string path = Path.Combine(Path.GetTempPath(), "shvlchck-never-written.txt");

        editor.Play($"wait 20 steps\nanswer save with {path}\nwait 1 step\nanswer open with {path}\nwait 1 step");

        Assert.Equal(Now.Name, Encoding.UTF8.GetString(Assert.Single(editor.WrittenFiles).Value));
        Assert.False(File.Exists(path));
        int length = Encoding.UTF8.GetByteCount(Now.Name);
        Assert.Equal(string.Create(CultureInfo.InvariantCulture, $"shvlchck-never-written.txt has {length} bytes."), editor.Game.ControlsPage.LastFileNote);
        editor.Play("cancel open\nwait 1 step");
        Assert.Equal("You chose nothing.", editor.Game.ControlsPage.LastFileNote);
    }

    [Fact]
    public void AFileThatIsGoneIsNoCrash()
    {
        OpenControls();

        editor.Play($"answer open with {Path.Combine(Path.GetTempPath(), "shvlchck-is-not-there.txt")}\nwait 1 step");

        Assert.Contains("Could not read the file", editor.Game.ControlsPage.LastFileNote);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(200, 100)]
    [InlineData(5000, 3000)]
    public void AnyWindowSizeWorks(int width, int height)
    {
        using HeadlessGame<EffectsEditor> resized = HeadlessGame.Start(
            start => new EffectsEditor(start), screenSize: new ScreenSize(width, height) { DisplayScale = 2f });

        resized.Play(
            "press key tab\npress key tab\npress key tab\npress key tab\npress key right\npress key right\npress key right\npress key right\nwait 1 step\npress key tab\npress key enter\nwait 5 steps");

        Assert.Equal(EditorPage.Controls, resized.Game.Page);
        resized.Game.Open(resized.Game.Library.Find("effects/light-and-moods/torch.json")!);
        resized.Play("wait 20 steps");
        Assert.Equal(EditorPage.Effect, resized.Game.Page);
    }

    private void OpenControls()
    {
        editor.Play("wait 1 step");
        GiveKeyboardTo("pages");
        editor.Play("press key right\npress key right\npress key right\npress key right\nwait 1 step");
        Assert.Equal(EditorPage.Controls, editor.Game.Page);
    }

    private void GiveKeyboardTo(string name)
    {
        Assert.True(editor.Game.Screen.GiveKeyboardTo(name), $"There is no control named '{name}'.");
    }
}
