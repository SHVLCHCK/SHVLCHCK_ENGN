// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.CardMatches;

/// <summary>The code that .NET generates for reading the rules and the cards.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(CardRulesFile))]
[JsonSerializable(typeof(CardSetFile))]
internal sealed partial class CardMatchesJson : JsonSerializerContext;
