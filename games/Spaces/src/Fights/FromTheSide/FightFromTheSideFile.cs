// 270101_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.FightViews;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.Spaces.Fights.FromTheSide;

/// <summary>
/// The contents of <c>placeholder_side-fight.json</c>. The attacks are in <c>placeholder_moves.json</c>, the enemies in
/// <c>placeholder_enemies.json</c>, and how it feels to run and jump in <c>placeholder_feel.json</c>.
/// </summary>
internal sealed record FightFromTheSideFile
{
    public const string FileName = "fights/from-the-side/placeholder_side-fight.json";
    public const string FeelFileName = "fights/from-the-side/placeholder_feel.json";
    public const string MovesFileName = "fights/from-the-side/placeholder_moves.json";
    public const string EnemiesFileName = "fights/from-the-side/placeholder_enemies.json";

    public static DataFormat<FightFromTheSideFile> Format { get; } = new(
        "side-fight", version: 1, "A fight on a map that is seen from the side.", FightFromTheSideJson.Default.FightFromTheSideFile);

    [DataValue("What the player can take, and what a hit does.")]
    public required FighterSettings Fighter { get; init; }

    [DataValue("Which enemies live on the map, and when new ones come. Each kind begins at the marks with its name.")]
    public required EnemyHomesSettings Homes { get; init; }

    [DataValue("How long the line of an arrow or a fireball is, in tiles.", Minimum = 0.1, Maximum = 10)]
    public required float ShotLineTiles { get; init; }

    [DataValue("How much of the map the picture shows.")]
    public required ViewSettings View { get; init; }

    [DataValue("The line at the top, where {beaten} is how many enemies were beaten.")]
    public required string TopText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {jump}, become keys.")]
    public required string HelpText { get; init; }

    [DataValue("The sounds.")]
    public required FightSoundSettings Sounds { get; init; }

    [DataValue("The sound of a jump.", FileExtension = ".wav")]
    public required string JumpSound { get; init; }

    [DataValue("The sound of an explosion.", FileExtension = ".wav")]
    public required string ExplosionSound { get; init; }

    [DataValue("The map. The player begins at the mark 'player'. The bottom needs solid ground everywhere, because nothing ends a fall.")]
    public required TileMapEntry Map { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(FightFromTheSideFile))]
internal sealed partial class FightFromTheSideJson : JsonSerializerContext;
