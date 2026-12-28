// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.WellSpoken.Files;

namespace Shvlchck.WellSpoken.Tests;

/// <summary>The real files of the game.</summary>
internal static class TestFiles
{
    public static string GameFolder { get; } = Path.Combine(AppContext.BaseDirectory, "GameData");

    public static GameFiles Game { get; } = Read(GameFolder);

    public static GameFiles Read(string folder)
    {
        using GameData data = GameData.OpenFolder(folder);
        return GameFiles.Read(data);
    }
}
