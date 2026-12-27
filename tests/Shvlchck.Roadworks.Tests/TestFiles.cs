// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Tracks;

namespace Shvlchck.Roadworks.Tests;

/// <summary>Where the data for the tests is, and the numbers of the real game.</summary>
internal static class TestFiles
{
    /// <summary>A copy of the data of the real game.</summary>
    public static string GameFolder { get; } = Path.Combine(AppContext.BaseDirectory, "GameData");

    public static string RecordingsFolder { get; } = Path.Combine(AppContext.BaseDirectory, "Recordings");

    /// <summary>What the real game plays with.</summary>
    public static GameFiles Game { get; } = Read();

    /// <summary>Builds a track with the numbers of the real game.</summary>
    public static Track CreateTrack(TrackEntry entry)
    {
        return new Track(entry, Game.Roads, Game.Rules, Game.Scenery, Game.Look.Backdrop);
    }

    private static GameFiles Read()
    {
        using GameData data = GameData.OpenFolder(GameFolder);
        return GameFiles.Read(data);
    }
}
