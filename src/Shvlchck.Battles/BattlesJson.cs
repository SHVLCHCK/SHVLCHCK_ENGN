// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.Battles;

/// <summary>The code that .NET generates for reading fighters and battles.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(FightersFile))]
[JsonSerializable(typeof(BattleFile))]
internal sealed partial class BattlesJson : JsonSerializerContext;
