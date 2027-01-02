// 270101_code
// 270101_documentation
using Shvlchck.Editors.SFXEDTR.Manual;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;

namespace Shvlchck.Editors.IMGEDTR.Manual;

/// <summary>A picture of the manual and how to take it.</summary>
/// <param name="File">Its file in the folder of the manual.</param>
/// <param name="Look">Uses the editor and looks at it.</param>
internal sealed record ManualPicture(string File, Func<Pixels> Look)
{
    public static IReadOnlyList<ManualPicture> All { get; } =
    [
        new("Library.png", TakeLibrary),
        new("Copy.png", TakeCopying),
        new("Stand-In.png", TakeSwapping),
        new("Colors.png", TakeColors),
        new("Map.png", TakeMap),
        new("Add.png", TakeAdding),
        new("Sort.png", TakeSorting),
    ];

    public byte[] Take()
    {
        return PngFile.Write(Look());
    }

    private static Pixels TakeLibrary()
    {
        using Studio studio = new();
        studio.Write("search", "house");
        studio.Choose("red-house");
        return studio.LookAt("search", "kinds", "Red house", "large picture").Pixels;
    }

    private static Pixels TakeCopying()
    {
        using SmallGame game = new();
        using Studio studio = new();
        studio.Choose("red-house");
        studio.Play($"answer gameFolder with {game.Folder}\nwait 2 steps");
        return CutRightSide(studio, studio.LookAt("Game", "Another folder", "Copy"));
    }

    private static Pixels TakeSwapping()
    {
        using SmallGame game = new();
        using Studio studio = new();
        studio.Choose("smith");
        studio.Play($"answer gameFolder with {game.Folder}\nwait 2 steps");
        return CutRightSide(studio, studio.LookAt("stand-ins", "Swap it in"));
    }

    private static Pixels TakeColors()
    {
        using Studio studio = new();
        studio.Choose("red-house");
        studio.Press("Change colors");
        studio.Press("Roof");
        studio.Write("Value", "#2f5fb0");
        studio.Play("press key escape\nwait 2 steps");
        studio.Write("New name", "House with a blue roof");
        studio.Write("It shows", "A small house with a blue roof.");
        return studio.LookAt("Roof", "Tones", "Undo", "New name", "Save as a new picture").Pixels;
    }

    private static Pixels TakeMap()
    {
        using Studio studio = new();
        studio.Choose("wooden-fence");
        studio.Press("Try it on a map");

        // A second, smaller yard beside the first one.
        MapTile[] way = [new(37, 28), new(37, 29), new(37, 30), new(38, 30), new(39, 30), new(39, 29), new(39, 28), new(38, 28), new(37, 28)];
        studio.Drag(way.Select(tile => studio.Editor.Map.Window.FindArea(tile).Center));
        return studio.LookAt("sets", "pens", "map", "Ground").Pixels;
    }

    private static Pixels TakeAdding()
    {
        // A house that is no longer in the library stands for the picture that somebody drew.
        string folder = Directory.CreateTempSubdirectory("imgedtr-manual-").FullName;
        string file = Path.Combine(folder, "house-by-the-sea.png");
        System.IO.File.Copy(Path.Combine(ManualFolder.Editor, "src/data/pictures/blue-house/blue-house.png"), file);

        try
        {
            using SmallLibrary library = new();
            using Studio studio = new(library.Data);
            studio.Play($"drop file {file}\nwait 2 steps");
            return studio.LookAt("Name", "What it is", "Village", "Add to the library").Pixels;
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static Pixels TakeSorting()
    {
        using SmallLibrary library = new("blue-house", "mill-sails", "cartoon-toad");
        using Studio studio = new(library.Data);
        studio.GiveKeyboardTo("pages");
        studio.Play("press key right\npress key right\nwait 2 steps");
        studio.Choose("blue-house");
        return studio.LookAt("Keep", "Redo", "Remove").Pixels;
    }

    private static Pixels CutRightSide(Studio studio, Sheet sheet)
    {
        ScreenArea picture = studio.Find("large picture");
        const float Around = 14f;
        return sheet.Cut(ScreenArea.FromSides(picture.Left - Around, picture.Top - Around, 1280f, 720f));
    }
}
