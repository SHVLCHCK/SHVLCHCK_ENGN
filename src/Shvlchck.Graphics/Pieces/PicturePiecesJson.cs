// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.Graphics;

/// <summary>The code that .NET generates for reading the file with the pieces. The program with the commands shares it as source.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(PicturePiecesFile))]
internal sealed partial class PicturePiecesJson : JsonSerializerContext;
