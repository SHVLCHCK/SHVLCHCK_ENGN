// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Races;
using Shvlchck.RaceViews;
using Shvlchck.Roads;
using Shvlchck.Roadsides;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>The contents of <c>race-track.json</c>: what the road of <c>drive.json</c> needs for a race.</summary>
internal sealed record RaceTrackFile
{
    public const string FileName = "race-track.json";

    public static DataFormat<RaceTrackFile> Format { get; } = new(
        "race-track", version: 1, "What a road needs for a race.", RaceTrackJson.Default.RaceTrackFile);

    [DataValue("The start line and the checkpoints.")]
    public required TrackSettings Track { get; init; }

    [DataValue("What stands beside the road.")]
    public required RoadsidePlan Roadside { get; init; }

    [DataValue("The color of each kind of thing beside the road.")]
    public required IReadOnlyDictionary<string, Color> Colors { get; init; }

    [DataValue("The map of the track.")]
    public required TrackMapLook Map { get; init; }

    [DataValue("The dial for the speed.")]
    public required SpeedDialLook Dial { get; init; }

    [DataValue("The words of the race.")]
    public required RaceSignsLook Signs { get; init; }

    /// <summary>Reads the file, and finds what is wrong with the things beside the road before they are placed.</summary>
    public static RaceTrackFile Load(GameData data, RoadPlan road, IReadOnlyCollection<string> surfaces)
    {
        RaceTrackFile file = data.Read(FileName, Format);
        IReadOnlyList<string> mistakes = RoadsidePlanner.FindMistakes(file.Roadside, road, surfaces);

        if (mistakes.Count > 0)
        {
            throw new ShvlchckException("RACE1", $"{FileName}: {string.Join(Environment.NewLine, mistakes)}");
        }

        return file;
    }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(RaceTrackFile))]
internal sealed partial class RaceTrackJson : JsonSerializerContext;
