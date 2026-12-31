// 261231_code
// 261231_documentation
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Inventory;
using Shvlchck.InventoryViews;

namespace Shvlchck.Games.ActionRoguelite.Bag;

/// <summary>The page with the bag, the storage chest and what she wears. The engine leads it, and this says what her things do.</summary>
internal sealed class BagPage : IInventoryGame
{
    private readonly BagLookFile look;
    private readonly ThingStack[] wornBefore;

    /// <param name="holder">Whoever holds what she has.</param>
    /// <param name="pageLook">Where everything is on the page.</param>
    /// <param name="look">What the game says about things.</param>
    public BagPage(IBagHolder holder, InventoryLookFile pageLook, BagLookFile look)
    {
        this.look = look;
        Holder = holder;
        Page = new InventoryPage(Belongings.Grids, pageLook, this);
        wornBefore = Belongings.Grids.GetSquares(Belongings.Worn).ToArray();
    }

    /// <summary>Whoever holds the things.</summary>
    public IBagHolder Holder { get; }

    public InventoryPage Page { get; }

    private Belongings Belongings => Holder.Belongings;

    /// <summary>Plays one step.</summary>
    /// <returns>Whether the player leaves the page.</returns>
    public bool Step(in InventoryInput input)
    {
        if (Page.Step(input))
        {
            return true;
        }

        CountWorn();
        return false;
    }

    /// <summary>The storage chest stands beside the well in the village. Everything else is always with her.</summary>
    public bool IsOpen(int grid)
    {
        return grid != Belongings.Chest || Holder.IsChestHere;
    }

    /// <summary>From the chest, everything goes into the bag. What she wears goes into the chest where there is one.</summary>
    public int FindGoal(SquarePlace place)
    {
        return place.Grid == Belongings.Chest || (place.Grid == Belongings.Worn && !Holder.IsChestHere) ? Belongings.Bag : Belongings.Chest;
    }

    public InventoryReply Use(SquarePlace place)
    {
        string thing = Belongings.Grids[place].Thing;

        if (place.Grid == Belongings.Worn)
        {
            return InventoryReply.From(Belongings.Grids.Send(place, Belongings.Bag));
        }

        if (Belongings.Rules.Wearables.Contains(thing))
        {
            return InventoryReply.From(Belongings.Grids.Send(place, Belongings.Worn));
        }

        if (thing != CarryingRules.Cake)
        {
            return InventoryReply.Refuse(look.Texts.NoUse);
        }

        (bool ate, CarryingNews news) = Holder.TryEat();
        return new InventoryReply(ate ? InventoryDeed.Used : InventoryDeed.Refused, CarryingWords.Fill(look.GetText(news.Kind), news, Belongings));
    }

    public InventoryReply PutDown(SquarePlace place)
    {
        return Holder.CanPutDown ? InventoryReply.From(Holder.PutDown(place), look.Texts.PutDown) : InventoryReply.Refuse(look.Texts.NotHere);
    }

    /// <summary>What she puts on counts at once.</summary>
    private void CountWorn()
    {
        ReadOnlySpan<ThingStack> worn = Belongings.Grids.GetSquares(Belongings.Worn);

        if (!worn.SequenceEqual(wornBefore))
        {
            worn.CopyTo(wornBefore);
            Holder.CountWorn();
        }
    }
}
