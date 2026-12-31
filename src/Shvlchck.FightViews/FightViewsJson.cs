// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.FightViews;

/// <summary>The code that .NET generates for reading the files of this library.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(HeartsFile))]
[JsonSerializable(typeof(BossBarFile))]
internal sealed partial class FightViewsJson : JsonSerializerContext;
