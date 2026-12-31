// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Art.Cartoon;
using Shvlchck.Games.ActionRoguelite.Art.Textures;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Art;

/// <summary>Draws all pictures of the game from the text files in its folder <c>art</c>, and saves them in its data folder.</summary>
internal static class GameArt
{
    /// <summary>The figures. Each has a text file in <c>art/figures</c>.</summary>
    public static IReadOnlyList<string> FigureNames { get; } = ["heroine", "clod"];

    /// <summary>Draws and saves everything.</summary>
    /// <param name="gameFolder">The folder of the game.</param>
    /// <exception cref="ShvlchckException">Thrown when a text file has a mistake.</exception>
    public static void Save(string gameFolder)
    {
        string dataFolder = Path.Combine(gameFolder, "src", "data");
        Directory.CreateDirectory(Path.Combine(dataFolder, "figures"));
        Directory.CreateDirectory(Path.Combine(dataFolder, "surfaces"));

        using GameData textFiles = GameData.OpenFolder(Path.Combine(gameFolder, "art"));

        foreach (string name in FigureNames)
        {
            CartoonSheet sheet = DrawFigure(textFiles, name);
            sheet.Picture.SavePng(Path.Combine(dataFolder, "figures", $"{name}.png"));
            File.WriteAllText(Path.Combine(dataFolder, "figures", $"{name}.json"), DescribeFigure(sheet, name));
        }

        foreach ((string name, Image picture) in DrawSurfaces(textFiles))
        {
            picture.SavePng(Path.Combine(dataFolder, "surfaces", $"{name}.png"));
        }
    }

    /// <summary>Draws one figure from all sides.</summary>
    /// <param name="textFiles">The folder <c>art</c> of the game.</param>
    /// <param name="name">Its name.</param>
    public static CartoonSheet DrawFigure(GameData textFiles, string name)
    {
        CartoonColorsFile colors = textFiles.Read(CartoonColorsFile.FileName, CartoonColorsFile.Format);
        return CartoonSheet.Draw(CartoonFigure.Load(textFiles, $"figures/{name}.json", colors));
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

        return pictures;
    }

    /// <summary>Gives the text of the file that belongs to a picture.</summary>
    public static string DescribeFigure(CartoonSheet sheet, string name)
    {
        return sheet.Describe($"figures/{name}.png", "../../schemas/figure-picture.schema.json");
    }
}
