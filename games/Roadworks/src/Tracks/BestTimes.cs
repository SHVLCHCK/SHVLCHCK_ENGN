// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Files;

namespace Shvlchck.Games.Roadworks.Tracks;

/// <summary>The player's shortest lap and shortest race on each track, which are still there after a restart.</summary>
/// <remarks>A track is known by the name of its file, so its name on the screen and its place in the menu can change.</remarks>
internal sealed class BestTimes
{
    private readonly SafePlayerFiles files;
    private readonly Dictionary<string, double> lapSecondsByTrack;
    private readonly Dictionary<(string Track, int Laps), double> raceSeconds = [];

    public BestTimes(SafePlayerFiles files)
    {
        this.files = files;
        BestTimesFile? file = files.Read(BestTimesFile.FileName, BestTimesFile.Format);
        lapSecondsByTrack = new Dictionary<string, double>(file?.Seconds ?? new Dictionary<string, double>(), StringComparer.Ordinal);

        foreach (BestRace race in file?.Races ?? [])
        {
            raceSeconds[(race.Track, race.Laps)] = race.Seconds;
        }
    }

    /// <summary>Gives the shortest lap in seconds, or null when there is none.</summary>
    /// <param name="trackFileName">The file of the track, such as <c>tracks/meadow-loop.json</c>.</param>
    public double? GetLap(string trackFileName)
    {
        return lapSecondsByTrack.TryGetValue(trackFileName, out double seconds) ? seconds : null;
    }

    /// <summary>Gives the shortest race in seconds, or null when the player finished none with this number of laps.</summary>
    public double? GetRace(string trackFileName, int laps)
    {
        return raceSeconds.TryGetValue((trackFileName, laps), out double seconds) ? seconds : null;
    }

    /// <summary>Keeps a lap time if it is the best one on its track.</summary>
    /// <returns>Whether it is. The first one always is.</returns>
    public bool OfferLap(string trackFileName, double seconds)
    {
        if (GetLap(trackFileName) <= seconds)
        {
            return false;
        }

        lapSecondsByTrack[trackFileName] = seconds;
        Save();
        return true;
    }

    /// <summary>Keeps the time of a race if it is the best one on its track with this number of laps.</summary>
    /// <returns>Whether it is. The first one always is.</returns>
    public bool OfferRace(string trackFileName, int laps, double seconds)
    {
        if (GetRace(trackFileName, laps) <= seconds)
        {
            return false;
        }

        raceSeconds[(trackFileName, laps)] = seconds;
        Save();
        return true;
    }

    private void Save()
    {
        BestRace[] races = [.. raceSeconds.Select(race => new BestRace { Track = race.Key.Track, Laps = race.Key.Laps, Seconds = race.Value })];
        files.Write(BestTimesFile.FileName, new BestTimesFile { Seconds = lapSecondsByTrack, Races = races }, BestTimesFile.Format);
    }
}
