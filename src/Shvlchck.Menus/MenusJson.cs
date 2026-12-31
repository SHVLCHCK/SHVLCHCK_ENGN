// 261229_code
// 261226_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.Menus;

/// <summary>The code that .NET generates for reading the engine's own files with settings.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(PlayerSettings))]
[JsonSerializable(typeof(ControlsFile))]
[JsonSerializable(typeof(SettingsScreen))]
[JsonSerializable(typeof(ManualScreen))]
[JsonSerializable(typeof(ScreenTextFile))]
internal sealed partial class MenusJson : JsonSerializerContext;
