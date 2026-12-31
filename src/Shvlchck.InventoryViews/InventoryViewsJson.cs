// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.InventoryViews;

/// <summary>The code that .NET generates for reading the files of this library.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(InventoryLookFile))]
internal sealed partial class InventoryViewsJson : JsonSerializerContext;
