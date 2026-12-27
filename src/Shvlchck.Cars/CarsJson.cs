// 261227_code
// 261227_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.Cars;

/// <summary>The code that .NET generates for reading cars.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(CarSettings))]
internal sealed partial class CarsJson : JsonSerializerContext;
