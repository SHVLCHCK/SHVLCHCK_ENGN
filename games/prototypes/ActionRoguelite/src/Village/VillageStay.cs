// 261231_code
// 261231_documentation
using Shvlchck.Games.ActionRoguelite.Bag;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Inventory;
using Shvlchck.Games.ActionRoguelite.Numbers;
using Shvlchck.Games.ActionRoguelite.Upgrades;

namespace Shvlchck.Games.ActionRoguelite.Village;

/// <summary>
/// What is hers while she is in the village: her bag, the storage chest, what she wears, the bricks at home and what stands. Everything that changes is
/// saved at once.
/// </summary>
internal sealed class VillageStay : IBagHolder
{
    private readonly FightFiles fight;
    private readonly NightSave save;
    private FightFiles files;

    public VillageStay(FightFiles fight, NightSave save)
    {
        this.fight = fight;
        this.save = save;
        State = save.ReadVillage();
        Belongings = new Belongings(fight.Carrying, save.ReadThings(fight.Carrying), Rules.CountBagSquares(State));
        files = UpgradeMath.Apply(fight, new Dictionary<string, int>(), Belongings.ListSources());
    }

    public VillageRules Rules => fight.Village;

    public VillageState State { get; }

    public Belongings Belongings { get; private set; }

    public bool IsChestHere => true;

    public FightFiles Files => files;

    public int BaseHearts => fight.Fight.Heroine.Health;

    public int MostHealth => files.Fight.Heroine.Health;

    /// <summary>In the village she is well.</summary>
    public int Health => MostHealth;

    public int Bricks => Belongings.Bricks;

    public int KeptBricks => save.KeptBricks;

    /// <summary>Whether she can pay for the next size of a building.</summary>
    public bool CanBuild(string name)
    {
        return Rules.CanBuild(State, name, KeptBricks);
    }

    /// <summary>Pays for the next size of a building, and gets what it gives.</summary>
    /// <returns>What it gave, or null when she cannot build it.</returns>
    public VillageLevel? Build(string name)
    {
        if (!CanBuild(name))
        {
            return null;
        }

        VillageLevel level = Rules.FindNext(State, name)!;
        State.SetLevel(name, State.GetLevel(name) + 1);
        save.Pay(level.Bricks);

        if (level.BagSquares is not null)
        {
            Belongings = new Belongings(fight.Carrying, Belongings.Grids.List(), Rules.CountBagSquares(State));
        }

        foreach (string thing in level.Things ?? [])
        {
            Give(thing);
        }

        Store();
        return level;
    }

    public void CountWorn()
    {
        files = UpgradeMath.Apply(fight, new Dictionary<string, int>(), Belongings.ListSources());
    }

    public IReadOnlyDictionary<string, NumberResult> CountNumbers(string? instead = null)
    {
        return UpgradeMath.CountNumbers(fight.Upgrades, new Dictionary<string, int>(), Belongings.ListSources(with: instead));
    }

    public IReadOnlyDictionary<string, NumberResult> CountNumbersWithout(string thing)
    {
        return UpgradeMath.CountNumbers(fight.Upgrades, new Dictionary<string, int>(), Belongings.ListSources(without: thing));
    }

    /// <summary>There is no ground to lay it on in the village, where the chest is.</summary>
    public MoveAnswer PutDown(SquarePlace square)
    {
        return MoveAnswer.NothingThere;
    }

    public bool CanPutDown => false;

    public (bool Ate, CarryingNews News) TryEat()
    {
        return (false, new CarryingNews(CarryingNewsKind.NotHungry));
    }

    /// <summary>Writes what is hers into the player's files.</summary>
    public void Store()
    {
        save.WriteVillage(State, Belongings.Grids.List());
    }

    /// <summary>A thing goes into the bag, or into the chest when the bag is full. A first jar goes on at once.</summary>
    private void Give(string thing)
    {
        if (Belongings.Has(thing))
        {
            return;
        }

        if (Belongings.Grids.Add(Belongings.Bag, new ThingStack(thing)) != MoveAnswer.Done)
        {
            Belongings.Grids.Add(Belongings.Chest, new ThingStack(thing));
        }

        if (!Belongings.HasJar && Belongings.Grids.Find(Belongings.Bag, thing) is SquarePlace place && fight.Carrying.Jars.Contains(thing))
        {
            Belongings.Grids.Send(place, Belongings.Worn);
        }

        CountWorn();
    }
}
