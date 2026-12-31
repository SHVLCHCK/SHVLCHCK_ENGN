// 261231_code
// 261231_documentation
using Shvlchck.Traps;
using System.Globalization;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Story;
using Shvlchck.Games.ActionRoguelite.Village;
using Shvlchck.Inventory;
using Shvlchck.LevelPlans;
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
/// <param name="Upgrades">How often she has each upgrade, by its name.</param>
/// <param name="Things">What was in her bag, in her chest and on her when she came in, or null for what she has before the first night.</param>
/// <param name="Tally">What happened before this room.</param>
/// <param name="Visited">The places where she was, in their order, with this one.</param>
/// <param name="Found">The places where she opened or found what the sign promised.</param>
internal sealed record SavedNight(
    int Number,
    int Place,
    int? Health,
    IReadOnlyDictionary<string, int> Upgrades,
    IReadOnlyList<PlacedThing>? Things,
    NightTally Tally,
    IReadOnlyList<int> Visited,
    IReadOnlyList<int> Found,
    int Swapped = 0)
{
    /// <summary>The beginning of a night.</summary>
    /// <param name="number">The number of the night.</param>
    /// <param name="things">What she has, or null for what she has before the first night.</param>
    public static SavedNight Begin(int number, IReadOnlyList<PlacedThing>? things = null)
    {
        return new SavedNight(number, 0, null, new Dictionary<string, int>(), things, default, [0], []);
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
            upgrades,
            visit.Belongings.Grids.List(),
            Tally.Add(visit),
            [.. Visited, next],
            visit.HasFoundThing ? [.. Found, Place] : Found,
            Swapped);
    }
}

/// <summary>Saves one night in the player's files together with everything that is hers, and reads it again.</summary>
/// <param name="files">The player's files.</param>
/// <param name="warnings">Gets the details when something goes wrong. Without it, the console does.</param>
internal sealed class NightSave(PlayerFiles files, TextWriter? warnings = null)
{
    /// <summary>The names of the buildings, as village.json has them.</summary>
    private static readonly string[] VillageNames = ["oven", "anvil", "beehives", "bench", "bell"];


    private const string Night = "night";
    private const string Place = "place";
    private const string Health = "health";

    /// <summary>A night from before she had a bag says these three as numbers.</summary>
    private const string OldTool = "tool";
    private const string OldJar = "jar";
    private const string OldBricks = "bricks";
    private const string Beaten = "beaten";
    private const string Treasures = "treasures";
    private const string Lost = "lost";
    private const string Visitors = "visitors";
    private const string Walls = "walls";

    /// <summary>The bricks of all nights before, which wait for the village.</summary>
    private const string BricksAtHome = "bricks-at-home";
    private const string UpgradeStart = "upgrade-";
    private const string VisitedStart = "visited-";
    private const string FoundStart = "found-";
    private const string Swapped = "swapped";
    private const string VillageStart = "village-";
    private const string HomeStart = "home-";

    /// <summary>What the story has said and seen begins with this, and outlives every night.</summary>
    private const string StoryStart = "story-";
    private const string StoryNights = "story-nights";
    private const string StoryOutcome = "story-outcome";
    private const string StoryFound = "story-found";
    private static readonly string[] StoryNumbers = [StoryNights, StoryOutcome, StoryFound, "story-night-letters", "story-letter-night", "story-building-letters"];

    /// <summary>The titles are only for whoever looks into the file.</summary>
    private readonly SingleSave save = new(files, "No night", warnings);

    /// <summary>What went wrong with the file and is still so.</summary>
    public PlayerFileProblem Problem => save.Problem;

    /// <summary>How many bricks she has brought home in all nights before.</summary>
    public int KeptBricks => Math.Max(save.Memory.GetNumber(BricksAtHome) ?? 0, 0);

    /// <summary>How many nights are over.</summary>
    public int Nights => GetStoryNumber(StoryNights);

    /// <summary>How the last night ended.</summary>
    public NightOutcome LastOutcome => (NightOutcome)GetStoryNumber(StoryOutcome);

    /// <summary>Whether something lost was found in the last night.</summary>
    public bool HasFoundLost => GetStoryNumber(StoryFound) > 0;

    public bool HasStory(string fact)
    {
        return save.Memory.HasFact(StoryStart + fact);
    }

    /// <summary>Remembers something of the story, and saves it at once.</summary>
    public void AddStory(string fact)
    {
        save.Memory.AddFact(StoryStart + fact);
        save.Save();
    }

    public int GetStoryNumber(string name)
    {
        return Math.Max(save.Memory.GetNumber(name) ?? 0, 0);
    }

    public void SetStoryNumber(string name, int number)
    {
        save.Memory.SetNumber(name, number);
        save.Save();
    }

    /// <summary>Counts a night that is over. Call it before the night is forgotten.</summary>
    public void CountNight(NightOutcome outcome, bool foundLost)
    {
        save.Memory.SetNumber(StoryNights, Nights + 1);
        save.Memory.SetNumber(StoryOutcome, (int)outcome);
        save.Memory.SetNumber(StoryFound, foundLost ? 1 : 0);
        save.Save();
    }

    /// <summary>Gives what is hers between two nights, or null when nothing was saved yet.</summary>
    /// <param name="carrying">Which bags and chests there are.</param>
    public IReadOnlyList<PlacedThing>? ReadThings(CarryingRules carrying)
    {
        GameMemory memory = save.Memory;
        PlacedThing[] things =
        [
            .. from grid in carrying.CreateGrids().Grids
               from saved in memory.GetThings(grid.Name) ?? []
               select new PlacedThing(grid.Name, saved.Square, new ThingStack(saved.Thing, saved.Count, saved.Variant)),
        ];
        return things.Length > 0 ? things : null;
    }

