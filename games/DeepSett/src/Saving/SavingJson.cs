// 261226_code
// 261226_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.Games.DeepSett.Saving;

/// <summary>The code that .NET generates for reading and writing saved games.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(SavedGame))]
internal sealed partial class SavingJson : JsonSerializerContext;
