// 261228_code
// 261228_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.Panels;

/// <summary>The code that .NET generates for reading the file with the look of a program.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(PanelStyle))]
internal sealed partial class PanelsJson : JsonSerializerContext;
