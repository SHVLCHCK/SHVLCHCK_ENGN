// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Files;

namespace Shvlchck.TurnedEarth.Tests;

/// <summary>Where the data for the tests is, and the numbers of the real game.</summary>
internal static class TestFiles
{
    /// <summary>A copy of the data of the real game.</summary>
    public static string GameFolder { get; } = Path.Combine(AppContext.BaseDirectory, "GameData");

    /// <summary>What the real game plays with.</summary>
    public static GameFiles Game { get; } = Read(GameFolder);

    public static GameFiles Read(string folder)
    {
        using GameData data = GameData.OpenFolder(folder);
        return GameFiles.Read(data);
    }
}
