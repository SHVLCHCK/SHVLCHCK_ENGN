// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.MapRooms;

namespace Shvlchck.Games.Spaces.Shared;

/// <summary>The contents of <c>placeholder_rooms.json</c>: how all rooms in 3D look.</summary>
internal sealed record RoomsLook
{
    public const string FileName = "placeholder_rooms.json";

    public static DataFormat<RoomsLook> Format { get; } = new(
        "rooms", version: 1, "How the rooms in 3D look in every space.", SharedJson.Default.RoomsLook);

    [DataValue("The ground, the walls and what stands there. Each kind has the name of a mark.")]
    public required RoomLook Room { get; init; }

    [DataValue("The camera, which follows the player.")]
    public required FollowCameraSettings Camera { get; init; }

    [DataValue("The light that is everywhere.")]
    public required Color Light { get; init; }

    [DataValue("How strong that light is where it does not shine directly.", Minimum = 0, Maximum = 5)]
    public required float ShadeStrength { get; init; }

    [DataValue("How strong that light is where it shines directly.", Minimum = 0, Maximum = 5)]
    public required float LightStrength { get; init; }

    [DataValue("The color of the lamp that the player carries.")]
    public required Color Lamp { get; init; }

    [DataValue("How strong the lamp is.", Minimum = 0, Maximum = 20)]
    public required float LampStrength { get; init; }

    [DataValue("How far the lamp reaches, in tiles.", Minimum = 1, Maximum = 50)]
    public required float LampTiles { get; init; }

    [DataValue("How high the lamp is above the feet of the player, in tiles.", Minimum = 0, Maximum = 10)]
    public required float LampTilesUp { get; init; }
}
