// 261226_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Roads;

namespace Shvlchck.Games.Roadworks.Files;

/// <summary>The contents of a file in the folder <c>tracks</c>: a road to drive laps on.</summary>
internal sealed record TrackFile
{
    public static DataFormat<TrackFile> Format { get; } = new(
        "track", version: 1, "A track to drive laps on. One unit is one meter.", RoadworksJson.Default.TrackFile);

    [DataValue("The name on the screen.")]
    public required string Name { get; init; }

    [DataValue("Where the start line is.")]
    public required TrackStart Start { get; init; }

    [DataValue(
        "How many checkpoints there are, evenly spaced along the road. The start line is the first one. A lap counts only when the "
            + "car went through all of them in order, so use more of them where a shortcut is possible.",
        Minimum = 3,
        Maximum = 100)]
    public required int Checkpoints { get; init; }

    [DataValue("The road and the land beside it.")]
    public required RoadPlan Road { get; init; }
}

/// <summary>Where the start line of a track is.</summary>
internal sealed record TrackStart
{
    [DataValue("The name of a point of the road.")]
    public required string After { get; init; }

    [DataValue("How far after this point the line is, along the road.", Minimum = 0, Maximum = 10000)]
    public required float Meters { get; init; }
}
