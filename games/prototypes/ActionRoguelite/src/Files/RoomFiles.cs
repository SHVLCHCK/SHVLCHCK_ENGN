// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.ActionRoguelite.Files;

/// <summary>A file in the folder <c>rooms</c>: one room.</summary>
internal sealed record RoomFile
{
    public static DataFormat<RoomFile> Format { get; } = new("room", version: 1, "One room of the tunnels.", GameJson.Default.RoomFile);

    [DataValue(
        "What the sign at the way to this room says: fight, treasure, lost for something that the village has lost, visitor, rest for a resting place, "
            + "or hall for the hall of the Landlord.")]
    public required string Kind { get; init; }

    [DataValue("On which levels it can be, counted from 1. Leave it out for all levels.")]
    public IReadOnlyList<int>? Levels { get; init; }

    [DataValue(
        "The files with its waves of enemies: the first one for the first level, the second one for the second level, and so on. The last one also counts for "
            + "all deeper levels. The kinds fight, treasure and lost need it, and the others must not have it.")]
    public IReadOnlyList<string>? Waves { get; init; }

    [DataValue(
        "The room from above. The viewer is below the last row. These marks have a meaning: heroine is where she begins, torch is a torch on the "
            + "nearest wall, soft-wall is a wall that breaks when she hits it, heart is a heart that lies there, and way is a place in the first row where "
            + "a way can lead on. A room has one or three of them, each a few tiles wide. Then there is what the kind of the room promises: treasure, lost "
            + "and visitor, rope for rest, and rope, bell and landlord for hall. All marks in room-look.json work too. The game also uses each room mirrored.")]
    public required TileMapEntry Map { get; init; }
}

/// <summary>The contents of <c>room-look.json</c>.</summary>
internal sealed record RoomLookFile
{
    public const string FileName = "room-look.json";

    public static DataFormat<RoomLookFile> Format { get; } = new(
        "room-look", version: 1, "How the rooms of the tunnels look.", GameJson.Default.RoomLookFile);

    [DataValue("The shapes and pictures.")]
    public required RoomLook Look { get; init; }

    [DataValue("The torches.")]
    public required TorchLook Torches { get; init; }

    [DataValue("The effect that plays in the whole room, such as dust.", FileExtension = ".json")]
    public required string Air { get; init; }

    [DataValue("How high above the ground that effect has its middle, in tiles.", Minimum = 0, Maximum = 20)]
    public required float AirHeight { get; init; }

    [DataValue("The pictures of the ground on which feet leave marks.")]
    public required IReadOnlyList<string> KeepsMarks { get; init; }
}

/// <summary>How the torches look.</summary>
internal sealed record TorchLook
{
    [DataValue("The effect of the flame, with its light.", FileExtension = ".json")]
    public required string Effect { get; init; }

    [DataValue("How high the flame is, in tiles.", Minimum = 0, Maximum = 20)]
    public required float Height { get; init; }

    [DataValue("How far the flame is from the wall, in tiles.", Minimum = 0, Maximum = 1)]
    public required float FromWall { get; init; }

    [DataValue("How large the flame is. 1 is as large as in the file of the effect.", Minimum = 0.05, Maximum = 10)]
    public required float Size { get; init; }

    [DataValue("The color of the stick.")]
    public required Color StickColor { get; init; }

    [DataValue("How long and how thick the stick is, in tiles.")]
    public required IReadOnlyList<float> StickSize { get; init; }
}
