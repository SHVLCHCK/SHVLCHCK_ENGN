// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.ChaseCameras;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Menus;
using Shvlchck.Races;
using Shvlchck.RaceViews;
using Shvlchck.Roads;
using Shvlchck.Roadsides;

namespace Shvlchck.Games.Spaces.Racing.ARace;

/// <summary>
/// The contents of <c>placeholder_track.json</c>. The rules and the computer drivers are in <c>placeholder_race.json</c>, how the cars drive
/// is in <c>placeholder_car.json</c>, and the lists of the best times are in <c>placeholder_records.json</c>.
/// </summary>
internal sealed record RaceFile
{
    public const string FileName = "racing/a-race/placeholder_track.json";
    public const string RaceFileName = "racing/a-race/placeholder_race.json";
    public const string CarFileName = "racing/a-race/placeholder_car.json";
    public const string RecordsFileName = "racing/a-race/placeholder_records.json";

    public static DataFormat<RaceFile> Format { get; } = new(
        "a-race", version: 1, "A track with what stands beside it, and everything that is shown in a race.", RaceJson.Default.RaceFile);

    [DataValue("How fast things fall.", Minimum = 1, Maximum = 100)]
    public required float Gravity { get; init; }

    [DataValue("The start line and the checkpoints.")]
    public required TrackSettings Track { get; init; }

    [DataValue("The road and the land around it.")]
    public required RoadPlan Road { get; init; }

    [DataValue("The sizes of everything that is built.")]
    public required RoadBuildSettings Building { get; init; }

    [DataValue("What the road, the ground and the walls can be made of.")]
    public required IReadOnlyDictionary<string, RoadSurface> Surfaces { get; init; }

    [DataValue("How much darker every second piece of the edges and walls is. It shows the speed.", Minimum = 0, Maximum = 1)]
    public required float DarkPieces { get; init; }

    [DataValue("What stands beside the road.")]
    public required RoadsidePlan Roadside { get; init; }

    [DataValue("The color of each kind of thing beside the road. All are blocks.")]
    public required IReadOnlyDictionary<string, Color> ThingColors { get; init; }

    [DataValue("The color of the wheels.")]
    public required Color Wheels { get; init; }

    [DataValue("How the camera follows the player's car.")]
    public required ChaseCameraSettings Camera { get; init; }

    [DataValue("The map of the track.")]
    public required TrackMapLook Map { get; init; }

    [DataValue("The dial for the speed.")]
    public required SpeedDialLook Dial { get; init; }

    [DataValue("The words of the race: the place, the lap, the countdown and the warnings.")]
    public required RaceSignsLook Signs { get; init; }

    [DataValue("The page after a race. In its heading, {place} is the player's place, and {cars} is how many cars there are.")]
    public required ResultsScreen ResultsPage { get; init; }

    [DataValue("The name of its list with everybody in this race.")]
    public required string ThisRaceName { get; init; }

    [DataValue("The name of its list with the best times for whole races.")]
    public required string BestRacesName { get; init; }

    [DataValue("The name of its list with the best times for single laps.")]
    public required string BestLapsName { get; init; }

    [DataValue("What stands there for a car that was not at the finish.")]
    public required string NoTimeText { get; init; }

    [DataValue("What stands beside a time that is new in a list.")]
    public required string NewTimeText { get; init; }

    [DataValue("The sound for each number of the countdown.", FileExtension = ".wav")]
    public required string CountSound { get; init; }

    [DataValue("The sound at the start and after each lap.", FileExtension = ".wav")]
    public required string LapSound { get; init; }

    [DataValue("The sound when the player's car hits something.", FileExtension = ".wav")]
    public required string HitSound { get; init; }

    [DataValue("How hard a hit has to be at least to be heard.", Minimum = 0, Maximum = 100)]
    public required float SoftestHit { get; init; }

    [DataValue("The line at the top. {level} is the name of the level of the computer drivers.")]
    public required string TopText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {use}, become keys.")]
    public required string HelpText { get; init; }

    [DataValue("The line at the bottom after the player's finish, while others still drive.")]
    public required string FinishedText { get; init; }

    /// <summary>Reads the file, and finds what is wrong with the road and the things beside it before they are built.</summary>
    /// <exception cref="ShvlchckException">Thrown when the file, the road or the things have mistakes.</exception>
    public static RaceFile Load(GameData data)
    {
        RaceFile file = data.Read(FileName, Format);
        IReadOnlyCollection<string> surfaces = [.. file.Surfaces.Keys];
        string[] mistakes =
        [
            .. RoadBuilder.FindMistakes(file.Road, file.Building, surfaces),
            .. RoadsidePlanner.FindMistakes(file.Roadside, file.Road, surfaces),
            .. file.Roadside.Kinds.Keys.Except(file.ThingColors.Keys).Select(kind => $"'thingColors' needs a color for the kind '{kind}'."),
        ];
        return mistakes.Length == 0 ? file : throw DataMistake.In(FileName, string.Join(Environment.NewLine, mistakes));
    }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(RaceFile))]
internal sealed partial class RaceJson : JsonSerializerContext;
