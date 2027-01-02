// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.Games.Blank.Shared;

/// <summary>The code that .NET generates for reading the file of the menus. Each place has such a class of its own.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(MenusFile))]
internal sealed partial class SharedJson : JsonSerializerContext;