    /// <summary>Gives the saved night, or null when there is none.</summary>
    /// <param name="fight">The upgrades and things that there are. Others in the file are left out.</param>
    public SavedNight? Read(FightFiles fight)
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
            fight.Upgrades.Upgrades.Keys.Where(name => Get(UpgradeStart + name) > 0).ToDictionary(name => name, name => Get(UpgradeStart + name)),
            ReadThings(fight.Carrying) ?? fight.Carrying.ListEverything(Get(OldTool), Get(OldJar), Get(OldBricks)),
            new NightTally(Get(Beaten), Get(Treasures), Get(Lost), Get(Visitors), Get(Walls)),
            ReadPlaces(memory, VisitedStart),
            ReadPlaces(memory, FoundStart),
            Get(Swapped));

        int Get(string name)
        {
            return Math.Max(memory.GetNumber(name) ?? 0, 0);
        }
    }

    /// <summary>Saves a night at the beginning of a room.</summary>
    /// <param name="night">The night.</param>
    /// <param name="place">Where she is in the plan.</param>
    /// <param name="room">The room there.</param>
    public void Write(SavedNight night, LevelPlanPlace place, Room room)
    {
        // Facts can only be added, so another night begins with nothing. Within a night, there are only more of them.
        bool isAnother = save.Memory.GetNumber(Night) != night.Number || night.Visited.Count == 1;
        GameMemory memory = isAnother ? CreateMemoryWithoutNight(KeptBricks) : save.Memory;
        memory.SetNumber(Night, night.Number);
        memory.SetNumber(Place, night.Place);
        SetThings(memory, night.Things);

        foreach ((string name, int count) in night.Upgrades)
        {
            memory.SetNumber(UpgradeStart + name, count);
        }

        memory.SetNumber(Beaten, night.Tally.Beaten);
        memory.SetNumber(Treasures, night.Tally.Treasures);
        memory.SetNumber(Lost, night.Tally.Lost);
        memory.SetNumber(Visitors, night.Tally.Visitors);
        memory.SetNumber(Walls, night.Tally.Walls);
        memory.SetNumber(Swapped, night.Swapped);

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

        SavedPlace savedPlace = new($"Night {night.Number}, level {place.Level + 1}", room.FileName, room.Start.X, room.Start.Y, "");

        if (isAnother)
        {
            save.StartAgain(memory, savedPlace);
        }
        else
        {
            save.Save(savedPlace);
        }
    }

    /// <summary>Reads which lost things are home and what stands.</summary>
    public VillageState ReadVillage()
    {
        GameMemory memory = save.Memory;
        VillageState state = new();

        foreach (string name in memory.Facts.Where(fact => fact.StartsWith(HomeStart, StringComparison.Ordinal)))
        {
            state.BringHome(name[HomeStart.Length..]);
        }

        foreach (string name in VillageNames)
        {
            state.SetLevel(name, memory.GetNumber(VillageStart + name) ?? 0);
        }

        return state;
    }

    /// <summary>Saves what stands and what is home, and, when given, everything that is hers.</summary>
    /// <param name="state">What stands and what is home.</param>
    /// <param name="things">Everything that is hers, or null when that stays as it is.</param>
    /// <param name="paidBricks">How many of the bricks at home she has paid for it.</param>
    public void WriteVillage(VillageState state, IReadOnlyList<PlacedThing>? things = null, int paidBricks = 0)
    {
        save.Memory.SetNumber(BricksAtHome, Math.Max(KeptBricks - paidBricks, 0));
        SetVillage(save.Memory, state);
        SetThings(save.Memory, things);
        save.Save();
    }

    /// <summary>Forgets the night, because it is over.</summary>
    /// <param name="broughtHome">How many bricks she brings home from it.</param>
    /// <param name="things">What stays hers.</param>
    public void Forget(int broughtHome, IReadOnlyList<PlacedThing> things)
    {
        GameMemory memory = CreateMemoryWithoutNight(KeptBricks + broughtHome);
        SetThings(memory, things);
        save.StartAgain(memory);
    }

    /// <summary>
    /// Makes a memory with what outlives every night, apart from her things: the story, the village and the bricks at home. The saved game stays as it is
    /// until the new memory is complete.
    /// </summary>
    private GameMemory CreateMemoryWithoutNight(int keptBricks)
    {
        GameMemory memory = new();

        foreach (string fact in save.Memory.Facts.Where(fact => fact.StartsWith(StoryStart, StringComparison.Ordinal)))
        {
            memory.AddFact(fact);
        }

        foreach (string name in StoryNumbers)
        {
            memory.SetNumber(name, GetStoryNumber(name));
        }

        memory.SetNumber(BricksAtHome, keptBricks);
        SetVillage(memory, ReadVillage());
        return memory;
    }

    private static void SetVillage(GameMemory memory, VillageState state)
    {
        foreach (string name in state.Home)
        {
            memory.AddFact(HomeStart + name);
        }

        foreach ((string name, int level) in state.Levels)
        {
            memory.SetNumber(VillageStart + name, level);
        }
    }

    /// <summary>Also says which bags are empty, because a file without them is from before she had one.</summary>
    private static void SetThings(GameMemory memory, IReadOnlyList<PlacedThing>? things)
    {
        if (things is null)
        {
            return;
        }

        foreach (string grid in CarryingRules.GridNames)
        {
            memory.SetThings(
                grid,
                things.Where(thing => thing.Grid == grid).Select(thing => new SavedThing
                {
                    Square = thing.Square,
                    Thing = thing.Stack.Thing,
                    Count = thing.Stack.Count,
                    Variant = thing.Stack.Variant,
                }));
        }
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
