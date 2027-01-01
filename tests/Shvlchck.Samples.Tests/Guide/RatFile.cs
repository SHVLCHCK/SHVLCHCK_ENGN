// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.FightViews;
using Shvlchck.Graphics;
using Shvlchck.MapViews;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>The contents of <c>rats.json</c>: a smith, who lives in the yard, and the map.</summary>
internal sealed record RatFile
{
    public const string FileName = "rats.json";

    public static DataFormat<RatFile> Format { get; } = new(
        "rats", version: 1, "A smith, who lives in the yard, and the map.", RatJson.Default.RatFile);

    [DataValue("How the smith walks.")]
    public required WalkSettings Walk { get; init; }

    [DataValue("What the smith can take, and what happens when somebody hits them.")]
    public required FighterSettings Smith { get; init; }

    [DataValue("Who lives in the yard. Each of them has a mark with its name in the map.")]
    public required EnemyHomesSettings Homes { get; init; }

    [DataValue("The map. The smith begins at the mark 'smith'.")]
    public required TileMapEntry Map { get; init; }
}

/// <summary>The contents of <c>look.json</c>: how the yard looks.</summary>
internal sealed record RatLook
{
    public const string FileName = "look.json";

    public static DataFormat<RatLook> Format { get; } = new("rat-look", version: 1, "How the yard looks.", RatJson.Default.RatLook);

    [DataValue("How much of the map the picture shows.")]
    public required LevelViewSettings View { get; init; }

    [DataValue("The smith.")]
    public required HeroLook Smith { get; init; }

    [DataValue("Each kind of enemy, by its name.")]
    public required IReadOnlyDictionary<string, MapFigureLook> Enemies { get; init; }

    [DataValue("How long an enemy is white after a hit.", Minimum = 0, Maximum = 2)]
    public required float SecondsOfWhite { get; init; }

    [DataValue("Warnings, shots and clouds.")]
    public required AttackLook Attacks { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(RatFile))]
[JsonSerializable(typeof(RatLook))]
internal sealed partial class RatJson : JsonSerializerContext;
