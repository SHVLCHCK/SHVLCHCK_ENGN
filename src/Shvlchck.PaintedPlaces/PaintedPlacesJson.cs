// 270102_code
// 270101_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.PaintedPlaces;

/// <summary>Reads the files of this library without looking at types while the game runs, so that exported games can do it too.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(PaintedPlacesFile))]
[JsonSerializable(typeof(PaintedViewFile))]
internal sealed partial class PaintedPlacesJson : JsonSerializerContext;
