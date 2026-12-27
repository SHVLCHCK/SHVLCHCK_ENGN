// 261226_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Files;

namespace Shvlchck.Games.Roadworks.Tracks;

/// <summary>The player's shortest lap on each track, which is still there after a restart.</summary>
/// <remarks>A track is known by the name of its file, so its name on the screen and its place in the menu can change.</remarks>
internal sealed class BestTimes
{
    private readonly SafePlayerFiles files;
    private readonly Dictionary<string, double> secondsByTrack;

    public BestTimes(SafePlayerFiles files)
    {
        this.files = files;
        BestTimesFile? file = files.Read(BestTimesFile.FileName, BestTimesFile.Format);
        secondsByTrack = new Dictionary<string, double>(file?.Seconds ?? new Dictionary<string, double>(), StringComparer.Ordinal);
    }

    /// <summary>Gives the shortest lap in seconds, or null when there is none.</summary>
    /// <param name="trackFileName">The file of the track, such as <c>tracks/meadow-loop.json</c>.</param>
    public double? Get(string trackFileName)
    {
        return secondsByTrack.TryGetValue(trackFileName, out double seconds) ? seconds : null;
    }

    /// <summary>Keeps a lap time if it is the best one on its track.</summary>
    /// <returns>Whether it is. The first one always is.</returns>
    public bool Offer(string trackFileName, double seconds)
    {
        if (Get(trackFileName) <= seconds)
        {
            return false;
        }

        secondsByTrack[trackFileName] = seconds;
        files.Write(BestTimesFile.FileName, new BestTimesFile { Seconds = secondsByTrack }, BestTimesFile.Format);
        return true;
    }
}
