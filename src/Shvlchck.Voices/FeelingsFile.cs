// 261227_code
// 261227_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Voices;

/// <summary>The feelings of a game by their names, for a data file such as <c>voices/feelings.json</c>.</summary>
public sealed record FeelingsFile
{
    /// <summary>Gets the format, for <see cref="GameData.Read"/>. Its schema is schemas/feelings.schema.json.</summary>
    public static DataFormat<FeelingsFile> Format { get; } =
        new("feelings", version: 1, "How feelings change the voices of a game.", VoiceDataJson.Default.FeelingsFile);

    /// <summary>Gets the feelings by their names, such as "sad".</summary>
    [DataValue("The feelings by their names, such as sad.")]
    public required IReadOnlyDictionary<string, Feeling> Feelings { get; init; }
}

/// <summary>The code that .NET generates to read the engine's own files for voices.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(FeelingsFile))]
[JsonSerializable(typeof(PronunciationsFile))]
internal sealed partial class VoiceDataJson : JsonSerializerContext;
