// 261231_code
// 261231_documentation
using System.Numerics;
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

    /// <summary>The name of the icon in the data folder. The export command puts it into the program.</summary>
    public const string IconName = "icon.png";

    /// <summary>The export command needs an icon of this many pixels in each direction.</summary>
    private const int IconSize = 1024;

    private const int IconTimesLarger = 2;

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

        DrawIcon(textFiles).SavePng(Path.Combine(dataFolder, IconName));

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
    /// Draws the icon of the program: a clod in the light of a lamp. It is drawn half as large and then enlarged, because drawing
    /// takes four times as long in twice the size, and an icon is nearly always seen small.
    /// </summary>
    /// <param name="textFiles">The folder <c>art</c> of the game.</param>
    public static Image DrawIcon(GameData textFiles)
    {
        CartoonColorsFile colors = textFiles.Read(CartoonColorsFile.FileName, CartoonColorsFile.Format);
        CartoonFigure figure = CartoonFigure.Load(textFiles, "icon.json", colors);
        Image drawn = DrawThing(figure.File, figure.Pieces.Values.Single());
        Image icon = new(IconSize, IconSize);
        float left = (drawn.Width - (IconSize / IconTimesLarger)) / 2f;
        float top = (drawn.Height - (IconSize / IconTimesLarger)) / 2f;

        for (int y = 0; y < IconSize; y++)
        {
            for (int x = 0; x < IconSize; x++)
            {
                icon.SetPixel(x, y, MixPixels(drawn, left + ((x + 0.5f) / IconTimesLarger) - 0.5f, top + ((y + 0.5f) / IconTimesLarger) - 0.5f));
            }
        }

        return icon;
    }

    /// <summary>Mixes the four pixels around a place, each as much as it is near and can be seen.</summary>
    private static Color MixPixels(Image picture, float x, float y)
    {
        int left = (int)MathF.Floor(x);
        int top = (int)MathF.Floor(y);
        Vector3 colors = Vector3.Zero;
        float alpha = 0f;

        for (int corner = 0; corner < 4; corner++)
        {
            int column = left + (corner % 2);
            int row = top + (corner / 2);

            if (column < 0 || row < 0 || column >= picture.Width || row >= picture.Height)
            {
                continue;
            }

            Color color = picture.GetPixel(column, row);
            float share = (1f - MathF.Abs(x - column)) * (1f - MathF.Abs(y - row)) * color.Alpha;
            colors += new Vector3(color.Red, color.Green, color.Blue) * share;
            alpha += share;
        }

        return alpha > 0f ? new Color(colors.X / alpha, colors.Y / alpha, colors.Z / alpha, alpha) : default;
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
        return sheet.Describe("../../../../../../schemas/jointed-figure.schema.json");
    }
}
