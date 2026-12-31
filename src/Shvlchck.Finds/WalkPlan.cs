// 261230_code
// 261230_documentation
using Shvlchck.TileMaps;

namespace Shvlchck.Finds;

/// <summary>What a <see cref="FindsWorld"/> and the rules come to: the ground, and everything that can be done on it.</summary>
internal sealed class WalkPlan
{
    private const string ChestsGroup = "chests";
    private const string DoorsGroup = "doors";

    private readonly FindsRules rules;
    private readonly FindsWorld world;
    private readonly TileMap[] maps;
    private readonly string?[][,] blockers;
    private readonly (int Area, int Column, int Row)[][,] exits;

    private WalkPlan(FindsRules rules, FindsWorld world)
    {
        this.rules = rules;
        this.world = world;

        if (world.Areas.Select(area => area.FileName).Distinct().Count() != world.Areas.Count)
        {
            throw new ArgumentException("Two areas have the same file name.", nameof(world));
        }

        maps = [.. world.Areas.Select(area => area.Map)];
        blockers = [.. maps.Select(map => new string?[map.Columns, map.Rows])];
        exits = [.. maps.Select(CreateNoExits)];
    }

    public List<Deed> Deeds { get; } = [];

    public List<string> Mistakes { get; } = [];

    /// <summary>The ground, or null when there is no place to begin.</summary>
    public WalkGround? Ground { get; private set; }

    public static WalkPlan Create(FindsRules rules, FindsWorld world)
    {
        WalkPlan plan = new(rules, world);
        plan.AddChestsAndDoors(ChestsGroup, rules.Chests);
        plan.AddChestsAndDoors(DoorsGroup, rules.Doors);
        plan.AddSources();
        plan.AddExits();
        plan.AddGround();
        return plan;
    }

    public bool IsOpenDoor(WalkState state, string name)
    {
        return rules.Doors.ContainsKey(name) && state.Facts.Contains(FindsRules.GetOpenedFact(name));
    }

    private static (int Area, int Column, int Row)[,] CreateNoExits(TileMap map)
    {
        (int Area, int Column, int Row)[,] none = new (int, int, int)[map.Columns, map.Rows];

        for (int column = 0; column < map.Columns; column++)
        {
            for (int row = 0; row < map.Rows; row++)
            {
                none[column, row] = (-1, 0, 0);
            }
        }

        return none;
    }

    private static TileMark[] FindMarks(TileMap map, string name)
    {
        return [.. map.Marks.Where(mark => mark.Name == name)];
    }

    private void AddChestsAndDoors<TEntry>(string group, IReadOnlyDictionary<string, TEntry> entries)
        where TEntry : LockEntry
    {
        foreach ((string name, TEntry entry) in entries)
        {
            (int Area, TileMark[] Tiles)[] found =
            [
                .. maps.Select((map, area) => (Area: area, Tiles: FindMarks(map, name))).Where(place => place.Tiles.Length > 0),
            ];

            bool isDoor = group == DoorsGroup;
            string what = isDoor ? "door" : "chest";

            if (found.Length != 1)
            {
                Mistakes.Add(rules.Describe(group, name, found.Length == 0
                    ? $"The {what} '{name}' is on no map. Give a tile of a map the mark '{name}' in its legend."
                    : $"The {what} '{name}' is on several maps. Give each its own name."));
                continue;
            }

            if (!isDoor && found[0].Tiles.Length > 1)
            {
                Mistakes.Add(rules.Describe(group, name, $"The chest '{name}' is on {found[0].Tiles.Length} tiles. A chest has one."));
                continue;
            }

            foreach (TileMark tile in found[0].Tiles)
            {
                blockers[found[0].Area][tile.Column, tile.Row] = name;
            }

            Deeds.Add(CreateDeed(name, isDoor, entry, found[0].Area, found[0].Tiles));
        }
    }

    private static Deed CreateDeed(string name, bool isDoor, LockEntry entry, int area, TileMark[] tiles)
    {
        ChestEntry? chest = entry as ChestEntry;

        return new Deed
        {
            Name = name,
            IsDoor = isDoor,
            NeedsFacts = entry.NeedsFacts ?? [],
            NeedsThing = entry.NeedsThing,
            UsesItUp = entry.UsesItUp == true,
            Holds = chest?.Holds ?? Deed.NoThings,
            SetsFacts = [FindsRules.GetOpenedFact(name), .. chest?.Sets ?? []],
            Area = area,
            Tiles = [.. tiles.Select(tile => (tile.Column, tile.Row))],
        };
    }

    private void AddSources()
    {
        foreach (FactSource source in world.Sources)
        {
            Deed deed = new() { NeedsFacts = source.Rule.Needs, SetsFacts = source.Rule.Sets };

            if (source.At is not MarkInArea at)
            {
                Deeds.Add(deed);
                continue;
            }

            int area = FindArea(at.Area);
            TileMark[] tiles = FindMarks(maps[area], at.Mark);

            if (tiles.Length == 0)
            {
                Mistakes.Add($"{at.Area}: no tile has the mark '{at.Mark}', where something sets {string.Join(", ", source.Rule.Sets)}.");
                continue;
            }

            Deeds.Add(deed with { Area = area, Tiles = [.. tiles.Select(tile => (tile.Column, tile.Row))] });
        }
    }

    private void AddExits()
    {
        for (int area = 0; area < world.Areas.Count; area++)
        {
            foreach ((string mark, MarkInArea target) in world.Areas[area].Exits)
            {
                int toArea = FindArea(target.Area);
                TileMark[] from = FindMarks(maps[area], mark);
                TileMark[] to = FindMarks(maps[toArea], target.Mark);

                if (from.Length == 0 || to.Length == 0)
                {
                    Mistakes.Add(
                        $"{(from.Length == 0 ? world.Areas[area].FileName : target.Area)}: no tile has the mark "
                        + $"'{(from.Length == 0 ? mark : target.Mark)}', which a way out needs.");
                    continue;
                }

                foreach (TileMark tile in from)
                {
                    exits[area][tile.Column, tile.Row] = (toArea, to[0].Column, to[0].Row);
                }
            }
        }
    }

    private void AddGround()
    {
        int area = FindArea(world.Start.Area);
        TileMark[] start = FindMarks(maps[area], world.Start.Mark);

        if (start.Length == 0)
        {
            Mistakes.Add($"{world.Start.Area}: no tile has the mark '{world.Start.Mark}', where a new game begins.");
            return;
        }

        Ground = new WalkGround(maps, blockers, exits, (area, start[0].Column, start[0].Row));
    }

    private int FindArea(string fileName)
    {
        for (int area = 0; area < world.Areas.Count; area++)
        {
            if (world.Areas[area].FileName == fileName)
            {
                return area;
            }
        }

        throw new ArgumentException(
            $"There is no area '{fileName}'. The areas are {string.Join(", ", world.Areas.Select(area => area.FileName))}.", nameof(world));
    }
}
