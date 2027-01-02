// 270101_code
// 261230_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.Platforming;

/// <summary>The code that .NET generates for reading how somebody runs and jumps.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(PlatformerSettings))]
internal sealed partial class PlatformingJson : JsonSerializerContext;
