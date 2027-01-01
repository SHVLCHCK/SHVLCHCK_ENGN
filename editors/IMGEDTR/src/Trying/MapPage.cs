// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Panels;
using Shvlchck.PictureLibrary;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>What the mouse or the keyboard puts on a tile.</summary>
/// <param name="Name">What the list calls it.</param>
/// <param name="Mark">The mark, or null for taking away.</param>
internal sealed record MapPen(string Name, string? Mark);

/// <summary>A small map on which somebody tries a set of fences or walls, such as with a yard and its gate. Nothing of it is saved.</summary>
/// <param name="shelf">The library.</param>
/// <param name="map">Draws the map.</param>
/// <param name="people">Who stands on it.</param>
/// <param name="file">The sizes.</param>
internal sealed class MapPage(PictureShelf shelf, MapPicture map, PeopleForScale people, EditorFile file)
{
    /// <summary>The action of the right mouse button in <c>input.json</c>.</summary>
    private const string TakeAwayAction = "takeAway";

    private const string PressAction = "press";
    private const float LineHeight = 26f;
    private const float ListPadding = 8f;
    private const int MostSets = 5;
    private const int MostPens = 9;
    private const float OutlineWidth = 2f;
    private const float GroundNameWidth = 64f;
    private const float GroundWidth = 290f;

    /// <summary>The ground that somebody chose, for each style.</summary>
    private readonly Dictionary<PictureStyle, string> chosenGrounds = [];

    private MapWish? wish;
    private BackgroundWork<MapFiles>? reading;
    private IReadOnlyList<MapPen> pens = [];
    private string[] penNames = [];
    private string[] setNames = [];
    private string[] groundNames = [];
    private int pen;
    private MapTile cursor = new((int)MapDrawing.Middle.X, (int)MapDrawing.Middle.Y);
    private MapTile? lastDrawn;
    private bool isTakingAway;
    private string note = "";

    /// <summary>The tab in which the map is open, or null when it is not.</summary>
    public EditorPage? Tab { get; private set; }

    /// <summary>What is drawn, with everything that can be taken back. It stays until the editor closes.</summary>
    public ChangeHistory<MapDrawing> History { get; } = new(MapDrawing.Yard);

    public MapPicture Map => map;

    public IReadOnlyList<MapPen> Pens => pens;

    public MapPen? Pen => pen < pens.Count ? pens[pen] : null;

    /// <summary>The tile that the keyboard draws on.</summary>
    public MapTile Cursor => cursor;

    /// <summary>The part of the map that can be seen.</summary>
    public MapWindow Window { get; private set; }

    public bool IsReading => reading is not null || (Tab is not null && people.IsReading);

    /// <summary>Says whether a picture can be tried on a map.</summary>
    public static bool IsFor(LibraryPicture picture, PictureContents? contents)
    {
        return contents?.Pieces is PicturePiecesFile pieces && (MapChoice.IsSet(picture.Card, pieces) || MapChoice.IsGround(picture.Card, pieces));
    }

    /// <summary>Opens the map with a set or a ground. What was drawn before is still there.</summary>
    /// <param name="tab">The tab that the picture is in.</param>
    /// <param name="picture">The picture.</param>
    public void Open(EditorPage tab, LibraryPicture picture)
    {
        Tab = tab;
        PictureStyle style = picture.Card.Style;
        bool isGround = picture.Card.Kind == PictureKind.Ground;

        if (isGround)
        {
            chosenGrounds[style] = picture.Name;
        }

        string? set = !isGround ? picture.Name : wish?.Style == style ? wish.Set : null;
        Read(new MapWish(style, tab == EditorPage.Reserved, set, chosenGrounds.GetValueOrDefault(style)));
    }

    /// <summary>Closes the map when it has a picture that is gone. What was drawn stays.</summary>
    public void Forget(string name)
    {
        foreach (PictureStyle style in chosenGrounds.Where(ground => ground.Value == name).Select(ground => ground.Key).ToArray())
        {
            chosenGrounds.Remove(style);
        }

        if (wish is null || (wish.Set != name && wish.Ground != name && map.Files?.Set.Picture.Name != name && map.Files?.Ground.Picture.Name != name))
        {
            return;
        }

        wish = null;
        reading = null;
        Tab = null;
    }

    /// <summary>Takes over the pictures that were read. Call it before the page is described.</summary>
    public void TakeOver()
    {
        if (Tab is not null)
        {
            people.Step();
        }

        if (reading is not { IsFinished: true })
        {
            return;
        }

        MapFiles? files = reading.Take(out string? problem);
        note = problem ?? "";
        reading = null;

        if (files is not null)
        {
            map.Use(files);
            FillLists(files);
        }
    }

