// 261226_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Roads;

namespace Shvlchck.Games.Roadworks.Files;

/// <summary>A track and the file that it comes from.</summary>
/// <param name="FileName">Its file, such as <c>tracks/meadow-loop.json</c>. The best time of the track is kept under this name.</param>
/// <param name="File">What the file says.</param>
internal sealed record TrackEntry(string FileName, TrackFile File);

/// <summary>Reads the tracks and finds the mistakes in them that no schema can express.</summary>
internal static class TrackReader
{
    /// <summary>Reads all tracks. A mistake in any of them is found at the start, and not when the player chooses it.</summary>
    /// <exception cref="ShvlchckException">Thrown when a file is missing or a track has mistakes. It names all mistakes of the track.</exception>
    public static IReadOnlyList<TrackEntry> Read(GameData data, RoadsFile roads)
    {
        CheckBuildingSurfaces(roads);
        List<TrackEntry> tracks = [];

        foreach (string fileName in data.Read(TracksFile.FileName, TracksFile.Format).Tracks)
        {
            if (tracks.Any(track => track.FileName == fileName))
            {
                throw DataMistake.In(TracksFile.FileName, $"The track '{fileName}' is in the list more than once. Remove one of them.");
            }

            TrackFile file = data.Read(fileName, TrackFile.Format);
            Check(fileName, file, roads);
            tracks.Add(new TrackEntry(fileName, file));
        }

        return tracks;
    }

    private static void CheckBuildingSurfaces(RoadsFile roads)
    {
        foreach (string name in new[] { roads.Building.WallSurface, roads.Building.FenceSurface })
        {
            if (!roads.Surfaces.ContainsKey(name))
            {
                throw DataMistake.In(
                    RoadsFile.FileName,
                    $"There is no surface with the name '{name}'. There are: {string.Join(", ", roads.Surfaces.Keys)}.");
            }
        }
    }

    private static void Check(string fileName, TrackFile file, RoadsFile roads)
    {
        List<string> mistakes = [.. RoadChecks.FindMistakes(file.Road, roads.Building, [.. roads.Surfaces.Keys])];

        if (file.Road.Points.All(point => point.Name != file.Start.After))
        {
            mistakes.Add($"The start needs a point with the name '{file.Start.After}', and there is none.");
        }

        if (mistakes.Count > 0)
        {
            throw DataMistake.In(fileName, string.Join("\n", mistakes));
        }
    }
}
