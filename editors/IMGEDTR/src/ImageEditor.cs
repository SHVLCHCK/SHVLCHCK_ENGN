// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Manuals;
using Shvlchck.Panels;
using Shvlchck.PictureLibrary;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>The tabs of the editor, in their order.</summary>
internal enum EditorPage
{
    All,
    Reserved,
    New,
}

/// <summary>An editor for images. It shows every picture of our library, and copies pictures into games.</summary>
internal sealed class ImageEditor : Game
{
    private const string ManualPageName = "README.md";

    private static readonly string[] PageNames = ["All", "Reserved", "New"];

    private readonly GameStart gameStart;
    private readonly GameData data;
    private readonly EditorFile file;
    private readonly PanelStyle style;
    private readonly int stepsPerSecond;
    private readonly GameManual manual;
    private Loaded? loaded;

    public ImageEditor(GameStart start)
    {
        gameStart = start;
        data = start.Data;
        file = data.Read(EditorFile.FileName, EditorFile.Format);
        style = data.Read(PanelStyle.FileName, PanelStyle.Format);
        stepsPerSecond = data.ReadGameFile().StepsPerSecond;
        manual = GameManual.Open(data);
    }

    public EditorPage Page => (EditorPage)GetLoaded().Bar.Page;

    public ToolScreen Screen => GetLoaded().Screen;

    public bool IsManualOpen => GetLoaded().Bar.IsManualOpen;

    public LibraryPictures Library => GetLoaded().Library;

    public CardPictures Cards => GetLoaded().Cards;

    public ChosenPicture Chosen => GetLoaded().Chosen;

    public ChosenPanel ChosenPanel => GetLoaded().Panel;

    /// <summary>The tab with cards that is open, or null for the one that has none yet.</summary>
    public LibraryPage? OpenPage => Page switch
    {
        EditorPage.All => GetLoaded().All,
        EditorPage.Reserved => GetLoaded().Reserved,
        _ => null,
    };

    /// <summary>Whether a picture is still read beside the program.</summary>
    public bool IsReading => Cards.IsReading || Chosen.IsReading;

    /// <summary>Waits for everything that is read now. The next step takes it over.</summary>
    public void WaitForPictures()
    {
        Cards.Wait();
        Chosen.Wait();
    }

    protected override void Load(GameDevices devices)
    {
        GraphicsDevice graphics = devices.Graphics;
        LibraryPictures library = LibraryPictures.Load(data);
        PictureMaker maker = new(file, stepsPerSecond);
        PicturePainter painter = new(file);
        CardPictures cards = new(data, graphics, maker, file);
        cards.ReadLater(library.Pictures);
        ChosenPicture chosen = new(data, graphics, maker, new PeopleForScale(data, library, graphics, maker, file.Person));
        GameList<GameFolder> games = CopyTarget.CreateList(gameStart);
        string engineFolder = games.EngineFolder ?? string.Empty;
        bool canWrite = gameStart.PlayerFiles.Folder.Length > 0;
        loaded = new Loaded(
            devices.Window,
            new ToolScreen(style, data, graphics),
            new ProgramBar(PageNames, file.Zooms, new ManualPanel(manual, graphics)),
            library,
            cards,
            chosen,
            new ChosenPanel(
                chosen, painter, file, data.Folder, new PictureCopying(data, games, canWrite), new StandInSwapping(data, engineFolder, canWrite), engineFolder),
            new LibraryPage(library, cards, painter, file, isReserved: false),
            new LibraryPage(library, cards, painter, file, isReserved: true));
    }

    protected override void Update(StepTime time, InputState input)
    {
        Loaded parts = GetLoaded();
        ToolScreen screen = parts.Screen;

        if (input.WasPressed("manual") && !screen.HasPopup)
        {
            parts.Bar.OpenOrCloseManual(ManualPageName);
        }

        screen.Zoom = parts.Bar.Zoom / 100f;
        parts.Panel.Copying.ReadAnswers(input);

        // A new picture frees the one before. Later in the step, the page would still show the old one.
        Chosen.TakeOver();
        screen.Begin(time, input);

        if (parts.Bar.IsManualOpen)
        {
            ShowManual(parts);
        }
        else
        {
            if (screen.TopBar(parts.Bar, ManualPageName))
            {
                parts.Window.ShowLicenses();
            }

            ShowPage(parts);
        }

        screen.End();
        Cards.Step();
        Chosen.Step();
        parts.Window.Typing = screen.Typing;

        if ((ChosenPanel.CopiedText ?? screen.CopiedText) is string copied)
        {
            parts.Window.CopyText(copied);
        }
    }

    protected override void Draw(Frame frame)
    {
        // These draw their own pictures, which the controls then show.
        if (!IsManualOpen)
        {
            Cards.Draw(frame.Blend);
            Chosen.Draw(frame.Blend);
        }

        frame.Clear(file.ViewColor);
        GetLoaded().Screen.Draw(frame);
    }

    protected override void ReportState(GameState state)
    {
        Loaded parts = GetLoaded();
        state.Add("page", Page);
        state.Add("zoom", parts.Bar.Zoom);
        state.Add("isManualOpen", IsManualOpen);
        state.Add("isReading", IsReading);
        parts.Bar.Manual.ReportState(state.AddGroup("manual"));
        OpenPage?.ReportState(state.AddGroup("library"));
        ChosenPanel.ReportState(state.AddGroup("chosen"));
        parts.Screen.ReportState(state.AddGroup("controls"));
    }

    private void ShowPage(Loaded parts)
    {
        if (OpenPage is not LibraryPage page)
        {
            ShowNew(parts.Screen);
            return;
        }

        page.Show(parts.Screen);
        Chosen.Show(page.Chosen);
        ChosenPanel.Show(parts.Screen, parts.Window);
        page.ShowFound(parts.Screen);
    }

    /// <summary>Describes the tab for pictures that somebody still has to look at. Nothing can add one yet.</summary>
    private static void ShowNew(ToolScreen screen)
    {
        screen.BeginArea("new", AreaSide.Rest);
        screen.Heading("There are no new pictures");
        screen.Text("Later, every picture that is added to the library comes here first. You then say whether it stays.");
        screen.EndArea();
    }

    private static void ShowManual(Loaded parts)
    {
        // The panel asked the person already.
        if (parts.Screen.ManualPage(parts.Bar) is string address)
        {
            parts.Window.ShowWebPage(address);
        }
    }

    private Loaded GetLoaded()
    {
        return loaded ?? throw new InvalidOperationException("The editor has not been loaded yet.");
    }

    private sealed record Loaded(
        GameWindow Window,
        ToolScreen Screen,
        ProgramBar Bar,
        LibraryPictures Library,
        CardPictures Cards,
        ChosenPicture Chosen,
        ChosenPanel Panel,
        LibraryPage All,
        LibraryPage Reserved);
}
