// 261226_code
// 261226_documentation
using Shvlchck.Games.DeepSett.Files;
using Shvlchck.Games.DeepSett.Items;
using Shvlchck.Games.DeepSett.Saving;

namespace Shvlchck.DeepSett.Tests.Items;

/// <summary>What she carries, and the screen that shows it.</summary>
public sealed class InventoryTests
{
    private static readonly ItemsFile Items = new()
    {
        Items = new Dictionary<string, ItemEntry>
        {
            ["key"] = new ItemEntry { Kind = ItemKind.Key, Name = "Key", About = "A key." },
            ["bucket"] = new ItemEntry { Kind = ItemKind.Quest, Name = "Bucket", About = "A bucket." },
            ["cake"] = new ItemEntry { Kind = ItemKind.Food, Name = "Cake", About = "A cake.", Heals = 3 },
            ["comb"] = new ItemEntry { Kind = ItemKind.Comb, Name = "Comb", About = "A comb." },
        },
    };

    private readonly GameMemory memory = new();
    private readonly Inventory inventory;

    public InventoryTests()
    {
        inventory = new Inventory(Items, memory);
    }

    [Theory]
    [InlineData("key", 1)]
    [InlineData("bucket", 1)]
    [InlineData("cake", 3)]
    [InlineData("comb", 3)]
    public void ThereIsOnlyOneOfEachKeyAndQuestThing(string id, int expected)
    {
        for (int time = 0; time < 3; time++)
        {
            inventory.Add(id);
        }

        Assert.Equal(expected, inventory.Count(id));
        Assert.True(memory.HasFact($"found-{id}"));
    }

    [Fact]
    public void EachCombIsOneMoreHit()
    {
        inventory.Add("cake");
        inventory.Add("comb");
        inventory.Add("comb");

        Assert.Equal(2, inventory.ExtraHits);
    }

    [Fact]
    public void AnEatenCakeIsGoneButStaysFound()
    {
        inventory.Add("cake");

        inventory.RemoveOne("cake");

        Assert.False(inventory.Has("cake"));
        Assert.Empty(inventory.ListHeld());
        Assert.True(memory.HasFact("found-cake"));
    }

    [Fact]
    public void ThingsAreListedInTheOrderOfTheFileWhateverOrderTheyWereFoundIn()
    {
        inventory.Add("comb");
        inventory.Add("key");
        inventory.Add("cake");

        Assert.Equal(["key", "cake", "comb"], inventory.ListHeld().Select(held => held.Id));
    }

    [Fact]
    public void TheScreenScrollsThroughMoreThingsThanFitOnIt()
    {
        foreach (string id in Items.Items.Keys)
        {
            inventory.Add(id);
        }

        InventoryScreen screen = new(inventory, visibleLines: 2);
        screen.Step(new InventoryInput(IsUp: false, IsDown: true, IsOtherPage: false, IsSelect: false, IsClose: false));
        screen.Step(new InventoryInput(IsUp: false, IsDown: true, IsOtherPage: false, IsSelect: false, IsClose: false));

        Assert.Equal(("cake", 1), (screen.Selected!.Value.Id, screen.List.FirstVisible));
    }

    [Fact]
    public void AThingCanBeChosenOnlyOnThePageOfTheThings()
    {
        inventory.Add("key");
        inventory.Add("cake");
        InventoryScreen screen = new(inventory, visibleLines: 5);
        InventoryInput select = new(IsUp: false, IsDown: false, IsOtherPage: false, IsSelect: true, IsClose: false);
        InventoryInput down = select with { IsSelect = false, IsDown = true };
        InventoryInput otherPage = select with { IsSelect = false, IsOtherPage = true };

        Assert.Equal("key", screen.Step(select)!.Value.Id);
        screen.Step(down);
        Assert.Equal("cake", screen.Step(select)!.Value.Id);

        screen.Step(otherPage);
        Assert.Equal(InventoryPage.Quests, screen.Page);
        Assert.Null(screen.Step(select));
    }

    [Fact]
    public void TheScreenClosesWhenThePlayerSaysSo()
    {
        InventoryScreen screen = new(inventory, visibleLines: 5);

        Assert.Null(screen.Selected);
        screen.Step(new InventoryInput(IsUp: false, IsDown: false, IsOtherPage: false, IsSelect: false, IsClose: true));

        Assert.True(screen.IsOver);
    }
}
