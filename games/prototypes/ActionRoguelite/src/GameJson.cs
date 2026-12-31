// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;
using Shvlchck.Games.ActionRoguelite.Figures;
using Shvlchck.Games.ActionRoguelite.Files;

namespace Shvlchck.Games.ActionRoguelite;

/// <summary>The code that .NET generates for reading and writing the game's files. Add a line for each new kind of file.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(FigurePictureFile))]
[JsonSerializable(typeof(HeroineFile))]
[JsonSerializable(typeof(LightsFile))]
[JsonSerializable(typeof(LookFile))]
[JsonSerializable(typeof(MenusFile))]
[JsonSerializable(typeof(RoomFile))]
[JsonSerializable(typeof(RoomLookFile))]
[JsonSerializable(typeof(ViewsFile))]
internal sealed partial class GameJson : JsonSerializerContext;
