// 261231_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.Numbers;

/// <summary>Finds the mistakes in upgrades that no schema can find, such as one that changes nothing.</summary>
public static class UpgradesCheck
{
    private const string Numbers = "numbers";
    private const string Upgrades = "upgrades";

    /// <summary>Checks the numbers and upgrades of a file.</summary>
    /// <remarks>The file needs the groups <c>numbers</c> and <c>upgrades</c>, each with an entry for every name.</remarks>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file, which was read before, such as <c>upgrades.json</c>.</param>
    /// <param name="offers">What was read from it.</param>
    /// <exception cref="ShvlchckException">Thrown when there are mistakes. The message lists them with their lines and columns.</exception>
    public static void ThrowIfWrong(GameData data, string fileName, UpgradeOffers offers)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(offers);
        byte[] contents = data.ReadBytes(fileName);
        string[] mistakes =
        [
            .. FindMistakes(offers).Select(mistake => $"{fileName}, {JsonPlaceFinder.FindName(contents, mistake.Group, mistake.Name)}: {mistake.Message}"),
        ];

        if (mistakes.Length > 0)
        {
            throw new ShvlchckException(NumberErrorCodes.WrongUpgrades, string.Join(Environment.NewLine, mistakes));
        }
    }

    /// <summary>Finds what is wrong with the changes of something that is no upgrade, such as boots that somebody wears.</summary>
    /// <typeparam name="TNumber">The game's record for a number, or <see cref="NumberSettings"/>.</typeparam>
    /// <param name="numbers">The numbers, by name.</param>
    /// <param name="changes">What the thing does.</param>
    /// <returns>What is wrong, or null.</returns>
    public static string? FindMistake<TNumber>(IReadOnlyDictionary<string, TNumber> numbers, IReadOnlyList<NumberChange> changes)
        where TNumber : NumberSettings
    {
        ArgumentNullException.ThrowIfNull(numbers);
        ArgumentNullException.ThrowIfNull(changes);

        if (changes.FirstOrDefault(change => !numbers.ContainsKey(change.Number)) is NumberChange unknown)
        {
            return $"There is no number '{unknown.Number}'. The numbers are: {string.Join(", ", numbers.Keys)}.";
        }

        if (changes.Count == 0)
        {
            return null;
        }

        IReadOnlyDictionary<string, NumberResult> results = NumberCounter.Count(numbers, [new NumberSource("", 0, 1, changes)]);
        return changes.FirstOrDefault(change => results[change.Number].Value == results[change.Number].Start) is NumberChange idle
            ? $"The change of '{idle.Number}' does nothing. Give it an 'add' other than 0 or a 'times' other than 1, within the limits of the number."
            : null;
    }

    private static IEnumerable<(string Group, string Name, string Message)> FindMistakes(UpgradeOffers offers)
    {
        (string Group, string Name, string Message)[] wrongNumbers =
        [
            .. offers.Numbers
                .Select(number => (Numbers, number.Key, Message: number.Value.FindMistake()))
                .Where(mistake => mistake.Message is not null)
                .Select(mistake => (mistake.Numbers, mistake.Key, $"{mistake.Message}.")),
        ];

        // With a wrong limit, nearly every upgrade would seem wrong too.
        return wrongNumbers.Length > 0
            ? wrongNumbers
            : offers.Upgrades.Keys
                .Select(name => (Upgrades, name, Message: FindMistake(offers, name)))
                .Where(mistake => mistake.Message is not null)
                .Select(mistake => (mistake.Upgrades, mistake.name, mistake.Message!));
    }

    private static string? FindMistake(UpgradeOffers offers, string name)
    {
        UpgradeSettings upgrade = offers.Upgrades[name];

        if (upgrade.Changes.FirstOrDefault(change => !offers.Numbers.ContainsKey(change.Number)) is NumberChange unknown)
        {
            return $"There is no number '{unknown.Number}'. The numbers are: {string.Join(", ", offers.Numbers.Keys)}.";
        }

        if (upgrade.Changes.FirstOrDefault(change => change.IsIdle) is NumberChange idle)
        {
            return $"The change of '{idle.Number}' does nothing. Give it an 'add' other than 0 or a 'times' other than 1.";
        }

        int useful = Enumerable.Range(0, upgrade.Most)
            .TakeWhile(count => offers.FindSteps(name, new Dictionary<string, int> { [name] = count }).Count > 0)
            .Count();
        return useful == upgrade.Most
            ? null
            : $"Number {useful + 1} of it changes nothing. Lower its 'most' to {useful}, or let the number go farther.";
    }
}
