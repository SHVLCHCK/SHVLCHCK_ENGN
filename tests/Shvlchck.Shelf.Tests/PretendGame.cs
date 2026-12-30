// 261228_code
// 261228_documentation
using Shvlchck.Tests.Shared;

namespace Shvlchck.Shelf.Tests;

/// <summary>What the new command would have made, as far as the shelf looks at it, with the real data files of Starter.</summary>
internal static class PretendGame
{
    private static readonly string StarterData = Path.Combine(SavedSchema.FindRepository(), "games/prototypes/Starter/src/data");

    public static void Make(string gameFolder)
    {
        string data = Path.Combine(gameFolder, "src", "data");
        Directory.CreateDirectory(Path.Combine(data, "fonts"));
        File.WriteAllText(Path.Combine(gameFolder, "engine-folder.txt"), "engine");

        foreach (string file in new[] { "game.json", "menus.json", "fonts/plain.json" })
        {
            File.Copy(Path.Combine(StarterData, file), Path.Combine(data, file));
        }
    }
}
