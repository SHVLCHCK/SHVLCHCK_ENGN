// 261226_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Files;

namespace Shvlchck.Roadworks.Tests;

/// <summary>Where the data for the tests is, and the numbers of the real game.</summary>
internal static class TestFiles
{
    /// <summary>A copy of the data of the real game.</summary>
    public static string GameFolder { get; } = Path.Combine(AppContext.BaseDirectory, "GameData");

    public static string RecordingsFolder { get; } = Path.Combine(AppContext.BaseDirectory, "Recordings");

    /// <summary>What the real game plays with.</summary>
    public static GameFiles Game { get; } = Read();

    private static GameFiles Read()
    {
        using GameData data = GameData.OpenFolder(GameFolder);
        return GameFiles.Read(data);
    }
}
