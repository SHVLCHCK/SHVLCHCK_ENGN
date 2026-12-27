// 261226_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Roads;
using Shvlchck.Physics;

namespace Shvlchck.Games.Roadworks.Files;

/// <summary>The contents of <c>roads.json</c>: how all roads are built, and what they can be made of.</summary>
internal sealed record RoadsFile
{
    public const string FileName = "roads.json";

    public static DataFormat<RoadsFile> Format { get; } = new(
        "roads", version: 1, "How all roads are built, and what they can be made of.", RoadworksJson.Default.RoadsFile);

    [DataValue("The sizes that all roads share.")]
    public required RoadBuildSettings Building { get; init; }

    [DataValue("What roads, ground, walls and buildings can be made of, by the names that the tracks use.")]
    public required IReadOnlyDictionary<string, RoadSurface> Surfaces { get; init; }
}

/// <summary>Something that a road, the ground, a wall or a building can be made of.</summary>
internal sealed record RoadSurface
{
    [DataValue("How it feels to a car.")]
    public required SurfaceMaterial Material { get; init; }

    [DataValue("Its color in the light bands.")]
    public required Color LightColor { get; init; }

    [DataValue("Its color in the dark bands. The bands show how fast the car drives.")]
    public required Color DarkColor { get; init; }
}
