// 261226_code
// 261226_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.Roadworks.Files;

/// <summary>The contents of <c>best-times.json</c>, which is kept for the player.</summary>
internal sealed record BestTimesFile
{
    public const string FileName = "best-times.json";

    public static DataFormat<BestTimesFile> Format { get; } = new(
        "best-times", version: 1, "The best lap times of a player.", RoadworksJson.Default.BestTimesFile);

    [DataValue("The shortest lap on each track, in seconds, by the name of the track's file.", Minimum = 0)]
    public required IReadOnlyDictionary<string, double> Seconds { get; init; }
}
