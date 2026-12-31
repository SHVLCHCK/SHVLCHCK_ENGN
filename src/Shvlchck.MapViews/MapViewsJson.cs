// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.MapViews;

/// <summary>The code that .NET generates for reading the files.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(MapGroundFile))]
[JsonSerializable(typeof(SideGroundFile))]
internal sealed partial class MapViewsJson : JsonSerializerContext;
