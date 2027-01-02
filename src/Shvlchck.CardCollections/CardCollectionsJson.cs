// 270102_code
// 270102_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.CardCollections;

/// <summary>The code that .NET generates for reading and writing what makes a good deck and which decks were chosen.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(DeckChoicesFile))]
[JsonSerializable(typeof(DeckFillingFile))]
internal sealed partial class CardCollectionsJson : JsonSerializerContext;
