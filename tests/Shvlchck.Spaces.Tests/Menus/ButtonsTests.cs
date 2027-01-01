// 270101_code
// 270101_documentation
using System.Globalization;
using System.Text;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Menus.ButtonsForEditors;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Panels;

namespace Shvlchck.Spaces.Tests.Menus;

/// <summary>Uses the page with every control, the way a person would.</summary>
public sealed class ButtonsTests : IDisposable
{
    private readonly HeadlessGame<SpacesGame> game = SpaceGames.Start("menus/buttons-for-editors");

    public ButtonsTests()
    {
        game.Play("wait 1 step");
    }

    private ButtonsSpace Space => game.Get<ButtonsSpace>();

    private TryOut Now => Space.Page.History.Current;

    public void Dispose()
    {
        game.Dispose();
    }

    [Fact]
    public void EverythingIsReachedWithTheKeyboardAlone()
    {
        List<string> reached = [];

        for (int press = 0; press < 40; press++)
        {
            game.Play("press key tab");
            string name = game.GetState().ToJson().Split("\"keyboard\": \"")[1].Split('"')[0];

            if (reached.Contains(name))
            {
                break;
            }

            reached.Add(name);
        }

        // Undo and redo are left out until there is something to undo.
        string[] expected =
        [
            "Press me", "Repeat", "With smoke", "tabs", "Ask me something", "Open", "Save as", "Style", "search", "themes", "Name", "Notes",
            "Smoke", "Smoke number", "Seconds", "Main color",
        ];
        Assert.Equal(expected, reached.Where(expected.Contains));
    }

    [Fact]
    public void AChangeIsUndoneWithTheUsualKeys()
    {
        GiveKeyboardTo("Smoke");
        game.Play("press key right\npress key right\npress key right\nwait 60 steps\npress key end\nwait 60 steps");
        Assert.Equal(2f, Now.Smoke);

        // Several presses one after another are one change, and the one after a pause is another.
        game.Play("press key z with control");
        Assert.Equal(1.06f, Now.Smoke, 0.001f);
        game.Play("press key z with control");
        Assert.Equal(1f, Now.Smoke);
        game.Play("press key y with control\npress key z with control and shift");
        Assert.Equal(2f, Now.Smoke);
    }

    [Fact]
    public void ATypedNameIsOneChange()
    {
        GiveKeyboardTo("Name");
        game.Play("type \"Übel\"\ntype \" groß\"\npress key enter\nwait 1 step");
        Assert.Equal("Übel groß", Now.Name);
        Assert.Equal("Name", Space.Page.History.UndoName);

        game.Play("press key z with control");

        Assert.Equal(new TryOut().Name, Now.Name);
    }

    /// <summary>Then the window gives letters to the text and not to the actions of the game, such as P for the pause.</summary>
    [Fact]
    public void TheWindowKnowsWhenSomebodyTypes()
    {
        Assert.Equal(TypingMode.Controls, game.Typing);
        GiveKeyboardTo("Name");
        game.Play("wait 1 step");
        Assert.Equal(TypingMode.Text, game.Typing);
    }

    [Fact]
    public void EscapeClosesAQuestionAndOnlyThenLeadsToTheMap()
    {
        GiveKeyboardTo("Ask me something");
        game.Play("press key enter\nwait 2 steps");
        Assert.True(Space.Screen.HasPopup);

        // The real key does both at once.
        game.Play("press back-to-map");
        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
        game.Play("press key escape\nwait 2 steps");
        Assert.False(Space.Screen.HasPopup);

        game.Play("press back-to-map\nwait 2 steps");
        Assert.Equal(GameScreen.Map, game.Game.Flow.Screen);
        Assert.Equal(TypingMode.Off, game.Typing);
    }

    [Fact]
    public void FilesAreAskedForReadAndWritten()
    {
        GiveKeyboardTo("Save as");
        game.Play("press key enter");
        Assert.Equal("save", Assert.Single(game.FileQuestions).Name);
        string path = Path.Combine(Path.GetTempPath(), "shvlchck-never-written.txt");

        game.Play($"wait 20 steps\nanswer save with {path}\nwait 1 step\nanswer open with {path}\nwait 1 step");

        Assert.Equal(Now.Name, Encoding.UTF8.GetString(Assert.Single(game.WrittenFiles).Value));
        Assert.False(File.Exists(path));
        int length = Encoding.UTF8.GetByteCount(Now.Name);
        Assert.Equal(string.Create(CultureInfo.InvariantCulture, $"shvlchck-never-written.txt has {length} bytes."), Space.Page.FileNote);
        game.Play("cancel open\nwait 1 step");
        Assert.Equal("You chose nothing.", Space.Page.FileNote);
    }

    [Fact]
    public void AFileThatIsGoneIsNoCrash()
    {
        game.Play($"answer open with {Path.Combine(Path.GetTempPath(), "shvlchck-is-not-there.txt")}\nwait 1 step");

        Assert.Contains("Could not read the file", Space.Page.FileNote);
    }

    private void GiveKeyboardTo(string name)
    {
        Assert.True(Space.Screen.GiveKeyboardTo(name), $"There is no control named '{name}'.");
    }
}
