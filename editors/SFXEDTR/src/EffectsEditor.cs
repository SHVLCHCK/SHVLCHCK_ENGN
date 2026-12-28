// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>The pages of the editor, in the order of their tabs.</summary>
internal enum EditorPage
{
    Effects,
    Controls,
}

/// <summary>An editor for special effects. Its screens are still empty, apart from a page for trying out every control.</summary>
internal sealed class EffectsEditor : Game
{
    private static readonly string[] PageNames = ["Effects", "Try the controls"];

    private readonly GameData data;
    private readonly EditorFile file;
    private readonly PanelStyle style;
    private readonly EffectsPage effectsPage;
    private readonly ControlsPage controlsPage;
    private readonly string[] zoomNames;
    private Loaded? loaded;
    private int page;
    private int zoom;
    private bool isAskingToClose;

    public EffectsEditor(GameStart start)
    {
        data = start.Data;
        file = data.Read(EditorFile.FileName, EditorFile.Format);
        style = data.Read(PanelStyle.FileName, PanelStyle.Format);
        effectsPage = new EffectsPage(file);
        controlsPage = new ControlsPage();
        zoomNames = [.. file.Zooms.Select(percent => $"{percent} %")];
        zoom = Math.Max(0, file.Zooms.ToList().IndexOf(100));
    }

    public EditorPage Page => (EditorPage)page;

    public ControlsPage ControlsPage => controlsPage;

    public ToolScreen Screen => GetLoaded().Screen;

    protected override void Load(GameDevices devices)
    {
        loaded = new Loaded(devices.Window, new ToolScreen(style, data, devices.Graphics));
    }

    protected override void Update(StepTime time, InputState input)
    {
        (GameWindow window, ToolScreen screen) = GetLoaded();
        screen.Zoom = file.Zooms[zoom] / 100f;
        screen.Begin(time, input);
        ShowTopBar(window, screen);

        if (Page == EditorPage.Effects)
        {
            effectsPage.Show(screen);
        }
        else
        {
            controlsPage.Show(screen, window, input);
        }

        AskBeforeClosing(window, screen, input);
        screen.End();

        window.Typing = screen.Typing;
        window.AsksBeforeClosing = controlsPage.History.HasUnsavedChanges;

        if (screen.CopiedText is string copied)
        {
            window.CopyText(copied);
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(file.ViewColor);
        GetLoaded().Screen.Draw(frame);
    }

    protected override void ReportState(GameState state)
    {
        state.Add("page", Page);
        state.Add("zoom", file.Zooms[zoom]);
        state.Add("isAskingToClose", isAskingToClose);
        controlsPage.ReportState(state.AddGroup("tryOut"));
        GetLoaded().Screen.ReportState(state.AddGroup("controls"));
    }

    private void ShowTopBar(GameWindow window, ToolScreen screen)
    {
        PanelSizes sizes = style.Sizes;
        screen.BeginArea(
            "top", AreaSide.Top, sizes.ControlHeight + (2 * sizes.Spacing), options: AreaOptions.FixedSize | AreaOptions.NoPadding);
        screen.Space(sizes.Spacing);
        AreaOptions plain = AreaOptions.FixedSize | AreaOptions.NoPadding | AreaOptions.NoLine;
        screen.BeginArea("top left", AreaSide.Left, sizes.AreaPadding, options: plain);
        screen.EndArea();
        screen.BeginArea("top right", AreaSide.Right, 340f, options: plain);
        screen.SetNextWidth(232f);
        screen.Choice("Size##zoom", zoomNames, ref zoom);
        screen.Hint("How large all texts and controls are. It comes on top of the setting of Windows.");
        screen.SameLine();

        // Everybody who gets the program must be able to read these.
        if (screen.Button("Licenses"))
        {
            window.ShowLicenses();
        }

        screen.EndArea();
        screen.Tabs("pages", PageNames, ref page);
        screen.EndArea();
    }

    private void AskBeforeClosing(GameWindow window, ToolScreen screen, InputState input)
    {
        isAskingToClose |= input.WasCloseRequested;

        if (!isAskingToClose)
        {
            return;
        }

        int? answer = screen.Question(
            "close",
            "Close without saving?",
            "You changed something on the page for trying the controls. Nothing there is worth keeping, but this is how the editor will ask.",
            ["Close", "Go on"]);
        isAskingToClose = answer is null;

        if (answer == 0)
        {
            window.Close();
        }
    }

    private Loaded GetLoaded()
    {
        return loaded ?? throw new InvalidOperationException("The editor has not been loaded yet.");
    }

    private sealed record Loaded(GameWindow Window, ToolScreen Screen);
}
