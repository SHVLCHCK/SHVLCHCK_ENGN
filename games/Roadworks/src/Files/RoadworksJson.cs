// 261227_code
// 261226_documentation
using System.Text.Json.Serialization;
using Shvlchck.Games.Roadworks.Driving;

namespace Shvlchck.Games.Roadworks.Files;

/// <summary>The code that .NET generates for reading and writing the data files. Add a line for each new kind of file.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(CarSettings))]
[JsonSerializable(typeof(WorldFile))]
[JsonSerializable(typeof(AreaFile))]
[JsonSerializable(typeof(CamerasFile))]
[JsonSerializable(typeof(LookFile))]
[JsonSerializable(typeof(SceneryFile))]
[JsonSerializable(typeof(BuggyFile))]
[JsonSerializable(typeof(HudFile))]
[JsonSerializable(typeof(MenusFile))]
[JsonSerializable(typeof(TracksFile))]
[JsonSerializable(typeof(TrackFile))]
[JsonSerializable(typeof(RoadsFile))]
[JsonSerializable(typeof(RulesFile))]
[JsonSerializable(typeof(RaceFile))]
[JsonSerializable(typeof(DriversFile))]
[JsonSerializable(typeof(CarColorsFile))]
[JsonSerializable(typeof(SoundsFile))]
[JsonSerializable(typeof(MusicFile))]
[JsonSerializable(typeof(BestTimesFile))]
[JsonSerializable(typeof(PlayerCarFile))]
internal sealed partial class RoadworksJson : JsonSerializerContext;
