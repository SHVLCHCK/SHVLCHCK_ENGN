// 261227_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.PixelArt.Figures;
using Shvlchck.PixelArt.People;
using Shvlchck.PixelArt.Scenery;

namespace Shvlchck.PixelArt;

/// <summary>
/// Draws everything that the text files of a game seen from above describe, and saves it in the data folder of the game. The person who
/// is played is in <c>art/hero</c>, everybody else in <c>art/figures</c> and the landscapes in <c>art/world</c>.
/// </summary>
internal static class GameArt
{
    /// <summary>Draws and saves all pictures, and the files that say where each one is.</summary>
    /// <param name="gameFolder">The folder of the game, such as <c>games/prototypes/ActionRoguelite</c>.</param>
    /// <returns>The data folder with the pictures.</returns>
    /// <exception cref="ShvlchckException">Thrown when a text file has a mistake.</exception>
    public static string Save(string gameFolder)
    {
        string dataFolder = Path.Combine(gameFolder, "src", "data");
        Directory.CreateDirectory(Path.Combine(dataFolder, "art"));
        Directory.CreateDirectory(Path.Combine(dataFolder, "animations"));
        Directory.CreateDirectory(Path.Combine(dataFolder, "world"));

        SaveSheets(dataFolder, Draw(gameFolder, "hero", PersonSheets.Draw).Sheets);
        SaveSheets(dataFolder, Draw(gameFolder, "figures", FigureSheets.Draw));
        SaveWorld(dataFolder, Draw(gameFolder, "world", WorldArt.Draw));
        return dataFolder;
    }

    private static T Draw<T>(string gameFolder, string folder, Func<GameData, T> draw)
    {
        using GameData textFiles = GameData.OpenFolder(Path.Combine(gameFolder, "art", folder));
        return draw(textFiles);
    }

    private static void SaveSheets(string dataFolder, IReadOnlyDictionary<string, MotionSheet> sheets)
    {
        foreach ((string name, MotionSheet sheet) in sheets)
        {
            sheet.Picture.SavePng(Path.Combine(dataFolder, "art", $"{name}.png"));
            File.WriteAllText(Path.Combine(dataFolder, "animations", $"{name}.json"), AnimationText.Write(sheet, name));
        }
    }

    private static void SaveWorld(string dataFolder, WorldArt art)
    {
        art.Grounds.Picture.SavePng(Path.Combine(dataFolder, "art", "grounds.png"));
        art.Things.Picture.SavePng(Path.Combine(dataFolder, "art", "things.png"));
        File.WriteAllText(Path.Combine(dataFolder, "world", "grounds.json"), WorldText.Write(art.Grounds));
        File.WriteAllText(Path.Combine(dataFolder, "world", "things.json"), WorldText.Write(art.Things));
    }
}
