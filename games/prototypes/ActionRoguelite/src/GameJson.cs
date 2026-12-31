// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Games.ActionRoguelite.Figures.Files;
using Shvlchck.Games.ActionRoguelite.Files;

namespace Shvlchck.Games.ActionRoguelite;

/// <summary>The code that .NET generates for reading and writing the game's files. Add a line for each new kind of file.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(FightFile))]
[JsonSerializable(typeof(UpgradesFile))]
[JsonSerializable(typeof(UpgradeLookFile))]
[JsonSerializable(typeof(VillageFile))]
[JsonSerializable(typeof(FightLookFile))]
[JsonSerializable(typeof(FigureFile))]
[JsonSerializable(typeof(BagLookFile))]
[JsonSerializable(typeof(HallFile))]
[JsonSerializable(typeof(HallLookFile))]
[JsonSerializable(typeof(HeroineFile))]
[JsonSerializable(typeof(InventoryFile))]
[JsonSerializable(typeof(ItemsFile))]
[JsonSerializable(typeof(LightsFile))]
[JsonSerializable(typeof(LookFile))]
[JsonSerializable(typeof(MenusFile))]
[JsonSerializable(typeof(ModelsFile))]
[JsonSerializable(typeof(MovementsFile))]
[JsonSerializable(typeof(NightLookFile))]
[JsonSerializable(typeof(RoomFile))]
[JsonSerializable(typeof(RoomLookFile))]
[JsonSerializable(typeof(StoryFile))]
[JsonSerializable(typeof(TunnelsFile))]
[JsonSerializable(typeof(ViewsFile))]
internal sealed partial class GameJson : JsonSerializerContext;
