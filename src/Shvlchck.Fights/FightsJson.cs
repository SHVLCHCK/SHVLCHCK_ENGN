// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.Fights;

/// <summary>The code that .NET generates for reading moves.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(MovesFile))]
internal sealed partial class FightsJson : JsonSerializerContext;
