// 270101_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.FightViews;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.TheCrowd;

/// <summary>The contents of <c>placeholder_crowd.json</c>.</summary>
internal sealed record CrowdFile
{
    public const string FileName = "the-crowd/placeholder_crowd.json";
    public const string MovesFileName = "the-crowd/placeholder_moves.json";
    public const string EnemiesFileName = "the-crowd/placeholder_enemies.json";

    public static DataFormat<CrowdFile> Format { get; } = new(
        "crowd", version: 1, "A fight against very many blocks at once.", CrowdJson.Default.CrowdFile);

    [DataValue("How the player walks.")]
    public required WalkSettings Player { get; init; }

    [DataValue("What the player can take, and what a hit does.")]
    public required FighterSettings Fighter { get; init; }

    [DataValue("The crowd, and the sizes that the player can choose.")]
    public required EnemyCrowdSettings Crowd { get; init; }

    [DataValue("How long the line of a shot is, in tiles.", Minimum = 0.1, Maximum = 10)]
    public required float ShotLineTiles { get; init; }

    [DataValue("How much of the map the picture shows.")]
    public required ViewSettings View { get; init; }

    [DataValue("The line at the top, where {count} is how many blocks there are, and {beaten} how many were beaten.")]
    public required string TopText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces become keys, and {rules} and {picture} are thousandths of a second.")]
    public required string HelpText { get; init; }

    [DataValue("The sounds.")]
    public required FightSoundSettings Sounds { get; init; }

    [DataValue("The map. The player begins at the mark 'player', and new blocks come at the mark that 'crowd' names.")]
    public required TileMapEntry Map { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(CrowdFile))]
internal sealed partial class CrowdJson : JsonSerializerContext;
