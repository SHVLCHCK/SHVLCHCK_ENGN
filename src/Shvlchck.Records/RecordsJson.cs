// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.Records;

/// <summary>The code that .NET generates for reading and writing the files.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(RecordsFile))]
[JsonSerializable(typeof(ResultsFile))]
internal sealed partial class RecordsJson : JsonSerializerContext;
