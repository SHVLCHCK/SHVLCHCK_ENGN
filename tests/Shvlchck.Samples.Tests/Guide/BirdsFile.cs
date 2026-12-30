// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>The contents of <c>birds.json</c>.</summary>
internal sealed record BirdsFile
{
    public static DataFormat<BirdsFile> Format { get; } = new(
        "birds", version: 1, "The birds of each kind.", BirdsJson.Default.BirdsFile);

    [DataValue("The birds by name.")]
    public required IReadOnlyDictionary<string, Bird> Birds { get; init; }
}

internal sealed record Bird
{
    [DataValue("How many notes its song has.", Minimum = 1, Maximum = 100)]
    public required int Notes { get; init; }

    [DataValue("How it moves.")]
    public required BirdMovement Movement { get; init; }

    [DataValue("The color.")]
    public required Color Color { get; init; }

    // Not required, and nullable: a file can leave it out.
    [DataValue("How many points it gives. 0 if it is left out.", Minimum = 0)]
    public int? Points { get; init; }
}

[JsonConverter(typeof(DataEnumConverter<BirdMovement>))]
internal enum BirdMovement
{
    Walks,
    FliesInCircles,
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(BirdsFile))]
internal sealed partial class BirdsJson : JsonSerializerContext;
