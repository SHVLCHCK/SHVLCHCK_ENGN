// 261227_code
// 261227_documentation
using System.Text.Json.Serialization;
using Shvlchck.ChaseCameras;
using Shvlchck.Core;
using Shvlchck.Physics;
using Shvlchck.Roads;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>The contents of <c>drive.json</c>: a road, what it is made of, and the camera.</summary>
internal sealed record DriveFile
{
    public const string FileName = "drive.json";

    public static DataFormat<DriveFile> Format { get; } = new(
        "drive", version: 1, "A road to drive on, and how it is seen.", DriveJson.Default.DriveFile);

    [DataValue("How fast things fall.", Minimum = 1, Maximum = 100)]
    public required float Gravity { get; init; }

    [DataValue("How many small steps the physics makes in each step of the game. More are calmer and take more time.", Minimum = 1, Maximum = 16)]
    public required int SmallSteps { get; init; }

    [DataValue("How many places of the road a lap must pass.", Minimum = 2, Maximum = 100)]
    public required int Gates { get; init; }

    [DataValue("The road and the land around it.")]
    public required RoadPlan Road { get; init; }

    [DataValue("The sizes of everything that is built.")]
    public required RoadBuildSettings Building { get; init; }

    [DataValue("What the road, the ground and the walls can be made of.")]
    public required IReadOnlyDictionary<string, DriveSurface> Surfaces { get; init; }

    [DataValue("How the camera follows the car.")]
    public required ChaseCameraSettings Camera { get; init; }

    /// <summary>Reads the file, and finds what is wrong with the road before it is built.</summary>
    public static DriveFile Load(GameData data)
    {
        DriveFile file = data.Read(FileName, Format);
        IReadOnlyList<string> mistakes = RoadBuilder.FindMistakes(file.Road, file.Building, [.. file.Surfaces.Keys]);

        if (mistakes.Count > 0)
        {
            throw new ShvlchckException("DRIVE1", $"{FileName}: {string.Join(Environment.NewLine, mistakes)}");
        }

        return file;
    }
}

/// <summary>Something that the land can be made of.</summary>
internal sealed record DriveSurface
{
    [DataValue("Its color.")]
    public required Color Color { get; init; }

    [DataValue("How it feels to a wheel.")]
    public required SurfaceMaterial Feel { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(DriveFile))]
internal sealed partial class DriveJson : JsonSerializerContext;
