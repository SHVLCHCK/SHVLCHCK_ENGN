// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.Finds;

/// <summary>The code that .NET generates for reading the file.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(FindsFile))]
internal sealed partial class FindsJson : JsonSerializerContext;