    /// <summary>Describes the whole page.</summary>
    public void Show(ToolScreen screen, InputState input)
    {
        screen.BeginArea("map choices", AreaSide.Left, file.LibraryWidth, file.LeastAreaWidth);
        ShowChoices(screen);
        screen.EndArea();
        screen.BeginArea("map area", AreaSide.Rest);
        OwnControl? place = ShowMap(screen);
        ShowButtons(screen);
        screen.EndArea();

        if (place is OwnControl control)
        {
            bool isDrawing = DrawWithMouse(control, input);
            DrawWithKeys(screen, control);
            PaintTile(screen, control, input);

            // Everything until the button is let go is one change.
            if (!isDrawing)
            {
                History.Settle();
            }
        }

        map.Show(History.Current);
    }

    /// <summary>Draws the map into its picture. Call it before the picture of the window is drawn.</summary>
    public void Draw()
    {
        map.Draw();
    }

    public void Wait()
    {
        reading?.Wait();

        if (Tab is not null)
        {
            people.Wait();
        }
    }

    public void ReportState(GameState state)
    {
        state.Add("isOpen", Tab is not null);
        state.Add("set", map.Files?.Set.Picture.Name);
        state.Add("ground", map.Files?.Ground.Picture.Name);
        state.Add("pen", Pen?.Name);
        state.Add("cursor", new Vector2(cursor.Column, cursor.Row));
        state.Add("tilePixels", Window.TilePixels);
        state.Add("drawnTiles", History.Current.Count);
        state.Add("lastChange", History.UndoName);
        state.Add("note", note);
    }

    private void Read(MapWish newWish)
    {
        wish = newWish;
        (GameData data, LibraryPictures pictures) = (shelf.Data, shelf.Pictures);
        reading = new BackgroundWork<MapFiles>(() => MapFiles.Read(data, pictures, newWish));
    }

    /// <summary>Writes the lists once, because they show in every step. What was chosen for drawing stays chosen when it is there again.</summary>
    private void FillLists(MapFiles files)
    {
        string? mark = Pen is MapPen before ? before.Mark : MapDrawing.Fence;
        setNames = [.. files.Sets.Select(set => set.Picture.Card.Name)];
        groundNames = [.. files.Grounds.Select(ground => ground.Picture.Card.Name)];
        MapPen[] gates = files.Set.HasGate ? [new MapPen("Gate, shut", MapDrawing.GateShut), new MapPen("Gate, open", MapDrawing.GateOpen)] : [];
        pens =
        [
            new MapPen(files.Set.Picture.Card.Name, MapDrawing.Fence),
            .. gates,
            .. files.Ground.OtherGrounds.Select(role => new MapPen(DescribeRole(role), role)),
            new MapPen("Take away", null),
        ];
        penNames = [.. pens.Select(choice => choice.Name)];
        pen = Math.Max(0, pens.ToList().FindIndex(choice => choice.Mark == mark));
    }

    /// <summary>Makes words out of a name in a file, such as "Soft ground".</summary>
    private static string DescribeRole(string role)
    {
        return char.ToUpperInvariant(role[0]) + role[1..].Replace('-', ' ');
    }

    private void ShowChoices(ToolScreen screen)
    {
        if (screen.Button("Back to the library"))
        {
            Tab = null;
            return;
        }

        screen.Hint("Your map stays here until you close the program.");

        if (map.Files is not MapFiles files)
        {
            screen.Note(note);
            return;
        }

        screen.Heading("Fences and walls");
        int set = FindIndex(files.Sets, wish!.Set ?? files.Set.Picture.Name);

        if (screen.List("sets", setNames, ref set, FindHeight(setNames.Length, MostSets)))
        {
            Read(wish with { Set = files.Sets[set].Picture.Name, Ground = wish.Ground ?? files.Ground.Picture.Name });
        }

        screen.Heading("Draw on the map");
        screen.List("pens", penNames, ref pen, FindHeight(penNames.Length, MostPens));
        screen.Note("Hold the left mouse button to draw, and the right one to take away. The right piece for each side and corner is chosen for you.");
    }

    private static float FindHeight(int lines, int mostLines)
    {
        return (Math.Min(lines, mostLines) * LineHeight) + ListPadding;
    }

    private static int FindIndex(IReadOnlyList<MapChoice> choices, string name)
    {
        return choices.ToList().FindIndex(choice => choice.Picture.Name == name);
    }

    /// <summary>Shows the map. In the step in which the page opens there can be no room for it yet.</summary>
    private OwnControl? ShowMap(ToolScreen screen)
    {
        float height = screen.GetFreeHeight() - file.Map.RoomBelow;

        if (height <= 0f || screen.GetFreeWidth() <= 0f)
        {
            return null;
        }

        OwnControl place = screen.AddOwnControl("map", 0f, height);

        if (map.Files is not MapFiles files)
        {
            screen.PaintBox(place.Area, file.FindBackground(shelf.Pictures.FindByName(wish!.Set ?? wish.Ground!)!.Card));
            return null;
        }

        Window = MapWindow.Find(place.Area, files.IsPixelArt, files.PixelsPerTile, file.Map);
        cursor = Window.KeepInside(cursor);
        map.Paint(screen, Window);
        return place;
    }

