// 261231_code
// 261231_documentation
using System.Globalization;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Plans;
using Shvlchck.SavedGames;

namespace Shvlchck.Games.ActionRoguelite;

/// <summary>What happened in a night.</summary>
/// <param name="Beaten">How many enemies she beat.</param>
/// <param name="Treasures">How many chests she opened.</param>
/// <param name="Lost">How many lost things she found.</param>
/// <param name="Visitors">How many visitors she met.</param>
/// <param name="Walls">How many tiles of soft walls she broke.</param>
internal readonly record struct NightTally(int Beaten, int Treasures, int Lost, int Visitors, int Walls)
{
    /// <summary>Adds what happened in a room.</summary>
    public NightTally Add(RoomVisit visit)
    {
        string kind = visit.HasFoundThing ? visit.Room.File.Kind : "";
        return new NightTally(
            Beaten + visit.BeatenCount,
            Treasures + (kind == RoomKinds.Treasure ? 1 : 0),
            Lost + (kind == RoomKinds.Lost ? 1 : 0),
            Visitors + (kind == RoomKinds.Visitor ? 1 : 0),
            Walls + visit.SoftWalls.BrokenCount);
    }
}

/// <summary>Everything that is saved of a night. The rooms come from the number again.</summary>
/// <param name="Number">The number of the night.</param>
/// <param name="Place">Where she is in the plan. She goes on at the beginning of that room.</param>
/// <param name="Health">How many hearts she had when she came in, or null for all.</param>
/// <param name="ToolNumber">Which tool she held, counted from 0.</param>
/// <param name="JarNumber">Which kind of jars she wore, counted from 0.</param>
/// <param name="Upgrades">How often she has each upgrade, by its name.</param>
/// <param name="Bricks">How many bricks she carried when she came in.</param>
/// <param name="Tally">What happened before this room.</param>
/// <param name="Visited">The places where she was, in their order, with this one.</param>
/// <param name="Found">The places where she opened or found what the sign promised.</param>
internal sealed record SavedNight(
    int Number,
    int Place,
    int? Health,
    int ToolNumber,
    int JarNumber,
    IReadOnlyDictionary<string, int> Upgrades,
    int Bricks,
    NightTally Tally,
    IReadOnlyList<int> Visited,
    IReadOnlyList<int> Found)
{
    /// <summary>The beginning of a night.</summary>
    public static SavedNight Begin(int number)
    {
        return new SavedNight(number, 0, null, 0, 0, new Dictionary<string, int>(), 0, default, [0], []);
    }

    /// <summary>The night as it is in the next room.</summary>
    /// <param name="next">Where she goes.</param>
    /// <param name="visit">What happened in the room that she leaves.</param>
    /// <param name="health">How many hearts she has now, with those of a new upgrade.</param>
    /// <param name="upgrades">Her upgrades, with those that she chose in the room.</param>
    public SavedNight GoOn(int next, RoomVisit visit, int health, IReadOnlyDictionary<string, int> upgrades)
    {
        return new SavedNight(
            Number,
            next,
            health,
            visit.ToolNumber,
            visit.JarNumber,
            upgrades,
            Bricks + visit.BrickCount,
            Tally.Add(visit),
            [.. Visited, next],
            visit.HasFoundThing ? [.. Found, Place] : Found);
    }
}

/// <summary>Saves one night in the player's files, and reads it again.</summary>
/// <param name="files">The player's files.</param>
/// <param name="warnings">Gets the details when something goes wrong. Without it, the console does.</param>
internal sealed class NightSave(PlayerFiles files, TextWriter? warnings = null)
{
    private const string Night = "night";
    private const string Place = "place";
    private const string Health = "health";
    private const string Tool = "tool";
    private const string Beaten = "beaten";
    private const string Treasures = "treasures";
    private const string Lost = "lost";
    private const string Visitors = "visitors";
    private const string Walls = "walls";
    private const string Jar = "jar";
    private const string BricksCarried = "bricks";

    /// <summary>The bricks of all nights before, which wait for the village.</summary>
    private const string BricksAtHome = "bricks-at-home";
    private const string UpgradeStart = "upgrade-";
    private const string VisitedStart = "visited-";
    private const string FoundStart = "found-";

