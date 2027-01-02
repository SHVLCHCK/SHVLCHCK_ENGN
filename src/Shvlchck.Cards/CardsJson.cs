// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.Cards;

/// <summary>Reads the files of this library without looking at types while the game runs, so that exported games can do it too.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(CardsFile))]
internal sealed partial class CardsJson : JsonSerializerContext;