    private void ShowButtons(ToolScreen screen)
    {
        HistoryButtons.Show(screen, History, canUseKeys: lastDrawn is null);
        screen.SameLine();
        screen.BeginDisabled(History.Current.Equals(MapDrawing.Empty));

        if (screen.Button("Clear"))
        {
            Replace("Clear", MapDrawing.Empty);
        }

        screen.Hint("Takes everything away. Undo brings it back.");
        screen.EndDisabled();
        screen.SameLine();
        screen.BeginDisabled(History.Current.Equals(MapDrawing.Yard));

        if (screen.Button("Yard with a gate"))
        {
            Replace("Yard with a gate", MapDrawing.Yard);
        }

        screen.Hint("Puts the yard there with which the page began. Undo brings yours back.");
        screen.EndDisabled();
        ShowGround(screen);
        screen.Note(note.Length > 0
            ? note
            : "With the keyboard, the arrows choose a tile, the space bar draws, and Delete takes away. Nothing of this map is saved.");
    }

    private void ShowGround(ToolScreen screen)
    {
        if (map.Files is not MapFiles files)
        {
            return;
        }

        int ground = FindIndex(files.Grounds, wish!.Ground ?? files.Ground.Picture.Name);
        screen.SameLine();
        screen.SetNextNameWidth(GroundNameWidth);
        screen.SetNextWidth(GroundWidth);

        if (screen.Choice("Ground", groundNames, ref ground))
        {
            string name = files.Grounds[ground].Picture.Name;
            chosenGrounds[wish.Style] = name;
            Read(wish with { Set = wish.Set ?? files.Set.Picture.Name, Ground = name });
        }

        screen.Hint("What is below everything. Its other grounds, such as a path, are in the list on the left.");
    }

    private void Replace(string name, MapDrawing drawing)
    {
        History.Change(name, drawing);
        History.Settle();
    }

    /// <summary>Draws from the tile of the last step to the one below the mouse, so that a fast hand leaves no gaps.</summary>
    /// <returns>Whether a button is still held.</returns>
    private bool DrawWithMouse(in OwnControl place, InputState input)
    {
        isTakingAway = input.IsDown(TakeAwayAction) && (isTakingAway || (place.IsHovered && input.WasPressed(TakeAwayAction)));
        bool isDrawing = place.IsHeld || (place.IsHovered && input.WasPressed(PressAction));

        if (!isDrawing && !isTakingAway)
        {
            lastDrawn = null;
            return false;
        }

        // Beside the map nothing is drawn, and coming back begins a new line.
        MapTile? tile = input.MousePosition is Vector2 mouse ? Window.FindTile(mouse) : null;

        if (tile is MapTile end)
        {
            string? mark = isDrawing ? Pen!.Mark : null;
            string name = mark is null ? "Take away" : Pen!.Name;

            foreach (MapTile next in (lastDrawn ?? end).GoTo(end))
            {
                History.Change(name, History.Current.With(next, mark));
            }

            cursor = end;
        }

        lastDrawn = tile;
        return true;
    }

    private void DrawWithKeys(ToolScreen screen, in OwnControl place)
    {
        if (!place.HasFocus || lastDrawn is not null)
        {
            return;
        }

        int across = (screen.WasKeyPressed(EditingKey.Right) ? 1 : 0) - (screen.WasKeyPressed(EditingKey.Left) ? 1 : 0);
        int up = (screen.WasKeyPressed(EditingKey.Up) ? 1 : 0) - (screen.WasKeyPressed(EditingKey.Down) ? 1 : 0);
        cursor = Window.KeepInside(new MapTile(cursor.Column + across, cursor.Row + up));

        if (place.WasClicked)
        {
            Replace(Pen!.Name, History.Current.With(cursor, Pen.Mark));
        }

        if (screen.WasKeyPressed(EditingKey.Delete) || screen.WasKeyPressed(EditingKey.Backspace))
        {
            Replace("Take away", History.Current.With(cursor, null));
        }
    }

    /// <summary>Paints a line around the tile on which the next click or key draws.</summary>
    private void PaintTile(ToolScreen screen, in OwnControl place, InputState input)
    {
        MapTile? pointed = place.IsHovered && input.MousePosition is Vector2 mouse ? Window.FindTile(mouse) : null;

        if ((pointed ?? (place.HasFocus ? cursor : null)) is not MapTile tile)
        {
            return;
        }

        ScreenArea area = Window.FindArea(tile).Intersect(Window.Area);
        float width = MathF.Max(1f, MathF.Round(OutlineWidth * screen.Scale));
        Color color = screen.Style.Colors.On;
        screen.PaintBox(area with { Height = width }, color);
        screen.PaintBox(area with { Top = area.Bottom - width, Height = width }, color);
        screen.PaintBox(area with { Width = width }, color);
        screen.PaintBox(area with { Left = area.Right - width, Width = width }, color);
    }
}
