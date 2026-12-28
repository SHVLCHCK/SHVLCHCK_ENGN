// 261228_code
// 261228_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.Figures;

/// <summary>The code that .NET generates for reading the files of large figures.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(FigureFile))]
[JsonSerializable(typeof(FacesFile))]
[JsonSerializable(typeof(FigureMovementFile))]
internal sealed partial class FiguresJson : JsonSerializerContext;
