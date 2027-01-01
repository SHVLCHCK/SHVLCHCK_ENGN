// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.PaintedPlaces;

/// <summary>Reads the files of this library without looking at types while the game runs, so that exported games can do it too.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(PaintedPlacesFile))]
internal sealed partial class PaintedPlacesJson : JsonSerializerContext;
