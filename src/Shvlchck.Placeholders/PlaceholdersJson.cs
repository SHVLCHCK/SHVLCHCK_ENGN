// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.Placeholders;

/// <summary>The code that .NET generates for reading how the stand-ins look.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(BlocksLook))]
[JsonSerializable(typeof(CardsLook))]
[JsonSerializable(typeof(RoomsLook))]
[JsonSerializable(typeof(WorldsLook))]
internal sealed partial class PlaceholdersJson : JsonSerializerContext;
