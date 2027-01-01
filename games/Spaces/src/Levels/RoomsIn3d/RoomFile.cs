// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Levels.RoomsIn3d;

/// <summary>The contents of <c>placeholder_room.json</c>. The things in the room are in <c>placeholder_models.json</c>.</summary>
internal sealed record RoomFile
{
    public const string FileName = "levels/rooms-in-3d/placeholder_room.json";
    public const string ModelsFileName = "levels/rooms-in-3d/placeholder_models.json";

    public static DataFormat<RoomFile> Format { get; } = new(
        "room", version: 1, "A room in 3D that is made from a map.", RoomJson.Default.RoomFile);

    [DataValue("How the player walks.")]
    public required WalkSettings Player { get; init; }

    [DataValue("How high the block of the player is, in tiles.", Minimum = 0.1, Maximum = 5)]
    public required float TilesHigh { get; init; }

    [DataValue("The models that give light, each with how far it reaches, in tiles.", Minimum = 0.1, Maximum = 50)]
    public required IReadOnlyDictionary<string, float> Lamps { get; init; }

    [DataValue("How high above the ground that light is, in tiles.", Minimum = 0, Maximum = 10)]
    public required float LampTilesUp { get; init; }

    [DataValue("The view of the map from above.")]
    public required ViewSettings View { get; init; }

    [DataValue("The line at the top for the room in 3D.")]
    public required string RoomText { get; init; }

    [DataValue("The line at the top for the map from above.")]
    public required string MapText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {use}, become keys.")]
    public required string HelpText { get; init; }

    [DataValue("The room, seen from above. The player begins at the mark 'player'. A model stands at each mark with its name. Its tile is empty here, and nobody can walk through it.")]
    public required TileMapEntry Map { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(RoomFile))]
internal sealed partial class RoomJson : JsonSerializerContext;
