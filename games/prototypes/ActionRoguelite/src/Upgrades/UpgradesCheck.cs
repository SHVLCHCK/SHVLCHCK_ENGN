// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Numbers;

namespace Shvlchck.Games.ActionRoguelite.Upgrades;

/// <summary>Finds the mistakes in <c>fight/upgrades.json</c> that its format cannot find, such as an upgrade that changes nothing.</summary>
internal static class UpgradesCheck
{
    /// <summary>Checks the file.</summary>
    /// <param name="file">The upgrades.</param>
    /// <param name="heroine">Her tools and jars.</param>
    /// <exception cref="ShvlchckException">Thrown for the first mistake.</exception>
    public static void ThrowIfWrong(UpgradesFile file, HeroineFile heroine)
    {
        if (FindMistake(file, heroine) is string mistake)
        {
            throw DataMistake.In(UpgradesFile.FileName, mistake);
        }
    }

    private static string? FindMistake(UpgradesFile file, HeroineFile heroine)
    {
        return FindMistakeOfNumbers(file)
            ?? file.Upgrades
                .Select(upgrade => FindMistake(file, heroine, upgrade.Key, upgrade.Value) is string mistake ? $"upgrades.{upgrade.Key}: {mistake}" : null)
                .FirstOrDefault(mistake => mistake is not null);
    }

    private static string? FindMistakeOfNumbers(UpgradesFile file)
    {
        if (HeroineNumbers.All.FirstOrDefault(name => !file.Numbers.ContainsKey(name)) is string missing)
        {
            return $"'numbers' needs '{missing}'.";
        }

        if (file.Numbers.Keys.FirstOrDefault(name => !HeroineNumbers.All.Contains(name)) is string unknown)
        {
            return $"numbers.{unknown}: The game does not know this number. It knows {string.Join(", ", HeroineNumbers.All)}.";
        }

        // The numbers are put on top of what the other files say, so at the start they must not change anything.
        foreach ((string name, ShownNumber number) in file.Numbers)
        {
            float? start = number.Shown == NumberKind.Share ? 1f : name is HeroineNumbers.MoreHearts or HeroineNumbers.Damage ? 0f : null;

            if (start is float needed && number.Start != needed)
            {
                return $"numbers.{name}: 'start' must be {needed}, because the number is put on top of what other files say. Change those instead.";
            }
        }

        return file.Numbers
            .Select(number => number.Value.FindMistake() is string mistake ? $"numbers.{number.Key}: {mistake}." : null)
            .FirstOrDefault(mistake => mistake is not null);
    }

    private static string? FindMistake(UpgradesFile file, HeroineFile heroine, string name, UpgradeEntry upgrade)
    {
        if (upgrade.Tools?.FirstOrDefault(tool => heroine.Tools.All(entry => entry.Name != tool)) is string unknownTool)
        {
            return $"There is no tool '{unknownTool}'.";
        }

        if (upgrade.Jars?.FirstOrDefault(jar => heroine.Jars.All(entry => entry.Name != jar)) is string unknownJar)
        {
            return $"There is no jar '{unknownJar}'.";
        }

        foreach (NumberChange change in upgrade.Changes)
        {
            if (!file.Numbers.ContainsKey(change.Number))
            {
                return $"There is no number '{change.Number}'.";
            }

            if (change.IsIdle)
            {
                return $"The change of '{change.Number}' does nothing. Give it an 'add' other than 0 or a 'times' other than 1.";
            }
        }

        UpgradeOffers offers = new(file);
        int useful = Enumerable.Range(0, upgrade.Most)
            .TakeWhile(count => offers.FindChanges(name, new Dictionary<string, int> { [name] = count }).Count > 0)
            .Count();
        return useful == upgrade.Most
            ? null
            : $"Number {useful + 1} of it changes nothing. Lower its 'most' to {useful}, or let the number go farther.";
    }
}
