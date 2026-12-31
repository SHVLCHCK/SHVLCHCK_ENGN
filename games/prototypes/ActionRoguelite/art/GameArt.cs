// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Art.Cartoon;
using Shvlchck.Games.ActionRoguelite.Art.Textures;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Art;

/// <summary>Draws all pictures of the game from the text files in its folder <c>art</c>, and saves them in its data folder.</summary>
internal static class GameArt
{
    /// <summary>
    /// So many bytes may the pictures of one figure need on the graphics card, with their smaller copies. More sides and pictures are quickly added, and
    /// nobody sees how much memory they need, so the tests check it.
    /// </summary>
    public const int MostBytesOfAFigure = 8 * 1024 * 1024;

    /// <summary>So many bytes may the figures need together, because the game loads all of them at its start.</summary>
    public const int MostBytesOfAllFigures = 64 * 1024 * 1024;

    /// <summary>So many figures are drawn at the same time. More would leave nothing of the computer for others.</summary>
    private const int FiguresAtOnce = 4;

    /// <summary>The figures. Each has a text file in <c>art/figures</c>.</summary>
    public static IReadOnlyList<string> FigureNames { get; } =
    [
        "heroine", "clod", "big-clod", "rat", "boar", "toad", "lantern-mole", "landlord",
        "visitor", "villager-baker", "villager-smith", "villager-beekeeper", "villager-grandmother",
    ];

    /// <summary>
    /// The files with everything that has only one side: chests and signs in the first, the pictures of the upgrades, the jars and what flies in the second, and
    /// the things that lie in a bag in the third.
    /// </summary>
    private static readonly string[] ThingsFileNames = ["things.json", "upgrades.json", "bag.json"];

    /// <summary>Draws and saves everything.</summary>
    /// <param name="gameFolder">The folder of the game.</param>
    /// <exception cref="ShvlchckException">Thrown when a text file has a mistake.</exception>
    public static void Save(string gameFolder)
    {
        string dataFolder = Path.Combine(gameFolder, "src", "data");
        Directory.CreateDirectory(Path.Combine(dataFolder, "figures"));
        Directory.CreateDirectory(Path.Combine(dataFolder, "surfaces"));
        Directory.CreateDirectory(Path.Combine(dataFolder, "things"));

        using GameData textFiles = GameData.OpenFolder(Path.Combine(gameFolder, "art"));

        // Drawing a figure from all sides takes seconds, so several are drawn at the same time.
        Parallel.ForEach(FigureNames, new ParallelOptions { MaxDegreeOfParallelism = FiguresAtOnce }, name =>
        {
            using GameData ownTextFiles = GameData.OpenFolder(Path.Combine(gameFolder, "art"));
            CartoonSheet sheet = DrawFigure(ownTextFiles, name);
            sheet.Picture.SavePng(Path.Combine(dataFolder, "figures", $"{name}.png"));
            File.WriteAllText(Path.Combine(dataFolder, "figures", $"{name}.json"), DescribeFigure(sheet));
        });

        foreach ((string name, Image picture) in DrawSurfaces(textFiles))
        {
            picture.SavePng(Path.Combine(dataFolder, "surfaces", $"{name}.png"));
        }

        foreach ((string name, Image picture) in DrawThings(textFiles))
        {
            picture.SavePng(Path.Combine(dataFolder, "things", $"{name}.png"));
        }
    }

    /// <summary>
    /// Draws everything that has only one side, such as chests and signs. Unlike the pieces of a figure, each is one picture with the line around it.
    /// </summary>
    /// <param name="textFiles">The folder <c>art</c> of the game.</param>
    public static IReadOnlyDictionary<string, Image> DrawThings(GameData textFiles)
    {
        CartoonColorsFile colors = textFiles.Read(CartoonColorsFile.FileName, CartoonColorsFile.Format);
        return ThingsFileNames
            .Select(name => CartoonFigure.Load(textFiles, name, colors))
            .SelectMany(things => things.Pieces.Select(piece => (Name: piece.Key, Image: DrawThing(things.File, piece.Value))))
            .ToDictionary(thing => thing.Name, thing => thing.Image);
    }

    private static Image DrawThing(CartoonFigureFile file, CartoonPiece piece)
    {
        (CartoonPicture inside, CartoonPicture line) = new CartoonPainter(file, piece, piece.Entry.Around[0], piece.Entry.Above[0]).Draw();
        return line.Cover(inside).Image;
    }

    /// <summary>Draws all pieces of one figure from all sides.</summary>
    /// <param name="textFiles">The folder <c>art</c> of the game.</param>
    /// <param name="name">Its name.</param>
    public static CartoonSheet DrawFigure(GameData textFiles, string name)
    {
        CartoonColorsFile colors = textFiles.Read(CartoonColorsFile.FileName, CartoonColorsFile.Format);
        return CartoonSheet.Draw(CartoonFigure.Load(textFiles, $"figures/{name}.json", colors), $"figures/{name}.png");
    }

    /// <summary>Draws the ground and the walls of the rooms.</summary>
    /// <param name="textFiles">The folder <c>art</c> of the game.</param>
    public static IReadOnlyDictionary<string, Image> DrawSurfaces(GameData textFiles)
    {
        SurfacesFile file = textFiles.Read(SurfacesFile.FileName, SurfacesFile.Format);
        Dictionary<string, Image> pictures = [];

        foreach ((string name, EarthSurface earth) in file.Earth)
        {
            pictures.Add(name, SurfacePainter.Draw(earth, file.Size));
        }

        foreach ((string name, WallSurface wall) in file.Walls)
        {
            pictures.Add(name, SurfacePainter.Draw(wall, file.Size));
        }

        foreach ((string name, PanelSurface panel) in file.Panels)
        {
            pictures.Add(name, SurfacePainter.Draw(panel, file.Size));
        }

        return pictures;
    }

    /// <summary>Gives the text of the file that belongs to a picture.</summary>
    public static string DescribeFigure(CartoonSheet sheet)
    {
        return sheet.Describe("../../schemas/jointed-figure.schema.json");
    }
}
