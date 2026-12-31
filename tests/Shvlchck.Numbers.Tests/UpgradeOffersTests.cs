// 261231_code
// 261231_documentation
namespace Shvlchck.Numbers.Tests;

/// <summary>What somebody can choose from. No test here knows a game.</summary>
public sealed class UpgradeOffersTests
{
    private static readonly Dictionary<string, NumberSettings> Numbers = new()
    {
        ["reach"] = new NumberSettings { Start = 1f, Least = 1f, Most = 3f },
        ["speed"] = new NumberSettings { Start = 1f, Least = 0.5f, Most = 2f },
    };

    private static readonly Dictionary<string, UpgradeSettings> Upgrades = new()
    {
        ["pole"] = Upgrade(2, "reach", add: 1f),
        ["boots"] = Upgrade(3, "speed", times: 1.1f),
        ["feather"] = Upgrade(1, "speed", times: 1.2f),
        ["rope"] = Upgrade(1, "reach", times: 1.5f),
    };

    private static readonly UpgradeOffers Offers = UpgradeOffers.Create(Numbers, Upgrades);

    [Fact]
    public void AnOfferNeverHoldsSomethingUselessOrTheSameTwice()
    {
        for (int seed = 0; seed < 200; seed++)
        {
            IReadOnlyDictionary<string, int> owned = new Dictionary<string, int>();

            while (Offers.Choose(owned, 3, seed) is { Count: > 0 } names)
            {
                Assert.Equal(names.Count, names.Distinct().Count());
                Assert.All(names, name => Assert.NotEmpty(Offers.FindSteps(name, owned)));
                owned = UpgradeOffers.AddOne(owned, names[0]);
            }

            Assert.All(owned, upgrade => Assert.InRange(upgrade.Value, 1, Upgrades[upgrade.Key].Most));
            Assert.Equal((3, 1), (owned["boots"], owned["feather"]));
        }
    }

    [Fact]
    public void TheSameSeedOffersTheSame()
    {
        Assert.Equal(Offers.Choose(None(), 2, 7), Offers.Choose(None(), 2, 7));
        Assert.True(Enumerable.Range(0, 20).Select(seed => string.Join(' ', Offers.Choose(None(), 2, seed))).Distinct().Count() > 3);
    }

    [Fact]
    public void AnUpgradeThatDoesNotFitIsNeverOffered()
    {
        Assert.All(Enumerable.Range(0, 50), seed => Assert.DoesNotContain("boots", Offers.Choose(None(), 4, seed, name => name != "boots")));
        Assert.Equal(3, Offers.Choose(None(), 4, 1, name => name != "boots").Count);
    }

    /// <summary>With the reach at its most because of something worn, a longer pole would do nothing.</summary>
    [Fact]
    public void WhatIsWornCountsBeforeTheUpgrades()
    {
        NumberSource gloves = new("gloves", 0, 1, [new NumberChange { Number = "reach", Add = 5f }]);
        Assert.True(Offers.IsUseful("pole", None()));
        Assert.False(Offers.IsUseful("pole", None(), [gloves]));
        Assert.DoesNotContain("pole", Offers.Choose(None(), 4, 1, others: [gloves]));
        Assert.Equal(["gloves", NumberReason.Limit], Offers.CountNumbers(None(), [gloves])["reach"].Reasons.Select(reason => reason.Source));
    }

    [Fact]
    public void AStepSaysWhatANumberIsBeforeAndAfter()
    {
        Assert.Equal([new NumberStep("reach", 2f, 3f)], Offers.FindSteps("pole", new Dictionary<string, int> { ["pole"] = 1 }));
    }

    [Fact]
    public void OneMoreLeavesTheOthersAsTheyAre()
    {
        Dictionary<string, int> owned = new() { ["boots"] = 1 };
        Assert.Equal(2, UpgradeOffers.AddOne(owned, "boots")["boots"]);
        Assert.Equal(1, owned["boots"]);
    }

    private static Dictionary<string, int> None()
    {
        return [];
    }

    private static UpgradeSettings Upgrade(int most, string number, float? add = null, float? times = null)
    {
        return new UpgradeSettings { Most = most, Changes = [new NumberChange { Number = number, Add = add, Times = times }] };
    }
}
