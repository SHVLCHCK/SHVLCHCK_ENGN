// 270101_code
// 270101_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Editors.IMGEDTR;
using Shvlchck.Graphics;
using Shvlchck.MapViews;
using Shvlchck.PictureLibrary;
using Shvlchck.Tests.Shared;

namespace Shvlchck.IMGEDTR.Tests;

/// <summary>Trying a set of fences or walls on a small map, with the mouse and the keyboard.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class MapPageTests
{
    private const string TryIt = "Try it on a map";

    /// <summary>A place in the yard without anything around it.</summary>
    private static readonly MapTile Free = new(32, 30);

    public static TheoryData<string> Sets { get; } =
        ["wooden-fence", "hedge", "low-wall", "cartoon-wooden-fence", "cartoon-hedge", "cartoon-low-wall", "cartoon-high-wall"];

    /// <summary>Draws every way to go on with the keyboard, and compares it with the piece that has this name in the file.</summary>
    [Theory]
    [MemberData(nameof(Sets))]
    public void EverySetCanBeDrawnWithAllItsPieces(string name)
    {
        using TestEditor editor = Open(name);
        MapPage page = editor.Editor.Map;
        PicturePiecesFile file = page.Map.Files!.Set.Pieces;

        Assert.Equal(name, page.Map.Files.Set.Picture.Name);
        Assert.Equal(page.Map.Files.Set.Picture.Card.Style, page.Map.Files.Ground.Picture.Card.Style);

        for (int sides = 0; sides < MapFences.AllNames.Length; sides++)
        {
            editor.Click("Clear");
            editor.GiveKeyboardTo("map");
            DrawWithKeys(editor, Free);
            (bool Has, MapTile Tile)[] neighbors =
            [
                ((sides & 1) != 0, Free with { Row = Free.Row + 1 }),
                ((sides & 2) != 0, Free with { Column = Free.Column + 1 }),
                ((sides & 4) != 0, Free with { Row = Free.Row - 1 }),
                ((sides & 8) != 0, Free with { Column = Free.Column - 1 }),
            ];

            foreach ((bool _, MapTile tile) in neighbors.Where(neighbor => neighbor.Has))
            {
                DrawWithKeys(editor, tile);
            }

            AssertShows(page, Free, file, MapFences.AllNames[sides]);
        }
    }

    [Theory]
    [InlineData("wooden-fence")]
    [InlineData("cartoon-wooden-fence")]
    [InlineData("cartoon-high-wall")]
    public void AGateTurnsInAFenceThatGoesUp(string name)
    {
        using TestEditor editor = Open(name);
        MapPage page = editor.Editor.Map;
        PicturePiecesFile file = page.Map.Files!.Set.Pieces;
        MapTile inFront = new(30, 27);
        MapTile atTheSide = new(35, 30);
        AssertShows(page, inFront, file, "gate-shut");

        ChoosePen(editor, MapDrawing.GateShut);
        ClickTile(editor, atTheSide);
        AssertShows(page, atTheSide, file, "gate-side-shut");
        AssertShows(page, atTheSide with { Row = 31 }, file, "up-down");

        ChoosePen(editor, MapDrawing.GateOpen);
        ClickTile(editor, atTheSide);
        ClickTile(editor, inFront);
        AssertShows(page, atTheSide, file, "gate-side-open");
        AssertShows(page, inFront, file, "gate-open");
    }

    /// <summary>The gate itself is not forgotten, so it is there again with the next set that has one.</summary>
    [Fact]
    public void ASetWithoutAGateGoesOnWhereTheGateWas()
    {
        using TestEditor editor = Open("wooden-fence");
        MapPage page = editor.Editor.Map;
        ChooseInList(editor, "sets", ["down"], ["up"]);

        Assert.NotEqual("wooden-fence", page.Map.Files!.Set.Picture.Name);
        Assert.False(page.Map.Files.Set.HasGate);
        Assert.DoesNotContain(MapDrawing.GateShut, GetPens(page));
        AssertShows(page, new MapTile(30, 27), page.Map.Files.Set.Pieces, "right-left");

        ChooseSet(editor, "wooden-fence");
        AssertShows(page, new MapTile(30, 27), page.Map.Files.Set.Pieces, "gate-shut");
    }

    /// <summary>A fast hand moves over several tiles in one step, and everything until the button is let go is one change.</summary>
    [Fact]
    public void DraggingDrawsALineWithoutGapsThatIsOneChange()
    {
        using TestEditor editor = Open("wooden-fence");
        MapPage page = editor.Editor.Map;
        editor.Click("Clear");

        Drag(editor, "press", new MapTile(25, 32), new MapTile(34, 32), new MapTile(34, 28));
        Assert.Equal(14, page.History.Current.Count);
        Assert.Equal("Wooden fence", page.History.UndoName);
        AssertShows(page, new MapTile(34, 32), page.Map.Files!.Set.Pieces, "down-left");

        Drag(editor, "takeAway", new MapTile(27, 32), new MapTile(30, 32));
        Assert.Equal(10, page.History.Current.Count);
        Assert.Null(page.History.Current[28, 32]);
        AssertShows(page, new MapTile(26, 32), page.Map.Files.Set.Pieces, "left");
        AssertShows(page, new MapTile(31, 32), page.Map.Files.Set.Pieces, "right");

        editor.Click("Undo");
        Assert.Equal(14, page.History.Current.Count);
        AssertShows(page, new MapTile(28, 32), page.Map.Files.Set.Pieces, "right-left");
        editor.Click("Undo");
        Assert.Equal(0, page.History.Current.Count);
        Assert.Null(page.Map.FindThing(28, 32));
        editor.Click("Redo");
        editor.Click("Redo");
        Assert.Equal(10, page.History.Current.Count);
    }

    /// <summary>What begins beside the map draws nothing, also when the mouse comes over it.</summary>
    [Fact]
    public void OnlyWhatBeginsOnTheMapDraws()
    {
        using TestEditor editor = Open("wooden-fence");
        MapDrawing before = editor.Editor.Map.History.Current;
        Vector2 beside = editor.Get("pens").Area.Center;
        Vector2 on = FindPlace(editor, Free);

        editor.Play(Script($"move mouse to {beside.X} {beside.Y}\nhold takeAway for 2 steps\nmove mouse to {on.X} {on.Y}\nhold takeAway for 2 steps\nwait 1 step"));
        editor.Play(Script($"move mouse to {beside.X} {beside.Y}\nhold press for 2 steps\nmove mouse to {on.X} {on.Y}\nhold press for 2 steps\nwait 1 step"));

        Assert.Same(before, editor.Editor.Map.History.Current);
    }

    [Fact]
    public void TheKeyboardCanDoEverything()
    {
        using TestEditor editor = Open("wooden-fence");
        MapPage page = editor.Editor.Map;
        editor.GiveKeyboardTo("Clear");
        editor.PressKeys("enter");
        Assert.Equal(MapDrawing.Empty, page.History.Current);

        editor.GiveKeyboardTo("map");
        MapTile start = page.Cursor;
        editor.PressKeys("space", "right", "enter", "up", "space");
        Assert.Equal(3, page.History.Current.Count);
        AssertShows(page, start with { Column = start.Column + 1 }, page.Map.Files!.Set.Pieces, "up-left");

        editor.PressKeys("down", "delete");
        Assert.Equal(2, page.History.Current.Count);
        AssertShows(page, start, page.Map.Files.Set.Pieces, "alone");

        editor.Play("press key z with control\nwait 1 step");
        Assert.Equal(3, page.History.Current.Count);
        editor.Play("press key y with control\nwait 1 step");
        Assert.Equal(2, page.History.Current.Count);

        ChoosePen(editor, "path");
        editor.GiveKeyboardTo("map");
        editor.PressKeys("space");
        Assert.Equal("path", page.History.Current[page.Cursor.Column, page.Cursor.Row]);

        editor.GiveKeyboardTo("Yard with a gate");
        editor.PressKeys("enter");
        Assert.Equal(MapDrawing.Yard, page.History.Current);
        editor.GiveKeyboardTo("Back to the library");
        editor.PressKeys("enter");
        Assert.False(editor.Editor.IsMapOpen);
    }

    /// <summary>The arrows never lead to a tile that cannot be seen.</summary>
    [Theory]
    [InlineData("left")]
    [InlineData("right")]
    [InlineData("up")]
    [InlineData("down")]
    public void TheChosenTileStaysInSight(string key)
    {
        using TestEditor editor = Open("wooden-fence");
        editor.GiveKeyboardTo("map");
        editor.PressKeys([.. Enumerable.Repeat(key, 40)]);

        MapPage page = editor.Editor.Map;
        ScreenArea tile = page.Window.FindArea(page.Cursor);
        Assert.Equal(tile, tile.Intersect(page.Window.Area));
    }

    [Fact]
    public void TheMapStaysUntilTheEditorCloses()
    {
        using TestEditor editor = Open("wooden-fence");
        ClickTile(editor, Free);
        MapDrawing drawn = editor.Editor.Map.History.Current;
        Assert.NotEqual(MapDrawing.Yard, drawn);
        editor.Click("Back to the library");
        OpenFromLibrary(editor, "cartoon-hedge");

        Assert.Same(drawn, editor.Editor.Map.History.Current);
        Assert.Equal("cartoon-hedge", editor.Editor.Map.Map.Files!.Set.Picture.Name);
        AssertShows(editor.Editor.Map, Free, editor.Editor.Map.Map.Files.Set.Pieces, "alone");
    }

    [Fact]
    public void AGroundOpensTheMapTooAndItsOtherGroundsCanBeDrawn()
    {
        using TestEditor editor = Open("mill-ground");
        MapPage page = editor.Editor.Map;
        Assert.Equal("mill-ground", page.Map.Files!.Ground.Picture.Name);
        Assert.Contains("ditch", GetPens(page));

        editor.Click("Ground");
        editor.PressKeys("down", "enter");
        editor.FinishReading();
        string ground = page.Map.Files.Ground.Picture.Name;
        Assert.NotEqual("mill-ground", ground);

        editor.Click("Back to the library");
        editor.Search("hedge");
        OpenFromLibrary(editor, "hedge");
        Assert.Equal(ground, page.Map.Files.Ground.Picture.Name);
    }

    [Theory]
    [InlineData("red-house")]
    [InlineData("baker")]
    [InlineData("side-ground")]
    [InlineData("cartoon-grass-ground")]
    [InlineData("cartoon-well")]
    public void OtherPicturesHaveNoButton(string name)
    {
        using TestEditor editor = new();
        editor.Choose(editor.Editor.Library.FindByName(name)!);
        editor.FinishReading();

        Assert.Null(editor.Screen.FindControl(TryIt));
    }

    /// <summary>The map offers only what the tab shows, and the other tab still has its own page.</summary>
    [Fact]
    public void ReservedPicturesStayInTheirTab()
    {
        using TestEditor editor = Open("wooden-fence");
        MapFiles files = editor.Editor.Map.Map.Files!;
        Assert.All(files.Sets.Concat(files.Grounds), choice => Assert.False(choice.Picture.IsReserved));

        editor.OpenTab(EditorPage.Reserved);
        Assert.False(editor.Editor.IsMapOpen);
        Assert.Contains("honey-badger", editor.Found);
        editor.OpenTab(EditorPage.All);
        Assert.True(editor.Editor.IsMapOpen);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(400, 300)]
    [InlineData(500, 2160)]
    [InlineData(3840, 2160)]
    public void EverySizeOfTheWindowWorks(int width, int height)
    {
        using TestEditor editor = new(width: width, height: height);
        MapPage page = editor.Editor.Map;

        foreach (string name in new[] { "wooden-fence", "cartoon-high-wall" })
        {
            page.Open(EditorPage.All, editor.Editor.Library.FindByName(name)!);
            editor.FinishReading();
            editor.Play("wait 2 steps");
            Assert.Equal(name, page.Map.Files!.Set.Picture.Name);
        }
    }

    /// <summary>Pixel art grows only by whole numbers, and cartoons never get larger than they were drawn.</summary>
    [Theory]
    [InlineData(1030f, 560f, true, 64)]
    [InlineData(1030f, 560f, false, 70)]
    [InlineData(2060f, 1120f, true, 128)]
    [InlineData(2060f, 1120f, false, 96)]
    [InlineData(300f, 200f, true, 32)]
    [InlineData(300f, 200f, false, 20)]
    public void ATileHasTheRightSize(float width, float height, bool isPixelArt, int tilePixels)
    {
        MapSettings settings = new() { TilesWide = 14, TilesHigh = 8, RoomBelow = 0f };
        MapWindow window = MapWindow.Find(new ScreenArea(10f, 20f, width, height), isPixelArt, isPixelArt ? 32 : 96, settings);

        Assert.Equal(tilePixels, window.TilePixels);
        Assert.Equal(new ScreenArea(10f, 20f, width, height), window.Area);
        ScreenArea tile = window.FindArea(Free);
        Assert.Equal(Free, window.FindTile(tile.Center));
        Assert.Equal(Free with { Column = Free.Column - 1 }, window.FindTile(tile.Center - new Vector2(tilePixels, 0f)));
        Assert.Equal(Free with { Row = Free.Row - 1 }, window.FindTile(tile.Center + new Vector2(0f, tilePixels)));
    }

    [Fact]
    public void TheWayBetweenTwoTilesHasNoGaps()
    {
        MapTile[] way = [.. new MapTile(3, 9).GoTo(new MapTile(-4, 12))];

        Assert.Equal(11, way.Length);
        Assert.Equal((new MapTile(3, 9), new MapTile(-4, 12)), (way[0], way[^1]));
        Assert.All(way.Zip(way.Skip(1)), pair => Assert.Equal(1, Math.Abs(pair.First.Column - pair.Second.Column) + Math.Abs(pair.First.Row - pair.Second.Row)));
        Assert.Equal([new MapTile(1, 1)], new MapTile(1, 1).GoTo(new MapTile(1, 1)));
    }

    [Theory]
    [InlineData("map-100.png", 1280, 720, 1f, "wooden-fence")]
    [InlineData("map-200.png", 2560, 1440, 2f, "cartoon-wooden-fence")]
    public void ThePageLooksAsSaved(string fileName, int width, int height, float displayScale, string set)
    {
        using TestEditor editor = new(canDraw: true, width, height, displayScale);
        Image page = SavedPicture.Draw(() =>
        {
            OpenFromLibrary(editor, set);
            ChoosePen(editor, MapDrawing.GateOpen);
            ClickTile(editor, new MapTile(35, 30));
            return editor.TakeScreenshot();
        });

        SavedPicture.AssertLooksLike(fileName, page);
    }

    /// <summary>A window shows every step, also those in which another set or size takes the place of the one before.</summary>
    [Fact]
    public void EverySetCanBeDrawnOneAfterTheOther()
    {
        using TestEditor editor = new(canDraw: true);
        SavedPicture.Draw(editor.TakeScreenshot);
        MapPage page = editor.Editor.Map;
        editor.FinishReading();

        foreach (string name in Sets.Select(row => row.Data))
        {
            page.Open(EditorPage.All, editor.Editor.Library.FindByName(name)!);
            page.Wait();
            editor.Play("wait 1 step");
            SavedPicture.Draw(editor.TakeScreenshot);
            Assert.Equal(name, page.Map.Files!.Set.Picture.Name);
        }

        editor.Click("Clear");
        SavedPicture.Draw(editor.TakeScreenshot);
        editor.Click("Back to the library");
        SavedPicture.Draw(editor.TakeScreenshot);
    }

    private static TestEditor Open(string name)
    {
        TestEditor editor = new();
        OpenFromLibrary(editor, name);
        return editor;
    }

    private static void OpenFromLibrary(TestEditor editor, string name)
    {
        editor.Choose(editor.Editor.Library.FindByName(name)!);
        editor.FinishReading();
        editor.GiveKeyboardTo(TryIt);
        editor.Click(TryIt);
        editor.FinishReading();
        editor.Play("wait 2 steps");
        Assert.True(editor.Editor.IsMapOpen);
    }

    private static IEnumerable<string?> GetPens(MapPage page)
    {
        return page.Pens.Select(pen => pen.Mark);
    }

    /// <summary>Chooses what to draw with the arrows of the list.</summary>
    private static void ChoosePen(TestEditor editor, string mark)
    {
        editor.GiveKeyboardTo("pens");
        editor.PressKeys("home");
        editor.PressKeys([.. Enumerable.Repeat("down", GetPens(editor.Editor.Map).ToList().IndexOf(mark))]);
        Assert.Equal(mark, editor.Editor.Map.Pen!.Mark);
    }

    /// <summary>Goes to another line of a list: one further down, or one further up when the last one is chosen.</summary>
    private static void ChooseInList(TestEditor editor, string list, string[] keys, string[] otherKeys)
    {
        MapFiles before = editor.Editor.Map.Map.Files!;
        editor.GiveKeyboardTo(list);

        foreach (string[] tried in new[] { keys, otherKeys })
        {
            editor.PressKeys(tried);
            editor.FinishReading();

            if (!ReferenceEquals(before, editor.Editor.Map.Map.Files))
            {
                return;
            }
        }

        Assert.Fail($"Nothing else can be chosen in '{list}'.");
    }

    private static void ChooseSet(TestEditor editor, string name)
    {
        int index = editor.Editor.Map.Map.Files!.Sets.ToList().FindIndex(set => set.Picture.Name == name);
        editor.GiveKeyboardTo("sets");
        editor.PressKeys(["home", .. Enumerable.Repeat("down", index)]);
        editor.FinishReading();
        Assert.Equal(name, editor.Editor.Map.Map.Files!.Set.Picture.Name);
    }

    private static void DrawWithKeys(TestEditor editor, MapTile tile)
    {
        MapTile from = editor.Editor.Map.Cursor;
        editor.PressKeys(
        [
            .. Enumerable.Repeat(tile.Column > from.Column ? "right" : "left", Math.Abs(tile.Column - from.Column)),
            .. Enumerable.Repeat(tile.Row > from.Row ? "up" : "down", Math.Abs(tile.Row - from.Row)),
            "space",
        ]);
        Assert.Equal(tile, editor.Editor.Map.Cursor);
    }

    private static void ClickTile(TestEditor editor, MapTile tile)
    {
        editor.MoveTo(FindPlace(editor, tile));
        editor.Play("press press\nwait 1 step");
    }

    private static void Drag(TestEditor editor, string action, params MapTile[] tiles)
    {
        IEnumerable<string> lines = tiles.Select(tile => FindPlace(editor, tile)).Select(place => Script($"move mouse to {place.X} {place.Y}\nhold {action} for 2 steps"));
        editor.Play(string.Join('\n', lines) + "\nwait 1 step");
    }

    private static Vector2 FindPlace(TestEditor editor, MapTile tile)
    {
        return editor.Editor.Map.Window.FindArea(tile).Center;
    }

    private static string Script(FormattableString script)
    {
        return script.ToString(CultureInfo.InvariantCulture);
    }

    private static void AssertShows(MapPage page, MapTile tile, PicturePiecesFile file, string role)
    {
        PicturePiece piece = file.Pieces[role];
        MapThing? thing = page.Map.FindThing(tile.Column, tile.Row);
        Assert.Equal(new PicturePart { X = piece.X, Y = piece.Y, Width = piece.Width, Height = piece.Height }, thing?.Part);
    }
}
