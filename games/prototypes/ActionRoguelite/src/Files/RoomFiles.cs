// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.MapRooms;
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

    /// <summary>The file with what stands around in the tunnels and in the village.</summary>
    public const string ModelsFileName = "models.json";

    public static DataFormat<RoomLookFile> Format { get; } = new(
        "room-look", version: 1, "How the rooms of the tunnels look.", GameJson.Default.RoomLookFile);

    [DataValue("The kinds of tunnel by their names.")]
    public required IReadOnlyDictionary<string, TunnelLook> Tunnels { get; init; }

    [DataValue("How each level looks: the first one for the first level, and so on.")]
    public required IReadOnlyList<PlaceLook> Levels { get; init; }

    [DataValue("Kinds of rooms that look different from the rest of their level, such as rest and hall. What they leave out is as in their level.")]
    public required IReadOnlyDictionary<string, OwnPlaceLook> Rooms { get; init; }

    /// <summary>Finds the kind of tunnel in which a room is.</summary>
    /// <param name="level">The level, counted from 0.</param>
    /// <param name="kind">The kind of the room.</param>
    public TunnelLook FindTunnel(int level, string kind)
    {
        return Tunnels[(Rooms.TryGetValue(kind, out OwnPlaceLook? own) ? own.Tunnel : null) ?? FindLevel(level).Tunnel];
    }

    /// <summary>Finds the name of the light in which a room is.</summary>
    /// <param name="level">The level, counted from 0.</param>
    /// <param name="kind">The kind of the room.</param>
    public string FindLight(int level, string kind)
    {
        return (Rooms.TryGetValue(kind, out OwnPlaceLook? own) ? own.Light : null) ?? FindLevel(level).Light;
    }

    /// <summary>Lists the effects that go on all the time in a room.</summary>
    public IEnumerable<string> ListEffects()
    {
        return Tunnels.Values.SelectMany(tunnel => new[] { tunnel.Torches.Effect, tunnel.Air }).Distinct();
    }

    /// <summary>Reads the file, and checks that every name in it means something.</summary>
    /// <param name="data">The game's data.</param>
    /// <exception cref="ShvlchckException">Thrown when the file has a mistake.</exception>
    public static RoomLookFile Load(GameData data)
    {
        RoomLookFile file = data.Read(FileName, Format);
        string[] names = [.. file.Levels.Select(level => level.Tunnel), .. file.Rooms.Values.Select(room => room.Tunnel).OfType<string>()];

        if (file.Levels.Count == 0)
        {
            throw DataMistake.In(FileName, "There has to be at least one level in 'levels'.");
        }

        if (names.FirstOrDefault(name => !file.Tunnels.ContainsKey(name)) is string unknown)
        {
            throw DataMistake.In(FileName, $"There is no kind of tunnel '{unknown}'. There are: {string.Join(", ", file.Tunnels.Keys)}.");
        }

        if (file.Rooms.Keys.FirstOrDefault(kind => !RoomKinds.All.Contains(kind)) is string wrongKind)
        {
            throw DataMistake.In(FileName, $"There is no kind of room '{wrongKind}'. There are: {string.Join(", ", RoomKinds.All)}.");
        }

        // A room can be on several levels, so its marks have to mean something in all of them.
        string[] kinds = [.. file.Tunnels.Values.SelectMany(tunnel => tunnel.Look.Kinds.Keys).Distinct()];

        foreach ((string name, TunnelLook tunnel) in file.Tunnels)
        {
            if (kinds.FirstOrDefault(kind => !tunnel.Look.Kinds.ContainsKey(kind)) is string missing)
            {
                throw DataMistake.In(FileName, $"The tunnel '{name}' has no '{missing}' in 'kinds', but another one does.");
            }
        }

        return file;
    }

    /// <summary>Says whether a mark of a map changes how its tile looks.</summary>
    public bool HasKind(string mark)
    {
        return Tunnels.Values.First().Look.Kinds.ContainsKey(mark);
    }

    private PlaceLook FindLevel(int level)
    {
        return Levels[Math.Clamp(level, 0, Levels.Count - 1)];
    }
}

/// <summary>How a level looks.</summary>
internal sealed record PlaceLook
{
    [DataValue("The name of the kind of tunnel.")]
    public required string Tunnel { get; init; }

    [DataValue("The name of its light in lights.json.")]
    public required string Light { get; init; }
}

/// <summary>What is different in a kind of room.</summary>
internal sealed record OwnPlaceLook
{
    [DataValue("The name of the kind of tunnel. Leave it out for that of the level.")]
    public string? Tunnel { get; init; }

    [DataValue("The name of its light in lights.json. Leave it out for that of the level.")]
    public string? Light { get; init; }
}

/// <summary>One kind of tunnel.</summary>
internal sealed record TunnelLook
{
    [DataValue("The shapes and pictures.")]
    public required RoomLook Look { get; init; }

    [DataValue("The room of the echo, as a file of an effect with a section room.", FileExtension = ".json")]
    public required string Echo { get; init; }

    [DataValue("The effect with the sound of a step on this ground.", FileExtension = ".json")]
    public required string Step { get; init; }

    [DataValue("The torches, or other lamps on the walls.")]
    public required TorchLook Torches { get; init; }

    [DataValue("The effect that plays in the whole room, such as dust.", FileExtension = ".json")]
    public required string Air { get; init; }

    [DataValue("How high above the ground that effect has its middle, in tiles.", Minimum = 0, Maximum = 20)]
    public required float AirHeight { get; init; }

    [DataValue("The pictures of the ground on which feet leave marks.")]
    public required IReadOnlyList<string> KeepsMarks { get; init; }

    [DataValue("What stands and hangs around at the walls. It is never in the way.")]
    public required IReadOnlyList<WallThing> Things { get; init; }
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

    [DataValue("The name of the model that holds the flame. It is made for a wall at its back, and its lower side is on the ground.")]
    public required string Model { get; init; }
}
