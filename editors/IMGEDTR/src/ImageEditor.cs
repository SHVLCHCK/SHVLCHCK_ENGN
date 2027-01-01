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

    public LibraryPictures Library => GetLoaded().Shelf.Pictures;

    public CardPictures Cards => GetLoaded().Cards;

    public ChosenPicture Chosen => GetLoaded().Chosen;

    public ChosenPanel ChosenPanel => GetLoaded().Panel;

    public ColoringPage Coloring => GetLoaded().Coloring;

    public MapPage Map => GetLoaded().Map;

    public PageCheck PageCheck => GetLoaded().PageCheck;

    /// <summary>Whether the open tab shows a picture that gets new colors, and not the cards.</summary>
    public bool IsColoring => Coloring.Tab == Page;

    /// <summary>Whether the open tab shows the map on which a set is tried.</summary>
    public bool IsMapOpen => Map.Tab == Page;

    /// <summary>The tab with cards that is open, or null for the one that has none yet.</summary>
    public LibraryPage? OpenPage => Page switch
    {
        EditorPage.All => GetLoaded().All,
        EditorPage.Reserved => GetLoaded().Reserved,
        _ => null,
    };

    /// <summary>Whether a picture is still read beside the program.</summary>
    public bool IsReading => Cards.IsReading || Chosen.IsReading || Coloring.IsReading || Map.IsReading || PageCheck.IsChecking;

    /// <summary>Waits for everything that is read now. The next step takes it over.</summary>
    public void WaitForPictures()
    {
        Cards.Wait();
        Chosen.Wait();
        Coloring.Wait();
        Map.Wait();
        PageCheck.Wait();
    }

    protected override void Load(GameDevices devices)
    {
        GraphicsDevice graphics = devices.Graphics;
        PictureShelf shelf = new(data);
        PictureMaker maker = new(file, stepsPerSecond);
        PicturePainter painter = new(file);
        CardPictures cards = new(shelf, graphics, maker, file);
        cards.ReadLater(shelf.Pictures.Pictures);
        PeopleForScale people = new(data, shelf.Pictures, graphics, maker, file.Person);
        ChosenPicture chosen = new(shelf, graphics, maker, people);
        GameList<GameFolder> games = CopyTarget.CreateList(gameStart);
        string engineFolder = games.EngineFolder ?? string.Empty;
        bool canWrite = gameStart.PlayerFiles.Folder.Length > 0;
        PageCheck page = new(engineFolder);
        page.Start(shelf.Pictures);
        loaded = new Loaded(
            devices.Window,
            new ToolScreen(style, data, graphics),
            new ProgramBar(PageNames, file.Zooms, new ManualPanel(manual, graphics)),
            shelf,
            cards,
            chosen,
            new ChosenPanel(
                chosen, painter, file, shelf, new PictureCopying(shelf, games, canWrite), new StandInSwapping(shelf, engineFolder, canWrite), engineFolder),
            new ColoringPage(shelf, new ChosenPicture(shelf, graphics, maker, people), painter, file, engineFolder, canWrite),
            new MapPage(shelf, new MapPicture(graphics, people, file.ViewColor), people, file),
            page,
            new LibraryPage(shelf, cards, painter, file, page, isReserved: false),
            new LibraryPage(shelf, cards, painter, file, page, isReserved: true));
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
        Map.TakeOver();
        PageCheck.Step();

        if (Coloring.TakeOver() is AddedPicture saved)
        {
            ShowSaved(parts, saved);
        }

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

            ShowPage(parts, input);
        }

        screen.End();
        Cards.Step();
        Chosen.Step();
        Coloring.Step();
        parts.Window.Typing = screen.Typing;

        if ((ChosenPanel.CopiedText ?? PageCheck.CopiedText ?? screen.CopiedText) is string copied)
        {
            parts.Window.CopyText(copied);
        }
    }

    protected override void Draw(Frame frame)
    {
        // These draw their own pictures, which the controls then show.
        if (IsColoring && !IsManualOpen)
        {
            Coloring.Draw(frame.Blend);
        }
        else if (IsMapOpen && !IsManualOpen)
        {
            Map.Draw();
        }
        else if (!IsManualOpen)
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
        Coloring.ReportState(state.AddGroup("coloring"));
        Map.ReportState(state.AddGroup("map"));
        state.Add("pageCommand", PageCheck.Command);
        parts.Screen.ReportState(state.AddGroup("controls"));
    }

    private void ShowPage(Loaded parts, InputState input)
    {
        if (OpenPage is not LibraryPage page)
        {
            ShowNew(parts.Screen);
            return;
        }

        if (IsColoring)
        {
            Coloring.Show(parts.Screen);
            return;
        }

        if (IsMapOpen)
        {
            Map.Show(parts.Screen, input);
            return;
        }

        page.Show(parts.Screen);
        Chosen.Show(page.Chosen);
        ChosenPanel.Show(parts.Screen, parts.Window);

        if (ChosenPanel.WantsColors && page.Chosen is LibraryPicture picture)
        {
            Coloring.Open(Page, picture, Chosen.Part);
        }

        if (ChosenPanel.WantsMap && page.Chosen is LibraryPicture tried)
        {
            Map.Open(Page, tried);
        }

        page.ShowFound(parts.Screen);
    }

    /// <summary>Goes on with the library that has the new picture, and shows it in the tab in which it was made.</summary>
    private void ShowSaved(Loaded parts, AddedPicture saved)
    {
        parts.Shelf.Use(saved.Library);
        LibraryPicture picture = parts.Shelf.Pictures.FindByName(saved.Name)!;
        parts.Cards.ReadLater([picture]);
        parts.PageCheck.Start(parts.Shelf.Pictures);
        parts.Panel.SavedName = saved.Name;
        parts.All.Refresh(picture.IsReserved ? null : saved.Name);
        parts.Reserved.Refresh(picture.IsReserved ? saved.Name : null);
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
        PictureShelf Shelf,
        CardPictures Cards,
        ChosenPicture Chosen,
        ChosenPanel Panel,
        ColoringPage Coloring,
        MapPage Map,
        PageCheck PageCheck,
        LibraryPage All,
        LibraryPage Reserved);
}
