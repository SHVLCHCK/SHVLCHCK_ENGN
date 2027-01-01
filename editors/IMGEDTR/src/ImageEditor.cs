// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Manuals;
using Shvlchck.Panels;
using Shvlchck.PictureLibrary;
using Shvlchck.PictureLibrary.Adding;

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

    public AddingPage Adding => GetLoaded().Adding;

    public SortingBox Sorting => GetLoaded().Sorting;

    public MapPage Map => GetLoaded().Map;

    public PageCheck PageCheck => GetLoaded().PageCheck;

    /// <summary>Whether the open tab shows a picture that gets new colors, and not the cards.</summary>
    public bool IsColoring => Coloring.Tab == Page;

    /// <summary>Whether the open tab shows the map on which a set is tried.</summary>
    public bool IsMapOpen => Map.Tab == Page;

    /// <summary>Whether the open tab shows a picture from outside that is about to be added.</summary>
    public bool IsAdding => Adding.Tab == Page;

    /// <summary>The tab with cards that is open, or null when the tab New has nothing to show.</summary>
    public LibraryPage? OpenPage => Page switch
    {
        EditorPage.All => GetLoaded().All,
        EditorPage.Reserved => GetLoaded().Reserved,
        _ => HasNewPictures ? GetLoaded().New : null,
    };

    private bool HasNewPictures => GetLoaded().Shelf.Pictures.Find(new PictureFilter { IsForNew = true }).Count > 0;

    /// <summary>Whether a picture is still read beside the program.</summary>
    public bool IsReading => Cards.IsReading || Chosen.IsReading || Coloring.IsReading || Map.IsReading || Adding.IsReading || Sorting.IsReading
        || PageCheck.IsChecking;

    /// <summary>Waits for everything that is read now. The next step takes it over.</summary>
    public void WaitForPictures()
    {
        Cards.Wait();
        Chosen.Wait();
        Coloring.Wait();
        Map.Wait();
        Adding.Wait();
        Sorting.Wait();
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
        SortingBox sorting = new(shelf, canWrite);
        LibraryPage added = new(shelf, cards, painter, file, page, isReserved: false, isNew: true) { ShowOnTop = sorting.ShowTakingBack };
        loaded = new Loaded(
            devices.Window,
            new ToolScreen(style, data, graphics),
            new ProgramBar(PageNames, file.Zooms, new ManualPanel(manual, graphics)),
            shelf,
            cards,
            chosen,
            new ChosenPanel(
                chosen, painter, file, shelf, new PictureCopying(shelf, games, canWrite), new StandInSwapping(shelf, engineFolder, canWrite), sorting,
                engineFolder),
            new ColoringPage(shelf, new ChosenPicture(shelf, graphics, maker, people), painter, file, engineFolder, canWrite),
            new MapPage(shelf, new MapPicture(graphics, people, file.ViewColor), people, file),
            new AddingPage(shelf, graphics, painter, file, engineFolder, canWrite),
            sorting,
            page,
            new LibraryPage(shelf, cards, painter, file, page, isReserved: false),
            new LibraryPage(shelf, cards, painter, file, page, isReserved: true),
            added);
    }

    protected override void Update(StepTime time, InputState input)
    {
        Loaded parts = GetLoaded();
        ToolScreen screen = parts.Screen;

        if (input.WasPressed("manual") && !screen.HasPopup)
        {
            parts.Bar.OpenOrCloseManual(FindManualPage());
        }

        screen.Zoom = parts.Bar.Zoom / 100f;
        parts.Shelf.ForgetRefusal();
        parts.Panel.Copying.ReadAnswers(input);

        // A new picture frees the one before. Later in the step, the page would still show the old one.
        Chosen.TakeOver();
        Map.TakeOver();
        PageCheck.Step();

        if (Coloring.TakeOver() is AddedPicture saved)
        {
            ShowSaved(parts, saved, "It is saved as a new picture of the library.");
        }

        if (Adding.TakeOver() is AddedPicture added)
        {
            // It shows where it is sorted, and can be copied into a game from there.
            parts.Bar.Page = (int)EditorPage.New;
            ShowSaved(parts, added, "It is in the library now.");
        }

        if (Sorting.TakeOver() is SortedLibrary sorted)
        {
            ShowSorted(parts, sorted);
        }

        // A question waits for its answer first.
        if (input.DroppedFiles.Count > 0 && !screen.HasPopup)
        {
            parts.Bar.IsManualOpen = false;
            Adding.Take(input.DroppedFiles, Page);
        }

        screen.Begin(time, input);

        if (parts.Bar.IsManualOpen)
        {
            ShowManual(parts);
        }
        else
        {
            if (screen.TopBar(parts.Bar, FindManualPage()))
            {
                parts.Window.ShowLicenses();
            }

            ShowPage(parts, input);
        }

        Adding.ShowProblem(screen);
        Sorting.ShowQuestion(screen);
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
        // These draw their own pictures, which the controls then show. A picture that is added stands still.
        if (IsColoring && !IsAdding && !IsManualOpen)
        {
            Coloring.Draw(frame.Blend);
        }
        else if (IsMapOpen && !IsAdding && !IsManualOpen)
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
        state.Add("refusal", parts.Shelf.Refusal);
        parts.Bar.Manual.ReportState(state.AddGroup("manual"));
        OpenPage?.ReportState(state.AddGroup("library"));
        ChosenPanel.ReportState(state.AddGroup("chosen"));
        Coloring.ReportState(state.AddGroup("coloring"));
        Adding.ReportState(state.AddGroup("adding"));
        Sorting.ReportState(state.AddGroup("sorting"));
        Map.ReportState(state.AddGroup("map"));
        state.Add("pageCommand", PageCheck.Command);
        parts.Screen.ReportState(state.AddGroup("controls"));
    }

    /// <summary>Gives the page of the manual about what is on the screen now.</summary>
    private string FindManualPage()
    {
        if (IsAdding)
        {
            return "Add-Your-Own.md";
        }

        if (IsColoring)
        {
            return "Change-Colors.md";
        }

        if (IsMapOpen)
        {
            return "Try-on-a-Map.md";
        }

        return Page == EditorPage.New ? "Sort-New-Pictures.md" : "README.md";
    }

    private void ShowPage(Loaded parts, InputState input)
    {
        if (IsAdding)
        {
            Adding.Show(parts.Screen);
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

        if (OpenPage is not LibraryPage page)
        {
            ShowNoNew(parts.Screen);
            return;
        }

        page.Show(parts.Screen);
        Chosen.Show(page.Chosen);

        // Our main characters are never in the tab New, so a new one of them is sorted in their own tab.
        ChosenPanel.Show(parts.Screen, parts.Window, canSort: Page != EditorPage.All);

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

    /// <summary>Goes on with the library that has the new picture, and shows it in the open tab.</summary>
    private static void ShowSaved(Loaded parts, AddedPicture saved, string words)
    {
        parts.Panel.SavedName = saved.Name;
        parts.Panel.SavedWords = words;
        UseLibrary(parts, saved.Library, saved.Name);
    }

    /// <summary>Goes on after a picture was kept, marked, removed or put back.</summary>
    private static void ShowSorted(Loaded parts, SortedLibrary sorted)
    {
        if (sorted.Removed is RemovedPicture gone)
        {
            parts.Cards.Forget(gone.Name);
            parts.Coloring.Forget(gone.Name);
            parts.Map.Forget(gone.Name);
        }

        UseLibrary(parts, sorted.Library, sorted.Wanted);
    }

    private static void UseLibrary(Loaded parts, ReadLibrary library, string? wanted)
    {
        parts.Shelf.Use(library);

        if (wanted is not null && parts.Shelf.Pictures.FindByName(wanted) is LibraryPicture picture)
        {
            parts.Cards.ReadLater([picture]);
        }

        parts.PageCheck.Start(parts.Shelf.Pictures);
        parts.All.Refresh(wanted);
        parts.Reserved.Refresh(wanted);
        parts.New.Refresh(wanted);
    }

    /// <summary>Describes the tab for new pictures while it has none.</summary>
    private void ShowNoNew(ToolScreen screen)
    {
        screen.BeginArea("new", AreaSide.Rest);
        Sorting.ShowTakingBack(screen);
        screen.Heading("There are no new pictures");

        if (GetLoaded().Shelf.IsPacked)
        {
            screen.Text(GetLoaded().Shelf.Refuse("add a picture of your own, or save one in other colors"));
        }
        else
        {
            screen.Text("To add a picture of your own, drag a PNG file from its folder onto this window. That works in every tab.");
            screen.Text("What you add, or save in other colors, comes here first. You then say whether it stays.");
        }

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
        AddingPage Adding,
        SortingBox Sorting,
        PageCheck PageCheck,
        LibraryPage All,
        LibraryPage Reserved,
        LibraryPage New);
}
