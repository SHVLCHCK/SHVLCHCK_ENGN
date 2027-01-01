// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.ChaseCameras;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Physics;
using Shvlchck.Roads;

namespace Shvlchck.Games.Spaces.Racing.Driving;

/// <summary>The contents of <c>placeholder_driving.json</c>. How the car drives is in <c>placeholder_car.json</c>.</summary>
internal sealed record DrivingFile
{
    public const string FileName = "racing/driving/placeholder_driving.json";
    public const string CarFileName = "racing/driving/placeholder_car.json";

    public static DataFormat<DrivingFile> Format { get; } = new(
        "driving", version: 1, "A road, the land around it, and the camera behind the car.", DrivingJson.Default.DrivingFile);

    [DataValue("How fast things fall.", Minimum = 1, Maximum = 100)]
    public required float Gravity { get; init; }

    [DataValue("How many small steps the physics makes in each step of the game. More keep the springs calmer and take more time.", Minimum = 1, Maximum = 16)]
    public required int SmallSteps { get; init; }

    [DataValue("The road and the land around it.")]
    public required RoadPlan Road { get; init; }

    [DataValue("The sizes of everything that is built.")]
    public required RoadBuildSettings Building { get; init; }

    [DataValue("What the road, the ground and the walls can be made of.")]
    public required IReadOnlyDictionary<string, DrivingSurface> Surfaces { get; init; }

    [DataValue("How much darker every second piece of the edges and walls is. It shows the speed.", Minimum = 0, Maximum = 1)]
    public required float DarkPieces { get; init; }

    [DataValue("The color of the wheels.")]
    public required Color Wheels { get; init; }

    [DataValue("How the camera follows the car.")]
    public required ChaseCameraSettings Camera { get; init; }

    [DataValue("The sound when the car hits a wall.", FileExtension = ".wav")]
    public required string HitSound { get; init; }

    [DataValue("How hard a hit has to be at least to be heard.", Minimum = 0, Maximum = 100)]
    public required float SoftestHit { get; init; }

    [DataValue("The line at the top. {speed} becomes the speed, and {gear} the gear.")]
    public required string TopText { get; init; }

    [DataValue("The line at the top while the car is beside the road.")]
    public required string BesideText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {use}, become keys.")]
    public required string HelpText { get; init; }

    /// <summary>Reads the file, and finds what is wrong with the road before it is built.</summary>
    /// <exception cref="ShvlchckException">Thrown when the file or the road has mistakes.</exception>
    public static DrivingFile Load(GameData data)
    {
        DrivingFile file = data.Read(FileName, Format);
        IReadOnlyList<string> mistakes = RoadBuilder.FindMistakes(file.Road, file.Building, [.. file.Surfaces.Keys]);
        return mistakes.Count == 0 ? file : throw DataMistake.In(FileName, string.Join(Environment.NewLine, mistakes));
    }
}

/// <summary>Something that the land can be made of.</summary>
internal sealed record DrivingSurface
{
    [DataValue("Its color.")]
    public required Color Color { get; init; }

    [DataValue("How it feels to a wheel.")]
    public required SurfaceMaterial Feel { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(DrivingFile))]
internal sealed partial class DrivingJson : JsonSerializerContext;
