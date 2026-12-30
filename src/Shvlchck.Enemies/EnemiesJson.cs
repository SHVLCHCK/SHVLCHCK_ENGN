// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.Enemies;

/// <summary>The code that .NET generates for reading enemies.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(EnemiesFile))]
internal sealed partial class EnemiesJson : JsonSerializerContext;
