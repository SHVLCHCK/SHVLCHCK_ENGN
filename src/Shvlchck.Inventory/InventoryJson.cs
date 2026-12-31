// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.Inventory;

/// <summary>The code that .NET generates for reading the files of this library.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(InventoryFile))]
internal sealed partial class InventoryJson : JsonSerializerContext;
