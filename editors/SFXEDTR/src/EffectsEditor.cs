// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Manuals;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>The pages of the editor, in the order of their tabs.</summary>
internal enum EditorPage
{
    Library,
    Sounds,
    Effect,
    Scenes,
    Controls,
}

/// <summary>An editor for special effects: a library with cards, one for what is only heard, a page for changing one effect, and one for trying out every control.</summary>
internal sealed class EffectsEditor : Game
{
    /// <summary>How long after the last change a copy of everything that is not saved is written.</summary>
    private const int SecondsUntilCopy = 2;

    private static readonly string[] PageNames = ["Library", "Sounds", "Effect", "Scenes", "Try the controls"];

    private readonly GameData data;
    private readonly EditorFile file;
    private readonly ChosenControls chosenControls;
    private readonly PanelStyle style;
    private readonly BackdropsFile backdropsFile;
    private readonly int stepsPerSecond;
    private readonly ControlsPage controlsPage;
    private readonly GameManual manual;
    private readonly string[] zoomNames;
    private Loaded? loaded;
    private int page;
    private int zoom;
    private readonly SafetyCopy safety;
    private bool isAskingToClose;
    private string closingText = "";

    public EffectsEditor(GameStart start)
    {
        data = start.Data;
        chosenControls = start.Controls;
        file = data.Read(EditorFile.FileName, EditorFile.Format);
        style = data.Read(PanelStyle.FileName, PanelStyle.Format);
        backdropsFile = data.Read(BackdropsFile.FileName, BackdropsFile.Format);
        stepsPerSecond = data.ReadGameFile().StepsPerSecond;
        Library = new EffectLibrary(start);
        controlsPage = new ControlsPage();
        manual = GameManual.Open(data);
        safety = new SafetyCopy(start.PlayerFiles, SecondsUntilCopy * stepsPerSecond);
        zoomNames = [.. file.Zooms.Select(percent => $"{percent} %")];
        zoom = Math.Max(0, file.Zooms.ToList().IndexOf(100));
    }

    public EditorPage Page => (EditorPage)page;

    public EffectLibrary Library { get; }

    /// <summary>The effects that can be seen, also when they have a sound.</summary>
    public LibraryPage LibraryPage => GetLoaded().LibraryPage;

    /// <summary>The effects that are only heard.</summary>
    public LibraryPage SoundsPage => GetLoaded().SoundsPage;

    public EffectPage EffectPage => GetLoaded().EffectPage;

    public ControlsPage ControlsPage => controlsPage;

    public ScenesPage ScenesPage => GetLoaded().ScenesPage;

    public Tour Tour => GetLoaded().Tour;

    public ToolScreen Screen => GetLoaded().Screen;

    /// <summary>Whether the manual covers the page. The page is the same as before when it is closed.</summary>
    public bool IsManualOpen { get; private set; }

    public ManualPanel ManualPanel => GetLoaded().ManualPanel;

    /// <summary>Opens an effect, as a click on its card does.</summary>
    public void Open(ShelfEffect effect)
    {
        GetLoaded().EffectPage.Open(effect);
        page = (int)EditorPage.Effect;
    }

    protected override void Load(GameDevices devices)
    {
        GraphicsDevice graphics = devices.Graphics;
        Backdrops backdrops = new(backdropsFile, data, graphics, stepsPerSecond);
        CardPictures pictures = new(graphics, backdrops, file, new NoiseChoice(Library, backdropsFile.Rooms));
        loaded = new Loaded(
            devices.Window,
            new ToolScreen(style, data, graphics),
            backdrops,
            pictures,
            new LibraryPage(Library, pictures, file, hasSounds: false),
            new LibraryPage(Library, pictures, file, hasSounds: true),
            new EffectPage(Library, file, backdrops, devices),
            new ScenesPage(Library, file, backdrops, devices, data),
            new Tour(Library, backdrops, devices, chosenControls, data),
            new ManualPanel(manual, graphics));
    }

    protected override void Update(StepTime time, InputState input)
    {
        Loaded parts = GetLoaded();
        ToolScreen screen = parts.Screen;

        if (input.WasPressed("reload"))
        {
            Reload(parts);
        }

        // While something is asked, the answer comes first.
        if (input.WasPressed("manual") && !parts.Tour.IsRunning && !screen.HasPopup)
        {
            OpenOrCloseManual(parts);
        }

        screen.Zoom = file.Zooms[zoom] / 100f;
        screen.Begin(time, input);

        if (parts.Tour.IsRunning)
        {
            parts.Tour.Step(time, input);

            if (parts.Tour.IsRunning)
            {
                parts.Tour.Show(screen);
            }
        }
        else if (IsManualOpen)
        {
            ShowManual(parts);
        }
        else
        {
            ShowTopBar(parts);
            ShowPage(parts, input);
            AskAboutTheLastTime(parts);
        }

        AskBeforeClosing(parts, input);
        screen.End();
        KeepSafe(parts);
        StepEffects(parts);

        parts.Window.Typing = screen.Typing;
        parts.Window.AsksBeforeClosing = parts.EffectPage.HasUnsavedChanges || controlsPage.History.HasUnsavedChanges;

        if (screen.CopiedText is string copied)
        {
            parts.Window.CopyText(copied);
        }
    }

