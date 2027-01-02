// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Games.Spaces.Menus.ButtonsForEditors;

/// <summary>Puts the page with every control on the screen. An editor does the same for its own pages.</summary>
internal sealed class ButtonsSpace : ISpace, IDisposable
{
    private readonly SpaceTools tools;
    private readonly string helpText;
    private long stepNumber;

    public ButtonsSpace(SpaceTools tools)
    {
        this.tools = tools;
        ListsFile lists = tools.Data.Read(ListsFile.FileName, ListsFile.Format);

        if (lists.Styles.Count == 0 || lists.Themes.Count == 0 || lists.Tabs.Count == 0 || lists.Tabs.Count != lists.TabTexts.Count)
        {
            throw DataMistake.In(ListsFile.FileName, "No list may be empty, and each of the tabs needs its text.");
        }

        helpText = lists.HelpText;
        Page = new ControlsPage(lists);
        Screen = new ToolScreen(tools.Data.Read(ListsFile.PanelsFileName, PanelStyle.Format), tools.Data, tools.Graphics);
    }

    public ControlsPage Page { get; }

    public ToolScreen Screen { get; }

    /// <summary>Escape closes a question or a list first. In a text field, the keys only type anyway.</summary>
    public bool KeepsAllKeys => Screen.HasPopup;

    /// <summary>The controls fill the whole screen, so nothing is written over them.</summary>
    public string TopText => "";

    public string HelpText => "";

    public void Step(InputState input)
    {
        const float HelpHeight = 46f;
        Screen.Begin(new StepTime(stepNumber++, tools.StepsPerSecond), input);
        Screen.BeginArea("help", AreaSide.Bottom, HelpHeight, HelpHeight);
        Screen.Note(tools.NameControls(helpText));
        Screen.EndArea();
        Page.Show(Screen, tools.Window, input);
        Screen.End();

        // Without this in every step, nobody could type.
        tools.Window.Typing = Screen.Typing;

        if (Screen.CopiedText is string copied)
        {
            tools.Window.CopyText(copied);
        }
    }

    /// <summary>The keys belong to the menu in front of the page.</summary>
    public void Rest()
    {
        tools.Window.Typing = TypingMode.Off;
    }

    public void Draw(Frame frame, float blend)
    {
        Screen.Draw(frame);
    }

    public void ReportState(GameState state)
    {
        Page.ReportState(state);
        Screen.ReportState(state.AddGroup("controls"));
    }

    public void Dispose()
    {
        Rest();
        Screen.Dispose();
    }
}
