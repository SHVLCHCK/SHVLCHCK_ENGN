// 261227_code
// 261227_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Grids;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>The contents of <c>steps.json</c>: a map of tiles, and how the player points and looks around.</summary>
internal sealed record StepsFile
{
    public const string FileName = "steps.json";

    public static DataFormat<StepsFile> Format { get; } = new(
        "steps", version: 1, "A map to walk on, step by step.", StepsJson.Default.StepsFile);

    [DataValue("How many steps somebody has in a turn.", Minimum = 1, Maximum = 100)]
    public required int StepsInTurn { get; init; }

    [DataValue("How many tiles far somebody sees.", Minimum = 1, Maximum = GridSight.MostDistance)]
    public required int Sight { get; init; }

    [DataValue("The map from the top to the bottom: '.' is grass, 'm' is mud, '#' is a wall, and '@' is the start.")]
    public required IReadOnlyList<string> Rows { get; init; }

    [DataValue("How the chosen tile moves with the keys or a gamepad.")]
    public required GridPointerSettings Pointing { get; init; }

    [DataValue("How the view moves over the map.")]
    public required MapCameraSettings Camera { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(StepsFile))]
internal sealed partial class StepsJson : JsonSerializerContext;