    protected override void Draw(Frame frame)
    {
        Loaded parts = GetLoaded();

        // These draw their own pictures, which the controls then show.
        if (IsManualOpen)
        {
            // The manual covers all of them.
        }
        else if (FindCardsPage(parts) is not null)
        {
            parts.Pictures.Draw(frame.Blend);
        }
        else if (Page == EditorPage.Effect)
        {
            parts.EffectPage.Draw(frame.Blend);
        }
        else if (Page == EditorPage.Scenes)
        {
            parts.ScenesPage.Draw(frame.Blend);
        }

        parts.Tour.Draw(frame.Blend);

        frame.Clear(file.ViewColor);
        parts.Screen.Draw(frame);
    }

    protected override void ReportState(GameState state)
    {
        Loaded parts = GetLoaded();
        state.Add("page", Page);
        state.Add("zoom", file.Zooms[zoom]);
        state.Add("isAskingToClose", isAskingToClose);
        state.Add("isManualOpen", IsManualOpen);
        parts.ManualPanel.ReportState(state.AddGroup("manual"));
        parts.LibraryPage.ReportState(state.AddGroup("library"));
        parts.SoundsPage.ReportState(state.AddGroup("sounds"));
        parts.EffectPage.ReportState(state.AddGroup("effect"));
        parts.ScenesPage.ReportState(state.AddGroup("scenes"));
        parts.Tour.ReportState(state.AddGroup("tour"));
        controlsPage.ReportState(state.AddGroup("tryOut"));
        parts.Screen.ReportState(state.AddGroup("controls"));
    }

    private void Reload(Loaded parts)
    {
        Library.Reload();
        parts.EffectPage.TakeOverFiles();
        parts.RefreshCards();
        parts.ScenesPage.Reload(data);
    }

    /// <summary>Gives the page with cards that is on the screen, or null when it is another one.</summary>
    private LibraryPage? FindCardsPage(Loaded parts)
    {
        return Page switch
        {
            EditorPage.Library => parts.LibraryPage,
            EditorPage.Sounds => parts.SoundsPage,
            _ => null,
        };
    }

    private void OpenOrCloseManual(Loaded parts)
    {
        IsManualOpen = !IsManualOpen;

        if (IsManualOpen)
        {
            parts.ManualPanel.Open(FindManualPage(parts));
        }
    }

    /// <summary>Finds the page of the manual that explains what is on the screen now.</summary>
    private string FindManualPage(Loaded parts)
    {
        return Page switch
        {
            EditorPage.Library => "Library.md",
            EditorPage.Sounds => "Sounds.md",
            EditorPage.Effect => parts.EffectPage.ManualPage,
            EditorPage.Scenes => "Scenes.md",
            _ => "Keys.md",
        };
    }

    private void ShowManual(Loaded parts)
    {
        parts.Screen.BeginArea("manual", AreaSide.Rest);
        ManualPanelResponse response = parts.Screen.Manual(parts.ManualPanel);
        parts.Screen.EndArea();

        // The panel asked the person already.
        if (response.AddressToOpen is string address)
        {
            parts.Window.ShowWebPage(address);
        }

        IsManualOpen = !response.IsLeaving;
    }

    private void ShowPage(Loaded parts, InputState input)
    {
        switch (Page)
        {
            case EditorPage.Library:
            case EditorPage.Sounds:
                if (FindCardsPage(parts)!.Show(parts.Screen, parts.EffectPage))
                {
                    page = (int)EditorPage.Effect;
                }

                break;

            case EditorPage.Effect:
                parts.EffectPage.Show(parts.Screen, parts.Window, input);
                break;

            case EditorPage.Scenes:
                if (parts.ScenesPage.Show(parts.Screen) is ShelfEffect opened)
                {
                    Open(opened);
                }

                if (parts.ScenesPage.WantsTour)
                {
                    parts.ScenesPage.WantsTour = false;
                    parts.Tour.Start();
                }

                break;

            default:
                controlsPage.Show(parts.Screen, parts.Window, input);
                break;
        }

        if (parts.EffectPage.WasSaved)
        {
            parts.EffectPage.WasSaved = false;
            parts.EffectPage.TakeOverFiles();
        }

        // What is a favorite or saved can have changed on the page of an effect.
        if (FindCardsPage(parts) is null)
        {
            parts.RefreshCards();
        }
    }

