// 261231_code
// 261231_documentation
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.MapRooms;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.ActionRoguelite.Village;

/// <summary>What the village gives and what it costs, without any picture. It only reads the state, and the state says what stands.</summary>
internal sealed class VillageRules
{
    private readonly CarryingRules carrying;

    private VillageRules(VillageFile file, IReadOnlyDictionary<string, ConversationFile> conversations, TileMap map, CarryingRules carrying)
    {
        Map = map;
        File = file;
        Conversations = conversations;
        this.carrying = carrying;
    }

    public VillageFile File { get; }

    public IReadOnlyList<VillageBuilding> Buildings => File.Buildings;

    /// <summary>Where she can walk.</summary>
    public TileMap Map { get; }

    /// <summary>What those who live in the village say, by the names of the files.</summary>
    public IReadOnlyDictionary<string, ConversationFile> Conversations { get; }

    /// <summary>Reads village.json and checks that every building gives something that there is.</summary>
    /// <exception cref="ShvlchckException">Thrown when the file has a mistake.</exception>
    public static VillageRules Load(GameData data, CarryingRules carrying)
    {
        VillageFile file = data.Read(VillageFile.FileName, VillageFile.Format);
        if (FindMistake(file, ModelsFile.Load(data, RoomLookFile.ModelsFileName), carrying) is string mistake)
        {
            throw DataMistake.In(VillageFile.FileName, mistake);
        }

        // Outside of the village nobody walks.
        TileMap map = TileMap.Load(data, VillageFile.FileName, file.Map);
        map.IsSolidAboveAndBelow = true;

        // The conversations ask for what stands.
        IEnumerable<string> facts = file.Buildings.SelectMany(building => new[] { $"{building.Name}-home", $"{building.Name}-built", $"{building.Name}-large" }).Concat(Story.StoryFacts.Computed);
        var conversations = ConversationFile.LoadAll(data, file.Villagers.Select(villager => villager.Conversation), file.Talk, facts);
        return new VillageRules(file, conversations, map, carrying);
    }

    public VillageBuilding Find(string name)
    {
        return Buildings.First(building => building.Name == name);
    }

    /// <summary>Gives what the next size of a building costs and gives, or null when it is as large as it gets.</summary>
    public VillageLevel? FindNext(VillageState state, string name)
    {
        VillageBuilding building = Find(name);
        int level = state.GetLevel(name);
        return level < building.Levels.Count ? building.Levels[level] : null;
    }

    /// <summary>Whether she can build the next size now.</summary>
    public bool CanBuild(VillageState state, string name, int bricks)
    {
        return state.IsHome(name) && FindNext(state, name) is VillageLevel next && bricks >= next.Bricks;
    }

    /// <summary>Gives the lost thing that the next room of a lost thing holds, or null when all are home.</summary>
    public VillageBuilding? FindNextLost(VillageState state)
    {
        return Buildings.FirstOrDefault(building => !state.IsHome(building.Name));
    }

    /// <summary>How many honey cakes she gets at the beginning of each night.</summary>
    public int CountCakes(VillageState state)
    {
        return Built(state).Max(level => level.Cakes) ?? 0;
    }

    /// <summary>How often a night she can swap the upgrades that she is offered.</summary>
    public int CountSwaps(VillageState state)
    {
        return Built(state).Max(level => level.Swaps) ?? 0;
    }

    public int CountBagSquares(VillageState state)
    {
        return Math.Max(Built(state).Max(level => level.BagSquares) ?? 0, carrying.Inventory.BagSquares);
    }

    /// <summary>Whether something is given by a building that does not stand yet, so no chest may give it before.</summary>
    public bool IsStillToBuild(VillageState state, string thing)
    {
        return Buildings.Any(building => building.Levels.Select((level, index) => (level, index))
            .Any(entry => entry.index >= state.GetLevel(building.Name) && entry.level.Things?.Contains(thing) == true));
    }

    /// <summary>Gives the sizes of all buildings that stand.</summary>
    private IEnumerable<VillageLevel> Built(VillageState state)
    {
        return Buildings.SelectMany(building => building.Levels.Take(state.GetLevel(building.Name)));
    }

    private static string? FindMistake(VillageFile file, ModelsFile modelsFile, CarryingRules carrying)
    {
        if (file.Buildings.Count == 0)
        {
            return "'buildings' needs at least one.";
        }

        if (file.Buildings.GroupBy(building => building.Name).FirstOrDefault(group => group.Count() > 1) is { Key: string twice })
        {
            return $"There are two buildings with the name '{twice}'.";
        }

        foreach (VillageBuilding building in file.Buildings)
        {
            if (building.Levels.Count == 0)
            {
                return $"buildings.{building.Name}: 'levels' needs at least one.";
            }

            foreach (VillageLevel level in building.Levels)
            {
                if (level is { Cakes: null, Things: null, Swaps: null, BagSquares: null, IsTheEnd: null })
                {
                    return $"buildings.{building.Name}: A size that costs {level.Bricks} bricks gives nothing. "
                        + "Give it 'cakes', 'things', 'swaps', 'bagSquares' or 'isTheEnd'.";
                }

                if (level.Things?.FirstOrDefault(thing => !carrying.Items.ContainsKey(thing)) is string unknown)
                {
                    return $"buildings.{building.Name}: There is no thing '{unknown}' in {ItemsFile.FileName}.";
                }
            }
        }

        IEnumerable<string> models = file.Buildings.SelectMany(building => building.Levels).Select(level => level.Model)
            .Concat(file.Scenery.Select(scenery => scenery.Model)).Append(file.EmptyPlace);

        if (models.FirstOrDefault(model => !modelsFile.Models.ContainsKey(model)) is string lost)
        {
            return $"There is no model '{lost}' in {RoomLookFile.ModelsFileName}.";
        }

        IEnumerable<string> owners = file.Lamps.Select(lamp => lamp.Building).Concat(file.Effects.Select(effect => effect.Building)).OfType<string>();
        return owners.FirstOrDefault(owner => file.Buildings.All(building => building.Name != owner)) is string stranger
            ? $"There is no building '{stranger}', but a lamp or an effect belongs to it."
            : file.Lights.Count == 0 ? "'lights' needs at least one." : null;
    }
}
