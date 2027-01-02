// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.CardOpponents;

/// <summary>The code that .NET generates for reading the file of an opponent.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(CardOpponentFile))]
internal sealed partial class CardOpponentsJson : JsonSerializerContext;
