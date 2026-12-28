// 261228_code
// 261228_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.Scenes;

/// <summary>The code that .NET generates for reading and writing the files of scenes.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(SceneFile<StageDirection>), TypeInfoPropertyName = "SceneFile")]
[JsonSerializable(typeof(StoryFile))]
[JsonSerializable(typeof(ReadLinesFile))]
[JsonSerializable(typeof(ChaptersFile))]
internal sealed partial class ScenesJson : JsonSerializerContext;
