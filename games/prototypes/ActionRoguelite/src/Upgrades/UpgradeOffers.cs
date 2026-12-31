// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Numbers;

namespace Shvlchck.Games.ActionRoguelite.Upgrades;

/// <summary>Finds the upgrades that she can choose from.</summary>
/// <param name="file">The upgrades.</param>
internal sealed class UpgradeOffers(UpgradesFile file)
{
    /// <summary>The number that says how many jars she takes into a room.</summary>
    private const string JarsNumber = "jars";

    /// <summary>Chooses different upgrades that all do something for her. There are fewer when not enough are left.</summary>
    /// <param name="upgrades">How often she has each upgrade.</param>
    /// <param name="tool">The name of her tool.</param>
    /// <param name="jar">The name of her jar.</param>
    /// <param name="seed">The same seed offers the same.</param>
    /// <param name="worn">What the things that she wears do, or null for nothing.</param>
    /// <returns>The names of the upgrades.</returns>
    public IReadOnlyList<string> Choose(
        IReadOnlyDictionary<string, int> upgrades, string tool, string jar, int seed, IReadOnlyList<NumberSource>? worn = null,
        IReadOnlyList<string>? leftOut = null)
    {
        List<string> useful =
        [
            .. file.Upgrades.Keys.Order(StringComparer.Ordinal).Where(name => leftOut?.Contains(name) != true && IsUseful(name, upgrades, tool, jar, worn)),
        ];
        RandomNumbers random = new(seed);
        List<string> offer = [];

        while (offer.Count < file.Choices && useful.Count > 0)
        {
            int index = random.NextInteger(0, useful.Count - 1);
            offer.Add(useful[index]);
            useful.RemoveAt(index);
        }

        return offer;
    }

    /// <summary>Finds out whether one more of an upgrade would do something for her.</summary>
    public bool IsUseful(
        string name, IReadOnlyDictionary<string, int> upgrades, string tool, string jar, IReadOnlyList<NumberSource>? worn = null)
    {
        UpgradeEntry entry = file.Upgrades[name];
        return upgrades.GetValueOrDefault(name) < entry.Most
            && entry.Tools?.Contains(tool) != false
            && entry.Jars?.Contains(jar) != false
            && !(jar.Length == 0 && entry.Changes.Any(change => change.Number == JarsNumber))
            && FindChanges(name, upgrades, worn).Count > 0;
    }

    /// <summary>Finds what one more of an upgrade would change.</summary>
    /// <returns>Each number that changes, with what it is before and after.</returns>
    public IReadOnlyList<UpgradeStep> FindChanges(
        string name, IReadOnlyDictionary<string, int> upgrades, IReadOnlyList<NumberSource>? worn = null)
    {
        IReadOnlyDictionary<string, NumberResult> before = UpgradeMath.CountNumbers(file, upgrades, worn);
        IReadOnlyDictionary<string, NumberResult> after = UpgradeMath.CountNumbers(file, AddOne(upgrades, name), worn);
        return
        [
            .. file.Upgrades[name].Changes
                .Select(change => new UpgradeStep(change.Number, before[change.Number].Value, after[change.Number].Value))
                .Where(step => step.Before != step.After),
        ];
    }

    /// <summary>Gives the upgrades with one more. The ones that it gets stay as they are.</summary>
    public static IReadOnlyDictionary<string, int> AddOne(IReadOnlyDictionary<string, int> upgrades, string name)
    {
        return new SortedDictionary<string, int>(upgrades.ToDictionary(), StringComparer.Ordinal) { [name] = upgrades.GetValueOrDefault(name) + 1 };
    }
}

/// <summary>What one more upgrade does to a number.</summary>
/// <param name="Number">The name of the number.</param>
/// <param name="Before">What it is now.</param>
/// <param name="After">What it would be.</param>
internal readonly record struct UpgradeStep(string Number, float Before, float After);
