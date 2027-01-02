// 270102_code
// 270102_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.CardMatchViews;

/// <summary>The code that .NET generates for reading the file with the effects of a match.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(MatchEffectsFile))]
internal sealed partial class CardMatchViewsJson : JsonSerializerContext;
