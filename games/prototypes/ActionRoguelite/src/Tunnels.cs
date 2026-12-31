// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Halls;
using Shvlchck.Games.ActionRoguelite.Plans;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.ActionRoguelite;

/// <summary>All rooms of the tunnels with their waves, and what makes the plan of a night from them.</summary>
internal sealed class Tunnels
{
    private const string RoomsFolder = "rooms/";
    private const string Ending = ".json";

    private readonly PlanMaker maker;
    private readonly Dictionary<string, Room> rooms;
    private readonly Dictionary<string, Room> mirroredRooms;
    private readonly Dictionary<string, WavesFile> waves;

    private Tunnels(TunnelsFile file, IReadOnlyList<Room> rooms, Dictionary<string, WavesFile> waves)
    {
        File = file;
        this.waves = waves;
        this.rooms = rooms.ToDictionary(room => room.Name);
        mirroredRooms = rooms.ToDictionary(room => room.Name, room => room.Mirror());
        PlanRooms = this.rooms.ToDictionary(pair => pair.Key, pair => CreatePlanRoom(pair.Value));
        maker = new PlanMaker(file.Plan, [.. PlanRooms.Values]);
    }

    /// <summary>What <c>tunnels.json</c> says.</summary>
    public TunnelsFile File { get; }

    public IReadOnlyCollection<Room> Rooms => rooms.Values;

    /// <summary>The rooms as a plan sees them, by their names.</summary>
    public IReadOnlyDictionary<string, PlanRoom> PlanRooms { get; }

    /// <summary>Lays out the tunnels of a night.</summary>
    /// <param name="number">Its number, from 1 to <see cref="TunnelsFile.Nights"/>.</param>
    public Plan MakePlan(int number)
    {
        return maker.Make(number);
    }

    /// <summary>Finds the room of a place, mirrored when the plan says so.</summary>
    public Room GetRoom(PlanPlace place)
    {
        return (place.IsMirrored ? mirroredRooms : rooms)[place.Room];
    }

    /// <summary>Finds who comes in a room.</summary>
    /// <param name="room">The room.</param>
    /// <param name="level">The level, counted from 0.</param>
    /// <returns>The waves, or null for a quiet room.</returns>
    public WavesFile? GetWaves(Room room, int level)
    {
        return room.File.Waves is IReadOnlyList<string> files ? waves[files[Math.Min(level, files.Count - 1)]] : null;
    }

    /// <summary>Reads all files, and checks what they say about each other.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="look">How rooms look.</param>
    /// <param name="enemies">Everybody who can come.</param>
    /// <exception cref="ShvlchckException">Thrown when a file has a mistake.</exception>
    public static Tunnels Load(GameData data, RoomLookFile look, EnemiesFile enemies)
    {
        TunnelsFile file = data.Read(TunnelsFile.FileName, TunnelsFile.Format);
        Room[] rooms =
        [
            .. data.FileNames
                .Where(name => name.StartsWith(RoomsFolder, StringComparison.Ordinal) && name.EndsWith(Ending, StringComparison.Ordinal))
                .Order(StringComparer.Ordinal)
                .Select(name => Room.Load(data, name[RoomsFolder.Length..^Ending.Length], look)),
        ];
        HallFile hall = data.Read(HallFile.FileName, HallFile.Format);
        Dictionary<string, WavesFile> waves = [];

        foreach (Room room in rooms)
        {
            ThrowIfPromiseIsBroken(room);

            if (room.File.Kind == RoomKinds.Hall && LandlordFight.FindMistake(room.CreateMap(), hall) is string mistakeOfHall)
            {
                throw DataMistake.In(room.FileName, mistakeOfHall);
            }

            foreach (string waveFile in room.File.Waves ?? [])
            {
                // Every room checks the file, because its marks may be missing in one of them.
                waves[waveFile] = WavesFile.Load(data, waveFile, enemies, room.CreateMap());
            }
        }

        return PlanRulesCheck.FindMistakes(file.Plan, [.. rooms.Select(CreatePlanRoom)]).FirstOrDefault() is string mistake
            ? throw DataMistake.In(TunnelsFile.FileName, mistake)
            : new Tunnels(file, rooms, waves);
    }

    private static PlanRoom CreatePlanRoom(Room room)
    {
        return new PlanRoom(room.Name, room.File.Kind, room.File.Levels, room.Exits.Count);
    }

    /// <summary>The sign at the way says what is in the room, so it has to be there.</summary>
    private static void ThrowIfPromiseIsBroken(Room room)
    {
        string kind = room.File.Kind;
        IReadOnlyList<TileMark> marks = room.CreateMap().Marks;

        foreach (string promised in RoomKinds.PromisedMarks)
        {
            int needed = RoomKinds.GetPromise(kind).Contains(promised) ? 1 : 0;
            int found = marks.Count(mark => mark.Name == promised);

            if (found != needed)
            {
                throw DataMistake.In(room.FileName, $"A room of the kind '{kind}' needs {needed} tiles with the mark '{promised}', but there are {found}.");
            }
        }

        if ((room.File.Waves is { Count: > 0 }) != RoomKinds.HasEnemies(kind))
        {
            throw DataMistake.In(
                room.FileName, RoomKinds.HasEnemies(kind) ? $"A room of the kind '{kind}' needs 'waves'." : $"Nobody attacks in a room of the kind '{kind}', so remove 'waves'.");
        }
    }
}