    private void StepEffects(Loaded parts)
    {
        parts.Backdrops.Step();
        parts.Pictures.IsCalm = Library.Memory.IsCalm;
        bool isPageCovered = parts.Tour.IsRunning || IsManualOpen;
        parts.Pictures.Step(isPageCovered ? null : FindCardsPage(parts)?.Hovered);

        if (Page == EditorPage.Effect && !isPageCovered)
        {
            parts.EffectPage.Step();
        }
        else if (Page == EditorPage.Sounds && Library.Memory.HasSound)
        {
            // The same player as on the page of an effect, because the doors of a house are in only one of them.
            parts.EffectPage.Sounds.Step(parts.Pictures.Playing);
        }
        else
        {
            parts.EffectPage.Silence();
        }

        if (Page == EditorPage.Scenes && !isPageCovered)
        {
            parts.ScenesPage.Step();
        }
        else
        {
            parts.ScenesPage.Silence();
        }
    }

    private void ShowTopBar(Loaded parts)
    {
        ToolScreen screen = parts.Screen;
        PanelSizes sizes = style.Sizes;
        screen.BeginArea(
            "top", AreaSide.Top, sizes.ControlHeight + (2 * sizes.Spacing), options: AreaOptions.FixedSize | AreaOptions.NoPadding);
        screen.Space(sizes.Spacing);
        AreaOptions plain = AreaOptions.FixedSize | AreaOptions.NoPadding | AreaOptions.NoLine;
        screen.BeginArea("top left", AreaSide.Left, sizes.AreaPadding, options: plain);
        screen.EndArea();
        screen.BeginArea("top right", AreaSide.Right, 430f, options: plain);
        screen.SetNextWidth(232f);
        screen.Choice("Size##zoom", zoomNames, ref zoom);
        screen.Hint("How large all texts and controls are. It comes on top of the setting of Windows.");
        screen.SameLine();

        if (screen.Button("Manual"))
        {
            OpenOrCloseManual(parts);
        }

        screen.Hint("F1 opens it at the page about what is on the screen now.");
        screen.SameLine();

        // Everybody who gets the program must be able to read these.
        if (screen.Button("Licenses"))
        {
            parts.Window.ShowLicenses();
        }

        screen.EndArea();
        screen.Tabs("pages", PageNames, ref page);
        screen.EndArea();
    }

    private void AskBeforeClosing(Loaded parts, InputState input)
    {
        if (input.WasCloseRequested && !isAskingToClose)
        {
            isAskingToClose = true;
            closingText = parts.EffectPage.HasUnsavedChanges
                ? $"These effects have changes that are not saved: {string.Join(", ", parts.EffectPage.UnsavedNames)}. They would be lost."
                : "You changed something on the page for trying the controls. Nothing there is worth keeping.";
        }

        if (!isAskingToClose)
        {
            return;
        }

        int? answer = parts.Screen.Question("close", "Close without saving?", closingText, ["Close", "Go on"]);
        isAskingToClose = answer is null;

        if (answer == 0)
        {
            safety.Clear();
            parts.Window.Close();
        }
    }

    /// <summary>Offers what was not saved when the program stopped unexpectedly.</summary>
    private void AskAboutTheLastTime(Loaded parts)
    {
        if (safety.Found.Count == 0 || isAskingToClose)
        {
            return;
        }

        int? answer = parts.Screen.Question(
            "last time",
            "Go on where you stopped?",
            "The program stopped before everything was saved. A copy of your changes is still there. When you throw it away, it is gone.",
            ["Bring it back", "Throw it away", "Ask me the next time"]);

        if (answer is null)
        {
            return;
        }

        switch (answer)
        {
            case 0:
                parts.EffectPage.BringBack(safety.TakeFound());
                page = parts.EffectPage.Document is null ? page : (int)EditorPage.Effect;
                break;

            case 1:
                safety.TakeFound();
                safety.Clear();
                break;

            default:
                safety.Leave();
                break;
        }
    }

    private void KeepSafe(Loaded parts)
    {
        if (parts.EffectPage.WasChanged)
        {
            parts.EffectPage.WasChanged = false;
            safety.NoteChange();
        }

        safety.Step(parts.EffectPage.HasUnsavedChanges, parts.EffectPage.CopyUnsaved);
    }

    private Loaded GetLoaded()
    {
        return loaded ?? throw new InvalidOperationException("The editor has not been loaded yet.");
    }

    private sealed record Loaded(
        GameWindow Window,
        ToolScreen Screen,
        Backdrops Backdrops,
        CardPictures Pictures,
        LibraryPage LibraryPage,
        LibraryPage SoundsPage,
        EffectPage EffectPage,
        ScenesPage ScenesPage,
        Tour Tour,
        ManualPanel ManualPanel)
    {
        /// <summary>Lets both pages with cards find everything again. A changed effect can belong to the other one now.</summary>
        public void RefreshCards()
        {
            LibraryPage.Refresh();
            SoundsPage.Refresh();
        }
    }
}
