// 261228_code
// 261228_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.Games.WellSpoken.Files;

/// <summary>The code that .NET generates for reading and writing the files of the game.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(SceneFile))]
[JsonSerializable(typeof(StoryFile))]
[JsonSerializable(typeof(CastFile))]
[JsonSerializable(typeof(FigureFile))]
[JsonSerializable(typeof(FacesFile))]
[JsonSerializable(typeof(MovementFile))]
[JsonSerializable(typeof(PlacesFile))]
[JsonSerializable(typeof(SceneryFile))]
[JsonSerializable(typeof(JarsFile))]
[JsonSerializable(typeof(StageFile))]
[JsonSerializable(typeof(SoundsFile))]
[JsonSerializable(typeof(ReadingFile))]
[JsonSerializable(typeof(MenusFile))]
[JsonSerializable(typeof(ReadLinesFile))]
[JsonSerializable(typeof(LastJarFile))]
[JsonSerializable(typeof(PreferencesFile))]
[JsonSerializable(typeof(ChaptersFile))]
[JsonSerializable(typeof(EndingsFile))]
internal sealed partial class WellSpokenJson : JsonSerializerContext;
