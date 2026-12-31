// 261231_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.Numbers;

/// <summary>Finds the upgrades that somebody can choose from, and what each of them would do.</summary>
/// <remarks>It keeps nothing about the player. The game remembers how often somebody has each upgrade, and hands that in.</remarks>
public sealed class UpgradeOffers
{
    private readonly SortedDictionary<string, NumberSettings> numbers;
    private readonly SortedDictionary<string, UpgradeSettings> upgrades;
    private readonly int group;

    private UpgradeOffers(SortedDictionary<string, NumberSettings> numbers, SortedDictionary<string, UpgradeSettings> upgrades, int group)
    {
        this.numbers = numbers;
        this.upgrades = upgrades;
        this.group = group;
    }

    /// <summary>Gets the numbers, by name.</summary>
    public IReadOnlyDictionary<string, NumberSettings> Numbers => numbers;

    /// <summary>Gets the upgrades, by name.</summary>
    public IReadOnlyDictionary<string, UpgradeSettings> Upgrades => upgrades;

    /// <summary>Prepares the offers.</summary>
    /// <typeparam name="TNumber">The game's record for a number, or <see cref="NumberSettings"/>.</typeparam>
    /// <typeparam name="TUpgrade">The game's record for an upgrade, or <see cref="UpgradeSettings"/>.</typeparam>
    /// <param name="numbers">The numbers, by name.</param>
    /// <param name="upgrades">The upgrades, by name.</param>
    /// <param name="group">
    /// When upgrades count among everything that changes numbers. Things in a lower group count first, as <see cref="NumberSource.Group"/> says.
    /// </param>
    /// <returns>The offers. <see cref="UpgradesCheck"/> finds mistakes in them.</returns>
    public static UpgradeOffers Create<TNumber, TUpgrade>(
        IReadOnlyDictionary<string, TNumber> numbers, IReadOnlyDictionary<string, TUpgrade> upgrades, int group = 1)
        where TNumber : NumberSettings
        where TUpgrade : UpgradeSettings
    {
        ArgumentNullException.ThrowIfNull(numbers);
        ArgumentNullException.ThrowIfNull(upgrades);
        return new UpgradeOffers(
            new(numbers.ToDictionary(number => number.Key, NumberSettings (number) => number.Value), StringComparer.Ordinal),
            new(upgrades.ToDictionary(upgrade => upgrade.Key, UpgradeSettings (upgrade) => upgrade.Value), StringComparer.Ordinal),
            group);
    }

    /// <summary>Works out all numbers, with the reasons for each.</summary>
    /// <param name="owned">How often somebody has each upgrade.</param>
    /// <param name="others">Everything else that changes numbers, such as things that are worn, or null for nothing.</param>
    /// <returns>What each number has become, by name.</returns>
    /// <exception cref="KeyNotFoundException">Thrown when somebody has an upgrade that does not exist.</exception>
    public IReadOnlyDictionary<string, NumberResult> CountNumbers(IReadOnlyDictionary<string, int> owned, IReadOnlyList<NumberSource>? others = null)
    {
        ArgumentNullException.ThrowIfNull(owned);
        return NumberCounter.Count(
            numbers, [.. others ?? [], .. owned.Select(upgrade => new NumberSource(upgrade.Key, group, upgrade.Value, upgrades[upgrade.Key].Changes))]);
    }

    /// <summary>
    /// Chooses different upgrades that all do something now. Those that somebody has as often as possible, or that would change nothing because a
    /// number is at its limit, are never among them.
    /// </summary>
    /// <param name="owned">How often somebody has each upgrade.</param>
    /// <param name="count">How many to choose. There are fewer when not enough are left.</param>
    /// <param name="seed">The same seed offers the same.</param>
    /// <param name="fits">Says whether an upgrade fits, such as only for the tool that somebody holds. Null when all do.</param>
    /// <param name="others">Everything else that changes numbers, or null for nothing.</param>
    /// <returns>The names of the upgrades.</returns>
    public IReadOnlyList<string> Choose(
        IReadOnlyDictionary<string, int> owned, int count, int seed, Func<string, bool>? fits = null, IReadOnlyList<NumberSource>? others = null)
    {
        List<string> useful = [.. upgrades.Keys.Where(name => fits?.Invoke(name) != false && IsUseful(name, owned, others))];
        RandomNumbers random = new(seed);
        List<string> offer = [];

        while (offer.Count < count && useful.Count > 0)
        {
            int index = random.NextInteger(0, useful.Count - 1);
            offer.Add(useful[index]);
            useful.RemoveAt(index);
        }

        return offer;
    }

    /// <summary>Finds out whether one more of an upgrade would do something.</summary>
    /// <param name="name">The name of the upgrade.</param>
    /// <param name="owned">How often somebody has each upgrade.</param>
    /// <param name="others">Everything else that changes numbers, or null for nothing.</param>
    /// <returns>Whether it is allowed once more and changes a number.</returns>
    public bool IsUseful(string name, IReadOnlyDictionary<string, int> owned, IReadOnlyList<NumberSource>? others = null)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(owned);
        return owned.GetValueOrDefault(name) < upgrades[name].Most && FindSteps(name, owned, others).Count > 0;
    }

    /// <summary>Finds what one more of an upgrade would change.</summary>
    /// <param name="name">The name of the upgrade.</param>
    /// <param name="owned">How often somebody has each upgrade.</param>
    /// <param name="others">Everything else that changes numbers, or null for nothing.</param>
    /// <returns>Each number that changes, with what it is before and after.</returns>
    public IReadOnlyList<NumberStep> FindSteps(string name, IReadOnlyDictionary<string, int> owned, IReadOnlyList<NumberSource>? others = null)
    {
        IReadOnlyDictionary<string, NumberResult> before = CountNumbers(owned, others);
        IReadOnlyDictionary<string, NumberResult> after = CountNumbers(AddOne(owned, name), others);
        return
        [
            .. upgrades[name].Changes
                .Select(change => new NumberStep(change.Number, before[change.Number].Value, after[change.Number].Value))
                .Where(step => step.Before != step.After),
        ];
    }

    /// <summary>Gives the upgrades with one more. The ones that it gets stay as they are.</summary>
    /// <param name="owned">How often somebody has each upgrade.</param>
    /// <param name="name">The name of the new one.</param>
    /// <returns>The same with one more, in the order of the names.</returns>
    public static IReadOnlyDictionary<string, int> AddOne(IReadOnlyDictionary<string, int> owned, string name)
    {
        ArgumentNullException.ThrowIfNull(owned);
        ArgumentNullException.ThrowIfNull(name);
        return new SortedDictionary<string, int>(owned.ToDictionary(), StringComparer.Ordinal) { [name] = owned.GetValueOrDefault(name) + 1 };
    }
}