    /// <summary>The titles are only for whoever looks into the file.</summary>
    private readonly SingleSave save = new(files, "No night", warnings);

    /// <summary>What went wrong with the file and is still so.</summary>
    public PlayerFileProblem Problem => save.Problem;

    /// <summary>How many bricks she has brought home in all nights before.</summary>
    public int KeptBricks => Math.Max(save.Memory.GetNumber(BricksAtHome) ?? 0, 0);

    /// <summary>Gives the saved night, or null when there is none.</summary>
    /// <param name="upgradeNames">The upgrades that there are. Others in the file are left out.</param>
    public SavedNight? Read(IEnumerable<string> upgradeNames)
    {
        GameMemory memory = save.Memory;

        if (save.Place is null || memory.GetNumber(Night) is not (int number and > 0) || memory.GetNumber(Place) is not (int place and >= 0))
        {
            return null;
        }

        return new SavedNight(
            number,
            place,
            memory.GetNumber(Health),
            Get(Tool),
            Get(Jar),
            upgradeNames.Where(name => Get(UpgradeStart + name) > 0).ToDictionary(name => name, name => Get(UpgradeStart + name)),
            Get(BricksCarried),
            new NightTally(Get(Beaten), Get(Treasures), Get(Lost), Get(Visitors), Get(Walls)),
            ReadPlaces(memory, VisitedStart),
            ReadPlaces(memory, FoundStart));

        int Get(string name)
        {
            return Math.Max(memory.GetNumber(name) ?? 0, 0);
        }
    }

    /// <summary>Saves a night at the beginning of a room.</summary>
    /// <param name="night">The night.</param>
    /// <param name="place">Where she is in the plan.</param>
    /// <param name="room">The room there.</param>
    public void Write(SavedNight night, PlanPlace place, Room room)
    {
        // Facts can only be added, so another night begins with nothing. Within a night, there are only more of them.
        if (save.Memory.GetNumber(Night) != night.Number || night.Visited.Count == 1)
        {
            StartAgain(KeptBricks);
        }

        GameMemory memory = save.Memory;
        memory.SetNumber(Night, night.Number);
        memory.SetNumber(Place, night.Place);
        memory.SetNumber(Tool, night.ToolNumber);
        memory.SetNumber(Jar, night.JarNumber);
        memory.SetNumber(BricksCarried, night.Bricks);

        foreach ((string name, int count) in night.Upgrades)
        {
            memory.SetNumber(UpgradeStart + name, count);
        }

        memory.SetNumber(Beaten, night.Tally.Beaten);
        memory.SetNumber(Treasures, night.Tally.Treasures);
        memory.SetNumber(Lost, night.Tally.Lost);
        memory.SetNumber(Visitors, night.Tally.Visitors);
        memory.SetNumber(Walls, night.Tally.Walls);

        if (night.Health is int health)
        {
            memory.SetNumber(Health, health);
        }

        foreach (int visited in night.Visited)
        {
            memory.AddFact(VisitedStart + visited.ToString(CultureInfo.InvariantCulture));
        }

        foreach (int found in night.Found)
        {
            memory.AddFact(FoundStart + found.ToString(CultureInfo.InvariantCulture));
        }

        save.Save(new SavedPlace($"Night {night.Number}, level {place.Level + 1}", room.FileName, room.Start.X, room.Start.Y, ""));
    }

    /// <summary>Forgets the night, because it is over.</summary>
    /// <param name="broughtHome">How many bricks she brings home from it.</param>
    public void Forget(int broughtHome)
    {
        StartAgain(KeptBricks + broughtHome);
    }

    /// <summary>The bricks at home outlive every night.</summary>
    private void StartAgain(int keptBricks)
    {
        save.StartAgain();
        save.Memory.SetNumber(BricksAtHome, keptBricks);
        save.Save();
    }

    /// <summary>Every way leads to a place farther back in the plan, so the order of the numbers is the order of the visits.</summary>
    private static int[] ReadPlaces(GameMemory memory, string start)
    {
        return
        [
            .. memory.Facts
                .Where(fact => fact.StartsWith(start, StringComparison.Ordinal))
                .Select(fact => int.TryParse(fact.AsSpan(start.Length), CultureInfo.InvariantCulture, out int place) ? place : -1)
                .Where(place => place >= 0)
                .Order(),
        ];
    }
}
