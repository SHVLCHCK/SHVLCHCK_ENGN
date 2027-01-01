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

namespace Shvlchck.Games.Spaces.Fights.InA3dRoom;

/// <summary>
/// The contents of <c>placeholder_room-fight.json</c>. The attacks are in <c>placeholder_moves.json</c>, and the enemies in
/// <c>placeholder_enemies.json</c>.
/// </summary>
internal sealed record RoomFightFile
{
    public const string FileName = "fights/in-a-3d-room/placeholder_room-fight.json";
    public const string MovesFileName = "fights/in-a-3d-room/placeholder_moves.json";
    public const string EnemiesFileName = "fights/in-a-3d-room/placeholder_enemies.json";

    public static DataFormat<RoomFightFile> Format { get; } = new(
        "room-fight", version: 1, "A fight in a room in 3D.", RoomFightJson.Default.RoomFightFile);

    [DataValue("How the player walks.")]
    public required WalkSettings Player { get; init; }

    [DataValue("What the player can take, and what a hit does.")]
    public required FighterSettings Fighter { get; init; }

    [DataValue("Which enemies live in the room, and when new ones come. Each kind begins at the marks with its name.")]
    public required EnemyHomesSettings Homes { get; init; }

    [DataValue("How high the blocks are, in tiles. The rules are flat and do not know it.", Minimum = 0.1, Maximum = 5)]
    public required float TilesHigh { get; init; }

    [DataValue("How high arrows, fireballs and lightning fly, in tiles.", Minimum = 0, Maximum = 5)]
    public required float ShotTilesUp { get; init; }

    [DataValue("The signs on the ground that show where an attack hits.")]
    public required AttackSignLook Signs { get; init; }

    [DataValue("The line at the top, where {beaten} is how many enemies were beaten.")]
    public required string TopText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {sword}, become keys.")]
    public required string HelpText { get; init; }

    [DataValue("The sounds.")]
    public required FightSoundSettings Sounds { get; init; }

    [DataValue("The sound of an explosion.", FileExtension = ".wav")]
    public required string ExplosionSound { get; init; }

    [DataValue("The room, seen from above. The player begins at the mark 'player'. The enemies begin at the marks with their names.")]
    public required TileMapEntry Map { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(RoomFightFile))]
internal sealed partial class RoomFightJson : JsonSerializerContext;
