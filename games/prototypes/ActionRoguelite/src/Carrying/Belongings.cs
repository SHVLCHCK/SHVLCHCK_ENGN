// 261231_code
// 261231_documentation
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Inventory;
using Shvlchck.Games.ActionRoguelite.Numbers;
using Shvlchck.Games.ActionRoguelite.Upgrades;

namespace Shvlchck.Games.ActionRoguelite.Carrying;

/// <summary>Everything that is hers: what is in the bag and in the storage chest, and what she wears.</summary>
internal sealed class Belongings
{
    public const int Bag = 0;
    public const int Chest = 1;
    public const int Worn = 2;

    private const string HatKind = "hat";
    private const string BootsKind = "boots";

    private readonly int toolSquare;
    private readonly int jarSquare;
    private readonly int hatSquare;
    private readonly int bootsSquare;

    /// <param name="rules">What the files say.</param>
    /// <param name="things">What she has, or null for what she begins with.</param>
    /// <param name="bagSquares">How many squares the bag has, or null for what inventory.json says.</param>
    public Belongings(CarryingRules rules, IReadOnlyList<PlacedThing>? things = null, int? bagSquares = null)
    {
        Rules = rules;
        Grids = rules.CreateGrids(bagSquares);
        toolSquare = FindSquareFor(rules.Tools[0]);
        jarSquare = FindSquareFor(rules.Jars[0]);
        hatSquare = FindSquareOfKind(HatKind);
        bootsSquare = FindSquareOfKind(BootsKind);
        Load(things ?? rules.ListStart());
    }

    public CarryingRules Rules { get; }

    public ThingGrids Grids { get; }

    /// <summary>Which tool she holds, by its number in heroine.json.</summary>
    public int ToolNumber => FindNumber(Rules.Tools, toolSquare);

    /// <summary>Which jar she wears, by its number in heroine.json.</summary>
    public int JarNumber => FindNumber(Rules.Jars, jarSquare);

    /// <summary>Whether she wears a jar. Before the beehives are back, she has none.</summary>
    public bool HasJar => !Grids.GetSquares(Worn)[jarSquare].IsEmpty;

    /// <summary>The hat that she wears, or null.</summary>
    public string? Hat => FindWorn(hatSquare);

    /// <summary>The boots that she found and wears, or null while she goes in her own.</summary>
    public string? Boots => FindWorn(bootsSquare);

    /// <summary>How many bricks are in the bag.</summary>
    public int Bricks => Grids.Count(Bag, CarryingRules.Brick);

    /// <summary>How many honey cakes are in the bag.</summary>
    public int Cakes => Grids.Count(Bag, CarryingRules.Cake);

    /// <summary>Puts everything where it was. She always has a tool in her hands, whatever a file says.</summary>
    public void Load(IReadOnlyList<PlacedThing> things)
    {
        _ = Grids.Load(things);
        FillNeeded(toolSquare, Rules.Tools);
    }

    /// <summary>Finds out whether she has a thing, wherever it is.</summary>
    public bool Has(string thing)
    {
        return Grids.Count(Bag, thing) + Grids.Count(Chest, thing) + Grids.Count(Worn, thing) > 0;
    }

    /// <summary>Takes the next tool out of the bag, and puts the one in her hands into its square.</summary>
    /// <returns>Whether there was another one.</returns>
    public bool TakeNextTool()
    {
        return TakeNext(Rules.Tools, toolSquare);
    }

    /// <summary>Takes the next jar out of the bag, and puts the one that she wears into its square.</summary>
    /// <returns>Whether there was another one.</returns>
    public bool TakeNextJar()
    {
        return TakeNext(Rules.Jars, jarSquare);
    }

    /// <summary>Lists what the things that she wears do to the numbers.</summary>
    /// <param name="with">A thing that counts in place of what she wears there, or null.</param>
    /// <param name="without">A thing that does not count although she wears it, or null.</param>
    public IReadOnlyList<NumberSource> ListSources(string? with = null, string? without = null)
    {
        List<NumberSource> sources = [];
        int? place = with is null ? null : FindSquareFor(with);

        for (int square = 0; square < Grids.GetSquares(Worn).Length; square++)
        {
            ThingStack stack = Grids.GetSquares(Worn)[square];
            string? thing = square == place ? with : stack.IsEmpty || stack.Thing == without ? null : stack.Thing;

            if (thing is not null && Rules.Items[thing].Changes is IReadOnlyList<NumberChange> changes)
            {
                sources.Add(new NumberSource(thing, UpgradeMath.WornGroup, 1, changes));
            }
        }

        return sources;
    }

    /// <summary>Lists the names of the things that she wears.</summary>
    public IReadOnlyList<string> ListWorn()
    {
        return [.. Grids.List().Where(placed => placed.Grid == Grids.Grids[Worn].Name).Select(placed => placed.Stack.Thing)];
    }

    /// <summary>Gives what she wears where another thing would go, or null when nothing is there or it cannot be worn.</summary>
    public string? FindWornInstead(string thing)
    {
        return Rules.Wearables.Contains(thing) && Grids.GetSquares(Worn)[FindSquareFor(thing)] is { IsEmpty: false } worn ? worn.Thing : null;
    }

    /// <summary>Finds the first place that is for a thing.</summary>
    private int FindSquareFor(string thing)
    {
        return FindSquareOfKind(Rules.Items[thing].Kind);
    }

    private int FindSquareOfKind(string kind)
    {
        IReadOnlyList<WornPlace> places = Rules.Inventory.Worn;
        return Enumerable.Range(0, places.Count).First(square => places[square].Accepts.Contains(kind));
    }

    private string? FindWorn(int square)
    {
        ThingStack worn = Grids.GetSquares(Worn)[square];
        return worn.IsEmpty ? null : worn.Thing;
    }

    private int FindNumber(IReadOnlyList<string> things, int square)
    {
        ThingStack worn = Grids.GetSquares(Worn)[square];

        for (int number = 0; number < things.Count; number++)
        {
            if (things[number] == worn.Thing)
            {
                return number;
            }
        }

        return 0;
    }

    private bool TakeNext(IReadOnlyList<string> things, int square)
    {
        int now = FindNumber(things, square);

        for (int step = 1; step < things.Count; step++)
        {
            if (Grids.Find(Bag, things[(now + step) % things.Count]) is SquarePlace place)
            {
                return Grids.Move(place, new SquarePlace(Worn, square)) == MoveAnswer.Done;
            }
        }

        return false;
    }

    /// <summary>A file that was changed by hand can leave her without a tool. Then she takes one that she has, or gets the first one again.</summary>
    private void FillNeeded(int square, IReadOnlyList<string> things)
    {
        if (!Grids.GetSquares(Worn)[square].IsEmpty)
        {
            return;
        }

        SquarePlace? found = things.Select(thing => Grids.Find(Bag, thing) ?? Grids.Find(Chest, thing)).FirstOrDefault(place => place is not null);

        if (found is SquarePlace place)
        {
            Grids.Move(place, new SquarePlace(Worn, square));
        }
        else
        {
            Grids.Add(Worn, new ThingStack(things[0]));
        }
    }
}
