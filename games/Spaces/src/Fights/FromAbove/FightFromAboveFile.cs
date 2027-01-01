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

namespace Shvlchck.Games.Spaces.Fights.FromAbove;

/// <summary>
/// The contents of <c>placeholder_fight.json</c>. The attacks are in <c>placeholder_moves.json</c>, and the enemies in
/// <c>placeholder_enemies.json</c>.
/// </summary>
internal sealed record FightFromAboveFile
{
    public const string FileName = "fights/from-above/placeholder_fight.json";
    public const string MovesFileName = "fights/from-above/placeholder_moves.json";
    public const string EnemiesFileName = "fights/from-above/placeholder_enemies.json";

    public static DataFormat<FightFromAboveFile> Format { get; } = new(
        "fight-from-above", version: 1, "A fight on a map that is seen from above.", FightFromAboveJson.Default.FightFromAboveFile);

    [DataValue("How the player walks.")]
    public required WalkSettings Player { get; init; }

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

    [DataValue("The line at the bottom. Names of actions in braces, such as {sword}, become keys.")]
    public required string HelpText { get; init; }

    [DataValue("The sounds.")]
    public required FightSoundSettings Sounds { get; init; }

    [DataValue("The sound of an explosion.", FileExtension = ".wav")]
    public required string ExplosionSound { get; init; }

    [DataValue("The map. The player begins at the mark 'player'. The enemies begin at the marks with their names.")]
    public required TileMapEntry Map { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(FightFromAboveFile))]
internal sealed partial class FightFromAboveJson : JsonSerializerContext;
