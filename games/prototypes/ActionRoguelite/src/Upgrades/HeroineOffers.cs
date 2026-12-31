// 261231_code
// 261231_documentation
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Numbers;

namespace Shvlchck.Games.ActionRoguelite.Upgrades;

/// <summary>Finds the upgrades that she can choose from. The engine finds what is useful, and this adds which tool and jar an upgrade needs.</summary>
/// <param name="file">The upgrades.</param>
internal sealed class HeroineOffers(UpgradesFile file)
{
    /// <summary>The number that says how many jars she takes into a room.</summary>
    private const string JarsNumber = "jars";

    private readonly UpgradeOffers offers = file.CreateOffers();

    /// <summary>Chooses different upgrades that all do something for her. There are fewer when not enough are left.</summary>
    /// <param name="upgrades">How often she has each upgrade.</param>
    /// <param name="tool">The name of her tool.</param>
    /// <param name="jar">The name of her jar.</param>
    /// <param name="seed">The same seed offers the same.</param>
    /// <param name="worn">What the things that she wears do, or null for nothing.</param>
    /// <param name="leftOut">Upgrades that must not come, or null for none.</param>
    /// <returns>The names of the upgrades.</returns>
    public IReadOnlyList<string> Choose(
        IReadOnlyDictionary<string, int> upgrades, string tool, string jar, int seed, IReadOnlyList<NumberSource>? worn = null,
        IReadOnlyList<string>? leftOut = null)
    {
        return offers.Choose(upgrades, file.Choices, seed, name => leftOut?.Contains(name) != true && Fits(name, tool, jar), worn);
    }

    /// <summary>Finds out whether one more of an upgrade would do something for her.</summary>
    public bool IsUseful(
        string name, IReadOnlyDictionary<string, int> upgrades, string tool, string jar, IReadOnlyList<NumberSource>? worn = null)
    {
        return Fits(name, tool, jar) && offers.IsUseful(name, upgrades, worn);
    }

    /// <summary>Finds what one more of an upgrade would change.</summary>
    /// <returns>Each number that changes, with what it is before and after.</returns>
    public IReadOnlyList<NumberStep> FindSteps(string name, IReadOnlyDictionary<string, int> upgrades, IReadOnlyList<NumberSource>? worn = null)
    {
        return offers.FindSteps(name, upgrades, worn);
    }

    private bool Fits(string name, string tool, string jar)
    {
        UpgradeEntry entry = file.Upgrades[name];
        return entry.Tools?.Contains(tool) != false
            && entry.Jars?.Contains(jar) != false
            && !(jar.Length == 0 && entry.Changes.Any(change => change.Number == JarsNumber));
    }
}
