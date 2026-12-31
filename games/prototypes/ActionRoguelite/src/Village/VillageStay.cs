// 261231_code
// 261231_documentation
using Shvlchck.Games.ActionRoguelite.Bag;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Upgrades;
using Shvlchck.Inventory;
using Shvlchck.Numbers;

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

    /// <summary>Whether everything that the next size of a building gives fits into the bag or the chest.</summary>
    public bool HasRoomFor(string name)
    {
        return Rules.FindNext(State, name) is not VillageLevel next || GiveAll(next) is not null;
    }

    /// <summary>Pays for the next size of a building, and gets what it gives. Without room for all of that, she pays nothing.</summary>
    /// <returns>What it gave, or null when she cannot build it.</returns>
    public VillageLevel? Build(string name)
    {
        if (!CanBuild(name) || Rules.FindNext(State, name) is not VillageLevel level || GiveAll(level) is not Belongings after)
        {
            return null;
        }

        State.SetLevel(name, State.GetLevel(name) + 1);
        Belongings = after;
        CountWorn();
        save.WriteVillage(State, Belongings.Grids.List(), level.Bricks);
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

    /// <summary>Gives everything of a size to a copy of what is hers, so that either all of it arrives or nothing changes.</summary>
    /// <returns>What is hers then, or null when not all of it fits.</returns>
    private Belongings? GiveAll(VillageLevel level)
    {
        int bagSquares = Math.Max(level.BagSquares ?? 0, Rules.CountBagSquares(State));
        Belongings after = new(fight.Carrying, Belongings.Grids.List(), bagSquares);
        return (level.Things ?? []).All(thing => Give(after, thing)) ? after : null;
    }

    /// <summary>A thing goes into the bag, or into the chest when the bag is full. A first jar goes on at once.</summary>
    /// <returns>Whether she has it now.</returns>
    private bool Give(Belongings to, string thing)
    {
        if (to.Has(thing))
        {
            return true;
        }

        ThingStack given = new(thing);

        if (to.Grids.Add(Belongings.Bag, given) != MoveAnswer.Done && to.Grids.Add(Belongings.Chest, given) != MoveAnswer.Done)
        {
            return false;
        }

        if (!to.HasJar && to.Grids.Find(Belongings.Bag, thing) is SquarePlace place && fight.Carrying.Jars.Contains(thing))
        {
            to.Grids.Send(place, Belongings.Worn);
        }

        return true;
    }
}
