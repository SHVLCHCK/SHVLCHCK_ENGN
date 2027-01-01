// 270101_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Games.Spaces.Map;

namespace Shvlchck.Games.Spaces.Shared;

/// <summary>The code that .NET generates for reading the files that all spaces share. Each space has such a class of its own.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(BlocksLook))]
[JsonSerializable(typeof(CardsLook))]
[JsonSerializable(typeof(MapLook))]
[JsonSerializable(typeof(MenusFile))]
[JsonSerializable(typeof(RoomsLook))]
[JsonSerializable(typeof(WorldsLook))]
internal sealed partial class SharedJson : JsonSerializerContext;
