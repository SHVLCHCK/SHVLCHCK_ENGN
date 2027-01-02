// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.CardMatches;

/// <summary>The code that .NET generates for reading the rules, the cards, the decks and the words.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(CardDecksFile))]
[JsonSerializable(typeof(CardRulesFile))]
[JsonSerializable(typeof(CardSetFile))]
[JsonSerializable(typeof(CardWordsFile))]
internal sealed partial class CardMatchesJson : JsonSerializerContext;
