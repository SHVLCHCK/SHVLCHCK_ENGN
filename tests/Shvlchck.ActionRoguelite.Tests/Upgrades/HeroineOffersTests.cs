// 261231_code
// 261231_documentation
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Upgrades;
using Shvlchck.Numbers;

namespace Shvlchck.ActionRoguelite.Tests.Upgrades;

public sealed class HeroineOffersTests
{
    private readonly FightFiles files = Load();

    /// <summary>Goes through thousands of offers while she collects, with each tool and each jar.</summary>
    [Fact]
    public void AnOfferNeverHoldsSomethingUselessOrTheSameTwice()
    {
        HeroineOffers offers = new(files.Upgrades);
        HashSet<string> seen = [];

        foreach (ToolEntry tool in files.Heroine.Tools)
        {
            foreach (JarEntry jar in files.Heroine.Jars)
            {
                for (int seed = 0; seed < 40; seed++)
                {
                    IReadOnlyDictionary<string, int> owned = new Dictionary<string, int>();

                    for (int choice = 0; choice < 60; choice++)
                    {
                        IReadOnlyList<string> names = offers.Choose(owned, tool.Name, jar.Name, (seed * 1000) + choice);
                        Assert.Equal(names.Count, names.Distinct().Count());
                        Assert.All(names, name => AssertIsUseful(name, owned, tool.Name, jar.Name));
                        seen.UnionWith(names);

                        if (names.Count == 0)
                        {
                            break;
                        }

                        Assert.True(names.Count == files.Upgrades.Choices || owned.Values.Sum() > 25, "There were fewer than three cards although she has little.");
                        owned = UpgradeOffers.AddOne(owned, names[choice % names.Count]);
                    }

                    Assert.All(owned, upgrade => Assert.InRange(upgrade.Value, 1, files.Upgrades.Upgrades[upgrade.Key].Most));
                }
            }
        }

        Assert.Equal(files.Upgrades.Upgrades.Count, seen.Count);
    }

    [Fact]
    public void TheSameNumberGivesTheSameOffer()
    {
        HeroineOffers offers = new(files.Upgrades);
        Dictionary<string, int> none = [];
        Assert.Equal(offers.Choose(none, "shovel", "bees", 12), offers.Choose(none, "shovel", "bees", 12));
        Assert.True(Enumerable.Range(0, 20).Select(seed => string.Join(' ', offers.Choose(none, "shovel", "bees", seed))).Distinct().Count() > 10);
    }

    /// <summary>What the card says has to be what the numbers do.</summary>
    [Fact]
    public void EveryCardShowsAChange()
    {
        HeroineOffers offers = new(files.Upgrades);

        foreach ((string name, UpgradeEntry upgrade) in files.Upgrades.Upgrades)
        {
            Dictionary<string, int> owned = [];

            for (int count = 0; count < upgrade.Most; count++)
            {
                IReadOnlyList<NumberStep> steps = offers.FindSteps(name, owned);
                Assert.NotEmpty(steps);
                Assert.All(steps, step => Assert.NotEqual(step.Before, step.After));
                owned[name] = count + 1;
            }

            Assert.False(offers.IsUseful(name, owned, upgrade.Tools?[0] ?? "shovel", upgrade.Jars?[0] ?? "bees"), $"'{name}' comes once too often.");
        }
    }

    private void AssertIsUseful(string name, IReadOnlyDictionary<string, int> owned, string tool, string jar)
    {
        UpgradeEntry upgrade = files.Upgrades.Upgrades[name];
        Assert.True(upgrade.Tools?.Contains(tool) != false, $"'{name}' does nothing for the {tool}.");
        Assert.True(upgrade.Jars?.Contains(jar) != false, $"'{name}' does nothing for the {jar}.");
        Assert.True(owned.GetValueOrDefault(name) < upgrade.Most, $"She has '{name}' as often as she can.");
    }

    private static FightFiles Load()
    {
        using GameData data = TestRoom.OpenGame();
        return FightFiles.Load(data);
    }
}
