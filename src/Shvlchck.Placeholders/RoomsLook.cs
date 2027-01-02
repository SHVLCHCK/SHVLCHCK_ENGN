// 270101_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.MapRooms;

namespace Shvlchck.Placeholders;

/// <summary>The contents of <c>placeholder_rooms.json</c>: how all rooms in 3D look.</summary>
public sealed record RoomsLook
{
    /// <summary>The name of the file in the data folder.</summary>
    public const string FileName = "placeholder_rooms.json";

    /// <summary>Gets the format, with which a game reads the file.</summary>
    public static DataFormat<RoomsLook> Format { get; } = new(
        "placeholder-rooms", version: 1, "How the rooms in 3D look everywhere in a game.", PlaceholdersJson.Default.RoomsLook);

    /// <summary>Gets the ground, the walls and what stands there. Each kind has the name of a mark.</summary>
    [DataValue("The ground, the walls and what stands there. Each kind has the name of a mark.")]
    public required RoomLook Room { get; init; }

    /// <summary>Gets the camera, which follows the player.</summary>
    [DataValue("The camera, which follows the player.")]
    public required FollowCameraSettings Camera { get; init; }

    /// <summary>Gets the light that is everywhere.</summary>
    [DataValue("The light that is everywhere.")]
    public required Color Light { get; init; }

    /// <summary>Gets how strong that light is where it does not shine directly.</summary>
    [DataValue("How strong that light is where it does not shine directly.", Minimum = 0, Maximum = 5)]
    public required float ShadeStrength { get; init; }

    /// <summary>Gets how strong that light is where it shines directly.</summary>
    [DataValue("How strong that light is where it shines directly.", Minimum = 0, Maximum = 5)]
    public required float LightStrength { get; init; }

    /// <summary>Gets the color of the lamp that the player carries.</summary>
    [DataValue("The color of the lamp that the player carries.")]
    public required Color Lamp { get; init; }

    /// <summary>Gets how strong the lamp is.</summary>
    [DataValue("How strong the lamp is.", Minimum = 0, Maximum = 20)]
    public required float LampStrength { get; init; }

    /// <summary>Gets how far the lamp reaches, in tiles.</summary>
    [DataValue("How far the lamp reaches, in tiles.", Minimum = 1, Maximum = 50)]
    public required float LampTiles { get; init; }

    /// <summary>Gets how high the lamp is above the feet of the player, in tiles.</summary>
    [DataValue("How high the lamp is above the feet of the player, in tiles.", Minimum = 0, Maximum = 10)]
    public required float LampTilesUp { get; init; }
}
