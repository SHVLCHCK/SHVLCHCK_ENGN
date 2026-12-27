// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Files;

namespace Shvlchck.TurnedEarth.Tests;

/// <summary>Where the data for the tests is, and the numbers of the real game.</summary>
internal static class TestFiles
{
    public const string DayMap = "battles/test-map.json";
    public const string NightMap = "battles/test-night.json";
    public const string DenMap = "battles/test-den.json";
    public const string BurrowMap = "battles/burrow.json";

    /// <summary>A copy of the data of the real game.</summary>
    public static string GameFolder { get; } = Path.Combine(AppContext.BaseDirectory, "GameData");

    /// <summary>What the real game plays with, on a small map by day. Tests that need every tile in sight use it.</summary>
    public static GameFiles Game { get; } = Read(GameFolder);

    /// <summary>A map by night with everybody, hidden areas and holes.</summary>
    public static GameFiles Night { get; } = Read(GameFolder, NightMap);

    /// <summary>The battle against the badger.</summary>
    public static GameFiles Den { get; } = Read(GameFolder, DenMap);

    /// <summary>The last battle of the game, against the badger.</summary>
    public static GameFiles Burrow { get; } = Read(GameFolder, BurrowMap);

    public static GameFiles Read(string folder, string battleName = DayMap)
    {
        using GameData data = GameData.OpenFolder(folder);
        return GameFiles.Read(data, battleName);
    }
}
