// 261226_code
// 261226_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.Roadworks.Files;

/// <summary>The contents of <c>world.json</c>: the rules of the world that the cars drive in.</summary>
internal sealed record WorldFile
{
    public const string FileName = "world.json";

    public static DataFormat<WorldFile> Format { get; } = new(
        "world", version: 1, "The rules of the world that the cars drive in.", RoadworksJson.Default.WorldFile);

    [DataValue(
        "How strongly everything falls, in meters per second and second. The real value is 9.81. More keeps the cars on the ground, "
            + "gives the tires more grip and makes jumps shorter.",
        Minimum = 0.1,
        Maximum = 1000)]
    public required float Gravity { get; init; }

    [DataValue(
        "How many small steps the physics makes in each step of the game. More is more exact and slower.", Minimum = 1, Maximum = 16)]
    public required int SmallSteps { get; init; }

    [DataValue("The slowest hit, in meters per second, that makes a car bounce.", Minimum = 0, Maximum = 1000)]
    public required float SlowestBounce { get; init; }

    [DataValue("How far below the lowest ground a car falls before it returns to the start.", Minimum = 0, Maximum = 1000)]
    public required float FallDepth { get; init; }
}
