// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.PictureLibrary;

/// <summary>The code that .NET generates for reading the files.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(PictureCard))]
[JsonSerializable(typeof(PicturePiecesFile))]
internal sealed partial class PictureLibraryJson : JsonSerializerContext;
