// 270101_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Finds;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Inventory;

namespace Shvlchck.Games.ActionRoguelite.Carrying;

/// <summary>Everything that the files say about things: what there is, what each does, and where it can be.</summary>
internal sealed class CarryingRules
{
    public const string FindsFileName = "finds.json";

    /// <summary>The bricks, for which the village builds houses. Enemies drop them under the same name.</summary>
    public const string Brick = RoomVisit.Brick;

    public const string Cake = "honey-cake";

    private const string BagName = "bag";
    private const string ChestName = "chest";
    private const string WornName = "worn";

    /// <summary>The names of the grids in a saved game.</summary>
    public static IReadOnlyList<string> GridNames { get; } = [BagName, ChestName, WornName];

    private readonly Dictionary<string, ThingRule> thingRules;
    private readonly ThingGridRule[] grids;

    private CarryingRules(FindsFile finds, ItemsFile items, CarryingFile inventory, HeroineFile heroine)
    {
        Finds = finds;
        Items = items.Items;
        Inventory = inventory;
        thingRules = items.Items
            .Select((item, order) => (item.Key, Rule: new ThingRule(item.Value.Kind, item.Value.MostInSquare ?? 1, order)))
            .ToDictionary(item => item.Key, item => item.Rule);
        grids =
        [
            ThingGridRule.CreateOpen(BagName, inventory.BagSquares),
            ThingGridRule.CreateOpen(ChestName, inventory.ChestSquares),
            new ThingGridRule(WornName, [.. inventory.Worn.Select(place => new SquareRule(place.Accepts, place.IsNeeded == true, place.Word))]),
        ];
        Tools = [.. heroine.Tools.Select(tool => items.Items.First(item => item.Value.Tool == tool.Name).Key)];
        Jars = [.. heroine.Jars.Select(jar => items.Items.First(item => item.Value.Jar == jar.Name).Key)];
        Wearables = [.. items.Items.Where(item => inventory.Worn.Any(place => place.Accepts.Contains(item.Value.Kind))).Select(item => item.Key)];
    }

    /// <summary>The names and sentences of all things. A chest or somebody in the village can give any of them.</summary>
    public FindsFile Finds { get; }

    /// <summary>What each thing is in a bag and what it does.</summary>
    public IReadOnlyDictionary<string, ItemEntry> Items { get; }

    public CarryingFile Inventory { get; }

    /// <summary>The things that are tools, in the order of heroine.json.</summary>
    public IReadOnlyList<string> Tools { get; }

    /// <summary>The things that are jars, in the order of heroine.json.</summary>
    public IReadOnlyList<string> Jars { get; }

    /// <summary>Everything that she can wear. There is only one of each.</summary>
    public IReadOnlyList<string> Wearables { get; }

    /// <summary>Reads the three files and checks what they say about each other.</summary>
    /// <exception cref="ShvlchckException">Thrown when a file has a mistake.</exception>
    public static CarryingRules Load(GameData data, HeroineFile heroine, UpgradesFile upgrades)
    {
        FindsFile finds = FindsFile.Load(data, FindsFileName);
        ItemsFile items = data.Read(ItemsFile.FileName, ItemsFile.Format);
        CarryingFile inventory = data.Read(CarryingFile.FileName, CarryingFile.Format);
        CarryingCheck.ThrowIfWrong(finds, items, inventory, heroine, upgrades);
        return new CarryingRules(finds, items, inventory, heroine);
    }

    /// <summary>Makes the empty bag, chest and places.</summary>
    /// <param name="bagSquares">How many squares the bag has, or null for what inventory.json says.</param>
    public ThingGrids CreateGrids(int? bagSquares = null)
    {
        ThingGridRule[] rules = bagSquares is int squares && squares != Inventory.BagSquares
            ? [ThingGridRule.CreateOpen(BagName, squares), grids[1], grids[2]]
            : grids;
        return new ThingGrids(thingRules, rules);
    }

    /// <summary>Lists what she has before the first night.</summary>
    /// <param name="tool">The tool that she wears instead of the first one, by its number in heroine.json, or null.</param>
    /// <param name="jar">The jar that she wears instead of the first one, or null.</param>
    /// <param name="bricks">How many bricks are in the bag too.</param>
    public IReadOnlyList<PlacedThing> ListStart(int? tool = null, int? jar = null, int bricks = 0)
    {
        return ListBelongings(isEverything: false, tool, jar, bricks);
    }

    /// <summary>
    /// Lists what a new game gave before there was a village: every tool and jar, and two honey cakes. A saved game from then keeps them, and so
    /// does a room that is tried.
    /// </summary>
    public IReadOnlyList<PlacedThing> ListEverything(int? tool = null, int? jar = null, int bricks = 0)
    {
        return ListBelongings(isEverything: true, tool, jar, bricks);
    }

    private IReadOnlyList<PlacedThing> ListBelongings(bool isEverything, int? tool, int? jar, int bricks)
    {
        ThingGrids start = CreateGrids();

        foreach (string worn in Inventory.StartsWearing)
        {
            start.Add(Belongings.Worn, new ThingStack(worn));
        }

        if (isEverything)
        {
            start.Add(Belongings.Worn, new ThingStack(Jars[0]));

            foreach (string thing in Tools.Concat(Jars).Where(thing => !Inventory.StartsWearing.Contains(thing) && thing != Jars[0]))
            {
                start.Add(Belongings.Bag, new ThingStack(thing));
            }
        }

        foreach ((string thing, int count) in Inventory.StartsWith)
        {
            start.Add(Belongings.Bag, new ThingStack(thing, count));
        }

        if (isEverything)
        {
            start.Add(Belongings.Bag, new ThingStack(Cake, 2));
        }

        Wear(tool, Tools);
        Wear(jar, Jars);

        // Whatever does not fit into the bag goes into the chest, so that nobody loses any.
        for (int brick = 0; brick < bricks; brick++)
        {
            if (start.Add(Belongings.Bag, new ThingStack(Brick)) != MoveAnswer.Done)
            {
                start.Add(Belongings.Chest, new ThingStack(Brick));
            }
        }

        return start.List();

        void Wear(int? number, IReadOnlyList<string> things)
        {
            if (number is int wanted && start.Find(Belongings.Bag, things[Math.Clamp(wanted, 0, things.Count - 1)]) is SquarePlace place)
            {
                start.Send(place, Belongings.Worn);
            }
        }
    }
}
