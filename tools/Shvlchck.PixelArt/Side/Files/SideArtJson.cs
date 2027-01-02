// 270101_code
// 261226_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.PixelArt.Side.Files;

/// <summary>The code that .NET generates for reading the files of the art program. Add a line for each new kind of file.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(BackgroundFile))]
[JsonSerializable(typeof(DecorationsFile))]
[JsonSerializable(typeof(FigureFile))]
[JsonSerializable(typeof(PuppetFile))]
[JsonSerializable(typeof(MotionFile))]
[JsonSerializable(typeof(TilesArtFile))]
[JsonSerializable(typeof(WorldColorsFile))]
internal sealed partial class SideArtJson : JsonSerializerContext;
