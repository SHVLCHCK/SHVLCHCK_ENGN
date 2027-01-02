// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.Races;

/// <summary>Reads the files of this library without looking at types while the game runs, so that exported games can do it too.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(RaceSettings))]
internal sealed partial class RacesJson : JsonSerializerContext;
